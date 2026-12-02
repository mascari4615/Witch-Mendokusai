using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 모델 잔상의 모양. 2D 잔상 (MonsterDeathStyle) 값을 3D 에 옮긴 것
	/// - Alpha: 전체 투명도 곡선, Dissolve: 녹은 정도 곡선 (3D 는 셰이더 녹음이 없어 투명해지는 것으로 대신: 알파 x (1 - Dissolve))
	/// - Flash, FlashAmount: 처음에 번쩍이는 색과 세기 곡선. 곡선이 null 이면 해당 층 없음 (Alpha 가 null 이면 1 에서 0 으로 직선)
	/// </summary>
	public readonly struct AvatarAfterimageLook
	{
		public readonly Color Color;
		public readonly float Seconds;
		public readonly AnimationCurve Alpha;
		public readonly AnimationCurve Dissolve;
		public readonly Color Flash;
		public readonly AnimationCurve FlashAmount;
		public readonly int MaxParts;

		public AvatarAfterimageLook(Color color, float seconds, AnimationCurve alpha, AnimationCurve dissolve, Color flash, AnimationCurve flashAmount, int maxParts)
		{
			Color = color;
			Seconds = seconds;
			Alpha = alpha;
			Dissolve = dissolve;
			Flash = flash;
			FlashAmount = flashAmount;
			MaxParts = maxParts;
		}

		/// <summary> 대시 잔상. 겉모습은 사망 잔상 에셋과 같은 값 (수명, 투명도, 녹음, 번쩍임, 상한), 색은 대시가 정한 tint </summary>
		public static AvatarAfterimageLook FromDeathStyle(MonsterDeathStyle style, Color tint)
			=> new(tint, style.Seconds, style.AlphaCurve, style.DissolveCurve, style.FlashColor, style.FlashCurve, style.MaxGhosts);

		/// <summary> 둔화 잔상. 직선으로 사라지고 번쩍임 없음 </summary>
		public static AvatarAfterimageLook Fading(Color color, float seconds, int maxParts) => new(color, seconds, null, null, Color.clear, null, maxParts);

		/// <summary> 시간 진행도 (0 에서 1) 에서의 색. 알파가 곧 남은 진하기 </summary>
		public Color ColorAt(float progress)
		{
			float alpha = Alpha != null ? Alpha.Evaluate(progress) : 1f - progress;
			if (Dissolve != null)
				alpha *= 1f - Mathf.Clamp01(Dissolve.Evaluate(progress));
			Color result = Color;
			if (FlashAmount != null)
			{
				float amount = Mathf.Clamp01(FlashAmount.Evaluate(progress) * Flash.a);
				result.r = Mathf.Lerp(result.r, Flash.r, amount);
				result.g = Mathf.Lerp(result.g, Flash.g, amount);
				result.b = Mathf.Lerp(result.b, Flash.b, amount);
			}
			result.a = Color.a * Mathf.Clamp01(alpha);
			return result;
		}
	}

	/// <summary>
	/// 3D 모델의 지금 모습을 복사해 투명하게 녹이는 잔상 구동기 (대시 잔상, 둔화 잔상)
	/// - 렌더러마다 한 조각: 스킨드는 BakeMesh 로 지금 자세를 굳히고, 일반 메시는 같은 메시를 그대로 씀
	/// - 재질은 원본 재질을 복사해 투명 혼합으로 바꾼 것 (원본 셰이더가 _Surface, _SrcBlend, _DstBlend, _ZWrite 를 가진 표준 꼴이어야 함. 없는 속성은 건너뜀)
	///   외곽선과 림은 꺼서 복사본이 윤곽만 진하게 남지 않게 함
	/// - 조각 오브젝트와 메시는 풀로 재사용. 수는 AvatarAfterimageLook.MaxParts 까지, 넘으면 새 조각은 생략
	/// - 게임 시간으로 흐름. 히트스톱과 일시정지 동안 같이 멈춤. CombatFxRunner 와 같은 오브젝트에 처음 쓸 때 붙음 (장면이 바뀌면 같이 사라짐)
	/// </summary>
	public sealed class AvatarAfterimageDriver : MonoBehaviour
	{
		private static readonly int BASE_COLOR_ID = Shader.PropertyToID(PlayerBodyColorMath.BASE_COLOR_NAME);
		private static readonly int SURFACE_ID = Shader.PropertyToID("_Surface");
		private static readonly int SRC_BLEND_ID = Shader.PropertyToID("_SrcBlend");
		private static readonly int DST_BLEND_ID = Shader.PropertyToID("_DstBlend");
		private static readonly int ZWRITE_ID = Shader.PropertyToID("_ZWrite");
		private static readonly int OUTLINE_WIDTH_ID = Shader.PropertyToID("_OutlineWidth");
		private static readonly int RIM_STRENGTH_ID = Shader.PropertyToID("_RimStrength");
		private const string TRANSPARENT_KEYWORD = "_SURFACE_TYPE_TRANSPARENT";

		private static AvatarAfterimageDriver instance;

		public static AvatarAfterimageDriver Instance
		{
			get
			{
				if (instance == null)
					instance = CombatFxRunner.Instance.gameObject.AddComponent<AvatarAfterimageDriver>();
				return instance;
			}
		}

		private sealed class Part
		{
			public GameObject Object;
			public MeshFilter Filter;
			public MeshRenderer Renderer;
			public Mesh Baked;
			public int MaterialCount;
		}

		private struct Live
		{
			public Part Part;
			public AvatarAfterimageLook Look;
			public float Elapsed;
		}

		private readonly List<Live> live = new();
		private readonly Stack<Part> idle = new();
		private readonly Dictionary<Material, Material> ghostMaterials = new();
		private readonly List<Part> allParts = new();
		private MaterialPropertyBlock block;

		private void OnDestroy()
		{
			if (instance == this)
				instance = null;
			foreach (Material ghostMaterial in ghostMaterials.Values)
				Destroy(ghostMaterial);
			ghostMaterials.Clear();
			foreach (Part part in allParts)
				Destroy(part.Baked);
			allParts.Clear();
		}

		/// <summary> 지금 모습 복사본을 남기고 만든 조각 수를 돌려줌. 안 보이는 렌더러 (화면 밖, 1인칭으로 숨김) 는 건너뜀 </summary>
		public int Emit(IReadOnlyList<Renderer> sources, in AvatarAfterimageLook look)
		{
			block ??= new MaterialPropertyBlock();
			int made = 0;
			for (int i = 0; i < sources.Count; i++)
			{
				Renderer source = sources[i];
				if (source == null || source.enabled == false || source.isVisible == false)
					continue;
				if (live.Count >= look.MaxParts)
					break;
				if (TryCopy(source, out Part part) == false)
					continue;
				live.Add(new Live { Part = part, Look = look, Elapsed = 0f });
				Paint(part, look.ColorAt(0f));
				made++;
			}
			return made;
		}

		private bool TryCopy(Renderer source, out Part part)
		{
			part = null;
			Mesh mesh;
			Transform sourceTransform = source.transform;
			Vector3 scale = Vector3.one;
			if (source is SkinnedMeshRenderer skinned)
			{
				part = Rent();
				// 크기를 굳힌 채 구우므로 조각 오브젝트 크기는 1
				skinned.BakeMesh(part.Baked, true);
				mesh = part.Baked;
			}
			else if (source is MeshRenderer && source.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
			{
				part = Rent();
				mesh = filter.sharedMesh;
				scale = sourceTransform.lossyScale;
			}
			else
				return false;

			Transform partTransform = part.Object.transform;
			partTransform.SetPositionAndRotation(sourceTransform.position, sourceTransform.rotation);
			partTransform.localScale = scale;
			part.Object.layer = source.gameObject.layer;
			part.Filter.sharedMesh = mesh;

			Material[] shared = source.sharedMaterials;
			Material[] ghost = new Material[shared.Length];
			for (int index = 0; index < shared.Length; index++)
				ghost[index] = shared[index] != null ? GhostOf(shared[index]) : null;
			part.Renderer.sharedMaterials = ghost;
			part.MaterialCount = ghost.Length;
			part.Object.SetActive(true);
			return true;
		}

		private void Update()
		{
			if (live.Count == 0)
				return;
			float deltaTime = Time.deltaTime;
			for (int i = live.Count - 1; i >= 0; i--)
			{
				Live item = live[i];
				item.Elapsed += deltaTime;
				if (item.Elapsed >= item.Look.Seconds)
				{
					Release(item.Part);
					live.RemoveAt(i);
					continue;
				}
				live[i] = item;
				Paint(item.Part, item.Look.ColorAt(item.Elapsed / item.Look.Seconds));
			}
		}

		private void Paint(Part part, Color color)
		{
			block.SetColor(BASE_COLOR_ID, color);
			for (int index = 0; index < part.MaterialCount; index++)
				part.Renderer.SetPropertyBlock(block, index);
		}

		private Part Rent()
		{
			if (idle.Count > 0)
				return idle.Pop();
			GameObject partObject = new("AvatarAfterimagePart");
			partObject.transform.SetParent(transform, false);
			MeshRenderer meshRenderer = partObject.AddComponent<MeshRenderer>();
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			meshRenderer.lightProbeUsage = LightProbeUsage.Off;
			meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			Mesh baked = new() { name = "AvatarAfterimageBaked" };
			baked.MarkDynamic();
			Part created = new()
			{
				Object = partObject,
				Filter = partObject.AddComponent<MeshFilter>(),
				Renderer = meshRenderer,
				Baked = baked,
			};
			allParts.Add(created);
			return created;
		}

		private void Release(Part part)
		{
			part.Object.SetActive(false);
			part.Filter.sharedMesh = null;
			idle.Push(part);
		}

		// 원본 재질을 복사해 투명 혼합 꼴로. 원본마다 한 번만 만듦
		private Material GhostOf(Material source)
		{
			if (ghostMaterials.TryGetValue(source, out Material cached))
				return cached;
			Material ghost = new(source) { name = source.name + " (afterimage)" };
			SetIfPresent(ghost, SURFACE_ID, 1f);
			SetIfPresent(ghost, SRC_BLEND_ID, (float)BlendMode.SrcAlpha);
			SetIfPresent(ghost, DST_BLEND_ID, (float)BlendMode.OneMinusSrcAlpha);
			SetIfPresent(ghost, ZWRITE_ID, 0f);
			SetIfPresent(ghost, OUTLINE_WIDTH_ID, 0f);
			SetIfPresent(ghost, RIM_STRENGTH_ID, 0f);
			ghost.EnableKeyword(TRANSPARENT_KEYWORD);
			ghost.SetOverrideTag("RenderType", "Transparent");
			ghost.renderQueue = (int)RenderQueue.Transparent;
			ghostMaterials[source] = ghost;
			return ghost;
		}

		private static void SetIfPresent(Material material, int propertyId, float value)
		{
			if (material.HasProperty(propertyId))
				material.SetFloat(propertyId, value);
		}
	}
}

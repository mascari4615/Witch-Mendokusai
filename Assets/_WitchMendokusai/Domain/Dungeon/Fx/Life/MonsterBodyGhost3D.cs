using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 몬스터 몸의 사망 잔상. 죽는 순간 몸 (스킨 메시와 애니메이터 상태 그대로) 을 몬스터에서 떼어 받아 사망 동작을 끝까지 틀고 투명해지게 한 뒤, 풀에 넣어 다음 몬스터가 다시 씀
	/// - 몬스터 본체는 그대로 즉시 꺼짐. 떼어 낸 몸은 이 오브젝트의 자식이라 같이 꺼지지 않음
	/// - 몸 프리팹 (MonsterMeshBody.deathFadeProperties) 이 적은 재질 값 (Jelly Toon 은 투명도, 하이라이트, 외곽선 폭, 위습 셰이더는 _Fade) 을 0 까지 같은 비율로 내림 (MaterialPropertyBlock). 색과 피격 점멸 (_BaseColor, _Emission) 은 죽은 순간 값 그대로
	/// - 불투명 부위 (싹, 얼굴, 렌더 큐 2500 미만) 는 잔상 동안만 같은 재질을 투명 큐로 복사한 것으로 바꿔 그림. 복사본은 재질마다 하나를 모두가 나눠 씀
	/// - 수 상한은 사망 스타일의 MaxGhosts 를 2D 잔상 (MonsterLifeFxDriver) 과 나눠 씀. 넘으면 떼지 않고 몸은 몬스터와 같이 꺼짐
	/// - 게임 시간으로 흐름. 시간과 투명도 곡선은 몸 프리팹 (MonsterMeshBody) 의 값
	/// - CombatFxRunner 와 같은 오브젝트에 처음 쓸 때 붙음
	/// </summary>
	public sealed class MonsterBodyGhost3D : MonoBehaviour
	{
		private static MonsterBodyGhost3D instance;

		public static bool HasInstance => instance != null;

		public static MonsterBodyGhost3D Instance
		{
			get
			{
				if (instance == null)
					instance = CombatFxRunner.Instance.gameObject.AddComponent<MonsterBodyGhost3D>();
				return instance;
			}
		}

		/// <summary> 지금 떠 있는 3D 잔상 수. 2D 잔상 상한 계산이 같이 읽음 </summary>
		public static int ActiveCount => instance != null ? instance.ghosts.Count : 0;

		// 몸 하나의 렌더러별 원래 재질과 값. 풀에서 같은 몸이 다시 죽으면 그대로 씀
		private sealed class Fade
		{
			// 몸 프리팹 (MonsterMeshBody.DeathFadePropertyIds) 이 적은, 같은 비율로 0 까지 내릴 재질 값
			public int[] PropertyIds;
			public Renderer[] Renderers;
			public Material[] LiveMaterials;
			public Material[] GhostMaterials;
			public float[] BaseValues;
		}

		private struct Ghost
		{
			public MonsterMeshBody Body;
			public Fade Fade;
			public float Elapsed;
			public float Seconds;
		}

		private readonly List<Ghost> ghosts = new();
		private readonly Dictionary<GameObject, Stack<MonsterMeshBody>> freeBodies = new();
		private readonly Dictionary<MonsterMeshBody, Fade> fades = new();
		private readonly Dictionary<Material, Material> transparentCopies = new();
		private MaterialPropertyBlock properties;

		public int Count => ghosts.Count;

		/// <summary> 쉬는 몸 수 (프리팹별). 시험과 점검용 </summary>
		public int FreeCount(GameObject bodyPrefab) => freeBodies.TryGetValue(bodyPrefab, out Stack<MonsterMeshBody> stack) ? stack.Count : 0;

		/// <summary> 죽은 몸을 받아 잔상으로 틂. 상한이면 받지 않고 거짓 (몸은 몬스터에 남음) </summary>
		public bool TryTake(MonsterMeshBody body, MonsterDeathStyle style)
		{
			int spriteGhostCount = MonsterLifeFxDriver.HasInstance ? MonsterLifeFxDriver.Instance.GhostCount : 0;
			if (ghosts.Count + spriteGhostCount >= style.MaxGhosts)
				return false;

			body.Detach(transform);
			Fade fade = FadeOf(body);
			for (int i = 0; i < fade.Renderers.Length; i++)
				SwapMaterial(fade.Renderers[i], fade.GhostMaterials[i]);

			Ghost ghost = new() { Body = body, Fade = fade, Elapsed = 0f, Seconds = body.DeathSeconds(style) };
			ghosts.Add(ghost);
			ApplyFade(ghost);
			return true;
		}

		/// <summary> 쉬는 몸 하나를 parent 아래로 꺼내 줌. 없으면 null (부르는 쪽이 새로 만듦) </summary>
		public MonsterMeshBody RentFree(GameObject bodyPrefab, Transform parent)
		{
			if (freeBodies.TryGetValue(bodyPrefab, out Stack<MonsterMeshBody> stack) == false || stack.Count == 0)
				return null;
			MonsterMeshBody body = stack.Pop();
			Transform bodyTransform = body.transform;
			Transform prefabTransform = bodyPrefab.transform;
			bodyTransform.SetParent(parent, false);
			bodyTransform.SetLocalPositionAndRotation(prefabTransform.localPosition, prefabTransform.localRotation);
			bodyTransform.localScale = prefabTransform.localScale;
			return body;
		}

		private void Update() => Tick(Time.deltaTime);

		/// <summary> 잔상 시간을 흘림. 끝난 몸은 풀로 </summary>
		public void Tick(float deltaTime)
		{
			// 뒤에서부터. 끝난 칸은 맨 뒤 것으로 메우고 줄임
			for (int i = ghosts.Count - 1; i >= 0; i--)
			{
				Ghost ghost = ghosts[i];
				ghost.Elapsed += deltaTime;
				if (ghost.Body == null || ghost.Elapsed >= ghost.Seconds)
				{
					Recycle(i);
					continue;
				}
				ghosts[i] = ghost;
				ApplyFade(ghost);
			}
		}

		private void ApplyFade(in Ghost ghost)
		{
			properties ??= new MaterialPropertyBlock();
			float opacity = ghost.Body.DeathOpacity(ghost.Elapsed / ghost.Seconds);
			Fade fade = ghost.Fade;
			for (int i = 0; i < fade.Renderers.Length; i++)
			{
				Renderer bodyRenderer = fade.Renderers[i];
				// 몸이 넣어 둔 색과 점멸을 지우지 않게 받아서 덧씀
				bodyRenderer.GetPropertyBlock(properties);
				for (int j = 0; j < fade.PropertyIds.Length; j++)
					properties.SetFloat(fade.PropertyIds[j], fade.BaseValues[i * fade.PropertyIds.Length + j] * opacity);
				bodyRenderer.SetPropertyBlock(properties);
			}
		}

		private void Recycle(int index)
		{
			Ghost ghost = ghosts[index];
			int last = ghosts.Count - 1;
			ghosts[index] = ghosts[last];
			ghosts.RemoveAt(last);
			if (ghost.Body == null)
				return;

			Fade fade = ghost.Fade;
			for (int i = 0; i < fade.Renderers.Length; i++)
			{
				// 다음 주인이 SyncFromDummy 로 색을 다시 넣음. 내린 값이 남지 않게 통째로 비움
				fade.Renderers[i].SetPropertyBlock(null);
				SwapMaterial(fade.Renderers[i], fade.LiveMaterials[i]);
			}
			ghost.Body.gameObject.SetActive(false);
			if (freeBodies.TryGetValue(ghost.Body.Source, out Stack<MonsterMeshBody> stack) == false)
			{
				stack = new Stack<MonsterMeshBody>();
				freeBodies.Add(ghost.Body.Source, stack);
			}
			stack.Push(ghost.Body);
		}

		// 같은 재질이면 건드리지 않음. 불씨 VFX 의 렌더러 (VFXRenderer) 는 재질을 못 바꾸고, 같은 재질을 다시 넣어도 죽을 때마다 경고를 냄
		private static void SwapMaterial(Renderer bodyRenderer, Material material)
		{
			if (bodyRenderer.sharedMaterial != material)
				bodyRenderer.sharedMaterial = material;
		}

		private Fade FadeOf(MonsterMeshBody body)
		{
			if (fades.TryGetValue(body, out Fade fade))
				return fade;
			Renderer[] renderers = body.BodyRenderers;
			int[] propertyIds = body.DeathFadePropertyIds;
			fade = new Fade
			{
				PropertyIds = propertyIds,
				Renderers = renderers,
				LiveMaterials = new Material[renderers.Length],
				GhostMaterials = new Material[renderers.Length],
				BaseValues = new float[renderers.Length * propertyIds.Length],
			};
			for (int i = 0; i < renderers.Length; i++)
			{
				Material live = renderers[i].sharedMaterial;
				fade.LiveMaterials[i] = live;
				fade.GhostMaterials[i] = TransparentCopy(live);
				for (int j = 0; j < propertyIds.Length; j++)
				{
					int propertyId = propertyIds[j];
					fade.BaseValues[i * propertyIds.Length + j] = live != null && live.HasProperty(propertyId) ? live.GetFloat(propertyId) : 0f;
				}
			}
			fades.Add(body, fade);
			return fade;
		}

		// 불투명 큐 재질은 투명 큐 복사본으로. 불투명 큐에서 섞으면 뒤 땅보다 먼저 그려져 구멍이 남
		private Material TransparentCopy(Material live)
		{
			if (live == null || live.renderQueue >= (int)RenderQueue.GeometryLast)
				return live;
			if (transparentCopies.TryGetValue(live, out Material copy))
				return copy;
			copy = new Material(live) { name = live.name + " (death ghost)", renderQueue = (int)RenderQueue.Transparent };
			transparentCopies.Add(live, copy);
			return copy;
		}

		private void OnDestroy()
		{
			if (instance == this)
				instance = null;
			foreach (Material copy in transparentCopies.Values)
				DestroyMaterial(copy);
			transparentCopies.Clear();
		}

		private static void DestroyMaterial(Material material)
		{
			if (Application.isPlaying)
				Destroy(material);
			else
				DestroyImmediate(material);
		}
	}
}

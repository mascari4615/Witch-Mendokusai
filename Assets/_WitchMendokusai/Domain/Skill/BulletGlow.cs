using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 플레이어 탄 가시성 층. 프리팹 그림 위 입체 알맹이 (타원체), 카메라를 보는 후광, 꼬리, 발사 순간 총구 섬광
	// - 모든 무기의 탄이 같은 길 (BulletMovement 가 처음 쓸 때 부착). 크기, 색, 수명은 SurvivalFeelConfig.PlayerBullet
	// - 풀링된 탄 안에 한 번만 생성, 재사용 때는 꼬리만 비움. 발사마다 할당 없음
	[DisallowMultipleComponent]
	public sealed class BulletGlow : MonoBehaviour
	{
		private static Mesh sphereMesh;
		private static readonly Dictionary<Color32, Mesh> quadMeshes = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics()
		{
			sphereMesh = null;
			quadMeshes.Clear();
			coreBlock = null;
		}

		private Transform root;
		private Transform core;
		private Transform halo;
		private MeshRenderer coreRenderer;
		private MeshFilter haloFilter;
		private TrailRenderer trail;
		private BulletMovement movement;
		private bool built;

		private void OnDisable()
		{
			if (root != null)
				root.gameObject.SetActive(false);
		}

		// 탄이 방향과 시작 자리를 정한 직후에 부름
		public void Begin(BulletMovement owner)
		{
			BulletLook look = ResourceManager.Instance.SurvivalFeel.PlayerBullet;
			movement = owner;
			if (built == false)
				Build(look);
			root.gameObject.SetActive(look.Enabled);
			if (look.Enabled == false)
				return;
			Apply(look);
			Vector3 center = Center;
			root.position = center;
			Face(owner.MoveDirection);
			trail.Clear();
			if (SurvivalFeel.Instance != null)
				SurvivalFeel.Instance.OnPlayerShot(center, owner.MoveDirection);
		}

		private Vector3 Center => transform.position + Vector3.up * movement.BodyCenterOffsetY;

		private void LateUpdate()
		{
			if (built == false || root.gameObject.activeSelf == false)
				return;
			root.position = Center;
			Face(movement.MoveDirection);
			Camera viewCamera = ViewCameraResolver.Current;
			if (viewCamera != null)
				halo.rotation = viewCamera.transform.rotation;
		}

		private void Face(Vector3 direction)
		{
			if (direction.sqrMagnitude > 0.0001f)
				core.rotation = Quaternion.LookRotation(direction);
		}

		private void Build(BulletLook look)
		{
			SurvivalFeelConfig config = ResourceManager.Instance.SurvivalFeel;
			root = new GameObject("BulletGlow").transform;
			root.SetParent(transform, false);

			core = NewRenderer("Core", SphereMesh(), config.BulletCoreMaterial, out coreRenderer, out _);
			halo = NewRenderer("Halo", QuadMesh(look.HaloColor), config.FlashMaterial, out _, out haloFilter);

			GameObject trailHost = new("Trail");
			trailHost.transform.SetParent(root, false);
			trail = trailHost.AddComponent<TrailRenderer>();
			trail.sharedMaterial = config.BulletTrailMaterial;
			trail.alignment = LineAlignment.View;
			trail.numCapVertices = 3;
			trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			trail.receiveShadows = false;
			built = true;
		}

		private Transform NewRenderer(string objectName, Mesh mesh, Material material, out MeshRenderer meshRenderer, out MeshFilter meshFilter)
		{
			GameObject host = new(objectName);
			host.transform.SetParent(root, false);
			meshFilter = host.AddComponent<MeshFilter>();
			meshFilter.sharedMesh = mesh;
			meshRenderer = host.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = material;
			meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			return host.transform;
		}

		// 수치는 발사마다 읽어 에셋을 고치면 다음 탄부터 반영
		private void Apply(BulletLook look)
		{
			core.localScale = new Vector3(look.CoreDiameter, look.CoreDiameter, look.CoreLength);
			if (coreRenderer != null)
				coreRenderer.SetPropertyBlock(CoreBlock(look.CoreColor));
			halo.localScale = Vector3.one * look.HaloDiameter;
			if (haloFilter != null)
				haloFilter.sharedMesh = QuadMesh(look.HaloColor);
			trail.time = look.TrailSeconds;
			trail.widthMultiplier = look.TrailWidth;
			trail.widthCurve = TrailTaper;
			trail.colorGradient = TrailFade(look.TrailColor);
		}

		private static readonly AnimationCurve TrailTaper = AnimationCurve.Linear(0f, 1f, 1f, 0f);
		private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");
		private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
		private static MaterialPropertyBlock coreBlock;

		private static MaterialPropertyBlock CoreBlock(Color color)
		{
			coreBlock ??= new MaterialPropertyBlock();
			coreBlock.SetColor(BASE_COLOR_ID, color);
			coreBlock.SetColor(COLOR_ID, color);
			return coreBlock;
		}

		private static Gradient TrailFade(Color color)
		{
			Gradient gradient = new();
			gradient.SetKeys(
				new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
				new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
			return gradient;
		}

		private static Mesh SphereMesh()
		{
			if (sphereMesh != null)
				return sphereMesh;
			GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			sphereMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
			Destroy(primitive);
			return sphereMesh;
		}

		// 정점 색이 후광 색인 한 장 짜리. 색마다 하나를 나눠 씀
		private static Mesh QuadMesh(Color color)
		{
			Color32 key = color;
			if (quadMeshes.TryGetValue(key, out Mesh cached) && cached != null)
				return cached;
			Mesh mesh = new() { name = "BulletHaloQuad" };
			mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
			mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
			mesh.colors = new[] { color, color, color, color };
			mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
			mesh.UploadMeshData(true);
			quadMeshes[key] = mesh;
			return mesh;
		}
	}
}

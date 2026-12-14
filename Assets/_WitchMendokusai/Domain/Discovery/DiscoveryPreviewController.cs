using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WitchMendokusai
{
	/// <summary>
	/// 도감 디테일 일러스트 영역의 3D 미리보기. 별도 메뉴 카메라 + RenderTexture + 모델 mount.
	/// DiscoveryDetailPanel 좌측이 RT.image 로 받아서 표시. 카드 swap 시 prefab 만 갈음 (카메라/RT 재사용).
	///
	/// 기본 보기: prefab 이 없으면 회전하는 placeholder Cube (손으로 쓴 코드)
	/// 몬스터 몸 보기 (ShowBody): 자동 회전 없이 3/4 각도, 몸 크기에 맞춘 카메라. 끌어서 회전.
	/// 단계 B (예정): entry.PreviewPrefab 로 swap. PreviewPrefab null 이면 Hide() — Detail Panel 이 정적 Icon 폴백.
	/// 단계 C (예정): World Space UIDocument 추가 (모델 옆 라벨 3D anchor).
	/// </summary>
	public class DiscoveryPreviewController : MonoBehaviour
	{
		// TASK-WM-133 — static Instance/TryGetExistingInstance 삭제. RegisterLeaf
		// prefab + DontDestroyOnLoad 가 단일성 보장(DI 소유), caller 는
		// UIRoot panel-root owner-push 된 UIServices 경유 획득.
		private const int RT_RESOLUTION = 512;
		private const int CAMERA_LAYER = 30; // 도감 미리보기 전용 layer (다른 씬 객체 안 비춤)

		private Camera previewCamera;
		private GameObject modelMount;
		private GameObject currentModel;
		private RenderTexture renderTexture;
		private bool isDragging;
		// 몬스터 몸 보기는 자동 회전 없이 끌어서만 돌림 (사용자 승인 설계). 기존 일러스트 미리보기는 자동 회전 유지.
		private bool autoRotateEnabled = true;
		private bool hasBodyFrame;
		private Vector3 bodyFocusCenter;
		private Vector3 bodyViewDirection;
		private float bodyBaseDistance;
		private float bodyZoomScale = 1f;

		private const float HALF_TURN_DEGREES = 180f;

		[Header("Preview Camera")]
		[SerializeField] private Vector3 cameraLocalPosition = new(0f, 1.2f, -2.5f);
		// 카메라가 바라보는 지점의 높이 — 모델 발밑이 아니라 몸통을 보게 하는 값.
		[SerializeField] private float cameraLookHeight = 0.5f;
		[SerializeField] private float cameraFieldOfView = 35f;
		[SerializeField] private Color previewBackgroundColor = new(0.12f, 0.13f, 0.16f, 1f);

		[Header("Rotation")]
		[SerializeField] private float autoRotateSpeed = 30f;
		// 마우스 1픽셀 끌 때 도는 각도.
		[SerializeField] private float dragYawSensitivity = 0.5f;

		[Header("Monster Body View")]
		// 3/4 각도: 몸 정면이 카메라를 향한 상태에서 옆으로 돌린 각도
		[SerializeField] private float bodyViewYaw = 30f;
		// 눈높이에서 살짝 내려다보는 각도
		[SerializeField] private float bodyViewPitch = 6f;
		// 이 길이의 몸이 bodyBaseFill 만큼 칸을 채움
		[SerializeField] private float referenceBodyExtent = 1.2f;
		[SerializeField] private float bodyBaseFill = 0.88f;
		[SerializeField] private float bodyMinFill = 0.7f;
		[SerializeField] private float bodyMaxFill = 0.95f;
		[SerializeField] private float zoomStep = 0.12f;
		[SerializeField] private float zoomMinScale = 0.55f;
		[SerializeField] private float zoomMaxScale = 1.6f;

		public RenderTexture RenderTexture => renderTexture;

		private void Awake()
		{
			BuildStage();
			ShowPlaceholder();
		}

		private void BuildStage()
		{
			// 공간 격리 — 메인 씬 Local Volume / Reflection Probe / GI bounds 밖으로.
			transform.position = new Vector3(10000f, 10000f, 10000f);

			renderTexture = new RenderTexture(RT_RESOLUTION, RT_RESOLUTION, 24, RenderTextureFormat.ARGB32)
			{
				name = "DiscoveryPreviewRT",
				antiAliasing = 2,
			};
			renderTexture.Create();

			GameObject cameraObject = new("DiscoveryPreviewCamera");
			cameraObject.transform.SetParent(transform);
			cameraObject.transform.localPosition = cameraLocalPosition;
			cameraObject.transform.LookAt(transform.position + Vector3.up * cameraLookHeight);

			previewCamera = cameraObject.AddComponent<Camera>();
			previewCamera.targetTexture = renderTexture;
			previewCamera.clearFlags = CameraClearFlags.SolidColor;
			previewCamera.backgroundColor = previewBackgroundColor;
			previewCamera.cullingMask = 1 << CAMERA_LAYER;
			previewCamera.fieldOfView = cameraFieldOfView;

			// URP — 메인 PP/Volume 영향 격리. 도감 미리보기는 깨끗한 렌더만.
			UniversalAdditionalCameraData cameraData = previewCamera.GetUniversalAdditionalCameraData();
			cameraData.renderType = CameraRenderType.Base;
			cameraData.renderPostProcessing = false;
			cameraData.volumeLayerMask = 0;
			cameraData.requiresColorOption = CameraOverrideOption.Off;
			cameraData.requiresDepthOption = CameraOverrideOption.Off;

			// 카메라 GameObject 에 자동 붙는 AudioListener 가 메인 AudioListener 와 충돌 — 즉시 제거.
			AudioListener audioListener = cameraObject.GetComponent<AudioListener>();
			if (audioListener != null)
				Destroy(audioListener);

			// Directional light 안 만듦 — URP forward+ light culling 에서 cullingMask 가 자주 무시되어
			// 메인 씬에 빛 누수. 대신 cube 를 Unlit material 로 박아 light 무관하게.

			// 평소에는 disable — 활성 시점에만 메인 PP/GI 등 평가에 끼어듦. DiscoveryDetailPanel 이 Activate/Deactivate.
			previewCamera.enabled = false;

			modelMount = new GameObject("DiscoveryPreviewMount");
			modelMount.transform.SetParent(transform);
			modelMount.transform.localPosition = Vector3.zero;
		}

		private void ShowPlaceholder()
		{
			// Light 안 만들었으니 Unlit 이라야 보인다. 셰이더 이름은 공용 정본에서 — 여기서 문자열로 부르면
			// 「항상 포함할 셰이더」 대조를 안 받아 빌드에서만 죽는다 (TASK-WM-208).
			GameObject cube = CombatPrimitive.Create(PrimitiveType.Cube, unlit: true);
			cube.name = "DiscoveryPreviewPlaceholder";
			cube.transform.SetParent(modelMount.transform);
			cube.transform.localPosition = Vector3.zero;
			cube.transform.localScale = Vector3.one * 0.8f;
			SetLayerRecursive(cube, CAMERA_LAYER);

			cube.GetComponent<Renderer>().sharedMaterial.color = new Color(0.6f, 0.65f, 0.75f, 1f);

			currentModel = cube;
		}

		/// <summary>
		/// 몬스터 3D 몸 보기. 자동 회전 없이 3/4 각도로 세우고, 몸 크기에 맞춰 카메라를 당기거나 물려 칸을 채움.
		/// 끌어서 돌리기는 DragYawDelta. 다른 보기로 돌아가려면 Show 나 Hide.
		/// </summary>
		public void ShowBody(GameObject bodyPrefab)
		{
			ClearModel();
			RestoreDefaultView();
			autoRotateEnabled = false;
			// 불투명 배경이 몸 뒤를 가리지 않게 투명. 칸 배경은 UI 쪽 담당.
			previewCamera.backgroundColor = Color.clear;

			currentModel = Instantiate(bodyPrefab, modelMount.transform);
			currentModel.SetActive(true);
			currentModel.transform.localPosition = Vector3.zero;
			// 몸 앞은 +Z. 카메라는 -Z 쪽에서 보므로 180도 돌려 앞을 카메라에 향하게 하고, 모델별 보정을 더함.
			MonsterMeshBody meshBody = currentModel.GetComponentInChildren<MonsterMeshBody>(true);
			float yawOffset = meshBody != null ? meshBody.ModelYawOffset : 0f;
			currentModel.transform.localRotation = Quaternion.Euler(0f, HALF_TURN_DEGREES + yawOffset, 0f);
			SetLayerRecursive(currentModel, CAMERA_LAYER);

			modelMount.transform.localRotation = Quaternion.Euler(0f, bodyViewYaw, 0f);
			FrameBody();
		}

		// 몸 범위를 재서 카메라를 몸 중심 앞에 놓음. 잴 수 없으면 기본 카메라 그대로.
		private void FrameBody()
		{
			if (DiscoveryPreviewRules.TryMeasure(currentModel, out Bounds bounds) == false)
			{
				return;
			}

			float extent = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
			float fill = DiscoveryPreviewRules.FillRatio(extent, referenceBodyExtent, bodyBaseFill, bodyMinFill, bodyMaxFill);
			bodyBaseDistance = DiscoveryPreviewRules.CameraDistance(extent, previewCamera.fieldOfView, fill);
			float pitchRadians = bodyViewPitch * Mathf.Deg2Rad;
			bodyViewDirection = new Vector3(0f, Mathf.Sin(pitchRadians), -Mathf.Cos(pitchRadians));
			bodyFocusCenter = bounds.center;
			bodyZoomScale = 1f;
			hasBodyFrame = true;
			ApplyBodyCamera();
		}

		private void ApplyBodyCamera()
		{
			previewCamera.transform.localPosition = bodyFocusCenter - transform.position + bodyViewDirection * (bodyBaseDistance * bodyZoomScale);
			previewCamera.transform.LookAt(bodyFocusCenter);
		}

		// 일러스트 미리보기 기본 상태로 되돌림 (자동 회전, 배경색, 기본 카메라 자리).
		private void RestoreDefaultView()
		{
			autoRotateEnabled = true;
			hasBodyFrame = false;
			bodyZoomScale = 1f;
			previewCamera.backgroundColor = previewBackgroundColor;
			previewCamera.transform.localPosition = cameraLocalPosition;
			previewCamera.transform.LookAt(transform.position + Vector3.up * cameraLookHeight);
			modelMount.transform.localRotation = Quaternion.identity;
		}

		public void Show(GameObject prefab)
		{
			ClearModel();
			RestoreDefaultView();
			if (prefab == null)
			{
				ShowPlaceholder();
				return;
			}

			currentModel = Instantiate(prefab, modelMount.transform);
			currentModel.SetActive(true); // 풀에 보관된 prefab 이 inactive 일 수 있음
			currentModel.transform.localPosition = Vector3.zero;
			currentModel.transform.localRotation = Quaternion.identity;
			SetLayerRecursive(currentModel, CAMERA_LAYER);
		}

		public void Hide()
		{
			ClearModel();
			RestoreDefaultView();
			ShowPlaceholder();
		}

		/// <summary>Detail 패널이 RT 사용 시작할 때 호출 — 카메라 활성. 평소 disable 유지.</summary>
		public void Activate()
		{
			if (previewCamera != null)
				previewCamera.enabled = true;
		}

		/// <summary>Detail 패널 detach / 다른 모드 진입 시 호출 — 카메라 비활성.</summary>
		public void Deactivate()
		{
			if (previewCamera != null)
				previewCamera.enabled = false;
		}

		private void ClearModel()
		{
			if (currentModel != null)
			{
				Destroy(currentModel);
				currentModel = null;
			}
		}

		private void Update()
		{
			if (modelMount != null && isDragging == false && autoRotateEnabled)
				modelMount.transform.Rotate(Vector3.up, autoRotateSpeed * Time.deltaTime);
		}

		public void BeginDrag() => isDragging = true;
		public void EndDrag() => isDragging = false;

		/// <summary>UI 마우스 X 변위 → yaw 회전. 양수 변위 = 시계방향 (오른쪽 드래그 시 모델 오른쪽 회전).</summary>
		public void DragYawDelta(float deltaPixelX)
		{
			if (modelMount == null)
				return;
			modelMount.transform.Rotate(Vector3.up, -deltaPixelX * dragYawSensitivity, Space.World);
		}

		/// <summary>UI 마우스 휠 Y 변위 -> 카메라 거리 배율 조절 (확대/축소).</summary>
		public void ZoomDelta(float wheelDeltaY)
		{
			if (hasBodyFrame == false || previewCamera == null)
				return;
			bodyZoomScale = DiscoveryPreviewRules.ClampZoom(bodyZoomScale, wheelDeltaY, zoomStep, zoomMinScale, zoomMaxScale);
			ApplyBodyCamera();
		}

		private static void SetLayerRecursive(GameObject root, int layer)
		{
			root.layer = layer;
			for (int i = 0; i < root.transform.childCount; i++)
				SetLayerRecursive(root.transform.GetChild(i).gameObject, layer);
		}
	}
}

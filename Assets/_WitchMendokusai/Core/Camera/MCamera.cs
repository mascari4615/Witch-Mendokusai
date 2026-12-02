using UnityEngine;
using Unity.Cinemachine;

namespace WitchMendokusai
{
	[RequireComponent(typeof(CinemachineCamera))]
	public class MCamera : MonoBehaviour
	{
		// TODO: 둘 중 하나만 보이도록 Editor 스크립트 작성
		[field: SerializeField] public ContentCameraMode ContentCameraMode { get; private set; }
		[field: SerializeField] public UICameraMode UICameraMode { get; private set; }

		[field: SerializeField] public CinemachineBlendDefinition.Styles BlendStyle { get; private set; }
		[field: SerializeField] public CinemachineCamera CinemachineCamera { get; private set; }
		[field: SerializeField] private CinemachinePositionComposer positionComposer;

		[SerializeField] private float minZoom = 2f;
		[SerializeField] private float maxZoom = 10f;
		[Tooltip("스크롤 한 단위당 target 거리 변화량 (Time.deltaTime 없음).")]
		[SerializeField] private float zoomWheelSensitivity = 3f;
		[Tooltip("줌이 목표 거리에 닿을 때까지 걸리는 대략적 시간(초). 0에 가깝게 하면 거의 즉시.")]
		[SerializeField] private float zoomSmoothTime = 0.12f;

		private float targetZoom;
		private float zoomSmoothVelocity;

		[SerializeField] private bool adjustPitchWithZoom;
		[SerializeField] private float pitchAtFarZoom = 25f;
		[SerializeField] private float pitchAtNearZoom = 0;
		[Tooltip("가까운 줌일 때 Target Offset에 더함 (Y: 위로 등). 멀면 0, 가까우면 전체.")]
		[SerializeField] private Vector3 targetOffsetBonusAtNear;

		private float originalZoom;
		private float currentZoom;
		private Vector3 originalLocalEuler;
		private Vector3 targetOffsetBase;
		private Vector3 originalDamping;
		private bool initialized;
		private float originalFieldOfView;
		private float profileZoom;
		public OrbitCameraProfile OrbitProfile { get; private set; }

		public void SetOrbitProfile(OrbitCameraProfile profile)
		{
			Init();
			bool hadProfileZoom = OrbitProfile?.AllowZoom == true;
			float zoomRatio = hadProfileZoom ? profileZoom / OrbitProfile.Distance : 1f;
			OrbitProfile = profile;
			if (profile?.AllowZoom == true)
				profileZoom = profile.Distance * zoomRatio;
			if (profile == null && positionComposer != null)
			{
				positionComposer.Damping = originalDamping;
				positionComposer.TargetOffset = targetOffsetBase;
				CinemachineCamera.Lens.FieldOfView = originalFieldOfView;
				if (hadProfileZoom)
				{
					currentZoom = positionComposer.CameraDistance;
					zoomSmoothVelocity = 0f;
				}
				else
					ResetCameraDistance();
			}
		}

		// 외부 구동 (전투 시야). 구동 중에는 부르는 쪽이 매 프레임 값을 정하고, 시작 때 잡아 둔 평소 값이 블렌드의 출발점
		private bool isDriven;
		private Vector3 drivenBaseTargetOffset;
		private Vector3 drivenBaseDamping;
		private float drivenBaseFieldOfView;
		private float drivenBaseLocalPitch;

		public bool IsDriven => isDriven;

		/// <summary> 평소 거리 (휠 줌 반영). 궤도 설정 (탐험 시점) 이 있으면 그 거리. 구동 중에도 줌 감쇠는 계속 돌아 값이 유효함 </summary>
		public float BaseDistance => OrbitProfile == null ? currentZoom : ProfileDistance;

		/// <summary> 궤도 설정의 현재 거리. 줌을 허용하는 설정이면 줌이 반영된 값 </summary>
		public float ProfileDistance => OrbitProfile.AllowZoom ? profileZoom : OrbitProfile.Distance;

		/// <summary> 줌을 허용하는 궤도 설정의 줌 거리를 바꿈. 한도는 부르는 쪽이 정함. 줌 불허 설정이면 예외 </summary>
		public void SetProfileZoom(float distance)
		{
			if (OrbitProfile == null || OrbitProfile.AllowZoom == false)
				throw new System.InvalidOperationException("줌을 허용하는 궤도 설정이 없음");
			profileZoom = distance;
		}

		/// <summary> 구동 시작 때의 평소 값. 구동 중에만 유효 </summary>
		public Vector3 BaseTargetOffset => drivenBaseTargetOffset;
		public Vector3 BaseDamping => drivenBaseDamping;
		public float BaseFieldOfView => drivenBaseFieldOfView;
		public float BaseLocalPitch => drivenBaseLocalPitch;

		/// <summary> 위 아래로 기울어진 각 (도, 아래가 양수). 부모 (피치 피벗) 회전은 안 포함 </summary>
		public float LocalPitch => Mathf.DeltaAngle(0f, transform.localEulerAngles.x);

		public void BeginDriven()
		{
			Init();
			if (positionComposer == null || isDriven)
				return;
			isDriven = true;
			drivenBaseTargetOffset = positionComposer.TargetOffset;
			drivenBaseDamping = positionComposer.Damping;
			drivenBaseFieldOfView = CinemachineCamera.Lens.FieldOfView;
			drivenBaseLocalPitch = LocalPitch;
		}

		public void ApplyDriven(float distance, float fieldOfView, Vector3 targetOffset, Vector3 damping, float localPitch)
		{
			positionComposer.CameraDistance = distance;
			positionComposer.TargetOffset = targetOffset;
			positionComposer.Damping = damping;
			CinemachineCamera.Lens.FieldOfView = fieldOfView;
			SetLocalPitch(localPitch);
		}

		/// <summary> 구동 끝. restoreBase 가 참이면 평소 값으로 되돌림, 거짓이면 지금 값에서 다른 주인 (궤도 설정) 이 이어받음 </summary>
		public void EndDriven(bool restoreBase)
		{
			if (isDriven == false)
				return;
			isDriven = false;
			if (restoreBase == false)
				return;
			positionComposer.CameraDistance = BaseDistance;
			positionComposer.TargetOffset = drivenBaseTargetOffset;
			positionComposer.Damping = drivenBaseDamping;
			CinemachineCamera.Lens.FieldOfView = drivenBaseFieldOfView;
			SetLocalPitch(drivenBaseLocalPitch);
		}

		private void SetLocalPitch(float pitch)
		{
			Vector3 angles = transform.localEulerAngles;
			transform.localEulerAngles = new Vector3(pitch, angles.y, angles.z);
		}

		private void Awake()
		{
			Init();
		}

		private void LateUpdate()
		{
			if (positionComposer == null)
				return;

			// 구동 중 (전투 시야) 에는 궤도 설정을 쓰지 않고 구동 값이 이김. 끝나면 설정으로 다시 섞여 들어감
			if (OrbitProfile != null && isDriven == false)
			{
				float blend = OrbitProfile.BlendTime <= 0f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / OrbitProfile.BlendTime);
				float distance = OrbitProfile.AllowZoom ? profileZoom : OrbitProfile.Distance;
				positionComposer.CameraDistance = Mathf.Lerp(positionComposer.CameraDistance, distance, blend);
				positionComposer.TargetOffset = Vector3.Lerp(positionComposer.TargetOffset, OrbitProfile.TargetOffset, blend);
				positionComposer.Damping = OrbitProfile.FollowDamping;
				CinemachineCamera.Lens.FieldOfView = Mathf.Lerp(CinemachineCamera.Lens.FieldOfView, OrbitProfile.FieldOfView, blend);
				Vector3 angles = transform.localEulerAngles;
				transform.localRotation = Quaternion.Euler(Mathf.LerpAngle(angles.x, OrbitProfile.Pitch, blend), angles.y, angles.z);
				return;
			}

			if (zoomSmoothTime > 0.0001f)
				currentZoom = Mathf.SmoothDamp(currentZoom, targetZoom, ref zoomSmoothVelocity, zoomSmoothTime, Mathf.Infinity, Time.deltaTime);
			else
			{
				currentZoom = targetZoom;
				zoomSmoothVelocity = 0f;
			}

			if (adjustPitchWithZoom)
				ApplyZoomFraming(originalLocalEuler.y, originalLocalEuler.z);
			else
				positionComposer.CameraDistance = currentZoom;
		}

		public void Init()
		{
			if (positionComposer == null || initialized)
				return;
			initialized = true;

			originalZoom = currentZoom = targetZoom = positionComposer.CameraDistance;
			originalDamping = positionComposer.Damping;
			originalFieldOfView = CinemachineCamera.Lens.FieldOfView;
			targetOffsetBase = positionComposer.TargetOffset;
			zoomSmoothVelocity = 0f;
			Vector3 euler0 = transform.localEulerAngles;

			if (adjustPitchWithZoom)
			{
				targetOffsetBase = positionComposer.TargetOffset;
				ApplyZoomFraming(euler0.y, euler0.z);
			}

			originalLocalEuler = transform.localEulerAngles;
		}

		public void Zoom()
		{
			if (positionComposer == null)
				return;

			if (InputManager.TryGetExistingInstance(out InputManager inputManager) == false)
				return;

			if (inputManager.IsZoomModifierHeld == false)
				return;

			float step = -inputManager.ScrollWheelDelta * zoomWheelSensitivity;
			if (OrbitProfile?.AllowZoom == true)
			{
				float center = OrbitProfile.Distance;
				profileZoom = Mathf.Clamp(profileZoom + step * .35f, center * .73f, center * 1.22f);
				return;
			}
			targetZoom = Mathf.Clamp(targetZoom + step, minZoom, maxZoom);
		}

		// 기본 내려다보는 각 (도) 바꾸기. ResetCameraDistance 가 되돌리는 값도 같이. 개발자 창 시험용
		public void SetBasePitch(float pitch)
		{
			Init();
			originalLocalEuler.x = pitch;
			Vector3 angles = transform.localEulerAngles;
			transform.localEulerAngles = new Vector3(pitch, angles.y, angles.z);
		}

		public float BasePitch => originalLocalEuler.x;

		/// <summary> 프리팹에 맞춰 둔 기본 거리. 휠 줌 한도의 기준 </summary>
		public float DefaultZoom => originalZoom;

		/// <summary> 손으로 맞춘 거리. 궤도 설정을 거둔 뒤 되돌릴 때 씀 </summary>
		public float ZoomTarget
		{
			get => targetZoom;
			set => targetZoom = Mathf.Clamp(value, minZoom, maxZoom);
		}

		public void ResetCameraDistance()
		{
			if (positionComposer == null)
				return;

			targetZoom = originalZoom;
			currentZoom = originalZoom;
			zoomSmoothVelocity = 0f;

			if (adjustPitchWithZoom)
				ApplyZoomFraming(originalLocalEuler.y, originalLocalEuler.z);
			else
			{
				positionComposer.CameraDistance = originalZoom;
				transform.localEulerAngles = originalLocalEuler;
			}
		}

		private void ApplyZoomFraming(float preserveY, float preserveZ)
		{
			float t = Mathf.InverseLerp(maxZoom, minZoom, currentZoom);
			positionComposer.CameraDistance = currentZoom;
			positionComposer.TargetOffset = targetOffsetBase + Vector3.Lerp(Vector3.zero, targetOffsetBonusAtNear, t);
			float pitchX = Mathf.LerpAngle(pitchAtFarZoom, pitchAtNearZoom, t);
			transform.localEulerAngles = new Vector3(pitchX, preserveY, preserveZ);
		}
	}
}

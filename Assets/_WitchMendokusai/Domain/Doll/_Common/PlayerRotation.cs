using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class PlayerRotation : MonoBehaviour
	{
		[SerializeField] private bool useRotate = true;
		[Tooltip("Player 프리팹에 든 3D 모델 (욘) 의 뿌리. 다른 모델은 이 부모 아래에 끼움. 3D 인지 2D 인지는 PlayerAvatarSettings 가 정함 (사용자 2026-12-02. 옛 show3DModel 대체)")]
		[SerializeField] private Transform meshPivotOf3DModel;
		[SerializeField] private float rotateSmoothTime = 0.1f;
		[Tooltip("2D 그림 묶음. 카메라 기울기만큼 눕혀 화면을 보게 함. 몬스터의 빌보드 셰이더와 같은 결")]
		[SerializeField] private Transform spriteRoot;

		[Header("전투 시야 몸 방향")]
		[Tooltip("공격 입력이나 스킬 사용 뒤 이 시간 (초) 동안 3D 모델이 카메라 방향을 바라봄. 어깨 너머 전투 시야일 때만. 달리는 중에도 같고, 다리는 AvatarAimLegs 가 이동 방향을 따르게 함")]
		[SerializeField, Min(0f)] private float aimHoldSeconds = 2.5f;
		[Tooltip("조준 중 카메라 방향으로 도는 시정수 (초). 평소 이동 방향으로 도는 시정수는 위 rotateSmoothTime")]
		[SerializeField, Min(0.01f)] private float aimTurnSmoothTime = 0.25f;

		// TASK-WM-163 — 카메라 yaw/pitch 회전 = CameraManager 단일 권위자로 이관.
		// PlayerRotation 은 body 를 camera yaw 에 맞추고, mesh 를 이동 방향으로만 회전.
		private Vector3 lastMoveDir = Vector3.forward;
		// 3D 모델이 보는 방향 (월드). 몸 (부모) 은 카메라 yaw 를 따라 돌아도 모델은 이 값을 지킴
		private Quaternion? facing;
		private Rigidbody unitRigidbody;
		private float aimUntilTime = float.NegativeInfinity;

		private PlayerProvider playerProvider;

		private void Awake()
		{
			unitRigidbody = GetComponent<Rigidbody>();
			Avatar = new PlayerAvatar(meshPivotOf3DModel);
			EventBusBridge.Subscribe<PlayerSkillUseRequestedEvent>(OnSkillUseRequested);
		}

		private void OnDestroy()
		{
			EventBusBridge.Unsubscribe<PlayerSkillUseRequestedEvent>(OnSkillUseRequested);
		}

		private void OnSkillUseRequested(PlayerSkillUseRequestedEvent evt) => NotifyAimActivity();

		/// <summary> 공격이나 스킬을 썼음. 조준 시간 (aimHoldSeconds) 을 새로 시작하고 전투 행동으로 알림. 자동 발사 무기도 부를 수 있음 </summary>
		public void NotifyAimActivity()
		{
			aimUntilTime = Time.time + aimHoldSeconds;
			// 공격과 스킬 사용은 전투 행동. 전투 시야 (어깨 시점) 가 이 알림으로 켜짐
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager))
				cameraManager.NotifyCombatAction();
		}

		/// <summary> 3D 모델을 이 방향 (월드) 으로 바로 돌림. 남은 조준 시간은 끝냄. 대화 상대를 볼 때 </summary>
		public void FaceDirection(Vector3 direction)
		{
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.0001f)
				return;
			aimUntilTime = float.NegativeInfinity;
			facing = Quaternion.LookRotation(direction, Vector3.up);
		}

		/// <summary> 3D 모델 또는 2D 그림 중 어느 표현인지와 모델 자리. PlayerObject 가 처음 Init 될 때 Apply </summary>
		public PlayerAvatar Avatar { get; private set; }

		/// <summary> 몸이 이동 방향 대신 카메라 방향을 보는 중 (전투 시야의 조준 시간). 다리를 이동 방향으로 트는 쪽이 읽음 </summary>
		public bool IsBodyAiming { get; private set; }

		[Inject]
		public void Construct(PlayerProvider playerProvider)
		{
			this.playerProvider = playerProvider;
		}

		private void Update()
		{
			if (useRotate == false)
				return;

			RotateCamera();
		}

		private void LateUpdate()
		{
			// 부모 회전이 반영된 뒤에 모델 방향을 씀
			if (useRotate)
				RotateMesh();
			if (Avatar.Is3D)
				return;
			FaceSpritesToCamera();
		}

		// 던전처럼 내려다보는 카메라에서도 2D 그림이 납작하게 보이지 않게
		private void FaceSpritesToCamera()
		{
			Camera cam = Camera.main;
			if (cam == null)
				return;
			Vector3 cameraAngles = cam.transform.eulerAngles;
			spriteRoot.rotation = Quaternion.Euler(cameraAngles.x, cameraAngles.y, 0f);
		}

		private void RotateCamera()
		{
			// 카메라 yaw 는 CameraManager 가 소유 — body 만 그 yaw 에 정렬 (이동 기준축 유지).
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager) == false)
				return;

			unitRigidbody.MoveRotation(cameraManager.FlatYawRotation);
		}

		private void RotateMesh()
		{
			IsBodyAiming = false;
			// 2D 표현이면 돌릴 3D 모델이 없음
			Transform modelPivot = Avatar.ModelPivot;
			if (modelPivot == null)
				return;

			facing ??= modelPivot.rotation;
			// 큰 포화의 등 뒤 시점 동안은 카메라 앞을 봄 (PlayerObject.SetBackFacing 과 같은 방향)
			if (CameraManager.TryGetExistingInstance(out CameraManager sweepCamera) && sweepCamera.IsSweepView)
			{
				facing = Quaternion.LookRotation(sweepCamera.SweepForward, Vector3.up);
				modelPivot.rotation = facing.Value;
				return;
			}

			Vector3 moveDirectionLocal = playerProvider.CurrentObject.UnitMovement.MoveDirectionLocal;
			float h = moveDirectionLocal.x;
			float v = moveDirectionLocal.z;

			{
				Camera cam = Camera.main;
				Vector3 camForward = cam.transform.forward;
				camForward.y = 0;
				camForward.Normalize();
				Vector3 camRight = cam.transform.right;
				camRight.y = 0;
				camRight.Normalize();
				Vector3 moveDir = (camForward * v + camRight * h).normalized;
				lastMoveDir = moveDir;
			}

			// 전투 시야에서 조준 중이면 카메라 방향, 아니면 이동 방향
			Vector3 faceDirection = lastMoveDir;
			float turnSmoothTime = rotateSmoothTime;
			if (IsAimingAtCamera(out Vector3 cameraDirection))
			{
				IsBodyAiming = true;
				faceDirection = cameraDirection;
				turnSmoothTime = aimTurnSmoothTime;
			}

			if (faceDirection.sqrMagnitude > 0.0001f)
			{
				Quaternion targetRot = Quaternion.LookRotation(faceDirection, Vector3.up);
				facing = Quaternion.Slerp(facing.Value, targetRot, 1 - Mathf.Exp(-Time.deltaTime / turnSmoothTime));
			}

			// 입력이 없어도 매 프레임 덮어씀. 안 그러면 모델이 부모를 따라 돌아 얼굴을 볼 수 없음
			modelPivot.rotation = facing.Value;
		}

		// 어깨 너머 전투 시야가 켜져 있고 조준 시간 안일 때. 달리는 중에도 쏘는 쪽을 봄
		private bool IsAimingAtCamera(out Vector3 cameraDirection)
		{
			cameraDirection = Vector3.zero;
			if (Time.time > aimUntilTime)
				return false;
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager) == false || cameraManager.IsShoulderViewActive == false)
				return false;
			cameraDirection = cameraManager.FlatYawRotation * Vector3.forward;
			return true;
		}
	}
}

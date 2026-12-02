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

		// TASK-WM-163 — 카메라 yaw/pitch 회전 = CameraManager 단일 권위자로 이관.
		// PlayerRotation 은 body 를 camera yaw 에 맞추고, mesh 를 이동 방향으로만 회전.
		private Vector3 lastMoveDir = Vector3.forward;
		private Rigidbody unitRigidbody;

		private PlayerProvider playerProvider;

		private void Awake()
		{
			unitRigidbody = GetComponent<Rigidbody>();
			Avatar = new PlayerAvatar(meshPivotOf3DModel);
		}

		/// <summary> 3D 모델 또는 2D 그림 중 어느 표현인지와 모델 자리. PlayerObject 가 처음 Init 될 때 Apply </summary>
		public PlayerAvatar Avatar { get; private set; }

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
			RotateMesh();
		}

		private void LateUpdate()
		{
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
			// 2D 표현이면 돌릴 3D 모델이 없음
			Transform modelPivot = Avatar.ModelPivot;
			if (modelPivot == null)
				return;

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

			if (lastMoveDir.sqrMagnitude > 0.0001f)
			{
				Quaternion targetRot = Quaternion.LookRotation(lastMoveDir, Vector3.up);
				modelPivot.rotation = Quaternion.Slerp(modelPivot.rotation, targetRot, 1 - Mathf.Exp(-Time.deltaTime / rotateSmoothTime));
			}
		}
	}
}

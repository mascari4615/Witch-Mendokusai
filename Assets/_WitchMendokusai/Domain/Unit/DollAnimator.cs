using System;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class DollAnimator : MonoBehaviour
	{
		[SerializeField] private Animator mainAnimator;
		[SerializeField] private Animator animatorOf3DModel;
		[SerializeField] private Transform pivot;
		[SerializeField] private Animator handAnimator;

		[Header("걸음 재생 속도")]
		[SerializeField, Min(0.01f), Tooltip("배율 1 인 치비 걷기 클립의 발이 밟는 속도 (u/s). 2026-12-07 실측 발 이동 폭 0.195, 길이 0.8 초")] private float walkClipSpeed = 0.49f;
		[SerializeField, Min(0.01f), Tooltip("배율 1 인 치비 달리기 클립의 발이 밟는 속도 (u/s). 실측 폭 0.274, 길이 0.53 초")] private float runClipSpeed = 1.03f;
		[SerializeField, Range(0.05f, 1f), Tooltip("걷기: 이동 속도에 비례한 재생 속도에 곱함. 1 이면 발이 안 미끄러지지만 다리가 안 보일 만큼 빠름. 0.18 이면 한 주기 약 0.7 초")] private float walkCadenceRatio = 0.18f;
		[SerializeField, Range(0.05f, 1f), Tooltip("달리기: 위와 같음. 0.22 면 한 주기 약 0.55 초")] private float runCadenceRatio = 0.22f;
		[SerializeField, Tooltip("재생 속도의 최소, 최대")] private Vector2 playbackRange = new(0.5f, 2.5f);


		[Header("발 디딤")]
		[SerializeField, Range(0f, 0.5f), Tooltip("걷기 클립에서 첫 발이 닿는 지점 (주기 비율). 다음 발은 반 주기 뒤")] private float walkContactPhase = 0.25f;
		[SerializeField, Range(0f, 0.5f), Tooltip("달리기 클립에서 첫 발이 닿는 지점 (주기 비율)")] private float runContactPhase = 0f;

		[SerializeField] private AvatarAirPose.Settings airPose = new();

		[Header("조준 중 다리")]
		[SerializeField] private AvatarAimLegs.Settings aimLegs = new();

		private static readonly int MOVE_ID = Animator.StringToHash("MOVE");
		private static readonly int RUN_ID = Animator.StringToHash("RUN");
		private static readonly int CHANNELING_ID = Animator.StringToHash("CHANNELING");
		private static readonly int LEG_DIRECTION_ID = Animator.StringToHash("LEG_DIRECTION");
		private static readonly int WALK_STATE_ID = Animator.StringToHash("Walk");
		private static readonly int RUN_STATE_ID = Animator.StringToHash("Run");

		private PlayerProvider playerProvider;
		private InputManager inputManager;

		// 2D 그림 쪽 (손 애니메이터) 은 2D 묶음이 켜진 동안만 구동. 꺼진 오브젝트의 Animator 에 값을 쓰면 경고가 남
		private bool drivesTwoDimensionalHand = true;
		// 3D 모델의 컨트롤러가 RUN (달리기), CHANNELING (공격 자세) 불을 가졌을 때만 구동. 모델마다 컨트롤러가 달라 없는 파라미터에 쓰면 경고가 남
		private bool modelHasRun;
		private bool modelHasChanneling;
		// 걷기와 달리기의 재생 방향 (1 앞, -1 거꾸로). Animator.speed 는 음수를 못 받아 상태의 속도 배수 파라미터로 줌
		private bool modelHasLegDirection;
		private AvatarAimLegs modelAimLegs;

		/// <summary>3D 모델의 발이 땅에 닿는 순간. 인자는 달리기 여부</summary>
		public event Action<bool> Stepped = delegate { };
		/// <summary>발 디딤을 3D 모델 동작에서 알 수 있는가. 2D 그림이면 false</summary>
		public bool HasModelSteps => animatorOf3DModel != null;

		private int lastStepState;
		private int lastStepCount;

		/// <summary>
		/// 3D 모델이나 2D 그림 중 하나만 보이게 함. 3D 면 2D 묶음 (pivot) 을 꺼서 모자와 잔상까지 같이 숨기고,
		/// 모델의 Animator 로 갈아 끼움. 2D 면 구동할 3D 모델이 없어 null. 투기장 인형은 부르지 않아 둘 다 그대로 구동
		/// </summary>
		public void ShowRepresentation(bool use3D, Animator modelAnimator)
		{
			pivot.gameObject.SetActive(use3D == false);
			drivesTwoDimensionalHand = use3D == false;
			animatorOf3DModel = modelAnimator;
			modelHasRun = HasParameter(modelAnimator, RUN_ID);
			modelHasChanneling = HasParameter(modelAnimator, CHANNELING_ID);
			modelHasLegDirection = HasParameter(modelAnimator, LEG_DIRECTION_ID);
			modelAimLegs = null;
			if (modelAnimator == null)
				return;
			if (modelAnimator.TryGetComponent(out AvatarAirPose _) == false)
				modelAnimator.gameObject.AddComponent<AvatarAirPose>().Bind(airPose, () => playerProvider.CurrentObject.UnitMovement.Velocity.y);
			if (modelAnimator.TryGetComponent(out modelAimLegs) == false)
			{
				modelAimLegs = modelAnimator.gameObject.AddComponent<AvatarAimLegs>();
				modelAimLegs.Bind(aimLegs, CanSteerLegs, () => playerProvider.CurrentObject.UnitMovement.Velocity);
			}
		}

		// 몸이 조준 방향을 보며 땅에서 걷거나 달릴 때만 다리를 틂. 점프, 대시와 넉백, 벽 타기, 패배와 공격 동작은 원래 자세 그대로
		private bool CanSteerLegs()
		{
			if (playerProvider.Current.Rotation.IsBodyAiming == false)
				return false;
			UnitMovement movement = playerProvider.CurrentObject.UnitMovement;
			if (movement.IsGrounded() == false || movement.IsExternallyDriven || movement.Traversal.Mode != TraversalMode.None)
				return false;
			// 넘어가는 중이면 도착할 동작 기준. 죽거나 멈추는 순간부터 다리가 풀리게
			AnimatorStateInfo info = animatorOf3DModel.IsInTransition(0) ? animatorOf3DModel.GetNextAnimatorStateInfo(0) : animatorOf3DModel.GetCurrentAnimatorStateInfo(0);
			return info.shortNameHash == WALK_STATE_ID || info.shortNameHash == RUN_STATE_ID;
		}

		private static bool HasParameter(Animator animator, int parameterId)
		{
			if (animator == null)
				return false;
			foreach (AnimatorControllerParameter parameter in animator.parameters)
			{
				if (parameter.nameHash == parameterId)
					return true;
			}
			return false;
		}

		[Inject]
		public void Construct(PlayerProvider playerProvider, InputManager inputManager)
		{
			this.playerProvider = playerProvider;
			this.inputManager = inputManager;
		}

		// 걷기, 달리기 상태일 때만 실제 이동 속도에 비례. 다른 동작은 원래 속도
		private float ResolvePlaybackSpeed(float horizontalSpeed)
		{
			int state = animatorOf3DModel.GetCurrentAnimatorStateInfo(0).shortNameHash;
			if (state != WALK_STATE_ID && state != RUN_STATE_ID)
				return 1f;
			float clipSpeed = (state == RUN_STATE_ID ? runClipSpeed : walkClipSpeed) * animatorOf3DModel.transform.lossyScale.y;
			float cadenceRatio = state == RUN_STATE_ID ? runCadenceRatio : walkCadenceRatio;
			return Mathf.Clamp(horizontalSpeed / clipSpeed * cadenceRatio, playbackRange.x, playbackRange.y);
		}

		// 걷기, 달리기 주기가 접지 지점을 지날 때마다 Stepped. 상태가 막 바뀐 프레임은 세기만 다시 시작
		private void DetectStep()
		{
			AnimatorStateInfo info = animatorOf3DModel.GetCurrentAnimatorStateInfo(0);
			int state = info.shortNameHash;
			if (state != WALK_STATE_ID && state != RUN_STATE_ID)
			{
				lastStepState = 0;
				return;
			}
			bool isRun = state == RUN_STATE_ID;
			int count = Mathf.FloorToInt((info.normalizedTime - (isRun ? runContactPhase : walkContactPhase)) * 2f);
			// 거꾸로 재생하면 세기가 줄어듦. 어느 쪽이든 접지 지점을 지나면 한 걸음
			if (state == lastStepState && count != lastStepCount)
				Stepped(isRun);
			lastStepState = state;
			lastStepCount = count;
		}

		private void Update()
		{
			Vector3 velocity = playerProvider.CurrentObject.UnitMovement.Velocity;
			bool isMoving = new Vector2(velocity.x, velocity.z).sqrMagnitude > 0.01f;
			mainAnimator.SetBool(MOVE_ID, isMoving);
			bool isChanneling = inputManager.IsMouseLeftButtonPressed || inputManager.IsMouseRightButtonPressed;
			if (animatorOf3DModel != null)
			{
				animatorOf3DModel.SetBool(MOVE_ID, isMoving);
				if (modelHasRun)
					animatorOf3DModel.SetBool(RUN_ID, isMoving && playerProvider.CurrentObject.UnitStat[UnitStatType.IS_SPRINTING] > 0);
				if (modelHasChanneling)
					animatorOf3DModel.SetBool(CHANNELING_ID, isChanneling);
				if (modelHasLegDirection)
					animatorOf3DModel.SetFloat(LEG_DIRECTION_ID, modelAimLegs.PlayDirection);
				animatorOf3DModel.speed = ResolvePlaybackSpeed(new Vector2(velocity.x, velocity.z).magnitude);
				DetectStep();
			}

			if (drivesTwoDimensionalHand)
				handAnimator.SetBool("CHANNELING", isChanneling);

			Vector3 moveDirection = playerProvider.CurrentObject.UnitMovement.MoveDirectionLocal;
			if (moveDirection.x == 0)
				return;

			float direction = Mathf.Sign(moveDirection.x);
			pivot.localScale = new Vector3(direction, 1, 1);
		}
	}
}

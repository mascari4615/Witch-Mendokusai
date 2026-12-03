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

		private static readonly int MOVE_ID = Animator.StringToHash("MOVE");
		private static readonly int RUN_ID = Animator.StringToHash("RUN");
		private static readonly int CHANNELING_ID = Animator.StringToHash("CHANNELING");

		private PlayerProvider playerProvider;
		private InputManager inputManager;

		// 2D 그림 쪽 (손 애니메이터) 은 2D 묶음이 켜진 동안만 구동. 꺼진 오브젝트의 Animator 에 값을 쓰면 경고가 남
		private bool drivesTwoDimensionalHand = true;
		// 3D 모델의 컨트롤러가 RUN (달리기), CHANNELING (공격 자세) 불을 가졌을 때만 구동. 모델마다 컨트롤러가 달라 없는 파라미터에 쓰면 경고가 남
		private bool modelHasRun;
		private bool modelHasChanneling;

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

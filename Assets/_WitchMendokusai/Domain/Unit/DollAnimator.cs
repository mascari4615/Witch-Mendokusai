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

		private PlayerProvider playerProvider;
		private InputManager inputManager;

		// 2D 그림 쪽 (손 애니메이터) 은 2D 묶음이 켜진 동안만 구동. 꺼진 오브젝트의 Animator 에 값을 쓰면 경고가 남
		private bool drivesTwoDimensionalHand = true;

		/// <summary>
		/// 3D 모델이나 2D 그림 중 하나만 보이게 함. 3D 면 2D 묶음 (pivot) 을 꺼서 모자와 잔상까지 같이 숨기고,
		/// 모델의 Animator 로 갈아 끼움. 2D 면 구동할 3D 모델이 없어 null. 투기장 인형은 부르지 않아 둘 다 그대로 구동
		/// </summary>
		public void ShowRepresentation(bool use3D, Animator modelAnimator)
		{
			pivot.gameObject.SetActive(use3D == false);
			drivesTwoDimensionalHand = use3D == false;
			animatorOf3DModel = modelAnimator;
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
			mainAnimator.SetBool("MOVE", isMoving);
			if (animatorOf3DModel != null)
				animatorOf3DModel.SetBool("MOVE", isMoving);

			if (drivesTwoDimensionalHand)
				handAnimator.SetBool("CHANNELING", inputManager.IsMouseLeftButtonPressed || inputManager.IsMouseRightButtonPressed);

			Vector3 moveDirection = playerProvider.CurrentObject.UnitMovement.MoveDirectionLocal;
			if (moveDirection.x == 0)
				return;

			float direction = Mathf.Sign(moveDirection.x);
			pivot.localScale = new Vector3(direction, 1, 1);
		}
	}
}

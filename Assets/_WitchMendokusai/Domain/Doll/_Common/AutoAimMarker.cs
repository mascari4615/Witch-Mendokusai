using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class AutoAimMarker : MonoBehaviour
	{
		private const string MarkerEnabled = "ENABLED";
		private const string MarkerResetTrigger = "RESET";

		private Animator animator;
		private Transform lastNearestTarget;
		private PlayerProvider playerProvider;

		private void Awake()
		{
			animator = GetComponent<Animator>();
		}

		[Inject]
		public void Construct(PlayerProvider playerProvider)
		{
			this.playerProvider = playerProvider;
		}

		private void Update()
		{
			// 조준 없음 (카메라 없음), 허공 (먼 지점으로 대체한 값), 중앙 조준 (크로스헤어가 표시를 맡음) 에서는 안 켬
			Player player = playerProvider.Current;
			if (player.AimPos == Vector3.zero || player.IsAimOnSurface == false || player.AimSource == AimSource.Center)
			{
				animator.SetBool(MarkerEnabled, false);
				return;
			}

			if (lastNearestTarget != player.NearestTarget)
			{
				lastNearestTarget = player.NearestTarget;
				animator.SetTrigger(MarkerResetTrigger);
			}

			animator.SetBool(MarkerEnabled, true);
			transform.position = player.AimPos;
		}
	}
}

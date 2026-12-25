using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>대화 얼굴 샷에 나오는 플레이어. 3D 모델이고 머리 자리를 찾았을 때만 만들어짐</summary>
	public sealed class PlayerTalkFigure : ITalkFigure
	{
		private readonly PlayerObject player;
		private readonly CameraManager cameraManager;

		public Transform Body => player.transform;
		public Transform Head { get; }

		private PlayerTalkFigure(PlayerObject player, Transform head, CameraManager cameraManager)
		{
			this.player = player;
			this.cameraManager = cameraManager;
			Head = head;
		}

		public static bool TryCreate(PlayerObject player, CameraManager cameraManager, out PlayerTalkFigure figure)
		{
			figure = player.TryGetHatMount(out HatMount mount) ? new PlayerTalkFigure(player, mount.Parent, cameraManager) : null;
			return figure != null;
		}

		public void SetTalkVisible(bool isVisible) => player.SetSelfVisible(isVisible);

		// 1인칭이면 원래 숨어 있음
		public void RestoreTalkVisibility() => player.SetSelfVisible(cameraManager.Perspective == CameraPerspective.ThirdPerson);
	}
}

namespace WitchMendokusai
{
	public partial class CameraManager
	{
		private object explorationViewOwner;
		private OrbitCameraProfile explorationView;

		public OrbitCameraProfile OrbitProfile { get; private set; }
		// 마을처럼 장소가 시점을 정하는 탐험 시점은 어깨 시점을 양보시킴
		private bool ExplorationOverridesShoulder => explorationView != null && explorationView.OverridesShoulder;

		public OrbitCameraProfile ActiveOrbitProfile => curCamera != null ? curCamera.OrbitProfile : null;

		public void SetOrbitProfile(OrbitCameraProfile profile)
		{
			OrbitProfile = profile;
			ApplyOrbitProfile();
		}

		public void SetExplorationView(object owner, OrbitCameraProfile profile)
		{
			if (profile == null && explorationViewOwner != owner)
				return;
			explorationViewOwner = profile == null ? null : owner;
			explorationView = profile;
			ApplyOrbitProfile();
		}

		private void ApplyOrbitProfile()
		{
			if (curCamera == null)
				return;
			OrbitCameraProfile effective = OrbitProfile;
			if (effective == null && CurrentContentMode == ContentCameraMode.Normal && Perspective == CameraPerspective.ThirdPerson)
				effective = explorationView;
			if (curCamera.OrbitProfile != effective)
				curCamera.SetOrbitProfile(effective);
		}
	}
}

namespace WitchMendokusai
{
	public partial class CameraManager
	{
		private object explorationViewOwner;
		private OrbitCameraProfile explorationView;

		public OrbitCameraProfile OrbitProfile { get; private set; }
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

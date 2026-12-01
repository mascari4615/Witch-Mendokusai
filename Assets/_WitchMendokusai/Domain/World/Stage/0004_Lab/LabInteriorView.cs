using UnityEngine;

namespace WitchMendokusai
{
	[DisallowMultipleComponent]
	public sealed class LabInteriorView : MonoBehaviour
	{
		[SerializeField] private OrbitCameraProfile interiorView = new();
		[SerializeField] private OrbitCameraProfile lowerGalleryView = new();
		private CameraManager owner;
		private OrbitCameraProfile activeView;

		private void OnEnable()
		{
			interiorView.LimitDistance = LimitAtEntrance;
			lowerGalleryView.LimitDistance = LimitAtEntrance;
		}

		private void Update()
		{
			if (CameraManager.TryGetExistingInstance(out CameraManager cameras) == false ||
				cameras.CurrentContentMode != ContentCameraMode.Normal ||
				cameras.Perspective != CameraPerspective.ThirdPerson || cameras.IsExternallyControlled ||
				PlayerProvider.TryGetExistingInstance(out PlayerProvider players) == false || players.HasObject == false)
			{
				Release();
				return;
			}

			Vector3 position = transform.InverseTransformPoint(players.CurrentObject.transform.position);
			if (Contains(position, owner != null ? .35f : 0f) == false)
			{
				Release();
				return;
			}
			float galleryMargin = activeView == lowerGalleryView ? .22f : 0f;
			bool belowGallery = position.y < 2.15f && Mathf.Abs(position.x) < 9.4f + galleryMargin &&
				position.z > 12.65f - galleryMargin && position.z < 15.15f + galleryMargin;
			OrbitCameraProfile view = belowGallery ? lowerGalleryView : interiorView;
			if (owner == cameras && activeView == view)
				return;
			owner = cameras;
			activeView = view;
			cameras.SetExplorationView(this, view);
		}

		private static bool Contains(Vector3 position, float margin)
		{
			if (position.y < -.5f - margin || position.y > 9f + margin)
				return false;
			float x = Mathf.Abs(position.x);
			float z = Mathf.Abs(position.z - 7.5f);
			bool hall = x <= 13.5f + margin && z <= 11.25f + margin && x + z <= 20.25f + margin;
			bool entrance = x <= 3.8f + margin && position.z >= -5.8f - margin && position.z <= -3.5f + margin;
			return hall || entrance;
		}

		private float LimitAtEntrance(Vector3 target, Vector3 direction, float distance)
		{
			Vector3 from = transform.InverseTransformPoint(target);
			Vector3 toward = transform.InverseTransformVector(direction);
			if (from.z <= -3.5f || toward.z >= -.001f)
				return distance;
			float toWall = (-3.50f - from.z) / toward.z;
			float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3.50f, -1.6f, from.z));
			return Mathf.Lerp(distance, Mathf.Min(distance, Mathf.Max(1.35f, toWall)), blend);
		}

		private void OnDisable()
		{
			Release();
			interiorView.LimitDistance = null;
			lowerGalleryView.LimitDistance = null;
		}

		private void Release()
		{
			if (owner != null)
				owner.SetExplorationView(this, null);
			owner = null;
			activeView = null;
		}
	}
}

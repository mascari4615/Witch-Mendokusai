using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WitchMendokusai
{
	public sealed class LabForestWorldView : MonoBehaviour
	{
		private Camera camera;
		private UniversalAdditionalCameraData cameraData;
		private CameraOverrideOption previousDepth;
		private CameraOverrideOption previousColor;
		private float previousFarClip;

		private void LateUpdate()
		{
			Camera activeCamera = Camera.main;
			if (activeCamera == camera)
				return;
			Restore();
			if (activeCamera == null || activeCamera.TryGetComponent(out UniversalAdditionalCameraData data) == false)
				return;
			camera = activeCamera;
			cameraData = data;
			previousDepth = data.requiresDepthOption;
			previousColor = data.requiresColorOption;
			previousFarClip = camera.farClipPlane;
			data.requiresDepthOption = CameraOverrideOption.On;
			data.requiresColorOption = CameraOverrideOption.On;
			camera.farClipPlane = Mathf.Max(previousFarClip, 420f);
		}

		private void OnDisable() => Restore();

		private void Restore()
		{
			if (cameraData)
			{
				cameraData.requiresDepthOption = previousDepth;
				cameraData.requiresColorOption = previousColor;
			}
			if (camera)
				camera.farClipPlane = previousFarClip;
			camera = null;
			cameraData = null;
		}
	}
}

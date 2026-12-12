using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WitchMendokusai
{
	[DefaultExecutionOrder(1000)]
	public sealed class LabForestWorldView : MonoBehaviour
	{
		[SerializeField] private Material daylightSky;
		private static readonly int WorldZenith = Shader.PropertyToID("_ZenithColor");
		private static readonly int WorldHorizon = Shader.PropertyToID("_HorizonColor");
		private static readonly int SunDirection = Shader.PropertyToID("_SunDirection");
		private static readonly int Zenith = Shader.PropertyToID("_Zenith");
		private static readonly int Horizon = Shader.PropertyToID("_Horizon");
		private Camera camera;
		private Skybox skybox;
		private Material priorCameraSky;
		private Material skyInstance;
		private bool ownsSkybox;
		private UniversalAdditionalCameraData cameraData;
		private CameraOverrideOption previousDepth;
		private CameraOverrideOption previousColor;
		private float previousFarClip;

		public void ConfigureSky(Material sky) => daylightSky = sky;

		private void LateUpdate()
		{
			Camera activeCamera = ViewCameraResolver.Current;
			if (activeCamera == camera)
			{
				if (camera)
					camera.farClipPlane = Mathf.Max(camera.farClipPlane, 490f);
				UpdateSky();
				return;
			}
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
			camera.farClipPlane = Mathf.Max(previousFarClip, 490f);
			if (daylightSky)
			{
				skybox = camera.GetComponent<Skybox>();
				ownsSkybox = skybox == null;
				if (ownsSkybox)
					skybox = camera.gameObject.AddComponent<Skybox>();
				priorCameraSky = skybox.material;
				skyInstance = new Material(daylightSky);
				UpdateSky();
			}
		}

		private void UpdateSky()
		{
			Material worldSky = RenderSettings.skybox;
			if (skybox == null || skyInstance == null || worldSky == null || worldSky.HasProperty(WorldZenith) == false)
				return;
			Vector4 sun = worldSky.GetVector(SunDirection);
			if (sun.y <= .12f)
			{
				skybox.material = priorCameraSky;
				return;
			}
			float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .52f, sun.y));
			skyInstance.SetColor(Zenith, Color.Lerp(worldSky.GetColor(WorldZenith), daylightSky.GetColor(Zenith), daylight * .7f));
			skyInstance.SetColor(Horizon, Color.Lerp(worldSky.GetColor(WorldHorizon), daylightSky.GetColor(Horizon), daylight * .65f));
			skyInstance.SetVector(SunDirection, sun);
			skybox.material = skyInstance;
		}

		private void OnDisable() => Restore();

		private void Restore()
		{
			if (skybox)
			{
				skybox.material = priorCameraSky;
				if (ownsSkybox)
					Destroy(skybox);
			}
			if (skyInstance)
				Destroy(skyInstance);
			skybox = null;
			skyInstance = null;
			priorCameraSky = null;
			ownsSkybox = false;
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

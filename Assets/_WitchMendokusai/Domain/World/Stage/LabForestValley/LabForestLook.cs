using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	[DefaultExecutionOrder(500)]
	public sealed class LabForestLook : MonoBehaviour
	{
		[Serializable]
		public struct Surface
		{
			public Renderer renderer;
			public Material[] original;
			public Material[] improved;

			public Surface(Renderer renderer, Material[] original, Material[] improved)
			{
				this.renderer = renderer;
				this.original = original;
				this.improved = improved;
			}
		}

		[SerializeField] private Light sun;
		[SerializeField] private Material originalSky;
		[SerializeField] private Material daylightSky;
		[SerializeField] private Volume exposure;
		[SerializeField] private RenderPipelineAsset daylightPipeline;
		[SerializeField] private Surface[] surfaces;
		[SerializeField] private GameObject[] finishingDetails;

		private SkyDirector pausedWorldSky;
		private RenderPipelineAsset worldPipeline;
		private bool managesPipeline;

		public void Configure(Light sun, Material originalSky, Material daylightSky, Volume exposure, RenderPipelineAsset daylightPipeline, Surface[] surfaces, GameObject[] details)
		{
			this.sun = sun;
			this.originalSky = originalSky;
			this.daylightSky = daylightSky;
			this.exposure = exposure;
			this.daylightPipeline = daylightPipeline;
			this.surfaces = surfaces;
			finishingDetails = details;
			Apply(false);
		}

		private void OnEnable()
		{
			worldPipeline = QualitySettings.renderPipeline;
			managesPipeline = daylightPipeline != null;
			Apply(false);
		}

		private void Start()
		{
			if (SkyDirector.TryGetExistingInstance(out SkyDirector worldSky) && worldSky.enabled)
			{
				pausedWorldSky = worldSky;
				worldSky.enabled = false;
			}
		}

		private void OnDisable()
		{
			if (managesPipeline && QualitySettings.renderPipeline == daylightPipeline)
				QualitySettings.renderPipeline = worldPipeline;
			if (pausedWorldSky)
				pausedWorldSky.enabled = true;
			pausedWorldSky = null;
			managesPipeline = false;
		}

		public void Apply(bool baseline)
		{
			foreach (Surface surface in surfaces)
				surface.renderer.sharedMaterials = baseline ? surface.original : surface.improved;
			foreach (GameObject detail in finishingDetails)
				detail.SetActive(baseline == false);

			exposure.weight = baseline ? 0f : 1f;
			if (managesPipeline)
				QualitySettings.renderPipeline = baseline ? worldPipeline : daylightPipeline;

			RenderSettings.skybox = baseline ? originalSky : daylightSky;
			RenderSettings.sun = sun;
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = baseline ? new Color32(143, 150, 155, 255) : new Color32(154, 186, 215, 255);
			RenderSettings.ambientEquatorColor = baseline ? new Color32(111, 114, 112, 255) : new Color32(94, 128, 132, 255);
			RenderSettings.ambientGroundColor = baseline ? new Color32(74, 70, 65, 255) : new Color32(91, 79, 64, 255);
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.Linear;
			RenderSettings.fogColor = baseline ? new Color32(158, 170, 177, 255) : new Color32(171, 202, 221, 255);
			RenderSettings.fogStartDistance = baseline ? 40f : 31f;
			RenderSettings.fogEndDistance = baseline ? 283f : 345f;

			bool enhancedDaylight = baseline == false && daylightPipeline;
			sun.colorTemperature = baseline ? 6500f : enhancedDaylight ? 5150f : 5250f;
			sun.useColorTemperature = true;
			sun.intensity = baseline ? 1.02f : enhancedDaylight ? 1.64f : 1.15f;
			sun.shadowStrength = baseline ? 0.62f : enhancedDaylight ? 0.96f : 0.88f;
			sun.shadows = baseline ? LightShadows.Hard : LightShadows.Soft;
		}
	}
}

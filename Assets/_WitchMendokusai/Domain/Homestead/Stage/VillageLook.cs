using UnityEngine;

namespace WitchMendokusai
{
	// 마을에 있는 동안의 빛. 하늘 상자, 눕힌 해와 부드러운 그림자, 안개
	// 하늘 시계 (SkyDirector) 가 쓴 값 위에 얹고 나갈 때 되돌림. 스테이지의 자식이라 마을을 나가면 같이 꺼짐
	[DefaultExecutionOrder(200)]
	public sealed class VillageLook : MonoBehaviour
	{
		private static readonly int SUN_DIRECTION = Shader.PropertyToID("_VillageSunDirection");
		private static readonly int SUN_COLOR = Shader.PropertyToID("_VillageSunColor");
		private static readonly int WIND = Shader.PropertyToID("_WM_Wind");
		private static readonly int DAYLIGHT = Shader.PropertyToID("_VillageDaylight");
		private static readonly int NORMALIZED_TIME = Shader.PropertyToID("_WMNormalizedTime");
		private static readonly int WORLD_BEND = Shader.PropertyToID("_WM_WorldBend");
		private static readonly int WORLD_BEND_FREE = Shader.PropertyToID("_WM_WorldBendFree");
		private static readonly int ZENITH_TINT = Shader.PropertyToID("_VillageZenithTint");
		private static readonly int HORIZON_TINT = Shader.PropertyToID("_VillageHorizonTint");
		private static readonly int SKY_PARAMS = Shader.PropertyToID("_VillageSkyParams");

		[Header("Sun")]
		[Tooltip("해가 가장 높을 때의 각. 낮출수록 그림자가 김")]
		[SerializeField] private float highestSun = 48f;
		[SerializeField] private float lowestSun = 16f;
		[Tooltip("하루 동안 해가 도는 방위 (도). 시작과 끝")]
		[SerializeField] private Vector2 sunAzimuth = new(-70f, 70f);
		[Tooltip("해 방위에 더하는 값 (도). 0 이면 한낮의 그림자가 걷는 시점의 정면 뒤로 숨음")]
		[SerializeField] private float sunYawOffset = 55f;
		[SerializeField] private float sunIntensity = 1.5f;
		[SerializeField] private Color sunTint = new(1f, 0.94f, 0.82f);
		[Tooltip("그림자 세기. 낮출수록 한 톤으로 얕은 그림자 (동숲 결). 0.9 에서 0.6, 참고 룩 색 비교 뒤 0.58")]
		[SerializeField, Range(0f, 1f)] private float shadowStrength = 0.58f;

		[Header("World bend")]
		[Tooltip("둥근 지평선. 거리 제곱으로 땅이 아래로 말림 (1/m). 0 이면 끔. 0.005 가 기본: 인물 둘레 8 m 는 평평하고 20 m 부터 땅이 눈에 띄게 말려 내려가 지평선이 둥글게 보임 (2026-12-12 참고 룩 사진과 나란히 비교, 0.0007 은 40 m 에서 16 px 라 평평해 보였음). 0.006 이상은 숲 가장자리 나무가 땅 밑으로 사라짐. 몸이 셰이더 밖에 있는 것은 이만큼 떠 보이므로 올릴 때 마을 주민 발을 확인")]
		[SerializeField] private float worldBend = 0.005f;
		[Tooltip("카메라에서 이 거리 안은 휘지 않음 (m)")]
		[SerializeField] private float worldBendFree = 8f;

		[Header("Air")]
		[Tooltip("주변광 배율. 0.86 에서 1.3 으로 올림: 마을 지면 밝기 V 0.59 에서 0.71 (실측 동숲 풀 V 0.67~0.71). 1.6 은 V 0.80 으로 바램. 참고 룩 색 비교 뒤 바깥만 1.42")]
		[SerializeField] private float ambient = 1.42f;
		[Tooltip("실내 (박물관, 갱도, 집 안) 의 주변광 배율. 바깥 마을만 밝히려고 따로 둠")]
		[SerializeField] private float indoorAmbient = 1.3f;
		[SerializeField] private float fogDensity = 0.2f;
		[SerializeField, Range(0f, 1f)] private float fogBlue = 0.5f;

		[Header("Night")]
		[Tooltip("밤 야외 남색 보간이 시작되는 해 높이 문턱. 이보다 높으면 낮 색 그대로 유지")]
		[SerializeField, Range(0.05f, 0.5f)] private float nightFadeAltitude = 0.2f;
		[Tooltip("밤 야외 천정 주변광 (남색 톤, 검정 뭉개짐 방지)")]
		[SerializeField] private Color nightSkyColor = new(0.22f, 0.30f, 0.48f);
		[Tooltip("밤 야외 수평 주변광")]
		[SerializeField] private Color nightEquatorColor = new(0.15f, 0.21f, 0.34f);
		[Tooltip("밤 야외 지면 주변광")]
		[SerializeField] private Color nightGroundColor = new(0.10f, 0.14f, 0.23f);
		[Tooltip("밤 야외 안개 색")]
		[SerializeField] private Color nightFogColor = new(0.14f, 0.19f, 0.31f);
		[Tooltip("밤 야외 하늘 천정 틴트")]
		[SerializeField] private Color nightZenithTint = new(0.14f, 0.21f, 0.38f);
		[Tooltip("밤 야외 하늘 지평선 틴트")]
		[SerializeField] private Color nightHorizonTint = new(0.20f, 0.27f, 0.42f);

		[Tooltip("하늘 위쪽 색에 곱하는 값 (R, G, B). 마을 하늘 셰이더가 쓰는 시계의 천정색에 곱함. 낮출수록 R 이 빠져 파랑이 진해짐. 이전 값 0.2, 0.55, 1 (연한 하늘색이라 참고 룩의 진한 파랑에 못 미침). 옛 값 0.5, 0.74, 1")]
		[SerializeField] private Color zenithTint = new(0.08f, 0.34f, 1f);
		[Tooltip("지평선 색에 곱하는 값 (R, G, B)")]
		[SerializeField] private Color horizonTint = new(0.94f, 1f, 1.04f);
		[Tooltip("지평선이 천정색으로 가는 비율. 높을수록 지평선도 천정처럼 진한 파랑. 옛 값 0.42")]
		[SerializeField, Range(0f, 1f)] private float horizonToZenith = 1f;
		[Tooltip("구름 밝기 배율. 1 이 지금까지의 값")]
		[SerializeField] private float cloudBrightness = 1f;
		[Tooltip("구름 가장자리 폭. 작을수록 또렷한 덩어리 (만화풍). 옛 값 0.13")]
		[SerializeField] private float cloudEdge = 0.04f;

		[Header("Wind")]
		[Tooltip("방향과 세기 (m)")]
		[SerializeField] private Vector2 wind = new(0.1f, 0.06f);
		[SerializeField] private float windSpeed = 1.3f;

		[Header("Screen")]
		[Tooltip("공통 카메라 프로필 (Camera.prefab 의 Gaussian, 던전 전투용) 위에 얹는 마을 후처리. 필름 그레인과 먼 곳 흐림을 걷어 맑게")]
		[SerializeField] private VillageScreenGrade screenGrade = new();

		private Light sun;
		private LightShadows sunShadows;
		private float sunStrength;
		private Quaternion sunRotation;
		private Material skybox;

		public static void Ensure(Transform parent)
		{
			if (parent.GetComponentInChildren<VillageLook>(true) != null)
				return;
			GameObject look = new(nameof(VillageLook));
			look.transform.SetParent(parent, false);
			look.AddComponent<VillageLook>();
		}

		private void OnEnable()
		{
			skybox = RenderSettings.skybox;
			RenderSettings.skybox = HomesteadArt.Instance.Sky;
			Shader.SetGlobalVector(WIND, new Vector4(wind.x, wind.y, windSpeed, transform.position.y));
			Shader.SetGlobalFloat(WORLD_BEND, worldBend);
			Shader.SetGlobalFloat(WORLD_BEND_FREE, worldBendFree);
			screenGrade.Apply(transform);
			sun = RenderSettings.sun;
			if (sun == null)
				return;
			sunShadows = sun.shadows;
			sunStrength = sun.shadowStrength;
			sunRotation = sun.transform.rotation;
			sun.shadows = LightShadows.Soft;
			sun.shadowStrength = shadowStrength;
		}

		private void OnDisable()
		{
			RenderSettings.skybox = skybox;
			Shader.SetGlobalVector(WIND, Vector4.zero);
			Shader.SetGlobalFloat(WORLD_BEND, 0f);
			screenGrade.Release();
			Shader.SetGlobalVector(ZENITH_TINT, Vector4.zero);
			Shader.SetGlobalVector(SKY_PARAMS, Vector4.zero);
			if (sun != null)
			{
				sun.shadows = sunShadows;
				sun.shadowStrength = sunStrength;
				sun.transform.rotation = sunRotation;
			}
			if (SkyDirector.TryGetExistingInstance(out SkyDirector sky) && sky.ActivePreset != null)
			{
				float time = Shader.GetGlobalFloat(NORMALIZED_TIME);
				// 박물관을 다시 지을 때처럼 실내인 채 꺼지면 실내 빛으로 되돌림
				if (IndoorScope.IsIndoor)
					SkyPresetApplier.ApplyIndoorEnvironment(sky.ActivePreset, time, sky.Indoor);
				else
					SkyPresetApplier.ApplyEnvironment(sky.ActivePreset, time);
				if (sun != null)
					SkyPresetApplier.ApplyDirectionalLight(sky.ActivePreset, sun, time, sunRotation.eulerAngles.y);
			}
		}

		private void LateUpdate()
		{
			if (sun == null || SkyDirector.TryGetExistingInstance(out SkyDirector sky) == false || sky.ActivePreset == null)
				return;
			SkyPresetSO preset = sky.ActivePreset;
			float time = Shader.GetGlobalFloat(NORMALIZED_TIME);
			float altitude = Mathf.Max(0f, preset.SunAltitude.Evaluate(time));
			bool isIndoor = IndoorScope.IsIndoor;
			float outdoorNight = isIndoor ? 0f : 1f - Mathf.SmoothStep(0f, nightFadeAltitude, altitude);
			Shader.SetGlobalVector(ZENITH_TINT, Color.Lerp(zenithTint, nightZenithTint, outdoorNight));
			Shader.SetGlobalVector(HORIZON_TINT, Color.Lerp(horizonTint, nightHorizonTint, outdoorNight));
			Shader.SetGlobalVector(SKY_PARAMS, new Vector4(horizonToZenith, cloudBrightness, cloudEdge, 1f));
			Color sunColor = preset.SunLightColor.Evaluate(time) * sunTint;
			sun.color = sunColor;
			sun.intensity = preset.SunIntensity.Evaluate(time) * sunIntensity;
			sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(lowestSun, highestSun, altitude), sunYawOffset + Mathf.Lerp(sunAzimuth.x, sunAzimuth.y, Mathf.InverseLerp(0.2f, 0.8f, time)), 0f);
			Shader.SetGlobalVector(SUN_DIRECTION, -sun.transform.forward);
			Shader.SetGlobalColor(SUN_COLOR, sunColor * Mathf.Clamp01(preset.SunIntensity.Evaluate(time)));
			// 하늘 시계의 해 높이 (0 밤, 1 한낮). 햇살 줄기처럼 낮에만 보이는 것
			Shader.SetGlobalFloat(DAYLIGHT, altitude);

			// 박물관과 갱도도 이 빛을 씀. 실내면 시계를 약하게만 따름
			Color air = (isIndoor ? sky.Indoor.Ambient(preset.AmbientColor, time) : preset.AmbientColor.Evaluate(time)) * (isIndoor ? indoorAmbient : ambient);
			RenderSettings.ambientSkyColor = Color.Lerp(air * preset.AmbientSkyTint, nightSkyColor, outdoorNight);
			RenderSettings.ambientEquatorColor = Color.Lerp(air * preset.AmbientEquatorTint, nightEquatorColor, outdoorNight);
			RenderSettings.ambientGroundColor = Color.Lerp(air * preset.AmbientGroundTint, nightGroundColor, outdoorNight);
			Color fog = isIndoor ? sky.Indoor.Blend(preset.FogColor, time) : preset.FogColor.Evaluate(time);
			Color zenith = isIndoor ? sky.Indoor.Blend(preset.ZenithColor, time) : preset.ZenithColor.Evaluate(time);
			RenderSettings.fogColor = Color.Lerp(Color.Lerp(fog, zenith, fogBlue), nightFogColor, outdoorNight);
			RenderSettings.fogDensity = preset.FogDensity.Evaluate(time) * fogDensity;
		}
	}
}

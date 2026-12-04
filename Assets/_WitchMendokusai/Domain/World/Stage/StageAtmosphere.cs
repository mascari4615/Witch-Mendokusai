using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 스테이지 고유 하늘, 안개, 환경광, 해 값. 굽기 도구 (RorAtmosphere) 가 채움
	[Serializable]
	public sealed class StageAtmosphereLook
	{
		public Material Skybox;
		public Color FogColor = new(0.9f, 0.85f, 0.8f);
		[Tooltip("선형 안개 시작 (m)")] public float FogStart = 60f;
		[Tooltip("선형 안개 끝 (m)")] public float FogEnd = 260f;
		[Tooltip("메인 카메라 먼 클립 (m). 0 이면 카메라 값 유지. 원경 구조물이 이 거리 안이어야 그려짐")] public float CameraFarClip;
		public Color AmbientSky = new(0.6f, 0.7f, 0.85f);
		public Color AmbientEquator = new(0.9f, 0.8f, 0.7f);
		public Color AmbientGround = new(0.6f, 0.5f, 0.45f);
		[Tooltip("해 고도와 방위 (도)")] public Vector2 SunAngles = new(30f, 180f);
		public Color SunColor = Color.white;
		public float SunIntensity = 1.3f;
		[Range(0f, 1f)] public float SunShadowStrength = 0.55f;
	}

	// 스테이지가 켜질 때 하늘, 안개, 환경광, 해를 덮고 꺼질 때 원래 값으로 되돌림
	// - 하늘 감독 (SkyDirector) 은 켜진 동안 멈춤. 매 틱 시간대 값으로 덮어쓰기 때문. 같은 방식 LabForestLook
	// - 해는 씬의 해 (RenderSettings.sun) 를 빌려 씀. 스테이지에 직접광을 두면 SkyDirector 가 씬 해를 꺼 버림
	// - 따라가는 입자 상자는 매 프레임 카메라 xz 로 옮김. 높이는 굽기 값 유지
	public sealed class StageAtmosphere : MonoBehaviour
	{
		[SerializeField] private StageAtmosphereLook look = new();
		[SerializeField] private Transform[] cameraFollowers = Array.Empty<Transform>();

		private RenderSnapshot snapshot;
		private SkyDirector pausedSky;
		private CinemachineCamera farClipVirtualCamera;
		private float previousFarClip;

		public StageAtmosphereLook Look => look;

		public void Configure(StageAtmosphereLook look, Transform[] cameraFollowers)
		{
			this.look = look;
			this.cameraFollowers = cameraFollowers;
		}

		private void OnEnable()
		{
			snapshot = RenderSnapshot.Capture();
			if (SkyDirector.TryGetExistingInstance(out SkyDirector sky) && sky.enabled)
			{
				pausedSky = sky;
				sky.enabled = false;
			}
			Apply();
		}

		private void OnDisable()
		{
			if (snapshot != null)
				snapshot.Restore();
			snapshot = null;
			RestoreFarClip();
			if (pausedSky != null && pausedSky.enabled == false)
				pausedSky.enabled = true;
			pausedSky = null;
		}

		private void LateUpdate()
		{
			ApplyFarClip();
			Camera mainCamera = Camera.main;
			if (mainCamera == null)
				return;
			Vector3 cameraPosition = mainCamera.transform.position;
			foreach (Transform follower in cameraFollowers)
			{
				Vector3 position = follower.position;
				follower.position = new Vector3(cameraPosition.x, position.y, cameraPosition.z);
			}
		}

		private void Apply()
		{
			if (look.Skybox != null)
			{
				RenderSettings.skybox = look.Skybox;
				Skybox cameraSkybox = MainCameraSkybox();
				if (cameraSkybox != null)
					cameraSkybox.material = look.Skybox;
			}

			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.Linear;
			RenderSettings.fogColor = look.FogColor;
			RenderSettings.fogStartDistance = look.FogStart;
			RenderSettings.fogEndDistance = look.FogEnd;
			ApplyFarClip();

			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = look.AmbientSky;
			RenderSettings.ambientEquatorColor = look.AmbientEquator;
			RenderSettings.ambientGroundColor = look.AmbientGround;

			Light sun = RenderSettings.sun;
			if (sun != null)
			{
				sun.transform.rotation = Quaternion.Euler(look.SunAngles.x, look.SunAngles.y, 0f);
				sun.useColorTemperature = false;
				sun.color = look.SunColor;
				sun.intensity = look.SunIntensity;
				sun.shadowStrength = look.SunShadowStrength;
			}
			DynamicGI.UpdateEnvironment();
		}

		// 먼 클립은 Cinemachine 렌즈가 매 프레임 카메라에 써 넣음. 지금 활성인 가상 카메라 렌즈를 올리고 꺼질 때 되돌림
		private void ApplyFarClip()
		{
			if (look.CameraFarClip <= 0f)
				return;
			Camera mainCamera = Camera.main;
			CinemachineBrain brain = mainCamera != null ? mainCamera.GetComponent<CinemachineBrain>() : null;
			CinemachineCamera active = brain != null ? brain.ActiveVirtualCamera as CinemachineCamera : null;
			if (active == null || active == farClipVirtualCamera)
				return;
			RestoreFarClip();
			farClipVirtualCamera = active;
			previousFarClip = active.Lens.FarClipPlane;
			LensSettings lens = active.Lens;
			lens.FarClipPlane = Mathf.Max(previousFarClip, look.CameraFarClip);
			active.Lens = lens;
		}

		private void RestoreFarClip()
		{
			if (farClipVirtualCamera != null)
			{
				LensSettings lens = farClipVirtualCamera.Lens;
				lens.FarClipPlane = previousFarClip;
				farClipVirtualCamera.Lens = lens;
			}
			farClipVirtualCamera = null;
		}

		private static Skybox MainCameraSkybox()
		{
			Camera mainCamera = Camera.main;
			return mainCamera != null ? mainCamera.GetComponent<Skybox>() : null;
		}

		// 덮기 전 렌더 설정과 씬 해. 꺼질 때 그대로 되돌림
		private sealed class RenderSnapshot
		{
			private Material skybox;
			private Skybox cameraSkybox;
			private Material cameraSkyboxMaterial;
			private bool fog;
			private FogMode fogMode;
			private Color fogColor;
			private float fogStart;
			private float fogEnd;
			private float fogDensity;
			private AmbientMode ambientMode;
			private Color ambientSky;
			private Color ambientEquator;
			private Color ambientGround;
			private Light sun;
			private Quaternion sunRotation;
			private bool sunUseTemperature;
			private Color sunColor;
			private float sunIntensity;
			private float sunShadowStrength;

			public static RenderSnapshot Capture()
			{
				RenderSnapshot snapshot = new()
				{
					skybox = RenderSettings.skybox,
					cameraSkybox = MainCameraSkybox(),
					fog = RenderSettings.fog,
					fogMode = RenderSettings.fogMode,
					fogColor = RenderSettings.fogColor,
					fogStart = RenderSettings.fogStartDistance,
					fogEnd = RenderSettings.fogEndDistance,
					fogDensity = RenderSettings.fogDensity,
					ambientMode = RenderSettings.ambientMode,
					ambientSky = RenderSettings.ambientSkyColor,
					ambientEquator = RenderSettings.ambientEquatorColor,
					ambientGround = RenderSettings.ambientGroundColor,
					sun = RenderSettings.sun,
				};
				if (snapshot.cameraSkybox != null)
					snapshot.cameraSkyboxMaterial = snapshot.cameraSkybox.material;
				if (snapshot.sun != null)
				{
					snapshot.sunRotation = snapshot.sun.transform.rotation;
					snapshot.sunUseTemperature = snapshot.sun.useColorTemperature;
					snapshot.sunColor = snapshot.sun.color;
					snapshot.sunIntensity = snapshot.sun.intensity;
					snapshot.sunShadowStrength = snapshot.sun.shadowStrength;
				}
				return snapshot;
			}

			public void Restore()
			{
				RenderSettings.skybox = skybox;
				if (cameraSkybox != null)
					cameraSkybox.material = cameraSkyboxMaterial;
				RenderSettings.fog = fog;
				RenderSettings.fogMode = fogMode;
				RenderSettings.fogColor = fogColor;
				RenderSettings.fogStartDistance = fogStart;
				RenderSettings.fogEndDistance = fogEnd;
				RenderSettings.fogDensity = fogDensity;
				RenderSettings.ambientMode = ambientMode;
				RenderSettings.ambientSkyColor = ambientSky;
				RenderSettings.ambientEquatorColor = ambientEquator;
				RenderSettings.ambientGroundColor = ambientGround;
				if (sun != null)
				{
					sun.transform.rotation = sunRotation;
					sun.useColorTemperature = sunUseTemperature;
					sun.color = sunColor;
					sun.intensity = sunIntensity;
					sun.shadowStrength = sunShadowStrength;
				}
				DynamicGI.UpdateEnvironment();
			}
		}
	}
}

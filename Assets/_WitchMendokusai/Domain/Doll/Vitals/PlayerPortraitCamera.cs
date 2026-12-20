using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WitchMendokusai
{
	[Serializable]
	public sealed class PlayerPortraitSettings
	{
		[field: SerializeField, Min(16)] public int TextureSize { get; private set; } = 256;
		[field: SerializeField, Range(1f, 90f)] public float FieldOfView { get; private set; } = 20f;
		[field: SerializeField, Min(0.1f), Tooltip("머리에서 카메라까지")] public float Distance { get; private set; } = 2.6f;
		[field: SerializeField, Tooltip("머리 뼈보다 얼마나 위를 보는지. 모자 챙까지 마름모 안에 들게")] public float LookHeight { get; private set; } = 0.3f;
		[field: SerializeField, Range(-90f, 90f), Tooltip("정면에서 옆으로 돈 각도")] public float CameraYaw { get; private set; } = 18f;
		[field: SerializeField, Tooltip("카메라가 보는 쪽에서 아래로, 옆으로 돌린 빛의 각도")] public Vector3 LightAngles { get; private set; } = new(30f, -30f, 0f);
		[field: SerializeField] public Color LightColor { get; private set; } = Color.white;
		[field: SerializeField, Min(0f)] public float LightIntensity { get; private set; } = 1f;
		[field: SerializeField, Tooltip("그늘에도 고르게 드는 빛")] public Color AmbientColor { get; private set; } = new(0.55f, 0.55f, 0.6f);
	}

	/// <summary>
	/// 체력 묶음 초상을 지금 조작하는 3D 모델에서 찍음. 그림 자산이 따로 없으므로 모델이 바뀌면 얼굴도 따라 바뀜.
	/// 사본을 세우지 않고 서 있는 모델을 찍으므로 플레이어 프리팹에 든 기본 모델도 찍힘.
	/// 렌더 요청은 부른 자리에서 끝나서, 그동안만 층과 조명을 바꾸면 게임 화면에는 안 보임
	/// </summary>
	public sealed class PlayerPortraitCamera : IDisposable
	{
		// 도감 미리보기, 리그 얼굴과 같은 미리보기 층. 월드는 안 찍힘
		private const int PREVIEW_LAYER = 30;
		private const int DEPTH_BITS = 24;
		private const int SAMPLE_COUNT = 4;
		// 카메라에서 머리까지를 1 로 본 잘림 거리
		private const float NEAR_RATIO = 0.1f;
		private const float FAR_RATIO = 2f;

		private readonly PlayerPortraitSettings settings;
		private readonly Camera studioCamera;
		private readonly Light studioLight;
		private readonly List<(GameObject part, int layer)> movedParts = new();
		private readonly List<(Transform sprite, Quaternion rotation)> turnedSprites = new();

		public RenderTexture Texture { get; }

		public PlayerPortraitCamera(PlayerPortraitSettings settings)
		{
			this.settings = settings;
			Texture = new RenderTexture(settings.TextureSize, settings.TextureSize, DEPTH_BITS, RenderTextureFormat.ARGB32)
			{
				name = nameof(PlayerPortraitCamera),
				antiAliasing = SAMPLE_COUNT,
				useMipMap = true,
				filterMode = FilterMode.Trilinear,
			};

			GameObject cameraObject = new(nameof(PlayerPortraitCamera)) { hideFlags = HideFlags.HideAndDontSave };
			studioCamera = cameraObject.AddComponent<Camera>();
			studioCamera.enabled = false;
			studioCamera.clearFlags = CameraClearFlags.SolidColor;
			// 바탕은 비워 두고 초상 판의 색이 비치게
			studioCamera.backgroundColor = Color.clear;
			studioCamera.cullingMask = 1 << PREVIEW_LAYER;
			studioCamera.fieldOfView = settings.FieldOfView;
			studioCamera.nearClipPlane = settings.Distance * NEAR_RATIO;
			studioCamera.farClipPlane = settings.Distance * FAR_RATIO;
			UniversalAdditionalCameraData cameraData = studioCamera.GetUniversalAdditionalCameraData();
			cameraData.renderPostProcessing = false;
			cameraData.volumeLayerMask = 0;
			cameraData.renderShadows = false;

			// 카메라에 달아 늘 같은 쪽에서 비춤. 찍는 동안만 켬
			GameObject lightObject = new("PlayerPortraitLight") { hideFlags = HideFlags.HideAndDontSave };
			lightObject.transform.SetParent(cameraObject.transform, false);
			lightObject.transform.localRotation = Quaternion.Euler(settings.LightAngles);
			studioLight = lightObject.AddComponent<Light>();
			studioLight.type = LightType.Directional;
			studioLight.shadows = LightShadows.None;
			studioLight.color = settings.LightColor;
			studioLight.intensity = settings.LightIntensity;
			studioLight.cullingMask = 1 << PREVIEW_LAYER;
			studioLight.enabled = false;
		}

		/// <param name="head">머리 뼈</param>
		/// <param name="model">모델 뿌리. 앞 (z) 을 보고 서 있고, 아래 렌더러를 찍음</param>
		public void Shoot(Transform head, Transform model)
		{
			Vector3 target = head.position + Vector3.up * settings.LookHeight;
			Vector3 toCamera = model.rotation * Quaternion.Euler(0f, settings.CameraYaw, 0f) * Vector3.forward;
			studioCamera.transform.SetPositionAndRotation(target + toCamera * settings.Distance, Quaternion.LookRotation(-toCamera, Vector3.up));

			// 게임의 해는 시각마다 방향과 색이 달라 그대로 찍으면 밤에 얼굴이 어두움
			List<Light> worldLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)
				.Where(light => light.type == LightType.Directional && light.enabled && light != studioLight)
				.ToList();
			AmbientMode worldAmbientMode = RenderSettings.ambientMode;
			SphericalHarmonicsL2 worldAmbient = RenderSettings.ambientProbe;
			SphericalHarmonicsL2 studioAmbient = new();
			studioAmbient.AddAmbientLight(settings.AmbientColor.linear);
			try
			{
				MoveToPreviewLayer(model);
				TurnSpritesToCamera(model);
				worldLights.ForEach(light => light.enabled = false);
				studioLight.enabled = true;
				RenderSettings.ambientMode = AmbientMode.Custom;
				RenderSettings.ambientProbe = studioAmbient;
				RenderPipeline.SubmitRenderRequest(studioCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = Texture });
			}
			finally
			{
				studioLight.enabled = false;
				worldLights.ForEach(light => light.enabled = true);
				RenderSettings.ambientMode = worldAmbientMode;
				RenderSettings.ambientProbe = worldAmbient;
				foreach ((GameObject part, int layer) in movedParts)
				{
					if (part != null)
						part.layer = layer;
				}
				movedParts.Clear();
				foreach ((Transform sprite, Quaternion rotation) in turnedSprites)
				{
					if (sprite != null)
						sprite.rotation = rotation;
				}
				turnedSprites.Clear();
			}
		}

		// 모델에 붙은 그림 (모자) 은 게임 카메라를 보게 돌아 있어 앞에서 찍으면 뒷면이라 안 보임. 찍는 동안만 이 카메라를 보게 돌림
		private void TurnSpritesToCamera(Transform model)
		{
			Vector3 cameraAngles = studioCamera.transform.eulerAngles;
			Quaternion facing = Quaternion.Euler(cameraAngles.x, cameraAngles.y, 0f);
			foreach (SpriteRenderer sprite in model.GetComponentsInChildren<SpriteRenderer>(false))
			{
				turnedSprites.Add((sprite.transform, sprite.transform.rotation));
				sprite.transform.rotation = facing;
			}
		}

		private void MoveToPreviewLayer(Transform model)
		{
			foreach (Renderer part in model.GetComponentsInChildren<Renderer>(false))
			{
				movedParts.Add((part.gameObject, part.gameObject.layer));
				part.gameObject.layer = PREVIEW_LAYER;
			}
		}

		public void Dispose()
		{
			if (studioCamera != null)
				UnityEngine.Object.Destroy(studioCamera.gameObject);
			Texture.Release();
			UnityEngine.Object.Destroy(Texture);
		}
	}
}

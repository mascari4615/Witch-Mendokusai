using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 상점과 정보 창에 넣을 초상을 무대와 같은 3D 모델에서 찍음. 모드에 들어올 때 한 장씩, 나갈 때 놓음.
	/// 그림 자산을 따로 두지 않으므로 모델이 바뀌면 초상도 따라 바뀜
	/// </summary>
	public sealed class AugmentDefensePortraits : MonoBehaviour
	{
		// 도감 미리보기와 같은 층. 자리로 떼어 놓음
		private const int PREVIEW_LAYER = 30;
		private const int DEPTH_BITS = 24;
		private const int SAMPLE_COUNT = 4;
		// 카메라에서 모델까지를 1 로 본 잘림 거리
		private const float NEAR_RATIO = 0.1f;
		private const float FAR_RATIO = 2f;
		// 옆 모델이 찍히지 않는 간격
		private const float MODEL_SPACING = 20f;
		private static readonly Vector3 STUDIO_POSITION = new(10000f, 9000f, 0f);

		private readonly Dictionary<AugmentDefenseModelArt, RenderTexture> portraits = new();
		private AugmentDefenseSettings settings;

		public static AugmentDefensePortraits Create(Transform parent, AugmentDefenseSettings settings)
		{
			GameObject studioObject = new(nameof(AugmentDefensePortraits));
			studioObject.transform.SetParent(parent, false);
			studioObject.transform.position = STUDIO_POSITION;
			AugmentDefensePortraits studio = studioObject.AddComponent<AugmentDefensePortraits>();
			studio.settings = settings;
			foreach (AugmentDefenseModelArt art in settings.Units.Concat<AugmentDefenseModelArt>(settings.Enemies))
				studio.portraits[art] = studio.CreateTexture(art.Name);
			studio.StartCoroutine(studio.Shoot());
			return studio;
		}

		/// <summary>찍기 전에 받아도 되고, 찍히면 그 자리에 나타남</summary>
		public StyleBackground Of(AugmentDefenseModelArt art) => new(Background.FromRenderTexture(portraits[art]));

		private RenderTexture CreateTexture(string modelName)
		{
			RenderTexture portrait = new(settings.Portrait.TextureSize, settings.Portrait.TextureSize, DEPTH_BITS, RenderTextureFormat.ARGB32)
			{
				name = $"AugmentDefensePortrait {modelName}",
				antiAliasing = SAMPLE_COUNT,
				useMipMap = true,
				filterMode = FilterMode.Trilinear,
			};
			// 찍히기 전 두 프레임 동안은 비어 보임
			RenderTexture previous = RenderTexture.active;
			RenderTexture.active = portrait;
			GL.Clear(true, true, Color.clear);
			RenderTexture.active = previous;
			return portrait;
		}

		private IEnumerator Shoot()
		{
			Dictionary<AugmentDefenseModelArt, AugmentDefenseModel> models = new();
			foreach (AugmentDefenseModelArt art in portraits.Keys)
			{
				AugmentDefenseModel model = new(transform, Vector3.right * (models.Count * MODEL_SPACING), art, float.MaxValue);
				model.Face(0f);
				foreach (Transform part in model.Holder.GetComponentsInChildren<Transform>(true))
					part.gameObject.layer = PREVIEW_LAYER;
				foreach (Animator animator in model.Holder.GetComponentsInChildren<Animator>(true))
					animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				models[art] = model;
			}
			// 표정과 몸이 자리 잡는 LateUpdate 를 한 번 지남
			yield return null;
			yield return null;

			Camera studioCamera = CreateCamera();
			UnderStudioLight(studioCamera.transform, () =>
			{
				foreach ((AugmentDefenseModelArt art, AugmentDefenseModel model) in models)
				{
					Aim(studioCamera, model.Measure(), art.MonsterBody == null);
					RenderPipeline.SubmitRenderRequest(studioCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = portraits[art] });
				}
			});
			Destroy(studioCamera.gameObject);
			foreach (AugmentDefenseModel model in models.Values)
				model.Destroy();
		}

		// 게임의 해는 시각마다 방향과 색이 달라 그대로 찍으면 밤에 연 초상이 어두움.
		// 렌더 요청은 부른 자리에서 끝나므로 그동안만 촬영 조명으로 바꾸면 게임 화면에는 안 보임
		private void UnderStudioLight(Transform studioCamera, Action shoot)
		{
			List<Light> worldLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude)
				.Where(light => light.type == LightType.Directional && light.enabled)
				.ToList();
			AmbientMode worldAmbientMode = RenderSettings.ambientMode;
			SphericalHarmonicsL2 worldAmbient = RenderSettings.ambientProbe;
			SphericalHarmonicsL2 studioAmbient = new();
			studioAmbient.AddAmbientLight(settings.Portrait.AmbientColor.linear);
			try
			{
				worldLights.ForEach(light => light.enabled = false);
				AddLight(studioCamera);
				RenderSettings.ambientMode = AmbientMode.Custom;
				RenderSettings.ambientProbe = studioAmbient;
				shoot();
			}
			finally
			{
				// 카메라와 같이 지워지는 것은 프레임 끝이라 먼저 끔
				studioCamera.gameObject.SetActive(false);
				worldLights.ForEach(light => light.enabled = true);
				RenderSettings.ambientMode = worldAmbientMode;
				RenderSettings.ambientProbe = worldAmbient;
			}
		}

		private void AddLight(Transform studioCamera)
		{
			GameObject lightObject = new("PortraitLight");
			lightObject.transform.SetParent(studioCamera, false);
			lightObject.transform.localRotation = Quaternion.Euler(settings.Portrait.LightAngles);
			Light studioLight = lightObject.AddComponent<Light>();
			studioLight.type = LightType.Directional;
			studioLight.shadows = LightShadows.None;
			studioLight.color = settings.Portrait.LightColor;
			studioLight.intensity = settings.Portrait.LightIntensity;
		}

		private Camera CreateCamera()
		{
			GameObject cameraObject = new("PortraitCamera");
			cameraObject.transform.SetParent(transform, false);
			Camera studioCamera = cameraObject.AddComponent<Camera>();
			studioCamera.enabled = false;
			studioCamera.clearFlags = CameraClearFlags.SolidColor;
			studioCamera.backgroundColor = Color.clear;
			studioCamera.cullingMask = 1 << PREVIEW_LAYER;
			studioCamera.fieldOfView = settings.Portrait.FieldOfView;

			UniversalAdditionalCameraData cameraData = studioCamera.GetUniversalAdditionalCameraData();
			cameraData.renderPostProcessing = false;
			cameraData.volumeLayerMask = 0;
			cameraData.renderShadows = false;
			return studioCamera;
		}

		// 모델은 앞 (z) 을 보고 서 있음. 캐릭터는 얼굴이 크게, 몬스터는 온몸
		private void Aim(Camera studioCamera, Bounds bounds, bool isCharacter)
		{
			Vector3 toCamera = Quaternion.Euler(-settings.Portrait.CameraPitch, settings.Portrait.CameraYaw, 0f) * Vector3.forward;
			Quaternion look = Quaternion.LookRotation(-toCamera, Vector3.up);
			float span;
			Vector3 target;
			if (isCharacter)
			{
				span = bounds.size.y * settings.Portrait.CharacterCrop;
				target = bounds.center;
				target.y = bounds.max.y - (span / 2f);
			}
			else
				// 카메라가 비스듬해 앞뒤로 긴 몸 (빗자루) 은 정면 크기보다 크게 비침. 화면에 비친 크기로 잼
				(span, target) = SeenSpan(bounds, look);
			float distance = span * settings.Portrait.Slack / (2f * Mathf.Tan(settings.Portrait.FieldOfView * Mathf.Deg2Rad / 2f));
			studioCamera.nearClipPlane = distance * NEAR_RATIO;
			studioCamera.farClipPlane = distance * FAR_RATIO;
			studioCamera.transform.SetPositionAndRotation(target + (toCamera * distance), look);
		}

		// 상자 꼭짓점 여덟을 카메라 면에 눕혀 잰 가로세로 중 큰 쪽과 그 가운데
		private static (float Span, Vector3 Center) SeenSpan(Bounds bounds, Quaternion look)
		{
			Quaternion toView = Quaternion.Inverse(look);
			Vector2 min = Vector2.positiveInfinity;
			Vector2 max = Vector2.negativeInfinity;
			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 offset = Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f));
				Vector2 seen = toView * offset;
				min = Vector2.Min(min, seen);
				max = Vector2.Max(max, seen);
			}
			Vector2 middle = (min + max) / 2f;
			Vector3 center = bounds.center + (look * new Vector3(middle.x, middle.y, 0f));
			return (Mathf.Max(max.x - min.x, max.y - min.y), center);
		}

		private void OnDestroy()
		{
			foreach (RenderTexture portrait in portraits.Values)
			{
				portrait.Release();
				Destroy(portrait);
			}
		}
	}
}

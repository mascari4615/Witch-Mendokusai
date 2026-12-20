using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WitchMendokusai
{
	/// <summary>
	/// 관리 화면에 넣을 얼굴을 게임 속 3D 모델에서 찍음. 리그를 열 때 모델마다 한 장, 닫으면 놓음.
	/// 그림 자산을 따로 두지 않으므로 모델이 바뀌면 얼굴도 따라 바뀜
	/// </summary>
	public sealed class LeaguePortraitStudio : MonoBehaviour
	{
		// 도감 미리보기, 메뉴 코어와 같은 미리보기 층. 자리로 떼어 놓음
		private const int PREVIEW_LAYER = 30;
		private const int DEPTH_BITS = 24;
		private const int SAMPLE_COUNT = 4;
		// 카메라에서 모델까지를 1 로 본 잘림 거리
		private const float NEAR_RATIO = 0.1f;
		private const float FAR_RATIO = 2f;
		// 옆 모델이 찍히지 않는 간격
		private const float MODEL_SPACING = 20f;
		private static readonly Vector3 STUDIO_POSITION = new(10000f, 10000f, 0f);

		private readonly Dictionary<string, RenderTexture> portraits = new();
		private readonly Dictionary<string, string> modelIds = new();

		public static LeaguePortraitStudio Create(Transform parent, IEnumerable<LeagueFighterSO> fighters, LeaguePortraitSettings settings)
		{
			GameObject studioObject = new(nameof(LeaguePortraitStudio));
			studioObject.transform.SetParent(parent, false);
			studioObject.transform.position = STUDIO_POSITION;
			LeaguePortraitStudio studio = studioObject.AddComponent<LeaguePortraitStudio>();
			foreach (LeagueFighterSO fighter in fighters)
			{
				studio.modelIds[fighter.Key] = fighter.AvatarModelId;
			}
			foreach (string modelId in studio.modelIds.Values.Distinct())
			{
				studio.portraits[modelId] = CreateTexture(modelId, settings);
			}
			studio.StartCoroutine(studio.Shoot(settings));
			return studio;
		}

		/// <summary>선수의 얼굴. 찍기 전에 받아도 되고, 찍히면 그 자리에 나타남</summary>
		public Texture Of(string fighterKey) => portraits[modelIds[fighterKey]];

		private static RenderTexture CreateTexture(string modelId, LeaguePortraitSettings settings)
		{
			RenderTexture portrait = new(settings.TextureSize, settings.TextureSize, DEPTH_BITS, RenderTextureFormat.ARGB32)
			{
				name = $"LeaguePortrait {modelId}",
				antiAliasing = SAMPLE_COUNT,
				useMipMap = true,
				filterMode = FilterMode.Trilinear,
			};
			// 찍히기 전 두 프레임 동안은 배경색만 보임
			RenderTexture previous = RenderTexture.active;
			RenderTexture.active = portrait;
			GL.Clear(true, true, settings.Background);
			RenderTexture.active = previous;
			return portrait;
		}

		private IEnumerator Shoot(LeaguePortraitSettings settings)
		{
			Dictionary<string, Transform> heads = new();
			foreach (string modelId in portraits.Keys)
			{
				heads[modelId] = StandModel(modelId, Vector3.right * (heads.Count * MODEL_SPACING));
			}
			// 표정 부품이 자리 잡는 LateUpdate 를 한 번 지남
			yield return null;
			yield return null;

			ShootUnderStudioLight(CreateCamera(settings), heads, settings);
			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				Destroy(transform.GetChild(i).gameObject);
			}
		}

		// 게임의 해는 시각마다 방향과 색이 달라 그대로 찍으면 밤에 연 얼굴이 어두움.
		// 렌더 요청은 부른 자리에서 끝나므로 그동안만 촬영 조명으로 바꾸면 게임 화면에는 안 보임
		private void ShootUnderStudioLight(Camera studioCamera, Dictionary<string, Transform> heads, LeaguePortraitSettings settings)
		{
			List<Light> worldLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude)
				.Where(light => light.type == LightType.Directional && light.enabled)
				.ToList();
			AmbientMode worldAmbientMode = RenderSettings.ambientMode;
			SphericalHarmonicsL2 worldAmbient = RenderSettings.ambientProbe;
			SphericalHarmonicsL2 studioAmbient = new();
			studioAmbient.AddAmbientLight(settings.AmbientColor.linear);
			try
			{
				worldLights.ForEach(light => light.enabled = false);
				Light studioLight = CreateLight(studioCamera.transform, settings);
				RenderSettings.ambientMode = AmbientMode.Custom;
				RenderSettings.ambientProbe = studioAmbient;
				foreach ((string modelId, Transform head) in heads)
				{
					Aim(studioCamera, head.position, settings);
					RenderPipeline.SubmitRenderRequest(studioCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = portraits[modelId] });
				}
				studioLight.enabled = false;
			}
			finally
			{
				worldLights.ForEach(light => light.enabled = true);
				RenderSettings.ambientMode = worldAmbientMode;
				RenderSettings.ambientProbe = worldAmbient;
			}
		}

		// 카메라에 달아 어느 모델이든 같은 쪽에서 비춤
		private static Light CreateLight(Transform studioCamera, LeaguePortraitSettings settings)
		{
			GameObject lightObject = new("LeaguePortraitLight");
			lightObject.transform.SetParent(studioCamera, false);
			lightObject.transform.localRotation = Quaternion.Euler(settings.LightAngles);
			Light studioLight = lightObject.AddComponent<Light>();
			studioLight.type = LightType.Directional;
			studioLight.shadows = LightShadows.None;
			studioLight.color = settings.LightColor;
			studioLight.intensity = settings.LightIntensity;
			return studioLight;
		}

		/// <returns>머리 뼈</returns>
		private Transform StandModel(string modelId, Vector3 localPosition)
		{
			GameObject holder = new(modelId);
			holder.transform.SetParent(transform, false);
			holder.transform.localPosition = localPosition;
			holder.SetActive(false);
			Transform model = LeagueFighterModel.Create(holder.transform, modelId);
			foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
			{
				part.gameObject.layer = PREVIEW_LAYER;
			}
			Animator animator = model.GetComponent<Animator>();
			// 보는 카메라가 없어도 서 있는 자세를 잡게
			animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			holder.SetActive(true);
			return AvatarHeadSocket.Find(model, animator, LeagueFighterModel.Find(modelId).HeadBoneName, out _);
		}

		private Camera CreateCamera(LeaguePortraitSettings settings)
		{
			GameObject cameraObject = new("LeaguePortraitCamera");
			cameraObject.transform.SetParent(transform, false);
			Camera studioCamera = cameraObject.AddComponent<Camera>();
			studioCamera.enabled = false;
			studioCamera.clearFlags = CameraClearFlags.SolidColor;
			studioCamera.backgroundColor = settings.Background;
			studioCamera.cullingMask = 1 << PREVIEW_LAYER;
			studioCamera.fieldOfView = settings.FieldOfView;
			studioCamera.nearClipPlane = settings.Distance * NEAR_RATIO;
			studioCamera.farClipPlane = settings.Distance * FAR_RATIO;

			UniversalAdditionalCameraData cameraData = studioCamera.GetUniversalAdditionalCameraData();
			cameraData.renderPostProcessing = false;
			cameraData.volumeLayerMask = 0;
			cameraData.renderShadows = false;
			return studioCamera;
		}

		// 모델은 앞 (z) 을 보고 서 있음
		private static void Aim(Camera studioCamera, Vector3 head, LeaguePortraitSettings settings)
		{
			Vector3 target = head + Vector3.up * settings.LookHeight;
			Vector3 toCamera = Quaternion.Euler(0f, settings.CameraYaw, 0f) * Vector3.forward;
			studioCamera.transform.SetPositionAndRotation(target + toCamera * settings.Distance, Quaternion.LookRotation(-toCamera, Vector3.up));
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

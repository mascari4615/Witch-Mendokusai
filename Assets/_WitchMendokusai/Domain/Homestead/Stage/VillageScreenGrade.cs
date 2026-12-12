using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WitchMendokusai
{
	// 마을에 있는 동안 화면에 얹는 후처리 한 겹. 카메라 공통 프로필 (Gaussian) 위에 우선순위가 더 높은 전역 Volume 하나를 둠
	// 공통 프로필은 던전 전투용이라 필름 그레인, 먼 곳 흐림, 옅은 채도가 걸려 있어 마을 하늘과 풀이 뿌옇게 보임 (2026-12-12 끄고 찍어 비교)
	// 여기서 덮는 칸만 켬. 나머지 칸 (노출, 대비, 비네트 색) 은 공통 프로필 값 그대로
	[System.Serializable]
	public sealed class VillageScreenGrade
	{
		[Tooltip("끄면 공통 프로필 그대로")]
		[SerializeField] private bool enabled = true;
		[Tooltip("카메라 공통 프로필의 Volume (Cinemachine 1000 부근) 보다 높아야 덮음")]
		[SerializeField] private float priority = 1100f;
		[Tooltip("필름 그레인 세기. 공통 프로필은 0.48 (하늘과 풀에 자글자글한 노이즈). 0 이면 깨끗한 면")]
		[SerializeField, Range(0f, 1f)] private float filmGrain;
		[Tooltip("채도 (-100 ~ 100). 공통 프로필은 0. 높을수록 선명한 색")]
		[SerializeField, Range(-100f, 100f)] private float saturation = 10f;
		[Tooltip("대비 (-100 ~ 100). 낮추면 면이 부드러워 찰흙처럼 굳은 느낌이 줄어듦")]
		[SerializeField, Range(-100f, 100f)] private float contrast = -2f;
		[Tooltip("노랑 연두 (색상 0.21 부근) 를 초록 쪽으로 미는 정도 (색상 바퀴 비율). 0 이면 그대로. 형광 연두 풀을 부드러운 초록으로")]
		[SerializeField, Range(0f, 0.2f)] private float lawnHueShift = 0.055f;
		[Tooltip("노랑 연두의 채도를 낮추는 정도 (0 ~ 1). 0 이면 그대로")]
		[SerializeField, Range(0f, 0.5f)] private float lawnSaturationCut = 0.14f;
		[Tooltip("그림자 쪽 색 곱 (RGB). 푸른 보라로 기울이면 그림자가 먹색 대신 투명하게 보임")]
		[SerializeField] private Color shadowTint = new(0.92f, 0.95f, 1.12f, 1f);
		[Tooltip("밝은 쪽 색 곱 (RGB). 따뜻한 쪽으로")]
		[SerializeField] private Color highlightTint = new(1.06f, 1.02f, 0.94f, 1f);
		[Tooltip("빛 번짐 세기. 공통 프로필은 0.5. 낮출수록 하늘과 흰 벽이 덜 번짐")]
		[SerializeField, Min(0f)] private float bloomIntensity = 0.25f;
		[Tooltip("비네트 세기. 공통 프로필은 0.3")]
		[SerializeField, Range(0f, 1f)] private float vignetteIntensity = 0.1f;
		[Tooltip("공통 프로필의 먼 곳 흐림 (25 m 부터) 을 끔. 지평선 나무와 건물이 또렷해짐")]
		[SerializeField] private bool clearFarDepth = true;

		private GameObject volumeObject;
		private VolumeProfile profile;

		public void Apply(Transform parent)
		{
			if (enabled == false || volumeObject != null)
				return;
			volumeObject = new GameObject(nameof(VillageScreenGrade));
			volumeObject.SetActive(false);
			volumeObject.transform.SetParent(parent, false);
			Volume volume = volumeObject.AddComponent<Volume>();
			volume.isGlobal = true;
			volume.priority = priority;
			volume.weight = 1f;
			profile = ScriptableObject.CreateInstance<VolumeProfile>();
			profile.Add<FilmGrain>(false).intensity.Override(filmGrain);
			ColorAdjustments adjustments = profile.Add<ColorAdjustments>(false);
			adjustments.saturation.Override(saturation);
			adjustments.contrast.Override(contrast);
			AddLawnCurves();
			ShadowsMidtonesHighlights tones = profile.Add<ShadowsMidtonesHighlights>(false);
			tones.shadows.Override(ToTone(shadowTint));
			tones.highlights.Override(ToTone(highlightTint));
			profile.Add<Bloom>(false).intensity.Override(bloomIntensity);
			profile.Add<Vignette>(false).intensity.Override(vignetteIntensity);
			if (clearFarDepth)
				profile.Add<DepthOfField>(false).mode.Override(DepthOfFieldMode.Off);
			volume.sharedProfile = profile;
			// 프로필을 다 채운 뒤에 켜야 Volume 이 등록 때 값을 읽음
			volumeObject.SetActive(true);
		}

		// 색상 곡선의 y 는 0.5 가 변화 없음. 색상 0.21 (노랑 연두) 한 곳만 부드럽게 들어 올리고 나머지는 그대로
		private void AddLawnCurves()
		{
			ColorCurves curves = profile.Add<ColorCurves>(false);
			curves.hueVsHue.Override(LawnCurve(0.5f + lawnHueShift));
			curves.hueVsSat.Override(LawnCurve(0.5f - lawnSaturationCut * 0.5f));
		}

		private static TextureCurve LawnCurve(float peak)
		{
			AnimationCurve curve = new(
				new Keyframe(0f, 0.5f), new Keyframe(0.14f, 0.5f), new Keyframe(0.21f, peak),
				new Keyframe(0.32f, Mathf.Lerp(0.5f, peak, 0.3f)), new Keyframe(0.45f, 0.5f), new Keyframe(1f, 0.5f));
			return new TextureCurve(curve, 0.5f, true, new Vector2(0f, 1f));
		}

		private static Vector4 ToTone(Color color) => new(color.r, color.g, color.b, 0f);

		public void Release()
		{
			if (volumeObject != null)
				Object.Destroy(volumeObject);
			if (profile != null)
				Object.Destroy(profile);
			volumeObject = null;
			profile = null;
		}
	}
}

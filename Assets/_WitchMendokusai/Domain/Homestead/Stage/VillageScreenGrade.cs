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
		[SerializeField, Range(-100f, 100f)] private float saturation = 8f;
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
			profile.Add<ColorAdjustments>(false).saturation.Override(saturation);
			profile.Add<Bloom>(false).intensity.Override(bloomIntensity);
			profile.Add<Vignette>(false).intensity.Override(vignetteIntensity);
			if (clearFarDepth)
				profile.Add<DepthOfField>(false).mode.Override(DepthOfFieldMode.Off);
			volume.sharedProfile = profile;
			// 프로필을 다 채운 뒤에 켜야 Volume 이 등록 때 값을 읽음
			volumeObject.SetActive(true);
		}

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

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// TODO: SceneManager
	// https://wergia.tistory.com/220
	public class UISceneLoading : MonoBehaviour
	{
		// Unity 는 allowSceneActivation=false 일 때 진행률을 0.9 에서 멈춘다. 엔진이 정한 값이라
		// 조절 대상이 아니지만, 두 곳에 0.9f 로 박혀 있으면 무슨 뜻인지 안 보인다.
		private const float SCENE_READY_PROGRESS = 0.9f;

		[SerializeField] private Image image;
		[SerializeField] private TextMeshProUGUI text;

		[Header("Loading Feel")]
		// 최소 로딩 시간 — 너무 빨리 지나가면 화면이 깜빡인 것처럼 보인다.
		[SerializeField] private float minLoadingTime = 1f;
		// 「로딩 완료」를 보여주고 넘어가기까지.
		[SerializeField] private float completedHoldTime = 0.5f;

		private static string sceneName;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => sceneName = null;

		public static void LoadScene(string targetSceneName)
		{
			sceneName = targetSceneName;
			BootObserver.Enter(BootPhase.SceneLoading); // TASK-WM-118 B1
			SceneFader.LoadScene("Loading");
		}

		// 로딩 진행률과 최소 로딩 시간을 함께 묶은 표시 진행도 (0 ~ 1)
		public static float ComputeDisplayProgress(float operationProgress, float elapsed, float minLoadingTime)
		{
			float loadRatio = Mathf.Clamp01(operationProgress / SCENE_READY_PROGRESS);
			float timeRatio = minLoadingTime > 0f ? Mathf.Clamp01(elapsed / minLoadingTime) : 1f;
			return Mathf.Min(loadRatio, timeRatio);
		}

		private void Start()
		{
			StartCoroutine(LoadSceneAsync());
		}

		private IEnumerator LoadSceneAsync()
		{
			if (string.IsNullOrEmpty(sceneName))
				yield break;

			float time = 0f;
			int lastPercent = -1;

			AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
			operation.allowSceneActivation = false;

			while ((operation.progress < SCENE_READY_PROGRESS) || (time < minLoadingTime))
			{
				float displayProgress = ComputeDisplayProgress(operation.progress, time, minLoadingTime);
				image.fillAmount = displayProgress;
				int percent = Mathf.RoundToInt(displayProgress * 100f);
				if (percent != lastPercent)
				{
					lastPercent = percent;
					text.text = $"Loading... {percent}%";
				}
				time += Time.unscaledDeltaTime;
				yield return null;
			}

			image.fillAmount = 1f;
			text.text = "로딩 완료 !";

			yield return new WaitForSecondsRealtime(completedHoldTime);
			// 활성화가 몇 초 걸려 미리 덮으면 검은 화면이 길어짐. 로딩 화면 유지, 월드 첫 프레임에 덮고 걷음
			SceneFader.CoverOnNextScene();

			operation.allowSceneActivation = true;
		}
	}
}
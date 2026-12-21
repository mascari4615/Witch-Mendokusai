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
		[Tooltip("막대에서 씬 읽기가 차지하는 몫. 나머지는 열린 씬의 준비 (SceneStartup)")]
		[SerializeField, Range(0f, 1f)] private float sceneLoadShare = 0.6f;

		private static string sceneName;

		private int shownPercent = -1;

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
			HomesteadManager.PreloadCatalog();
			AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
			operation.allowSceneActivation = false;

			while ((operation.progress < SCENE_READY_PROGRESS) || (time < minLoadingTime))
			{
				ShowProgress(ComputeDisplayProgress(operation.progress, time, minLoadingTime) * sceneLoadShare);
				time += Time.unscaledDeltaTime;
				yield return null;
			}

			// 새 씬이 열려도 이 화면이 덮고 있음 (캔버스 순서 4444, 게임 UI 위, 씬 사이 막 아래). 무거운 준비가 끝날 때까지 시간과 조작을 멈춰 두고 한 번에 엶
			DontDestroyOnLoad(gameObject);
			PauseGame();
			SceneStartup.Begin();
			operation.allowSceneActivation = true;
			yield return operation;
			// 새 씬의 Start 들이 줄을 서게 한 프레임 비움
			yield return null;
			yield return SceneStartup.Drain(ratio => ShowProgress(Mathf.Lerp(sceneLoadShare, 1f, ratio)));

			image.fillAmount = 1f;
			text.text = "로딩 완료 !";
			yield return new WaitForSecondsRealtime(completedHoldTime);
			SceneFader.CoverThenReveal(() => Destroy(gameObject));
		}

		private void ShowProgress(float progress)
		{
			image.fillAmount = progress;
			int percent = Mathf.RoundToInt(progress * 100f);
			if (percent == shownPercent)
				return;
			shownPercent = percent;
			text.text = $"Loading... {percent}%";
		}

		private void PauseGame()
		{
			if (TimeManager.TryGetExistingInstance(out TimeManager timeManager))
				timeManager.Pause(gameObject);
		}

		// 어떤 길로 사라져도 시간과 조작이 멈춘 채 남지 않게 여기서 풂
		private void OnDestroy()
		{
			if (TimeManager.TryGetExistingInstance(out TimeManager timeManager))
				timeManager.Resume(gameObject);
			SceneStartup.End();
		}
	}
}
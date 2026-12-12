using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

namespace WitchMendokusai
{
	public class IntroManager : MonoBehaviour
	{
		[SerializeField] private GameObject[] panels;

		private IEnumerator Start()
		{
			Debug.Log($"{nameof(IntroManager)} {nameof(Start)}");
			BootObserver.Enter(BootPhase.Intro); // TASK-WM-118 B1

			InitView();

			// 무인 실행(batchmode, 결정 부팅)과 일반 부팅 모두 Localization 초기화 후 로비 진입
			yield return LanguageSettings.InitializeOnBootRoutine();

			if (AppSetting.Data.UseIntro)
			{
				yield return StartCoroutine(Intro());
			}

			LoadLobby();
		}

		private void InitView()
		{
			for (int i = 0; i < panels.Length; i++)
			{
				panels[i].SetActive(false);
			}
		}

		private IDisposable anyButtonSub;
		private bool skipRequested;

		private void OnDestroy()
		{
			anyButtonSub?.Dispose();
			anyButtonSub = null;
		}

		private IEnumerator Intro()
		{
			skipRequested = false;
			anyButtonSub?.Dispose();
			anyButtonSub = InputSystem.onAnyButtonPress.CallOnce(_ => skipRequested = true);

			try
			{
				float startElapsed = 0f;
				while (startElapsed < 1f)
				{
					if (skipRequested)
						yield break;
					startElapsed += Time.unscaledDeltaTime;
					yield return null;
				}

				for (int i = 0; i < panels.Length; i++)
				{
					if (panels[i] == null)
						continue;
					panels[i].SetActive(true);
					float elapsed = 0f;
					while (elapsed < 3f)
					{
						if (skipRequested)
							break;
						elapsed += Time.unscaledDeltaTime;
						yield return null;
					}
					panels[i].SetActive(false);
					if (skipRequested)
						yield break;
				}

				float endElapsed = 0f;
				while (endElapsed < 1f)
				{
					if (skipRequested)
						yield break;
					endElapsed += Time.unscaledDeltaTime;
					yield return null;
				}
			}
			finally
			{
				anyButtonSub?.Dispose();
				anyButtonSub = null;
			}
		}
		
		private void LoadLobby()
		{
			SceneFader.LoadScene("Lobby");
		}
	}
}
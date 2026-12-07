using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Operations;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace WitchMendokusai
{
	/// <summary>
	/// 언어 설정 (한국어 기본, 영어). 저장소는 PlayerPrefs WM.Language, 화면 메뉴는 설정창 환경설정 탭.
	/// DisplaySettings, QualityPreset 과 같은 정적 설정 모양으로 부팅 때 초기화 대기 뒤 저장 언어를 적용.
	/// </summary>
	public static class LanguageSettings
	{
		public const string LANGUAGE_KEY = "WM.Language";
		public const string CODE_KOREAN = "ko";
		public const string CODE_ENGLISH = "en";

		public const int INDEX_KOREAN = 0;
		public const int INDEX_ENGLISH = 1;
		public const int CHOICE_COUNT = 2;

		private static readonly string[] CODES = { CODE_KOREAN, CODE_ENGLISH };
		private static readonly string[] DISPLAY_LABELS = { "한국어", "English" };

		private static bool isSubscribed;

		/// <summary> 언어가 바뀐 직후 알림. 열린 UI 창 재구축 구독용 </summary>
		public static event Action OnLanguageChanged = delegate { };

		/// <summary> 공식 LocalizationSettings.SelectedLocaleChanged 연결 통로 </summary>
		public static event Action<Locale> SelectedLocaleChanged
		{
			add
			{
				EnsureSubscribed();
				if (LocalizationSettings.HasSettings)
					LocalizationSettings.SelectedLocaleChanged += value;
			}
			remove
			{
				if (LocalizationSettings.HasSettings)
					LocalizationSettings.SelectedLocaleChanged -= value;
			}
		}

		/// <summary> 사용자가 언어를 직접 고른 적 있는지 여부 </summary>
		public static bool HasChoice => PlayerPrefs.HasKey(LANGUAGE_KEY);

		/// <summary> 현재 저장된 언어 코드. 저장값이 없거나 알 수 없으면 한국어(ko) 기본값 </summary>
		public static string Code
		{
			get => NormalizeCode(PlayerPrefs.GetString(LANGUAGE_KEY, CODE_KOREAN));
			set
			{
				string normalized = NormalizeCode(value);
				PlayerPrefs.SetString(LANGUAGE_KEY, normalized);
				PlayerPrefs.Save();
				ApplyLocale(normalized);
			}
		}

		/// <summary> 설정창 단계 막대용 선택 번호 (0: 한국어, 1: 영어) </summary>
		public static int ChoiceIndex
		{
			get => CodeToIndex(Code);
			set => Code = IndexToCode(value);
		}

		public static string NormalizeCode(string code)
		{
			if (string.IsNullOrWhiteSpace(code))
				return CODE_KOREAN;
			string trimmed = code.Trim();
			if (trimmed.StartsWith(CODE_ENGLISH, StringComparison.OrdinalIgnoreCase))
				return CODE_ENGLISH;
			return CODE_KOREAN;
		}

		public static int CodeToIndex(string code)
			=> string.Equals(NormalizeCode(code), CODE_ENGLISH, StringComparison.Ordinal) ? INDEX_ENGLISH : INDEX_KOREAN;

		public static string IndexToCode(int index)
			=> CODES[Mathf.Clamp(index, INDEX_KOREAN, INDEX_ENGLISH)];

		/// <summary> 어느 언어 상태에서든 읽고 되돌릴 수 있게 고유 표기 이름 반환 </summary>
		public static string GetDisplayLabel(int index)
			=> DISPLAY_LABELS[Mathf.Clamp(index, INDEX_KOREAN, INDEX_ENGLISH)];

		public static void ResetToDefault()
		{
			PlayerPrefs.DeleteKey(LANGUAGE_KEY);
			PlayerPrefs.Save();
			ApplyLocale(CODE_KOREAN);
		}

		/// <summary> 부팅 코루틴에서 Localization 초기화 완료 대기 후 저장 언어 적용 </summary>
		public static IEnumerator InitializeOnBootRoutine()
		{
			if (LocalizationSettings.HasSettings == false)
				yield break;

			EnsureSubscribed();
			AsyncOperationHandle<LocalizationSettings> initOperation = LocalizationSettings.InitializationOperation;
			if (initOperation.IsDone == false)
				yield return initOperation;

			Apply();
		}

		public static bool Apply() => ApplyLocale(Code);

		public static bool ApplyLocale(string code)
		{
			if (LocalizationSettings.HasSettings == false)
				return false;

			EnsureSubscribed();
			string targetCode = NormalizeCode(code);
			Locale locale = ResolveLocale(targetCode);
			if (locale == null)
				return false;

			if (LocalizationSettings.SelectedLocale != locale)
				LocalizationSettings.SelectedLocale = locale;
			return true;
		}

		public static Locale ResolveLocale(string code)
		{
			if (LocalizationSettings.HasSettings == false)
				return null;

			ILocalesProvider available = LocalizationSettings.AvailableLocales;
			if (available == null)
				return null;

			if (available is IPreloadRequired preload && preload.PreloadOperation.IsDone == false)
				preload.PreloadOperation.WaitForCompletion();

			return available.GetLocale(NormalizeCode(code));
		}

		private static void EnsureSubscribed()
		{
			if (isSubscribed || LocalizationSettings.HasSettings == false)
				return;

			LocalizationSettings.SelectedLocaleChanged -= HandleSelectedLocaleChanged;
			LocalizationSettings.SelectedLocaleChanged += HandleSelectedLocaleChanged;
			isSubscribed = true;
		}

		private static void HandleSelectedLocaleChanged(Locale locale) => OnLanguageChanged();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStaticState()
		{
			if (LocalizationSettings.HasSettings)
				LocalizationSettings.SelectedLocaleChanged -= HandleSelectedLocaleChanged;
			isSubscribed = false;
			OnLanguageChanged = delegate { };
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void ApplyOnBoot()
		{
			EnsureSubscribed();
			if (LocalizationSettings.HasSettings && LocalizationSettings.InitializationOperation.IsDone)
				Apply();
		}
	}
}

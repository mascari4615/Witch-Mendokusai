using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace WitchMendokusai
{
	/// <summary>
	/// 공식 Unity Localization String Table 조회 창구.
	/// 번역 누락 시 한국어(ko) 정본 문구로 대체하고 세션당 한 번 경고 기록.
	/// </summary>
	public static class WMLoc
	{
		public const string TABLE_UI = "UI";

		private static readonly HashSet<string> loggedMissingEntries = new(StringComparer.Ordinal);

		public static string UI(string key) => Get(TABLE_UI, key);

		public static string UIFormat(string key, params object[] arguments)
		{
			string pattern = Get(TABLE_UI, key);
			if (arguments == null || arguments.Length == 0)
				return pattern;
			return string.Format(CultureInfo.InvariantCulture, pattern, arguments);
		}

		public static string Get(string tableName, string key, Locale localeOverride = null)
		{
			if (string.IsNullOrEmpty(key))
				return string.Empty;

			if (LocalizationSettings.HasSettings == false)
			{
				LogMissingOnce($"no-settings:{tableName}:{key}", $"[WMLoc] LocalizationSettings 미설정, 키 원문 반환: {tableName}/{key}");
				return key;
			}

			Locale targetLocale = localeOverride ?? EnsureActiveLocale();
			if (targetLocale == null)
			{
				LogMissingOnce($"no-locale:{tableName}:{key}", $"[WMLoc] 선택된 Locale 없음, 키 원문 반환: {tableName}/{key}");
				return key;
			}

			LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult directResult =
				LocalizationSettings.StringDatabase.GetTableEntry(tableName, key, targetLocale, FallbackBehavior.DontUseFallback);

			if (directResult.Entry != null && string.IsNullOrEmpty(directResult.Entry.LocalizedValue) == false)
				return directResult.Entry.LocalizedValue;

			Locale koreanLocale = LanguageSettings.ResolveLocale(LanguageSettings.CODE_KOREAN);
			if (koreanLocale != null && targetLocale.Identifier != koreanLocale.Identifier)
			{
				LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult fallbackResult =
					LocalizationSettings.StringDatabase.GetTableEntry(tableName, key, koreanLocale, FallbackBehavior.DontUseFallback);

				if (fallbackResult.Entry != null && string.IsNullOrEmpty(fallbackResult.Entry.LocalizedValue) == false)
				{
					LogMissingOnce(
						$"fallback:{tableName}:{targetLocale.Identifier.Code}:{key}",
						$"[WMLoc] 번역 누락 ({tableName}/{key}, locale={targetLocale.Identifier.Code}), 한국어 원문으로 대체");
					return fallbackResult.Entry.LocalizedValue;
				}
			}

			LogMissingOnce($"missing:{tableName}:{key}", $"[WMLoc] 테이블 항목 없음: {tableName}/{key}");
			return key;
		}

		private static Locale EnsureActiveLocale()
		{
			Locale current = LocalizationSettings.SelectedLocale;
			if (current != null)
				return current;

			LanguageSettings.Apply();
			return LocalizationSettings.SelectedLocale;
		}

		private static void LogMissingOnce(string token, string message)
		{
			if (loggedMissingEntries.Add(token))
				Debug.LogWarning(message);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetLoggedMissingEntries() => loggedMissingEntries.Clear();
	}
}

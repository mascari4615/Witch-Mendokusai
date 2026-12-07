using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.Google;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using WitchMendokusai;
using WitchMendokusai.Editor;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 다국어 1단계(com.unity.localization 2.0.0, Google Sheets/CSV 확장, 설정창 문구, 빈칸 0건) 회귀 검증
	/// </summary>
	public class LocalizationStage1Tests
	{
		private bool hadSavedLanguage;
		private string savedLanguageValue;

		[SetUp]
		public void SetUp()
		{
			hadSavedLanguage = PlayerPrefs.HasKey(LanguageSettings.LANGUAGE_KEY);
			savedLanguageValue = PlayerPrefs.GetString(LanguageSettings.LANGUAGE_KEY, string.Empty);

			if (LocalizationSettings.HasSettings && LocalizationSettings.InitializationOperation.IsDone == false)
				LocalizationSettings.InitializationOperation.WaitForCompletion();
		}

		[TearDown]
		public void TearDown()
		{
			if (hadSavedLanguage)
				PlayerPrefs.SetString(LanguageSettings.LANGUAGE_KEY, savedLanguageValue);
			else
				PlayerPrefs.DeleteKey(LanguageSettings.LANGUAGE_KEY);

			PlayerPrefs.Save();
			LanguageSettings.Apply();
		}

		[Test]
		public void 공식_LocalizationSettings와_한국어_영어_로케일_및_UI_컬렉션이_준비된다()
		{
			Assert.IsTrue(LocalizationSettings.HasSettings, "Active LocalizationSettings 미설정");

			Locale koLocale = LanguageSettings.ResolveLocale(LanguageSettings.CODE_KOREAN);
			Locale enLocale = LanguageSettings.ResolveLocale(LanguageSettings.CODE_ENGLISH);
			Assert.IsNotNull(koLocale, "ko Locale 누락");
			Assert.IsNotNull(enLocale, "en Locale 누락");

			FallbackLocale fallback = enLocale.Metadata.GetMetadata<FallbackLocale>();
			Assert.IsNotNull(fallback, "en FallbackLocale 메타데이터 누락");
			Assert.AreEqual(koLocale, fallback.Locale, "en 대체 로케일이 ko 가 아님");

			StringTableCollection uiCollection = LocalizationEditorSettings.GetStringTableCollection(WMLoc.TABLE_UI);
			Assert.IsNotNull(uiCollection, "UI StringTableCollection 누락");
			Assert.GreaterOrEqual(uiCollection.SharedData.Entries.Count, WMLocalizationUiEntries.Entries.Length);
		}

		[Test]
		public void UI_테이블의_한국어와_영어_항목에_빈칸이_없다()
		{
			StringTableCollection uiCollection = LocalizationEditorSettings.GetStringTableCollection(WMLoc.TABLE_UI);
			Assert.IsNotNull(uiCollection, "UI StringTableCollection 누락");

			List<string> koMissing = WMLocalizationSheetSync.FindMissingOrEmptyKeys(uiCollection, LanguageSettings.CODE_KOREAN);
			List<string> enMissing = WMLocalizationSheetSync.FindMissingOrEmptyKeys(uiCollection, LanguageSettings.CODE_ENGLISH);

			Assert.IsEmpty(koMissing, "한국어 빈칸 키: " + string.Join(", ", koMissing));
			Assert.IsEmpty(enMissing, "영어 빈칸 키: " + string.Join(", ", enMissing));
		}

		[Test]
		public void 구글_시트와_CSV_확장이_연결되고_인증_비밀은_자산에_남지_않는다()
		{
			StringTableCollection uiCollection = LocalizationEditorSettings.GetStringTableCollection(WMLoc.TABLE_UI);
			Assert.IsNotNull(uiCollection, "UI StringTableCollection 누락");

			GoogleSheetsExtension googleExt = uiCollection.Extensions.OfType<GoogleSheetsExtension>().FirstOrDefault();
			Assert.IsNotNull(googleExt, "GoogleSheetsExtension 미연결");
			Assert.IsNull(googleExt.SheetsServiceProvider, "추적 자산에 SheetsServiceProvider 비밀 참조 직렬화 금지");

			CsvExtension csvExt = uiCollection.Extensions.OfType<CsvExtension>().FirstOrDefault();
			Assert.IsNotNull(csvExt, "CsvExtension 미연결");
			Assert.IsFalse(string.IsNullOrWhiteSpace(csvExt.File), "CSV 경로 미지정");
			Assert.IsTrue(File.Exists(Path.GetFullPath(csvExt.File)), "UI.csv 파일 누락: " + csvExt.File);
		}

		[Test]
		public void 언어_설정_저장과_한국어_영어_조회_전환이_동작한다()
		{
			int changedCount = 0;
			void CountChange() => changedCount++;
			LanguageSettings.OnLanguageChanged += CountChange;

			try
			{
				LanguageSettings.ResetToDefault();
				Assert.IsFalse(LanguageSettings.HasChoice);
				Assert.AreEqual(LanguageSettings.CODE_KOREAN, LanguageSettings.Code);
				Assert.AreEqual(LanguageSettings.INDEX_KOREAN, LanguageSettings.ChoiceIndex);
				Assert.AreEqual("// 설정", WMLoc.UI("setting.window.title"));
				Assert.AreEqual("글꼴", CreditCategoryText.Label(CreditCategory.Font));

				LanguageSettings.Code = LanguageSettings.CODE_ENGLISH;
				Assert.IsTrue(LanguageSettings.HasChoice);
				Assert.AreEqual(LanguageSettings.CODE_ENGLISH, LanguageSettings.Code);
				Assert.AreEqual(LanguageSettings.INDEX_ENGLISH, LanguageSettings.ChoiceIndex);
				Assert.GreaterOrEqual(changedCount, 1);
				Assert.AreEqual("// Settings", WMLoc.UI("setting.window.title"));
				Assert.AreEqual("Fonts", CreditCategoryText.Label(CreditCategory.Font));
				Assert.AreEqual("10s", WMLoc.UIFormat("setting.effects.linger_seconds_format", 10));

				LanguageSettings.ChoiceIndex = LanguageSettings.INDEX_KOREAN;
				Assert.AreEqual("// 설정", WMLoc.UI("setting.window.title"));
			}
			finally
			{
				LanguageSettings.OnLanguageChanged -= CountChange;
			}
		}
	}
}

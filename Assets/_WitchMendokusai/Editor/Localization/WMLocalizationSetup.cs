using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace WitchMendokusai.Editor
{
	/// <summary>
	/// 공식 com.unity.localization 2.0.0 에셋 생성기.
	/// Core/Localization 아래에 LocalizationSettings, ko/en Locale, UI String Table, 시트 설정 및 CSV 거울을 멱등 구축.
	/// </summary>
	public static class WMLocalizationSetup
	{
		public const string ROOT_FOLDER = "Assets/_WitchMendokusai/Core/Localization";
		public const string LOCALES_FOLDER = ROOT_FOLDER + "/Locales";
		public const string TABLES_FOLDER = ROOT_FOLDER + "/Tables";
		public const string SHEETS_FOLDER = ROOT_FOLDER + "/Sheets";

		public const string SETTINGS_ASSET_PATH = ROOT_FOLDER + "/LocalizationSettings.asset";
		public const string KO_LOCALE_ASSET_PATH = LOCALES_FOLDER + "/Korean (ko).asset";
		public const string EN_LOCALE_ASSET_PATH = LOCALES_FOLDER + "/English (en).asset";

		[MenuItem("WM/Localization/Bootstrap Stage 1 Assets")]
		public static void BootstrapAssetsMenu()
		{
			BootstrapAssets();
			Debug.Log($"[WMLocalization] 1단계 Localization 에셋 구축 완료: {SETTINGS_ASSET_PATH}");
		}

		/// <summary> 메뉴 및 배치(-executeMethod) 진입점 </summary>
		public static void BootstrapAssets()
		{
			EnsureAssetFolder(ROOT_FOLDER);
			EnsureAssetFolder(LOCALES_FOLDER);
			EnsureAssetFolder(TABLES_FOLDER);
			EnsureAssetFolder(SHEETS_FOLDER);

			LocalizationSettings settings = EnsureLocalizationSettings();
			Locale koLocale = EnsureLocale(SystemLanguage.Korean, LanguageSettings.CODE_KOREAN, KO_LOCALE_ASSET_PATH);
			Locale enLocale = EnsureLocale(SystemLanguage.English, LanguageSettings.CODE_ENGLISH, EN_LOCALE_ASSET_PATH);

			EnsureFallbackMetadata(enLocale, koLocale);
			ConfigureSettingsDefaults(settings, koLocale);

			StringTableCollection uiCollection = EnsureUiTableCollection(koLocale, enLocale);
			SeedUiEntries(uiCollection);

			WMLocalizationSheetsConfig sheetsConfig = WMLocalizationSheetSync.LoadOrCreateConfig();
			WMLocalizationSheetSync.ConfigureCollectionExtensions(uiCollection, sheetsConfig);
			WMLocalizationSheetsConfig.TableSheetBinding uiBinding = sheetsConfig.FindOrAddBinding(WMLoc.TABLE_UI);
			WMLocalizationSheetSync.ExportCollectionCsv(uiCollection, uiBinding.csvPath);

			EditorUtility.SetDirty(sheetsConfig);
			EditorUtility.SetDirty(settings);
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
		}

		private static LocalizationSettings EnsureLocalizationSettings()
		{
			LocalizationSettings settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SETTINGS_ASSET_PATH);
			if (settings == null)
			{
				settings = ScriptableObject.CreateInstance<LocalizationSettings>();
				settings.name = "LocalizationSettings";
				AssetDatabase.CreateAsset(settings, SETTINGS_ASSET_PATH);
			}

			LocalizationEditorSettings.ActiveLocalizationSettings = settings;
			LocalizationSettings.Instance = settings;
			return settings;
		}

		private static Locale EnsureLocale(SystemLanguage language, string expectedCode, string assetPath)
		{
			Locale existingInSettings = LocalizationEditorSettings.GetLocale(expectedCode);
			Locale locale = AssetDatabase.LoadAssetAtPath<Locale>(assetPath) ?? existingInSettings;
			if (locale == null)
			{
				locale = Locale.CreateLocale(language);
				AssetDatabase.CreateAsset(locale, assetPath);
			}

			if (LocalizationEditorSettings.GetLocale(expectedCode) == null)
				LocalizationEditorSettings.AddLocale(locale);

			EditorUtility.SetDirty(locale);
			return locale;
		}

		private static void EnsureFallbackMetadata(Locale targetLocale, Locale fallbackLocale)
		{
			if (targetLocale == null || fallbackLocale == null)
				return;

			FallbackLocale existing = targetLocale.Metadata.GetMetadata<FallbackLocale>();
			if (existing == null)
			{
				targetLocale.Metadata.AddMetadata(new FallbackLocale(fallbackLocale));
				EditorUtility.SetDirty(targetLocale);
				return;
			}

			if (existing.Locale != fallbackLocale)
			{
				existing.Locale = fallbackLocale;
				EditorUtility.SetDirty(targetLocale);
			}
		}

		private static void ConfigureSettingsDefaults(LocalizationSettings settings, Locale koLocale)
		{
			LocalizationSettings.ProjectLocale = koLocale;

			// 1단계 동안 OS 언어에 따라 반쪽 영어로 자동 전환되지 않도록 시작 선택기를 명령줄 + 한국어 고정으로 제한
			List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
			selectors.Clear();
			selectors.Add(new CommandLineLocaleSelector());
			selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier(LanguageSettings.CODE_KOREAN) });

			LocalizedStringDatabase stringDatabase = settings.GetStringDatabase();
			stringDatabase.UseFallback = true;
			stringDatabase.DefaultTable = WMLoc.TABLE_UI;
		}

		private static StringTableCollection EnsureUiTableCollection(Locale koLocale, Locale enLocale)
		{
			StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(WMLoc.TABLE_UI);
			if (collection == null)
			{
				List<Locale> locales = new List<Locale> { koLocale, enLocale };
				collection = LocalizationEditorSettings.CreateStringTableCollection(WMLoc.TABLE_UI, TABLES_FOLDER, locales);
			}
			else
			{
				if (collection.GetTable(koLocale.Identifier) == null)
					collection.AddNewTable(koLocale.Identifier);
				if (collection.GetTable(enLocale.Identifier) == null)
					collection.AddNewTable(enLocale.Identifier);
			}

			foreach (StringTable table in collection.StringTables)
				LocalizationEditorSettings.SetPreloadTableFlag(table, true);

			return collection;
		}

		private static void SeedUiEntries(StringTableCollection collection)
		{
			StringTable koTable = collection.GetTable(LanguageSettings.CODE_KOREAN) as StringTable;
			StringTable enTable = collection.GetTable(LanguageSettings.CODE_ENGLISH) as StringTable;

			foreach (WMLocalizationUiEntries.SeedEntry seed in WMLocalizationUiEntries.Entries)
			{
				SharedTableData.SharedTableEntry sharedEntry = collection.SharedData.GetEntry(seed.Key)
					?? collection.SharedData.AddKey(seed.Key);

				if (string.IsNullOrEmpty(seed.Note) == false)
				{
					Comment comment = sharedEntry.Metadata.GetMetadata<Comment>();
					if (comment == null)
						sharedEntry.Metadata.AddMetadata(new Comment { CommentText = seed.Note });
					else
						comment.CommentText = seed.Note;
				}

				UpsertTableEntry(koTable, sharedEntry.Id, seed.Ko);
				UpsertTableEntry(enTable, sharedEntry.Id, seed.En);
			}

			WMLocalizationSheetSync.MarkCollectionDirty(collection);
		}

		private static void UpsertTableEntry(StringTable table, long entryId, string value)
		{
			if (table == null)
				return;

			StringTableEntry entry = table.GetEntry(entryId);
			if (entry == null)
				table.AddEntry(entryId, value);
			else
				entry.Value = value;
		}

		public static void EnsureAssetFolder(string folderPath)
		{
			if (string.IsNullOrWhiteSpace(folderPath))
				return;

			string normalized = folderPath.Replace('\\', '/').TrimEnd('/');
			if (AssetDatabase.IsValidFolder(normalized))
				return;

			string parent = Path.GetDirectoryName(normalized)?.Replace('\\', '/');
			if (string.IsNullOrEmpty(parent) == false && AssetDatabase.IsValidFolder(parent) == false)
				EnsureAssetFolder(parent);

			string leaf = Path.GetFileName(normalized);
			AssetDatabase.CreateFolder(parent, leaf);
		}
	}
}

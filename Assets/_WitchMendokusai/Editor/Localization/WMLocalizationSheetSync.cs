using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.CSV.Columns;
using UnityEditor.Localization.Plugins.Google;
using UnityEditor.Localization.Plugins.Google.Columns;
using UnityEditor.Localization.Reporting;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace WitchMendokusai.Editor
{
	/// <summary>
	/// String Table Collection 에 GoogleSheetsExtension 과 CsvExtension 을 연결하고 동기화하는 에디터 도구.
	/// 인증 자격증명은 Git 추적 자산에 저장하지 않고 로컬 에셋(LocalSecrets/)이나 환경변수, 로컬 JSON 에서만 주입.
	/// </summary>
	public static class WMLocalizationSheetSync
	{
		private const string ENV_OAUTH_JSON_PATH = "WM_GOOGLE_SHEETS_OAUTH_JSON";
		private const string ENV_API_KEY = "WM_GOOGLE_SHEETS_API_KEY";

		[MenuItem("WM/Localization/Create Local Google Sheets Provider")]
		public static void CreateOrSelectLocalProviderMenu()
		{
			WMLocalizationSheetsConfig config = LoadOrCreateConfig();
			string assetPath = config.LocalProviderAssetPath;
			SheetsServiceProvider provider = AssetDatabase.LoadAssetAtPath<SheetsServiceProvider>(assetPath);
			if (provider == null)
			{
				string directory = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
				WMLocalizationSetup.EnsureAssetFolder(directory);
				provider = ScriptableObject.CreateInstance<SheetsServiceProvider>();
				provider.ApplicationName = "WitchMendokusai";
				AssetDatabase.CreateAsset(provider, assetPath);
				AssetDatabase.SaveAssets();
			}

			Selection.activeObject = provider;
			EditorGUIUtility.PingObject(provider);
			Debug.Log(
				$"[WMLocalization] 로컬 전용 인증 자산 선택됨 (gitignore 보호): {assetPath}\n"
				+ "Inspector 에서 OAuth Client Id / Secret 입력 후 Authorize 실행, 또는 환경변수 WM_GOOGLE_SHEETS_OAUTH_JSON / WM_GOOGLE_SHEETS_API_KEY 지정 가능");
		}

		[MenuItem("WM/Localization/Apply Sheet Config To Extensions")]
		public static void ApplyConfigToAllCollectionsMenu()
		{
			WMLocalizationSheetsConfig config = LoadOrCreateConfig();
			ReadOnlyCollection<StringTableCollection> collections = LocalizationEditorSettings.GetStringTableCollections();
			foreach (StringTableCollection collection in collections)
				ConfigureCollectionExtensions(collection, config);

			EditorUtility.SetDirty(config);
			AssetDatabase.SaveAssets();
			Debug.Log($"[WMLocalization] GoogleSheetsExtension / CsvExtension 설정 반영 완료: {collections.Count}개 컬렉션");
		}

		[MenuItem("WM/Localization/CSV/Export All Collections")]
		public static void ExportAllCsvMenu()
		{
			int exported = ExportAllCsv();
			Debug.Log($"[WMLocalization] CSV 내보내기 완료: {exported}개 파일");
		}

		[MenuItem("WM/Localization/CSV/Import All Collections")]
		public static void ImportAllCsvMenu()
		{
			int imported = ImportAllCsv();
			Debug.Log($"[WMLocalization] CSV 가져오기 완료: {imported}개 파일");
		}

		[MenuItem("WM/Localization/Google Sheets/Pull All Collections")]
		public static void PullAllGoogleSheetsMenu() => SyncGoogleSheets(isPush: false);

		[MenuItem("WM/Localization/Google Sheets/Push All Collections")]
		public static void PushAllGoogleSheetsMenu() => SyncGoogleSheets(isPush: true);

		public static WMLocalizationSheetsConfig LoadOrCreateConfig()
		{
			WMLocalizationSheetsConfig existing = AssetDatabase.LoadAssetAtPath<WMLocalizationSheetsConfig>(WMLocalizationSheetsConfig.ASSET_PATH);
			if (existing != null)
				return existing;

			string folder = Path.GetDirectoryName(WMLocalizationSheetsConfig.ASSET_PATH)?.Replace('\\', '/');
			WMLocalizationSetup.EnsureAssetFolder(folder);
			WMLocalizationSheetsConfig created = ScriptableObject.CreateInstance<WMLocalizationSheetsConfig>();
			AssetDatabase.CreateAsset(created, WMLocalizationSheetsConfig.ASSET_PATH);
			EditorUtility.SetDirty(created);
			return created;
		}

		public static void ConfigureCollectionExtensions(StringTableCollection collection, WMLocalizationSheetsConfig config)
		{
			if (collection == null || config == null)
				return;

			WMLocalizationSheetsConfig.TableSheetBinding binding = config.FindOrAddBinding(collection.TableCollectionName);

			GoogleSheetsExtension googleExt = collection.Extensions.OfType<GoogleSheetsExtension>().FirstOrDefault();
			if (googleExt == null)
			{
				googleExt = new GoogleSheetsExtension();
				collection.AddExtension(googleExt);
			}

			// 추적 자산에는 로컬 비밀 자산 참조를 직렬화하지 않음 (다른 PC 에서 깨진 GUID 방지)
			googleExt.SheetsServiceProvider = null;
			googleExt.SpreadsheetId = config.SpreadsheetId;
			googleExt.SheetId = binding.sheetId;
			googleExt.RemoveMissingPulledKeys = false;
			googleExt.Columns.Clear();
			googleExt.Columns.AddRange(BuildGoogleColumns());

			CsvExtension csvExt = collection.Extensions.OfType<CsvExtension>().FirstOrDefault();
			if (csvExt == null)
			{
				csvExt = new CsvExtension();
				csvExt.Initialize();
				collection.AddExtension(csvExt);
			}

			csvExt.File = binding.csvPath;
			csvExt.Columns.Clear();
			csvExt.Columns.AddRange(BuildCsvColumns());

			EditorUtility.SetDirty(collection);
		}

		public static List<SheetColumn> BuildGoogleColumns() => new()
		{
			new KeyColumn { Column = "A" },
			new KeyCommentColumn { Column = "B" },
			new LocaleColumn { Column = "C", LocaleIdentifier = LanguageSettings.CODE_KOREAN, IncludeComments = false },
			new LocaleColumn { Column = "D", LocaleIdentifier = LanguageSettings.CODE_ENGLISH, IncludeComments = false },
		};

		public static List<CsvColumns> BuildCsvColumns() => new()
		{
			new KeyIdColumns { IncludeId = false, IncludeSharedComments = true },
			new LocaleColumns { LocaleIdentifier = LanguageSettings.CODE_KOREAN, IncludeComments = false },
			new LocaleColumns { LocaleIdentifier = LanguageSettings.CODE_ENGLISH, IncludeComments = false },
		};

		public static int ExportAllCsv()
		{
			WMLocalizationSheetsConfig config = LoadOrCreateConfig();
			int count = 0;
			foreach (StringTableCollection collection in LocalizationEditorSettings.GetStringTableCollections())
			{
				ConfigureCollectionExtensions(collection, config);
				WMLocalizationSheetsConfig.TableSheetBinding binding = config.FindOrAddBinding(collection.TableCollectionName);
				ExportCollectionCsv(collection, binding.csvPath);
				count++;
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			return count;
		}

		public static void ExportCollectionCsv(StringTableCollection collection, string csvRelativePath)
		{
			if (collection == null || string.IsNullOrWhiteSpace(csvRelativePath))
				return;

			string fullPath = Path.GetFullPath(csvRelativePath);
			string directory = Path.GetDirectoryName(fullPath);
			if (string.IsNullOrEmpty(directory) == false && Directory.Exists(directory) == false)
				Directory.CreateDirectory(directory);

			CsvExtension csvExt = collection.Extensions.OfType<CsvExtension>().FirstOrDefault();
			IList<CsvColumns> columns = csvExt != null && csvExt.Columns != null && csvExt.Columns.Count > 0
				? csvExt.Columns
				: BuildCsvColumns();

			using StringWriter buffer = new StringWriter();
			Csv.Export(buffer, collection, columns);
			string normalized = buffer.ToString().Replace("\r\n", "\n");
			File.WriteAllText(fullPath, normalized, new UTF8Encoding(false));
		}

		public static int ImportAllCsv()
		{
			WMLocalizationSheetsConfig config = LoadOrCreateConfig();
			int count = 0;
			foreach (StringTableCollection collection in LocalizationEditorSettings.GetStringTableCollections())
			{
				WMLocalizationSheetsConfig.TableSheetBinding binding = config.FindOrAddBinding(collection.TableCollectionName);
				if (ImportCollectionCsv(collection, binding.csvPath))
					count++;
			}

			AssetDatabase.SaveAssets();
			return count;
		}

		public static bool ImportCollectionCsv(StringTableCollection collection, string csvRelativePath)
		{
			if (collection == null || string.IsNullOrWhiteSpace(csvRelativePath))
				return false;

			string fullPath = Path.GetFullPath(csvRelativePath);
			if (File.Exists(fullPath) == false)
				return false;

			CsvExtension csvExt = collection.Extensions.OfType<CsvExtension>().FirstOrDefault();
			IList<CsvColumns> columns = csvExt != null && csvExt.Columns != null && csvExt.Columns.Count > 0
				? csvExt.Columns
				: BuildCsvColumns();

			using StreamReader reader = new StreamReader(fullPath, Encoding.UTF8);
			Csv.ImportInto(reader, collection, columns);
			MarkCollectionDirty(collection);
			return true;
		}

		public static SheetsServiceProvider ResolveLocalServiceProvider(WMLocalizationSheetsConfig config, out bool isTemporary)
		{
			isTemporary = false;
			if (config != null)
			{
				SheetsServiceProvider localAsset = AssetDatabase.LoadAssetAtPath<SheetsServiceProvider>(config.LocalProviderAssetPath);
				if (localAsset != null && localAsset.Authentication != AuthenticationType.None)
					return localAsset;
			}

			string oauthPath = ResolveLocalOAuthJsonPath(config);
			if (string.IsNullOrEmpty(oauthPath) == false && File.Exists(oauthPath))
			{
				SheetsServiceProvider oauthProvider = ScriptableObject.CreateInstance<SheetsServiceProvider>();
				oauthProvider.hideFlags = HideFlags.HideAndDontSave;
				oauthProvider.ApplicationName = "WitchMendokusai";
				oauthProvider.SetOAuthCredentials(File.ReadAllText(oauthPath, Encoding.UTF8));
				isTemporary = true;
				return oauthProvider;
			}

			string apiKey = Environment.GetEnvironmentVariable(ENV_API_KEY);
			if (string.IsNullOrWhiteSpace(apiKey) == false)
			{
				SheetsServiceProvider apiKeyProvider = ScriptableObject.CreateInstance<SheetsServiceProvider>();
				apiKeyProvider.hideFlags = HideFlags.HideAndDontSave;
				apiKeyProvider.ApplicationName = "WitchMendokusai";
				apiKeyProvider.SetApiKey(apiKey.Trim());
				isTemporary = true;
				return apiKeyProvider;
			}

			return null;
		}

		private static string ResolveLocalOAuthJsonPath(WMLocalizationSheetsConfig config)
		{
			string fromEnv = Environment.GetEnvironmentVariable(ENV_OAUTH_JSON_PATH);
			if (string.IsNullOrWhiteSpace(fromEnv) == false)
				return fromEnv.Trim();

			if (config == null || string.IsNullOrWhiteSpace(config.UserHomeOAuthJsonPath))
				return string.Empty;

			string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
			return Path.Combine(home, config.UserHomeOAuthJsonPath);
		}

		private static void SyncGoogleSheets(bool isPush)
		{
			WMLocalizationSheetsConfig config = LoadOrCreateConfig();
			if (string.IsNullOrWhiteSpace(config.SpreadsheetId))
			{
				Debug.LogError($"[WMLocalization] SpreadsheetId 미입력 상태. {WMLocalizationSheetsConfig.ASSET_PATH} 의 SpreadsheetId 를 먼저 기입 필요");
				Selection.activeObject = config;
				return;
			}

			SheetsServiceProvider provider = ResolveLocalServiceProvider(config, out bool isTemporary);
			if (provider == null)
			{
				Debug.LogError(
					"[WMLocalization] Google Sheets 인증 자산 없음. WM/Localization/Create Local Google Sheets Provider 로 로컬 에셋을 만들거나 "
					+ "환경변수 WM_GOOGLE_SHEETS_OAUTH_JSON / WM_GOOGLE_SHEETS_API_KEY 설정 필요");
				return;
			}

			if (isPush && provider.Authentication != AuthenticationType.OAuth)
			{
				if (isTemporary)
					UnityEngine.Object.DestroyImmediate(provider);
				Debug.LogError("[WMLocalization] Google Sheets Push 는 OAuth 2.0 인증 필수 (API Key 는 공개 시트 읽기 전용)");
				return;
			}

			try
			{
				int synced = 0;
				foreach (StringTableCollection collection in LocalizationEditorSettings.GetStringTableCollections())
				{
					ConfigureCollectionExtensions(collection, config);
					GoogleSheetsExtension googleExt = collection.Extensions.OfType<GoogleSheetsExtension>().FirstOrDefault();
					if (googleExt == null)
						continue;

					GoogleSheets client = new GoogleSheets(provider)
					{
						SpreadSheetId = config.SpreadsheetId.Trim(),
					};

					if (isPush)
					{
						client.PushStringTableCollection(googleExt.SheetId, collection, googleExt.Columns, new ProgressBarReporter());
					}
					else
					{
						client.PullIntoStringTableCollection(
							googleExt.SheetId,
							collection,
							googleExt.Columns,
							removeMissingEntries: googleExt.RemoveMissingPulledKeys,
							reporter: new ProgressBarReporter());
						MarkCollectionDirty(collection);
						WMLocalizationSheetsConfig.TableSheetBinding binding = config.FindOrAddBinding(collection.TableCollectionName);
						ExportCollectionCsv(collection, binding.csvPath);
					}
					synced++;
				}

				AssetDatabase.SaveAssets();
				string actionName = isPush ? "Push" : "Pull";
				Debug.Log($"[WMLocalization] Google Sheets {actionName} 완료: {synced}개 컬렉션");
			}
			finally
			{
				if (isTemporary && provider != null)
					UnityEngine.Object.DestroyImmediate(provider);
			}
		}

		public static void MarkCollectionDirty(StringTableCollection collection)
		{
			if (collection == null)
				return;

			EditorUtility.SetDirty(collection);
			if (collection.SharedData != null)
				EditorUtility.SetDirty(collection.SharedData);
			foreach (StringTable table in collection.StringTables)
			{
				if (table != null)
					EditorUtility.SetDirty(table);
			}
		}

		public static List<string> FindMissingOrEmptyKeys(StringTableCollection collection, string localeCode)
		{
			List<string> missing = new();
			if (collection == null || collection.SharedData == null)
				return missing;

			StringTable table = collection.GetTable(localeCode) as StringTable;
			foreach (SharedTableData.SharedTableEntry sharedEntry in collection.SharedData.Entries)
			{
				StringTableEntry entry = table != null ? table.GetEntry(sharedEntry.Id) : null;
				if (entry == null || string.IsNullOrWhiteSpace(entry.LocalizedValue))
					missing.Add(sharedEntry.Key);
			}
			return missing;
		}
	}
}

using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.Google;
using UnityEngine;

namespace WitchMendokusai.Editor
{
	/// <summary>
	/// WM 번역 표(Google Sheets / CSV / 빈칸 검사) 통합 관리 창.
	/// </summary>
	public class WMLocalizationWindow : EditorWindow
	{
		private Vector2 scrollPosition;
		private string lastStatusMessage = string.Empty;

		[MenuItem("WM/Localization/Localization Sync Panel")]
		public static void OpenWindow()
		{
			WMLocalizationWindow window = GetWindow<WMLocalizationWindow>("WM Localization");
			window.minSize = new Vector2(440f, 380f);
			window.Show();
		}

		private void OnGUI()
		{
			WMLocalizationSheetsConfig config = WMLocalizationSheetSync.LoadOrCreateConfig();
			scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

			EditorGUILayout.LabelField("WM Localization (com.unity.localization 2.0.0)", EditorStyles.boldLabel);
			EditorGUILayout.HelpBox(
				"인증 자격증명(OAuth ClientSecret / API Key)은 Git 에 커밋하지 않습니다.\n"
				+ $"로컬 전용 에셋({config.LocalProviderAssetPath}) 또는 환경변수 WM_GOOGLE_SHEETS_OAUTH_JSON / WM_GOOGLE_SHEETS_API_KEY 를 사용합니다.",
				MessageType.Info);

			EditorGUILayout.Space(6f);
			EditorGUILayout.LabelField("1. 에셋 및 시트 설정", EditorStyles.boldLabel);

			EditorGUI.BeginChangeCheck();
			string nextSheetId = EditorGUILayout.TextField("Spreadsheet ID", config.SpreadsheetId);
			if (EditorGUI.EndChangeCheck())
			{
				Undo.RecordObject(config, "Edit Spreadsheet ID");
				config.SpreadsheetId = nextSheetId;
				EditorUtility.SetDirty(config);
			}

			EditorGUILayout.BeginHorizontal();
			if (GUILayout.Button("시트 설정 에셋 선택"))
			{
				Selection.activeObject = config;
				EditorGUIUtility.PingObject(config);
			}
			if (GUILayout.Button("로컬 Google 인증 에셋 생성/선택"))
			{
				WMLocalizationSheetSync.CreateOrSelectLocalProviderMenu();
			}
			EditorGUILayout.EndHorizontal();

			SheetsServiceProvider localProvider = WMLocalizationSheetSync.ResolveLocalServiceProvider(config, out bool isTemp);
			string authSummary = localProvider != null ? $"준비됨 ({localProvider.Authentication})" : "미설정 (CSV 로컬 동기화는 인증 없이 사용 가능)";
			if (isTemp && localProvider != null)
				DestroyImmediate(localProvider);
			EditorGUILayout.LabelField("Google 인증 상태", authSummary);

			EditorGUILayout.Space(8f);
			EditorGUILayout.LabelField("2. 구축 및 확장 동기화", EditorStyles.boldLabel);
			if (GUILayout.Button("1단계 기본 에셋 생성/갱신 (Bootstrap Stage 1)"))
			{
				WMLocalizationSetup.BootstrapAssetsMenu();
				lastStatusMessage = "1단계 에셋 구축 및 UI.csv 내보내기 완료";
			}
			if (GUILayout.Button("확장 설정 다시 입히기 (GoogleSheets + CSV)"))
			{
				WMLocalizationSheetSync.ApplyConfigToAllCollectionsMenu();
				lastStatusMessage = "모든 StringTableCollection 에 확장 설정 반영 완료";
			}

			EditorGUILayout.Space(8f);
			EditorGUILayout.LabelField("3. 로컬 CSV 내보내기 / 가져오기", EditorStyles.boldLabel);
			EditorGUILayout.BeginHorizontal();
			if (GUILayout.Button("CSV 전체 내보내기 (Export)"))
			{
				int count = WMLocalizationSheetSync.ExportAllCsv();
				lastStatusMessage = $"CSV {count}개 내보내기 완료";
			}
			if (GUILayout.Button("CSV 전체 가져오기 (Import)"))
			{
				int count = WMLocalizationSheetSync.ImportAllCsv();
				lastStatusMessage = $"CSV {count}개 가져오기 완료";
			}
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.Space(8f);
			EditorGUILayout.LabelField("4. Google Sheets 동기화", EditorStyles.boldLabel);
			EditorGUILayout.BeginHorizontal();
			if (GUILayout.Button("Google Sheets 에서 가져오기 (Pull)"))
			{
				WMLocalizationSheetSync.PullAllGoogleSheetsMenu();
				lastStatusMessage = "Google Sheets Pull 실행 완료 (콘솔 확인)";
			}
			if (GUILayout.Button("Google Sheets 로 올리기 (Push)"))
			{
				WMLocalizationSheetSync.PushAllGoogleSheetsMenu();
				lastStatusMessage = "Google Sheets Push 실행 완료 (콘솔 확인)";
			}
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.Space(8f);
			EditorGUILayout.LabelField("5. 번역 빈칸 점검", EditorStyles.boldLabel);
			if (GUILayout.Button("ko / en 빈칸 전수 검사"))
			{
				lastStatusMessage = RunValidationSummary();
			}

			if (string.IsNullOrEmpty(lastStatusMessage) == false)
			{
				EditorGUILayout.Space(6f);
				EditorGUILayout.HelpBox(lastStatusMessage, MessageType.None);
			}

			EditorGUILayout.EndScrollView();
		}

		private static string RunValidationSummary()
		{
			ReadOnlyCollection<StringTableCollection> collections = LocalizationEditorSettings.GetStringTableCollections();
			int koMissingCount = 0;
			int enMissingCount = 0;
			foreach (StringTableCollection collection in collections)
			{
				List<string> koMissing = WMLocalizationSheetSync.FindMissingOrEmptyKeys(collection, LanguageSettings.CODE_KOREAN);
				List<string> enMissing = WMLocalizationSheetSync.FindMissingOrEmptyKeys(collection, LanguageSettings.CODE_ENGLISH);
				koMissingCount += koMissing.Count;
				enMissingCount += enMissing.Count;
			}
			string summary = $"컬렉션 {collections.Count}개 검사: ko 빈칸 {koMissingCount}건, en 빈칸 {enMissingCount}건";
			Debug.Log($"[WMLocalization] {summary}");
			return summary;
		}
	}
}

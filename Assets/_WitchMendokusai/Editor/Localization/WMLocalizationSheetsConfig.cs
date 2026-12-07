using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai.Editor
{
	/// <summary>
	/// Google Sheets 및 로컬 CSV 시트 연동 설정 (비밀키 제외, Git 추적 가능).
	/// OAuth ClientSecret / API Key 가 담긴 SheetsServiceProvider 는 gitignore 경로(LocalSecrets/) 또는 로컬 JSON 에서만 읽음.
	/// </summary>
	[CreateAssetMenu(fileName = nameof(WMLocalizationSheetsConfig), menuName = "WM/Localization/Sheets Config")]
	public class WMLocalizationSheetsConfig : ScriptableObject
	{
		[Serializable]
		public class TableSheetBinding
		{
			[Tooltip("String Table Collection 이름 (예: UI, HUD, Content, Dialogue, Keybind)")]
			public string tableName = "UI";

			[Tooltip("Google Spreadsheet 탭 gid 번호 (URL 의 #gid= 뒤 숫자)")]
			public int sheetId;

			[Tooltip("프로젝트 루트 기준 로컬 CSV 파일 경로")]
			public string csvPath = "Assets/_WitchMendokusai/Core/Localization/Sheets/UI.csv";
		}

		public const string ASSET_PATH = "Assets/_WitchMendokusai/Core/Localization/WMLocalizationSheetsConfig.asset";
		public const string LOCAL_PROVIDER_PATH = "Assets/_WitchMendokusai/Core/Localization/LocalSecrets/GoogleSheetsService.asset";
		public const string DEFAULT_OAUTH_JSON_RELATIVE = ".karmoddrine/secrets/wm-google-sheets-oauth.json";

		[Header("Google Spreadsheet (비공개 인증 정보 제외)")]
		[Tooltip("문서 URL https://docs.google.com/spreadsheets/d/<SpreadsheetId>/edit 의 ID")]
		[SerializeField] private string spreadsheetId = string.Empty;

		[Header("로컬 인증 안내 (Git 미추적 경로)")]
		[Tooltip("로컬 전용 SheetsServiceProvider 에셋 경로 (.gitignore 처리됨)")]
		[SerializeField] private string localProviderAssetPath = LOCAL_PROVIDER_PATH;

		[Tooltip("홈 폴더 기준 OAuth 클라이언트 JSON 경로 (선택 사항, 환경변수 WM_GOOGLE_SHEETS_OAUTH_JSON 우선)")]
		[SerializeField] private string userHomeOAuthJsonPath = DEFAULT_OAUTH_JSON_RELATIVE;

		[Header("테이블별 시트 탭 / CSV 대응")]
		[SerializeField] private List<TableSheetBinding> tables = new()
		{
			new TableSheetBinding
			{
				tableName = WMLoc.TABLE_UI,
				sheetId = 0,
				csvPath = "Assets/_WitchMendokusai/Core/Localization/Sheets/UI.csv",
			},
			new TableSheetBinding
			{
				tableName = "HUD",
				sheetId = 1,
				csvPath = "Assets/_WitchMendokusai/Core/Localization/Sheets/HUD.csv",
			},
			new TableSheetBinding
			{
				tableName = "Content",
				sheetId = 2,
				csvPath = "Assets/_WitchMendokusai/Core/Localization/Sheets/Content.csv",
			},
			new TableSheetBinding
			{
				tableName = "Dialogue",
				sheetId = 3,
				csvPath = "Assets/_WitchMendokusai/Core/Localization/Sheets/Dialogue.csv",
			},
			new TableSheetBinding
			{
				tableName = "Keybind",
				sheetId = 4,
				csvPath = "Assets/_WitchMendokusai/Core/Localization/Sheets/Keybind.csv",
			},
		};

		public string SpreadsheetId
		{
			get => spreadsheetId;
			set => spreadsheetId = value ?? string.Empty;
		}

		public string LocalProviderAssetPath => string.IsNullOrWhiteSpace(localProviderAssetPath) ? LOCAL_PROVIDER_PATH : localProviderAssetPath;
		public string UserHomeOAuthJsonPath => userHomeOAuthJsonPath;
		public IReadOnlyList<TableSheetBinding> Tables => tables;

		public TableSheetBinding FindOrAddBinding(string collectionName)
		{
			foreach (TableSheetBinding item in tables)
			{
				if (string.Equals(item.tableName, collectionName, StringComparison.Ordinal))
					return item;
			}

			TableSheetBinding created = new TableSheetBinding
			{
				tableName = collectionName,
				sheetId = tables.Count,
				csvPath = $"Assets/_WitchMendokusai/Core/Localization/Sheets/{collectionName}.csv",
			};
			tables.Add(created);
			return created;
		}
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 개발용 콘텐츠 (개발 창, 개발 전용 던전과 NPC와 스테이지와 포털, 개발 키, 시험 설치기, 도감의 개발 칸) 를 보일지의 판정 한 곳 (데모 정리 2026-11-27, 개발자 모드 2026-12-02)
	// 구조는 마스터와 개별 기능 (DevFeature). 마스터는 설정창에 개별 옵션 목록을 보이게 하는 스위치일 뿐이고, 기능은 하나씩 켜야 동작
	//   마스터: 명령줄 -wmDevMode 또는 환경변수 WM_DEV_MODE 가 1 이나 true (설정창에서 끌 수 없음), 설정창 개발자 토글 (PlayerPrefs WM.Dev.Mode), 에디터 메뉴 WM/Dev/Dev Mode - Toggle
	//   개별 저장: 설정창 기능 토글과 에디터 메뉴 WM/Dev/Features/이름 (PlayerPrefs WM.Dev.Feature.이름, 0 또는 1)
	//   개별 실행 옵션: 명령줄 -wmDevFeatures 에 쉼표로 이은 이름들, 또는 환경변수 WM_DEV_FEATURES. 지정한 기능만 켜고 마스터는 안 켬 (마스터와 무관하게 켜짐, 설정창에서 끌 수 없음)
	// 판정: 실행 옵션으로 지정됨, 또는 마스터가 켜져 있고 저장값이 켜짐. 마스터가 꺼져 있으면 저장값은 무시
	// 설정을 바꾸면 바로 적용. 저장하는 쪽 (설정창, 에디터 메뉴) 이 DevContent 의 setter 를 거치고, 판정이 달라지면 Changed 가 한 번 울림. 실행 옵션으로 켠 값은 이번 실행 내내 고정
	// 한 번 읽고 끝나는 자리 (켜질 때 만든 창, 단축키 등록) 는 Changed 를 받아 다시 맞춤. 부르는 때마다 읽는 자리는 따로 할 일 없음
	// 이 판정을 안 쓰는 곳
	//   빌드 종류를 설명하거나 빌드 종류로 설정을 고르는 진단 도구 (BuildInfo.channel, 성능 기록, BuildStampOverlay, LocalDiagnosticLog) 는 Debug.isDebugBuild 그대로
	//   WM.Idle 은 WM.Core 를 참조하지 않아 설정 팝업의 세이브 지우기 버튼이 Debug.isDebugBuild 를 직접 읽음
	public static class DevContent
	{
		public const string PREFS_KEY = "WM.Dev.Mode";
		public const string FEATURE_PREFS_PREFIX = "WM.Dev.Feature.";
		public const string COMMAND_LINE_FLAG = "-wmDevMode";
		public const string ENVIRONMENT_VARIABLE = "WM_DEV_MODE";
		public const string COMMAND_LINE_FEATURES_PREFIX = "-wmDevFeatures=";
		public const string ENVIRONMENT_FEATURES_VARIABLE = "WM_DEV_FEATURES";

		private const string CAUSE_FLAG = "flag";
		private const string CAUSE_STORED = "stored";
		private const string CAUSE_NONE = "none";
		private const string FEATURE_SEPARATOR = ", ";

		private static readonly DevFeature[] allFeatures = (DevFeature[])Enum.GetValues(typeof(DevFeature));

		/// <summary> 마스터나 기능 판정이 실제로 달라진 직후 한 번. 저장값을 바꿨어도 판정이 그대로면 안 울림 </summary>
		public static event Action Changed = delegate { };

		private static bool? resolvedIsMasterOn;
		private static bool resolvedIsForcedByFlag;
		private static HashSet<DevFeature> resolvedForcedFeatures;
		private static HashSet<DevFeature> resolvedEnabledFeatures;

		/// <summary> 설정창 목록과 에디터 메뉴가 도는 전체 기능 </summary>
		public static IReadOnlyList<DevFeature> AllFeatures => allFeatures;

		/// <summary> 마스터가 켜졌는지. 개별 기능이 켜졌다는 뜻은 아님 (IsEnabled 로 물음) </summary>
		public static bool IsMasterOn
		{
			get
			{
#if UNITY_EDITOR
				if (overrideIsMasterOn.HasValue)
					return overrideIsMasterOn.Value;
#endif
				EnsureResolved();
				return resolvedIsMasterOn.Value;
			}
		}

		/// <summary> 이 실행에서 기능이 켜졌는지. 호출 자리가 읽는 판정의 전부 </summary>
		public static bool IsEnabled(DevFeature feature)
		{
#if UNITY_EDITOR
			if (overrideEnabledFeatures != null)
				return overrideEnabledFeatures.Contains(feature);
#endif
			EnsureResolved();
			return resolvedEnabledFeatures.Contains(feature);
		}

		/// <summary> 마스터가 명령줄이나 환경변수로 강제로 켜졌는지. 이번 실행에서 고정. 설정창이 마스터 토글을 잠그는 기준 </summary>
		public static bool IsForcedByFlag
		{
			get
			{
				EnsureResolved();
				return resolvedIsForcedByFlag;
			}
		}

		/// <summary> 기능이 -wmDevFeatures 나 WM_DEV_FEATURES 로 지정됐는지. 이번 실행에서 고정. 설정창이 기능 토글을 잠그는 기준 </summary>
		public static bool IsFeatureForcedByFlag(DevFeature feature)
		{
			EnsureResolved();
			return resolvedForcedFeatures.Contains(feature);
		}

		/// <summary> 저장된 마스터 선택. 저장하는 순간 IsMasterOn 에 반영되고 판정이 달라지면 Changed </summary>
		public static bool StoredChoice
		{
			get => PlayerPrefs.GetInt(PREFS_KEY, 0) == 1;
			set
			{
				PlayerPrefs.SetInt(PREFS_KEY, value ? 1 : 0);
				PlayerPrefs.Save();
				ApplyStoredAndNotify();
			}
		}

		public static string GetFeaturePrefsKey(DevFeature feature) => FEATURE_PREFS_PREFIX + feature;

		/// <summary> 저장된 기능 선택. 마스터가 꺼져 있으면 켜져 있어도 효력 없음 (IsEnabled 가 마스터를 같이 봄) </summary>
		public static bool GetStoredFeature(DevFeature feature) => PlayerPrefs.GetInt(GetFeaturePrefsKey(feature), 0) == 1;

		public static void SetStoredFeature(DevFeature feature, bool isOn)
		{
			PlayerPrefs.SetInt(GetFeaturePrefsKey(feature), isOn ? 1 : 0);
			PlayerPrefs.Save();
			ApplyStoredAndNotify();
		}

		/// <summary> 저장된 기능 선택을 모두 끔. 설정창이 마스터를 켜기 전에 부름 (켠 뒤에는 개별이 꺼진 채로 시작) </summary>
		public static void ClearStoredFeatures()
		{
			foreach (DevFeature feature in allFeatures)
				PlayerPrefs.SetInt(GetFeaturePrefsKey(feature), 0);
			PlayerPrefs.Save();
			ApplyStoredAndNotify();
		}

		/// <summary> 마스터 판정. 플래그 강제 켬 또는 저장된 선택 </summary>
		public static bool Resolve(bool forcedByFlag, bool storedChoice) => forcedByFlag || storedChoice;

		/// <summary> 기능 판정. 실행 옵션 지정 또는 (마스터 켜짐 그리고 저장값 켜짐). 마스터가 꺼지면 저장값은 무시 </summary>
		public static bool ResolveFeature(bool isMasterOn, bool storedFeature, bool forcedFeature) => forcedFeature || (isMasterOn && storedFeature);

		/// <summary> 명령줄에 -wmDevMode 가 있거나 환경변수 값이 1 또는 true. 마스터만 켜고 기능은 안 켬 </summary>
		public static bool HasFlag(string[] commandLineArgs, string environmentValue)
		{
			foreach (string argument in commandLineArgs)
			{
				if (string.Equals(argument, COMMAND_LINE_FLAG, StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return environmentValue == "1" || string.Equals(environmentValue, "true", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// 명령줄 -wmDevFeatures 의 이름들과 환경변수 WM_DEV_FEATURES 의 이름들을 합침. 쉼표로 가르고 대소문자 무시.
		/// 모르는 이름은 unknownNames 에 모으고 무시
		/// </summary>
		public static HashSet<DevFeature> ParseFeatures(string[] commandLineArgs, string environmentValue, out List<string> unknownNames)
		{
			HashSet<DevFeature> features = new();
			unknownNames = new List<string>();
			foreach (string argument in commandLineArgs)
			{
				if (argument.StartsWith(COMMAND_LINE_FEATURES_PREFIX, StringComparison.OrdinalIgnoreCase))
					AddFeatureNames(argument.Substring(COMMAND_LINE_FEATURES_PREFIX.Length), features, unknownNames);
			}
			AddFeatureNames(environmentValue, features, unknownNames);
			return features;
		}

		public static bool TryParseFeature(string name, out DevFeature feature)
		{
			foreach (DevFeature candidate in allFeatures)
			{
				if (string.Equals(candidate.ToString(), name, StringComparison.OrdinalIgnoreCase))
				{
					feature = candidate;
					return true;
				}
			}
			feature = default;
			return false;
		}

		private static void AddFeatureNames(string nameList, HashSet<DevFeature> features, List<string> unknownNames)
		{
			if (string.IsNullOrWhiteSpace(nameList))
				return;
			foreach (string rawName in nameList.Split(','))
			{
				string name = rawName.Trim();
				if (name.Length == 0)
					continue;
				if (TryParseFeature(name, out DevFeature feature))
					features.Add(feature);
				else
					unknownNames.Add(name);
			}
		}

		private static void EnsureResolved()
		{
			if (resolvedEnabledFeatures != null)
				return;
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			resolvedIsForcedByFlag = HasFlag(commandLineArgs, Environment.GetEnvironmentVariable(ENVIRONMENT_VARIABLE));
			resolvedForcedFeatures = ParseFeatures(commandLineArgs, Environment.GetEnvironmentVariable(ENVIRONMENT_FEATURES_VARIABLE), out List<string> unknownNames);
			ComputeFromStored();

			string cause = resolvedIsForcedByFlag ? CAUSE_FLAG : StoredChoice ? CAUSE_STORED : CAUSE_NONE;
			Debug.Log($"[DEV] 개발자 모드 {(resolvedIsMasterOn.Value ? "ON" : "OFF")} (원인: {cause}), 켜진 기능: {DescribeFeatures(resolvedEnabledFeatures)}");
			if (unknownNames.Count > 0)
				Debug.Log($"[DEV] 알 수 없는 기능 이름 무시: {string.Join(FEATURE_SEPARATOR, unknownNames)} (가능한 이름: {string.Join(FEATURE_SEPARATOR, allFeatures)})");
		}

		// 실행 옵션 (부팅 때 읽어 둔 고정값) 과 지금 저장값으로 판정을 다시 냄
		private static void ComputeFromStored()
		{
			bool isMasterOn = Resolve(resolvedIsForcedByFlag, StoredChoice);
			HashSet<DevFeature> enabledFeatures = new();
			foreach (DevFeature feature in allFeatures)
			{
				if (ResolveFeature(isMasterOn, GetStoredFeature(feature), resolvedForcedFeatures.Contains(feature)))
					enabledFeatures.Add(feature);
			}
			resolvedIsMasterOn = isMasterOn;
			resolvedEnabledFeatures = enabledFeatures;
		}

		// setter 가 저장한 뒤 부름. 판정이 달라졌을 때만 로그와 Changed
		private static void ApplyStoredAndNotify()
		{
			EnsureResolved();
			bool wasMasterOn = resolvedIsMasterOn.Value;
			HashSet<DevFeature> wasEnabled = resolvedEnabledFeatures;
			ComputeFromStored();
			if (wasMasterOn == resolvedIsMasterOn.Value && wasEnabled.SetEquals(resolvedEnabledFeatures))
				return;
			Debug.Log($"[DEV] 개발자 모드 {(resolvedIsMasterOn.Value ? "ON" : "OFF")} (바로 적용), 켜진 기능: {DescribeFeatures(resolvedEnabledFeatures)}");
			Changed();
		}

		private static string DescribeFeatures(HashSet<DevFeature> features)
		{
			if (features.Count == 0)
				return CAUSE_NONE;
			List<string> names = new();
			foreach (DevFeature feature in allFeatures)
			{
				if (features.Contains(feature))
					names.Add(feature.ToString());
			}
			return string.Join(FEATURE_SEPARATOR, names);
		}

		// 부팅 때 한 번 읽어 로그를 남기고 값을 고정
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void ResolveAtBoot() => EnsureResolved();

#if UNITY_EDITOR
		private static bool? overrideIsMasterOn;
		private static HashSet<DevFeature> overrideEnabledFeatures;

		// EditMode 시험 전용. 대부분 호출 자리가 시작 때 한 번 읽으므로 실행 중 미리보기 용도로는 안 맞음. enabledFeatures 가 null 이면 고정된 판정 (플래그와 저장값)
		public static void OverrideForTest(bool? isMasterOn, IEnumerable<DevFeature> enabledFeatures)
		{
			overrideIsMasterOn = isMasterOn;
			overrideEnabledFeatures = enabledFeatures == null ? null : new HashSet<DevFeature>(enabledFeatures);
			Changed();
		}

		// 도메인 리로드를 끈 Play 에서도 이전 값과 고정값이 남지 않게
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetOverride()
		{
			overrideIsMasterOn = null;
			overrideEnabledFeatures = null;
			resolvedIsMasterOn = null;
			resolvedIsForcedByFlag = false;
			resolvedForcedFeatures = null;
			resolvedEnabledFeatures = null;
		}
#endif
	}
}

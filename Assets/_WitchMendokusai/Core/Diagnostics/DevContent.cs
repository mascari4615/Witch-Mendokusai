using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 개발용 콘텐츠 (개발 창, 개발 전용 던전과 NPC와 스테이지와 포털, 개발 키, 시험 설치기, 도감의 개발 칸) 를 보일지의 판정 한 곳 (데모 정리 2026-11-27, 개발자 모드 2026-12-02)
	// 기본은 꺼짐. 에디터와 Development 빌드도 유저 빌드와 같음. 켜는 길은 셋
	//   실행 옵션: 명령줄 -wmDevMode 또는 환경변수 WM_DEV_MODE 가 1 이나 true (설정창에서 끌 수 없음)
	//   설정창의 개발자 토글 (PlayerPrefs WM.Dev.Mode)
	//   에디터 메뉴 WM/Dev/Dev Mode - Toggle (같은 PlayerPrefs 키)
	// 값은 첫 읽기에서 고정. 설정을 바꿔도 다음 실행부터 적용 (켜진 채로 살아 있는 개발 창과 포털이 반쯤만 바뀌지 않게)
	// 이 판정을 안 쓰는 곳
	//   빌드 종류를 설명하거나 빌드 종류로 설정을 고르는 진단 도구 (BuildInfo.channel, 성능 기록, BuildStampOverlay, DeviceLogRelay) 는 Debug.isDebugBuild 그대로
	//   WM.Idle 은 WM.Core 를 참조하지 않아 설정 팝업의 세이브 지우기 버튼이 Debug.isDebugBuild 를 직접 읽음
	public static class DevContent
	{
		public const string PREFS_KEY = "WM.Dev.Mode";
		public const string COMMAND_LINE_FLAG = "-wmDevMode";
		public const string ENVIRONMENT_VARIABLE = "WM_DEV_MODE";

		private const string CAUSE_FLAG = "flag";
		private const string CAUSE_STORED = "stored";
		private const string CAUSE_NONE = "none";

		private static bool? resolvedIsShown;
		private static bool? resolvedIsForcedByFlag;

		public static bool IsShown
		{
			get
			{
#if UNITY_EDITOR
				if (overrideIsShown.HasValue)
					return overrideIsShown.Value;
#endif
				EnsureResolved();
				return resolvedIsShown.Value;
			}
		}

		/// <summary> 명령줄이나 환경변수로 강제로 켜졌는지. 이번 실행에서 고정. 설정창이 토글을 잠그는 기준 </summary>
		public static bool IsForcedByFlag
		{
			get
			{
				EnsureResolved();
				return resolvedIsForcedByFlag.Value;
			}
		}

		/// <summary> 저장된 개발 모드 선택. 바로 저장하지만 IsShown 은 다음 실행부터 바뀜 </summary>
		public static bool StoredChoice
		{
			get => PlayerPrefs.GetInt(PREFS_KEY, 0) == 1;
			set
			{
				PlayerPrefs.SetInt(PREFS_KEY, value ? 1 : 0);
				PlayerPrefs.Save();
			}
		}

		/// <summary> 플래그 강제 켬 또는 저장된 선택. 판정 규칙의 전부 </summary>
		public static bool Resolve(bool forcedByFlag, bool storedChoice) => forcedByFlag || storedChoice;

		/// <summary> 명령줄에 -wmDevMode 가 있거나 환경변수 값이 1 또는 true </summary>
		public static bool HasFlag(string[] commandLineArgs, string environmentValue)
		{
			foreach (string argument in commandLineArgs)
			{
				if (string.Equals(argument, COMMAND_LINE_FLAG, StringComparison.OrdinalIgnoreCase))
					return true;
			}
			return environmentValue == "1" || string.Equals(environmentValue, "true", StringComparison.OrdinalIgnoreCase);
		}

		private static void EnsureResolved()
		{
			if (resolvedIsShown.HasValue)
				return;
			bool forcedByFlag = HasFlag(Environment.GetCommandLineArgs(), Environment.GetEnvironmentVariable(ENVIRONMENT_VARIABLE));
			bool storedChoice = StoredChoice;
			resolvedIsForcedByFlag = forcedByFlag;
			resolvedIsShown = Resolve(forcedByFlag, storedChoice);
			string cause = forcedByFlag ? CAUSE_FLAG : storedChoice ? CAUSE_STORED : CAUSE_NONE;
			Debug.Log($"[DEV] 개발 모드 {(resolvedIsShown.Value ? "ON" : "OFF")} (원인: {cause})");
		}

		// 부팅 때 한 번 읽어 로그를 남기고 값을 고정
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void ResolveAtBoot() => EnsureResolved();

#if UNITY_EDITOR
		private static bool? overrideIsShown;

		// EditMode 시험 전용. 대부분 호출 자리가 시작 때 한 번 읽으므로 실행 중 미리보기 용도로는 안 맞음. null 이면 고정된 판정 (플래그와 저장값)
		public static void OverrideIsShownForTest(bool? isShown) => overrideIsShown = isShown;

		// 도메인 리로드를 끈 Play 에서도 이전 값과 고정값이 남지 않게
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetOverride()
		{
			overrideIsShown = null;
			resolvedIsShown = null;
			resolvedIsForcedByFlag = null;
		}
#endif
	}
}

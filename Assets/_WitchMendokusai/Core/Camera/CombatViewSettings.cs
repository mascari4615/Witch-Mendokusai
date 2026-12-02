using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 전투 시야 스타일. 저장값은 정수라 번호 변경 금지
	/// </summary>
	public enum CombatViewStyle
	{
		Shoulder = 0,
		Quarter = 1,
	}

	/// <summary>
	/// 어깨 너머 시점의 카메라 쪽. 저장값은 정수라 번호 변경 금지
	/// </summary>
	public enum ShoulderSide
	{
		Center = 0,
		Right = 1,
		Left = 2,
	}

	/// <summary>
	/// 어깨 시점을 언제 쓰는지. 저장값은 정수라 번호 변경 금지
	/// Always: 마우스 시선 자유 시점이면 늘 기준 시점 (전투 상태와 무관). HoldAttack: 전투 중 좌클릭 누름 동안만
	/// InCombat: 전투 중 (스킬 사용, 피격, 처치 뒤 유지 시간) 에만. 평소엔 원래 시점
	/// </summary>
	public enum ShoulderEngage
	{
		Always = 0,
		HoldAttack = 1,
		InCombat = 2,
	}

	/// <summary>
	/// 전투 시야 설정. 스타일 (어깨 너머, 쿼터뷰), 어깨 방향 (중앙, 오른쪽, 왼쪽), 어깨 오프셋 단계.
	/// 값은 PlayerPrefs, 고르는 화면은 설정 창의 환경설정 탭 (SettingView.CombatView).
	/// 읽는 쪽은 매 프레임 PlayerPrefs 를 읽지 않도록 값을 캐시하고 Changed 로 갱신. 쓰기는 바로 저장
	/// </summary>
	public static class CombatViewSettings
	{
		private const string STYLE_KEY = "WM.CombatView.Style";
		private const string SIDE_KEY = "WM.CombatView.Side";
		private const string OFFSET_STEP_KEY = "WM.CombatView.OffsetStep";
		private const string ENGAGE_KEY = "WM.CombatView.Engage";

		/// <summary> 고른 적 없을 때의 스타일. 어깨 너머 </summary>
		public const CombatViewStyle DEFAULT_STYLE = CombatViewStyle.Shoulder;

		/// <summary> 고른 적 없을 때의 어깨 방향. 중앙 (기준 시점의 어깨 x 는 0) </summary>
		public const ShoulderSide DEFAULT_SIDE = ShoulderSide.Center;

		/// <summary> 고른 적 없을 때의 어깨 시점 사용 때. 전투 중만 (평소는 원래 시점. 사용자 2026-12-03) </summary>
		public const ShoulderEngage DEFAULT_ENGAGE = ShoulderEngage.InCombat;

		/// <summary> 어깨 오프셋 단계 수. 실제 미터 값은 ShoulderViewProfile.OffsetChoices </summary>
		public const int OFFSET_STEP_COUNT = 3;

		/// <summary> 고른 적 없을 때의 어깨 오프셋 단계. 가운데 단계 </summary>
		public const int DEFAULT_OFFSET_STEP = 1;

		/// <summary> 어느 값이든 바뀐 직후 한 번 </summary>
		public static event Action Changed = delegate { };

		public static CombatViewStyle Style
		{
			get => LoadStyle(STYLE_KEY);
			set
			{
				SaveStyle(STYLE_KEY, value);
				Changed();
			}
		}

		public static ShoulderSide Side
		{
			get => LoadSide(SIDE_KEY);
			set
			{
				SaveSide(SIDE_KEY, value);
				Changed();
			}
		}

		public static ShoulderEngage Engage
		{
			get => LoadEngage(ENGAGE_KEY);
			set
			{
				SaveEngage(ENGAGE_KEY, value);
				Changed();
			}
		}

		public static int OffsetStep
		{
			get => LoadOffsetStep(OFFSET_STEP_KEY);
			set
			{
				SaveOffsetStep(OFFSET_STEP_KEY, value);
				Changed();
			}
		}

		/// <summary> 키를 받는 읽기. 시험이 자기 키로 실제 저장값을 건드리지 않게 열어 둠 </summary>
		public static CombatViewStyle LoadStyle(string key)
			=> DecodeStyle(PlayerPrefs.GetInt(key, (int)DEFAULT_STYLE));

		public static ShoulderSide LoadSide(string key)
			=> DecodeSide(PlayerPrefs.GetInt(key, (int)DEFAULT_SIDE));

		public static ShoulderEngage LoadEngage(string key)
			=> DecodeEngage(PlayerPrefs.GetInt(key, (int)DEFAULT_ENGAGE));

		public static int LoadOffsetStep(string key)
			=> DecodeOffsetStep(PlayerPrefs.GetInt(key, DEFAULT_OFFSET_STEP));

		/// <summary> 키를 받는 쓰기. 바로 저장해 강제 종료에도 남김 </summary>
		public static void SaveStyle(string key, CombatViewStyle style)
		{
			PlayerPrefs.SetInt(key, (int)style);
			PlayerPrefs.Save();
		}

		public static void SaveSide(string key, ShoulderSide side)
		{
			PlayerPrefs.SetInt(key, (int)side);
			PlayerPrefs.Save();
		}

		public static void SaveEngage(string key, ShoulderEngage engage)
		{
			PlayerPrefs.SetInt(key, (int)engage);
			PlayerPrefs.Save();
		}

		public static void SaveOffsetStep(string key, int step)
		{
			PlayerPrefs.SetInt(key, DecodeOffsetStep(step));
			PlayerPrefs.Save();
		}

		/// <summary> 저장된 정수를 스타일로. 모르는 번호 (옛 빌드, 손으로 고친 값) 는 기본 스타일 </summary>
		public static CombatViewStyle DecodeStyle(int stored)
			=> stored == (int)CombatViewStyle.Quarter ? CombatViewStyle.Quarter
			: stored == (int)CombatViewStyle.Shoulder ? CombatViewStyle.Shoulder
			: DEFAULT_STYLE;

		public static ShoulderSide DecodeSide(int stored)
			=> stored == (int)ShoulderSide.Right ? ShoulderSide.Right
			: stored == (int)ShoulderSide.Left ? ShoulderSide.Left
			: stored == (int)ShoulderSide.Center ? ShoulderSide.Center
			: DEFAULT_SIDE;

		public static ShoulderEngage DecodeEngage(int stored)
			=> stored == (int)ShoulderEngage.HoldAttack ? ShoulderEngage.HoldAttack
			: stored == (int)ShoulderEngage.Always ? ShoulderEngage.Always
			: stored == (int)ShoulderEngage.InCombat ? ShoulderEngage.InCombat
			: DEFAULT_ENGAGE;

		/// <summary> 범위 밖 단계 (옛 빌드, 손으로 고친 값) 는 기본 단계 </summary>
		public static int DecodeOffsetStep(int stored)
			=> stored >= 0 && stored < OFFSET_STEP_COUNT ? stored : DEFAULT_OFFSET_STEP;
	}
}

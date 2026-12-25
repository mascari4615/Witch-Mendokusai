using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>인형 화면의 능력치 줄. 네 줄까지 보이고 나머지는 스크롤. 방향 키로는 이 칸에 들어와 위아래로 굴림</summary>
	public class DollStatList : ScrollView
	{
		// 시안의 세 줄이 먼저, 그 뒤는 옛 스탯 창의 순서
		private static readonly (UnitStatType Type, string Name)[] STATS =
		{
			(UnitStatType.HP_MAX, "최대 체력"),
			(UnitStatType.MOVEMENT_SPEED, "이동 속도"),
			(UnitStatType.COOLTIME_BONUS, "재사용 대기 감소"),
			(UnitStatType.EXP_BONUS, "경험치 획득"),
			(UnitStatType.PICKUP_RADIUS, "획득 범위"),
			(UnitStatType.ATTACK_SPEED_BONUS, "공격 속도"),
			(UnitStatType.PROJECTILE_COUNT_BONUS, "투사체 수"),
			(UnitStatType.PROJECTILE_SPEED_BONUS, "투사체 속도"),
			(UnitStatType.PROJECTILE_DURATION_BONUS, "투사체 지속"),
			(UnitStatType.PROJECTILE_SCALE_BONUS, "투사체 크기"),
			(UnitStatType.PROJECTILE_PIERCE_BONUS, "투사체 관통"),
			(UnitStatType.DAMAGE_BONUS, "데미지"),
			(UnitStatType.CRITICAL_CHANCE, "치명타 확률"),
			(UnitStatType.CRITICAL_DAMAGE, "치명타 피해"),
			(UnitStatType.ARMOR, "방어력"),
			(UnitStatType.DODGE, "회피"),
			(UnitStatType.INVINCIBLE_TIME, "무적 시간"),
			(UnitStatType.GOLD_BONUS, "냥 획득"),
		};

		private readonly List<Label> values = new();
		private VisualElement firstRow;

		public DollStatList() : base(ScrollViewMode.Vertical)
		{
			AddToClassList("wm-menu-doll-info__stats");
			AddToClassList(WMWindow.NAV_CLASS);
			focusable = true;
			foreach ((UnitStatType _, string name) in STATS)
			{
				VisualElement row = MenuWindow.Part(this, "wm-menu-doll-info__stat");
				MenuWindow.Text(row, "wm-menu-doll-info__stat-name").text = name;
				values.Add(MenuWindow.Text(row, "wm-menu-doll-info__stat-value"));
				firstRow ??= row;
			}
		}

		public void Show(UnitStat unitStat)
		{
			for (int i = 0; i < STATS.Length; i++)
				values[i].text = unitStat[STATS[i].Type].ToString("N0");
		}

		public void ScrollToTop() => scrollOffset = Vector2.zero;

		/// <summary>한 줄 굴림. 끝이면 false</summary>
		public bool Step(int direction)
		{
			float end = Mathf.Max(0f, verticalScroller.highValue);
			float next = Mathf.Clamp(scrollOffset.y + direction * firstRow.layout.height, 0f, end);
			if (Mathf.Approximately(next, scrollOffset.y))
				return false;
			scrollOffset = new Vector2(0f, next);
			return true;
		}
	}
}

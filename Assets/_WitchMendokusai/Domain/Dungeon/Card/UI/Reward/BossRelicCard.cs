using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 보스 유물 카드 한 장. 바탕, 테두리, 액자, 이름, 수치 아이콘은 강화 카드 (wm-cardtip) 와 같은 것
	public sealed class BossRelicCard : VisualElement
	{
		private const string BASE = "wm-cardtip";
		private const string ROOT = "wm-reliccard";

		public BossRelicCard(RunRelicSpec spec)
		{
			focusable = true;
			AddToClassList(BASE);
			AddToClassList($"{BASE}--common");
			AddToClassList(ROOT);

			VisualElement face = AddPart(this, new CardTooltipBackdrop(), "face");
			VisualElement art = AddPart(face, new CardTooltipArtFrame(), "art");
			// 유물 그림은 USS 의 유물별 클래스
			AddPart(art, new VisualElement(), "icon").AddToClassList($"{ROOT}__icon--{spec.Id.ToString().ToLowerInvariant()}");
			AddPart(face, new VisualElement(), "rule");
			VisualElement body = AddPart(face, new VisualElement(), "body");
			AddPart(body, new Label(spec.Name), "name");
			VisualElement stats = AddPart(body, new VisualElement(), "stats");
			foreach ((CardStatIcon icon, int percent) in StatsOf(spec))
			{
				VisualElement row = AddPart(stats, new VisualElement(), "stat");
				AddPart(row, new VisualElement(), "stat-icon").AddToClassList($"{BASE}__stat-icon--{icon.ToString().ToLowerInvariant()}");
				AddPart(row, new Label($"+{percent}%"), "stat-value");
				AddPart(row, new Label(NameOf(icon)), "stat-name");
			}

			// 눌림과 가리킴은 카드 뿌리 하나가 받음
			this.Query<VisualElement>().ForEach(element => element.pickingMode = element == this ? PickingMode.Position : PickingMode.Ignore);
		}

		private static string NameOf(CardStatIcon icon) => icon switch
		{
			CardStatIcon.Damage => "피해",
			CardStatIcon.AttackSpeed => "공격 속도",
			CardStatIcon.Critical => "치명타 확률",
			CardStatIcon.Move => "이동 속도",
			_ => throw new System.ArgumentOutOfRangeException(nameof(icon), icon, "유물에 없는 수치"),
		};

		// 0 인 수치는 줄 없음
		public static List<(CardStatIcon Icon, int Percent)> StatsOf(RunRelicSpec spec)
		{
			List<(CardStatIcon Icon, int Percent)> stats = new()
			{
				(CardStatIcon.Damage, spec.DamageBonus),
				(CardStatIcon.AttackSpeed, spec.AttackSpeedBonus),
				(CardStatIcon.Critical, spec.CriticalChance),
				(CardStatIcon.Move, spec.MovementSpeed),
			};
			stats.RemoveAll(stat => stat.Percent == 0);
			return stats;
		}

		private static T AddPart<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"{BASE}__{part}");
			parent.Add(child);
			return child;
		}
	}
}

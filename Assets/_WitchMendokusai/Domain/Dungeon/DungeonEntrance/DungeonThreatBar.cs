using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>위협 단계 칸. 잠긴 단계는 자물쇠. 아래 글은 가리킨 칸, 없으면 고른 칸의 효과</summary>
	public class DungeonThreatBar : VisualElement
	{
		private const string USS_CLASS = "wm-entrance-threat";
		private const string USS_LOCKED = USS_CLASS + "__level--locked";
		private const string MULTIPLIER_FORMAT = "0.##";

		private readonly Action<int> onPicked;
		private readonly VisualElement line;
		private readonly Label effectLabel;
		private readonly List<Button> levels = new();
		private Func<int, DungeonThreatEffect> resolve;
		private int selectedLevel;
		private int highestUnlocked;

		public IReadOnlyList<VisualElement> Levels => levels;

		public DungeonThreatBar(Action<int> onPicked)
		{
			this.onPicked = onPicked;
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_CLASS);
			line = MenuWindow.Part(this, "wm-entrance__line");
			MenuWindow.Text(line, "wm-entrance__caption").text = "위협";
			effectLabel = MenuWindow.Text(this, USS_CLASS + "__effect");
		}

		/// <summary>위협 단계가 없는 던전은 자리를 두고 감춤</summary>
		public void SetLevels(int newSelected, int newHighestUnlocked, int maxLevel, Func<int, DungeonThreatEffect> newResolve)
		{
			selectedLevel = newSelected;
			highestUnlocked = newHighestUnlocked;
			resolve = newResolve;
			bool isUsed = maxLevel > 0;
			style.visibility = isUsed ? Visibility.Visible : Visibility.Hidden;
			SetEnabled(isUsed);
			if (isUsed == false)
				return;

			EnsureLevels(maxLevel + 1);
			for (int i = 0; i < levels.Count; i++)
			{
				levels[i].style.display = i <= maxLevel ? DisplayStyle.Flex : DisplayStyle.None;
				levels[i].EnableInClassList(USS_LOCKED, i > highestUnlocked);
				levels[i].EnableInClassList(DungeonEntrancePanel.CHOSEN_CLASS, i == selectedLevel);
			}
			Describe(selectedLevel);
		}

		private void EnsureLevels(int count)
		{
			while (levels.Count < count)
			{
				int level = levels.Count;
				Button button = DungeonEntrancePanel.AddChoice(line, level.ToString(), () => onPicked(level));
				button.AddToClassList(USS_CLASS + "__level");
				MenuWindow.Part(button, "wm-entrance__lock");
				button.RegisterCallback<PointerEnterEvent>(_ => Describe(level));
				button.RegisterCallback<PointerLeaveEvent>(_ => Describe(selectedLevel));
				button.RegisterCallback<FocusInEvent>(_ => Describe(level));
				button.RegisterCallback<FocusOutEvent>(_ => Describe(selectedLevel));
				levels.Add(button);
			}
		}

		private void Describe(int level)
			=> effectLabel.text = level > highestUnlocked ? $"위협 {level - 1}에서 이기면 열림" : EffectText(resolve(level));

		private static string EffectText(DungeonThreatEffect threat)
		{
			List<string> parts = new();
			AddMultiplier(parts, "적 체력", threat.EnemyHealth);
			AddMultiplier(parts, "적 피해", threat.EnemyDamage);
			if (threat.EliteExtraPerGap > 0)
				parts.Add($"정예 추가 +{threat.EliteExtraPerGap}");
			AddMultiplier(parts, "적 속도", threat.EnemySpeed);
			AddMultiplier(parts, "웨이브 물량", threat.WaveRate);
			AddMultiplier(parts, "보상", threat.RewardMultiplier);
			return string.Join(", ", parts);
		}

		private static void AddMultiplier(List<string> parts, string statName, float multiplier)
		{
			if (Mathf.Approximately(multiplier, 1f) == false)
				parts.Add($"{statName} x{multiplier.ToString(MULTIPLIER_FORMAT)}");
		}
	}
}

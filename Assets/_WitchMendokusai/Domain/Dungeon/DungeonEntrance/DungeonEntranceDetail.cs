using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>고른 던전의 정보와 출발 설정. 이름, 적, 위협, 제약, 진행 방식, 프리셋, 보상, 입장</summary>
	public class DungeonEntranceDetail : VisualElement
	{
		private const string USS_CLASS = "wm-entrance-detail";
		private const int SECONDS_PER_MINUTE = 60;

		private readonly Label nameLabel;
		private readonly Label timeLabel;
		private readonly Label descriptionLabel;
		private readonly DungeonFoeStrip foes;
		private readonly Dictionary<DungeonRunMode, Button> modeButtons = new();
		private readonly VisualElement rewardLine;
		private readonly UIRewardsToolkit rewards;

		public DungeonThreatBar Threat { get; }
		public DungeonConstraintButton Constraints { get; }
		public DungeonPresetBar Presets { get; }
		public Button EnterButton { get; }

		public DungeonEntranceDetail(Action<int> onThreat, Action onConstraints, Action<DungeonRunMode> onMode, Action<int> onLoad, Action<int> onSave, Action onEnter)
		{
			AddToClassList(MenuWindow.TILE_CLASS);
			AddToClassList(USS_CLASS);
			VisualElement header = MenuWindow.Part(this, USS_CLASS + "__header");
			nameLabel = MenuWindow.Text(header, "wm-menu-detail__name");
			timeLabel = MenuWindow.Text(header, USS_CLASS + "__time");
			descriptionLabel = MenuWindow.Text(this, USS_CLASS + "__description");
			foes = new DungeonFoeStrip();
			Add(foes);
			Threat = new DungeonThreatBar(onThreat);
			Add(Threat);
			Constraints = new DungeonConstraintButton(onConstraints);
			Add(Constraints);

			VisualElement modes = MenuWindow.Part(this, "wm-entrance__line");
			modeButtons[DungeonRunMode.Equipped] = DungeonEntrancePanel.AddChoice(modes, "장착 모드", () => onMode(DungeonRunMode.Equipped));
			modeButtons[DungeonRunMode.Random] = DungeonEntrancePanel.AddChoice(modes, "랜덤 모드", () => onMode(DungeonRunMode.Random));
			Presets = new DungeonPresetBar(onLoad, onSave);
			Add(Presets);

			rewardLine = MenuWindow.Part(this, USS_CLASS + "__rewards");
			MenuWindow.Text(rewardLine, "wm-entrance__caption").text = "보상";
			rewards = new UIRewardsToolkit();
			rewardLine.Add(rewards);

			EnterButton = new Button(onEnter);
			EnterButton.AddToClassList(MenuWindow.TILE_CLASS);
			EnterButton.AddToClassList("wm-menu-action");
			EnterButton.AddToClassList(USS_CLASS + "__enter");
			EnterButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(EnterButton, "wm-menu-action__label").text = "입장";
			Add(EnterButton);
		}

		/// <summary>방향 키가 위에서 아래로 지나는 줄</summary>
		public IEnumerable<IEnumerable<VisualElement>> Lines
		{
			get
			{
				yield return foes.Tiles;
				yield return Threat.Levels;
				yield return new[] { Constraints };
				yield return modeButtons.Values;
				yield return Presets.Buttons;
				yield return rewards.Query<ToolkitSlot>().ToList();
				yield return new[] { EnterButton };
			}
		}

		public void SetDungeon(Dungeon dungeon, string title, IReadOnlyList<DungeonFoe> dungeonFoes)
		{
			nameLabel.text = title;
			timeLabel.text = dungeon.TimeBySecond > 0 ? dungeon.TimeBySecond / SECONDS_PER_MINUTE + "분" : string.Empty;
			descriptionLabel.text = dungeon.Description;
			foes.SetFoes(dungeonFoes);
			Constraints.SetDungeon(dungeon);
			rewardLine.style.visibility = dungeon.Rewards.Count > 0 ? Visibility.Visible : Visibility.Hidden;
			rewards.UpdateUI(dungeon.Rewards);
			foreach (ToolkitSlot slot in rewards.Query<ToolkitSlot>().ToList().Where(slot => slot.ClassListContains(WMWindow.NAV_CLASS) == false))
			{
				slot.AddToClassList(WMWindow.NAV_CLASS);
				// 보상 칸은 포커스로 툴팁을 띄우고 내리지 않음
				slot.RegisterCallback<FocusOutEvent>(_ => slot.GetUIServices()?.Tooltip?.Hide());
			}
			Presets.Refresh();
		}

		public void SetMode(DungeonRunMode mode)
		{
			foreach (KeyValuePair<DungeonRunMode, Button> entry in modeButtons)
				entry.Value.EnableInClassList(DungeonEntrancePanel.CHOSEN_CLASS, entry.Key == mode);
		}
	}
}

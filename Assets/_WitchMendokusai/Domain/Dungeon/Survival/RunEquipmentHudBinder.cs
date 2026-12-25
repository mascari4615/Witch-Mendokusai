using System.Collections.Generic;

namespace WitchMendokusai
{
	// 스킬창 (RunEquipmentHud) 에 상태를 옮김. 던전은 스킬 칸과 장비 (Refresh), 마을은 스킬 칸만 (RefreshSkills)
	// 장비 레벨은 고른 카드 수나 장비가 바뀔 때만 다시 셈
	public class RunEquipmentHudBinder
	{
		private readonly RunEquipmentHud hud = new();
		private readonly List<Skill> skills = new();
		private readonly List<int> levels = new();
		private int levelCardCount = -1;
		private int levelEquipmentCount = -1;

		public RunEquipmentHud Hud => hud;

		public void Refresh(DungeonManager dungeonManager, PlayerProvider playerProvider, CardManager cardManager)
		{
			Attach();
			hud.AddToClassList(RunEquipmentHud.USS_DUNGEON);

			RunLoadout loadout = dungeonManager.RunLoadout;
			List<EquipmentData> equipments = loadout.Equipments();
			// 랜덤 모드는 SO 칸 수 + 고유 장비. 장착 모드는 인형 장비 칸 그대로
			int slotCount = loadout.UsesRunSlots ? dungeonManager.RunEquipmentSlotCount + 1 : equipments.Count;

			int acquiredCount = loadout.Acquired.Count;
			if (levelCardCount != cardManager.SelectedCardCount || levelEquipmentCount != acquiredCount || levels.Count != equipments.Count)
			{
				levelCardCount = cardManager.SelectedCardCount;
				levelEquipmentCount = acquiredCount;
				levels.Clear();
				foreach (EquipmentData equipment in equipments)
					levels.Add(equipment != null ? cardManager.EquipmentLevel(equipment) : 0);
			}
			hud.RefreshEquipments(equipments, levels, slotCount);
			RefreshSkills(playerProvider);
		}

		// 스킬 번호마다 누르는 입력. InputStrategyWorld 가 스킬 번호에 묶는 순서와 같음
		private static readonly InputEventType[] SKILL_INPUTS = { InputEventType.Space, InputEventType.Click0, InputEventType.Click1 };
		private readonly List<string> skillKeys = new();

		// 스킬 칸 전부 (이동, 좌클릭, 우클릭). 마을 스킬 바 (UISkillBar) 도 이것만 부름
		public void RefreshSkills(PlayerProvider playerProvider)
		{
			Attach();
			skills.Clear();
			foreach (Skill skill in playerProvider.CurrentObject.SkillHandler.skillDic.Values)
				skills.Add(skill);
			// 바꾼 키도 따라가게 매번 읽음. 칸이 좁아 마우스 단추와 좌우 수식은 줄임
			skillKeys.Clear();
			for (int i = 0; i < skills.Count; i++)
				skillKeys.Add(i < SKILL_INPUTS.Length ? ShortKey(KeybindFormat.GetCurrentKey(SKILL_INPUTS[i])) : string.Empty);
			hud.RefreshSkills(skills, skillKeys);
		}

		private static string ShortKey(string key) => key switch
		{
			"Mouse Left" => "LMB",
			"Mouse Right" => "RMB",
			_ => key.Replace("Left ", string.Empty).Replace("Right ", string.Empty),
		};

		public void SetVisible(bool isVisible) => hud.SetVisible(isVisible);

		private void Attach()
		{
			if (hud.parent == null)
				UIRoot.Instance.HudLayer.Add(hud);
		}

		public void Hide()
		{
			hud.RemoveFromHierarchy();
			hud.ResetShown();
			levelCardCount = -1;
			levelEquipmentCount = -1;
		}
	}
}

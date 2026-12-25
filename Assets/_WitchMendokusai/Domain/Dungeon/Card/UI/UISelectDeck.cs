using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	// 레벨업 첫 단계의 장비 고르기 패널. 그림은 DeckChoiceScreen (UI Toolkit), 고른 결과는 CardManager
	public class UISelectDeck : UIPanel
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField, Min(1), Tooltip("한 번에 내놓는 장비 수")] private int choiceCount = 3;
		[SerializeField] private string title = "무엇을 강화할까?";
		[SerializeField] private string skipName = "스킵";
		[SerializeField, Min(1), Tooltip("툴팁의 강화 칸 상한. 넘으면 받은 카드와 열린 카드만 (DeckMiniCards)")] private int maxTooltipCards = 12;
		[SerializeField, Min(0f), Tooltip("공개 연출 없이 열렸을 때 고르기 입력을 버리는 시간. 공격하던 클릭이 장비를 고르지 않게")] private float choiceGuardSeconds = 0.4f;
		[SerializeField] private RewardRevealTiming revealTiming = new();

		private readonly List<DeckChoiceScreen.Offer> offers = new();
		private DeckChoiceScreen screen;

		public override bool IsFullscreen => true;
		public int ChoiceCount => choiceCount;

		protected override void OnInit() { }

		public override void UpdateUI()
		{
			screen ??= new DeckChoiceScreen(UIRoot.Instance, theme, (CardManager)PanelGroup, FindAnyObjectByType<TooltipController>(FindObjectsInactive.Include), title, skipName);
			screen.Show(offers, revealTiming, choiceGuardSeconds);
		}

		public void SetDeckSelectButtons(List<EquipmentData> equipmentList, IReadOnlyList<CardData> selectedCards, ICollection<EquipmentData> newEquipments, SkillTreeCatalog skillTrees)
		{
			offers.Clear();
			foreach (EquipmentData equipment in equipmentList)
			{
				bool isNew = newEquipments.Contains(equipment);
				offers.Add(new DeckChoiceScreen.Offer(equipment, isNew, BuildTooltip(equipment, selectedCards, isNew, skillTrees)));
			}
		}

		private DeckChoiceTooltipData BuildTooltip(EquipmentData equipment, IReadOnlyList<CardData> selectedCards, bool isNew, SkillTreeCatalog skillTrees)
		{
			List<CardData> cards = DeckMiniCards.Pick(skillTrees.CardsFor(equipment), selectedCards, skillTrees.Find(equipment.ID), maxTooltipCards);
			List<DeckChoiceTooltipData.UpgradeEntry> entries = new(cards.Count);
			int total = 0;
			foreach (CardData card in cards)
			{
				int count = selectedCards.Count(selected => selected.ID == card.ID);
				total += count;
				entries.Add(new DeckChoiceTooltipData.UpgradeEntry(card.Sprite, card.Name, count));
			}
			return new DeckChoiceTooltipData(equipment.Sprite, equipment.Name, equipment.Description, isNew, total, entries);
		}

		private void OnEnable() => UIHideWhileChatting.Request(this, true);

		private void OnDisable()
		{
			UIHideWhileChatting.Request(this, false);
			screen?.Hide();
		}

		// 입력 기기가 바뀌면 툴팁 대상도 바뀜
		private void LateUpdate() => screen.RefreshTooltip();

		private void OnDestroy() => screen?.Dispose();
	}
}

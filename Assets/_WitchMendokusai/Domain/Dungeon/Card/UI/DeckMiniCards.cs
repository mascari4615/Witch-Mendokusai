using System.Collections.Generic;

namespace WitchMendokusai
{
	// 장비 하나의 작은 카드 칸에 보일 카드. 레벨업 덱 칸 (UIDeckChoiceView) 과 카드 고르기 덱 탭 (UIDeckTabs) 이 같이 씀
	// 트리 카드가 상한 이하면 전부 (지금까지와 같음). 넘으면 받은 카드와 지금 열린 카드만, 받은 것 먼저 (알리사 반짇고리 46장이 칸 밖으로 넘친 것, 2026-11-23)
	public static class DeckMiniCards
	{
		public static List<CardData> Pick(IReadOnlyList<CardData> treeCards, IReadOnlyList<CardData> selectedCards, SkillTree tree, int maxCount)
		{
			List<CardData> cards = new();
			if (treeCards == null || maxCount <= 0)
				return cards;

			HashSet<int> seenIds = new();
			for (int i = 0; i < treeCards.Count; i++)
			{
				CardData card = treeCards[i];
				if (card != null && seenIds.Add(card.ID))
					cards.Add(card);
			}

			if (cards.Count <= maxCount || tree == null)
				return cards;

			List<CardData> owned = new();
			List<CardData> unlocked = new();
			for (int i = 0; i < cards.Count; i++)
			{
				CardData card = cards[i];
				if (IsOwned(card, selectedCards))
					owned.Add(card);
				else if (tree.IsUnlocked(card, selectedCards))
					unlocked.Add(card);
			}

			List<CardData> result = new(maxCount);
			for (int i = 0; i < owned.Count && result.Count < maxCount; i++)
				result.Add(owned[i]);
			for (int i = 0; i < unlocked.Count && result.Count < maxCount; i++)
				result.Add(unlocked[i]);
			return result;
		}

		private static bool IsOwned(CardData card, IReadOnlyList<CardData> selectedCards)
		{
			if (selectedCards == null)
				return false;
			for (int i = 0; i < selectedCards.Count; i++)
			{
				if (selectedCards[i] != null && selectedCards[i].ID == card.ID)
					return true;
			}
			return false;
		}
	}
}

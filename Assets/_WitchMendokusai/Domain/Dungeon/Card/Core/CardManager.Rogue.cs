using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FMODUnity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	public readonly struct CardEvolutionProgress
	{
		public readonly CardData Card;
		public readonly int Current;
		public readonly int Required;
		public readonly bool IsOwned;
		public readonly bool IsReady;
		public readonly bool IsBlocked;

		public CardEvolutionProgress(CardData card, int current, int required, bool isOwned, bool isReady, bool isBlocked)
		{
			Card = card;
			Current = current;
			Required = required;
			IsOwned = isOwned;
			IsReady = isReady;
			IsBlocked = isBlocked;
		}
	}

	// 리롤, 스킵, 차단, 상자, 진화
	public partial class CardManager
	{
		private readonly HashSet<int> bannedCardIds = new();
		private Coroutine chestCloseRoutine;

		private SurvivalRunRules RunRules => resourceManager.SurvivalRunRules;

		public int RerollsLeft { get; private set; }
		public int SkipsLeft { get; private set; }
		public int BansLeft { get; private set; }
		public bool IsChestOpen => choiceQueue.IsChestOpen;
		public int PendingChestCount => choiceQueue.PendingChests;
		// 대기 레벨업이 남아 이어 열린 고르기. 카드 공개가 짧은 일괄 공개 길을 고름
		public bool IsChainedChoice { get; private set; }
		public int OfferedCardCount => offeredCards.Count;
		public IReadOnlyList<RunDeckOffer> DeckOffers => deckOffers;

		public bool CanReroll => CurPanelType == CardPanelType.SelectCard && RerollsLeft > 0 && AvailableCards(curDeckIndex).Count > offeredCards.Count;
		public bool CanSkip => (CurPanelType == CardPanelType.SelectDeck || CurPanelType == CardPanelType.SelectCard) && SkipsLeft > 0;
		public bool CanBan(CardData card) => CurPanelType == CardPanelType.SelectCard && BansLeft > 0 && card != null && offeredCards.Contains(card) && IsTreeRoot(card) == false;
		public string BanDeniedText(CardData card) => card != null && IsTreeRoot(card) ? RunRules.BanRootDeniedText : null;
		private bool IsTreeRoot(CardData card) => deckTrees.Any(tree => tree != null && tree.IsRoot(card));
		public bool IsCardBanned(CardData card) => card != null && bannedCardIds.Contains(card.ID);

		private void ResetRunChoices()
		{
			SurvivalRunRules rules = RunRules;
			RerollsLeft = RunChoiceRules.StartCharges(rules.RerollCharges, UpgradeData.BonusOf(UpgradeType.RerollCharge));
			SkipsLeft = RunChoiceRules.StartCharges(rules.SkipCharges, UpgradeData.BonusOf(UpgradeType.SkipCharge));
			BansLeft = RunChoiceRules.StartCharges(rules.BanCharges, UpgradeData.BonusOf(UpgradeType.BanCharge));
			bannedCardIds.Clear();
			choiceQueue.ResetRun();
			PublishCharges();
		}

		private void PublishCharges()
		{
			EventBusBridge.Publish(new CardChoiceChargesChangedEvent { Rerolls = RerollsLeft, Skips = SkipsLeft, Bans = BansLeft });
		}

		private void DrawOfferedCards(List<CardData> candidates, int targetCount)
		{
			while (offeredCards.Count < targetCount && candidates.Count > 0)
			{
				int randomIndex = PickWeightedIndex(candidates);
				offeredCards.Add(candidates[randomIndex]);
				candidates.RemoveAt(randomIndex);
			}
		}

		private void RefreshOfferedCards()
		{
			ShowOfferedCards();
			Panels[CardPanelType.SelectCard].UpdateUI();
		}

		// 직전 제시와 겹치지 않게 다시 뽑고, 모자라면 겹치는 카드로 채움
		public bool RerollCards()
		{
			if (CanReroll == false)
				return false;

			RerollsLeft--;
			UiSfx.Play(UiSfxEvent.CardSelect);
			List<CardData> previous = new(offeredCards);
			List<CardData> candidates = AvailableCards(curDeckIndex);
			int choiceCount = RollChoiceCount(candidates.Count);
			offeredCards.Clear();
			List<CardData> fresh = new(candidates.Count);
			for (int i = 0; i < candidates.Count; i++)
			{
				if (previous.Contains(candidates[i]) == false)
					fresh.Add(candidates[i]);
			}
			DrawWithFormCardsFirst(fresh, choiceCount);

			List<CardData> fallback = new(candidates.Count);
			for (int i = 0; i < candidates.Count; i++)
			{
				if (offeredCards.Contains(candidates[i]) == false)
					fallback.Add(candidates[i]);
			}
			DrawOfferedCards(fallback, choiceCount);

			PublishCharges();
			RefreshOfferedCards();
			return true;
		}

		// 이번 판 후보에서 제외. 빈 칸은 같은 덱에서 바로 채움
		public bool BanCard(CardData card)
		{
			if (CanBan(card) == false)
				return false;

			BansLeft--;
			bannedCardIds.Add(card.ID);
			int slotIndex = offeredCards.IndexOf(card);
			offeredCards.RemoveAt(slotIndex);
			List<CardData> available = AvailableCards(curDeckIndex);
			List<CardData> candidates = new(available.Count);
			for (int i = 0; i < available.Count; i++)
			{
				if (offeredCards.Contains(available[i]) == false)
					candidates.Add(available[i]);
			}
			if (candidates.Count > 0)
				offeredCards.Insert(slotIndex, candidates[PickWeightedIndex(candidates)]);

			PublishCharges();
			EventBusBridge.Publish(new CardBannedEvent { Card = card });

			if (offeredCards.Count == 0)
			{
				SetPanel(CardPanelType.None);
				StartCoroutine(StartSelectCard());
				return true;
			}
			RefreshOfferedCards();
			return true;
		}

		// 레벨업 하나를 소비. 경험치 환급은 다음 레벨업을 낼 수 있어 흐름 정리 뒤에 지급
		public bool SkipLevelUp()
		{
			if (CanSkip == false)
				return false;

			SkipsLeft--;
			offeredCards.Clear();
			SetPanel(CardPanelType.None);
			choiceQueue.ConsumeLevelUp();
			PublishCharges();

			UnitStat playerStat = playerProvider.Current.UnitStat;
			int refundExp = Mathf.RoundToInt(playerStat[UnitStatType.EXP_MAX] * RunRules.SkipExpRefundRatio);
			ContinueAfterChoice();
			if (refundExp > 0)
				playerStat[UnitStatType.EXP_CUR] += refundExp;
			EventBusBridge.Publish(new LevelUpSkippedEvent { RefundExp = refundExp });
			return true;
		}

		// 새 장비 선택이 레벨업 하나를 소비
		private void AcquireEquipment(EquipmentData equipment)
		{
			UiSfx.Play(UiSfxEvent.CardSelect);
			deckOffers.Clear();
			SetPanel(CardPanelType.None);

			int deckIndex = Loadout.Acquire(equipment);
			while (cardDataBuffers.Count <= deckIndex)
				cardDataBuffers.Add(new List<CardData>());
			while (deckTrees.Count <= deckIndex)
				deckTrees.Add(null);
			cardDataBuffers[deckIndex].AddRange(skillTrees.CardsFor(equipment));
			deckTrees[deckIndex] = skillTrees.Find(equipment.ID);
			gameManager.EquipDuringRun(equipment);

			choiceQueue.ConsumeLevelUp();
			ContinueAfterChoice();
		}

		private void ContinueAfterChoice()
		{
			if (choiceQueue.PendingLevelUps > 0)
			{
				IsChainedChoice = true;
				StartCoroutine(StartSelectCard());
				return;
			}
			IsChainedChoice = false;
			timeManager.Resume(gameObject);
			playerProvider.CurrentObject.GrantInvincibility(postSelectionInvincibility, gameManager.IsFormMomentPlaying == false);
			TryOpenNextChest();
		}

		private void HandleChestPickedUp(ChestPickedUpEvent chestEvent)
		{
			if (DungeonManagerBridge.IsDungeon == false || DungeonManagerBridge.IsEnding)
				return;
			choiceQueue.AddChest();
			TryOpenNextChest();
		}

		// 카드 선택과 겹치면 대기, 선택이 끝난 뒤 개봉
		private void TryOpenNextChest()
		{
			if (choiceQueue.TryOpenChest() == false)
				return;

			timeManager.Pause(gameObject);
			EnsureCardPanels();
			SurvivalFeel.Instance.OnChestOpened(playerProvider.Current.transform.position);
			float autoCloseSeconds = RunRules.ChestAutoCloseSeconds;
			EventBusBridge.Publish(new ChestOpenedEvent { Rewards = RollChestRewards(), AutoCloseSeconds = autoCloseSeconds });
			if (autoCloseSeconds > 0f)
				chestCloseRoutine = StartCoroutine(CloseChestAfterDelay(autoCloseSeconds));
		}

		private IEnumerator CloseChestAfterDelay(float seconds)
		{
			// 상자 공개 연출이 끝난 뒤부터 셈
			UISelectCard selectCardPanel = Panels[CardPanelType.SelectCard] as UISelectCard;
			yield return null;
			while (selectCardPanel.IsChestRevealing)
				yield return null;
			yield return new WaitForSecondsRealtime(seconds);
			chestCloseRoutine = null;
			CloseChest();
		}

		public void CloseChest()
		{
			if (choiceQueue.IsChestOpen == false)
				return;
			if (chestCloseRoutine != null)
				StopCoroutine(chestCloseRoutine);
			ClearOpenChest();
			ContinueAfterChoice();
		}

		// OnDisable 경유면 메시지 통로가 이미 닫혔을 수 있어 발행 생략
		private void ClearOpenChest()
		{
			chestCloseRoutine = null;
			if (choiceQueue.CloseChest() == false)
				return;
			if (isActiveAndEnabled)
				EventBusBridge.Publish(new ChestClosedEvent());
		}

		private List<ChestReward> RollChestRewards()
		{
			SurvivalRunRules rules = RunRules;
			List<ChestReward> rewards = new();
			int rewardCount = rules.PickChestRewardCount(EffectiveLuck, Random.value);

			CardData evolution = FindReadyEvolution(rules);
			if (evolution != null)
			{
				UiSfx.Play(UiSfxEvent.Evolve);
				GrantChestCard(evolution);
				rewards.Add(new ChestReward { Card = evolution, IsEvolution = true });
			}

			while (rewards.Count < rewardCount)
			{
				List<CardData> pool = ChestCardPool();
				if (pool.Count == 0)
				{
					dataManager.GameStat[GameStatType.NYANG] += rules.ChestFallbackNyang;
					rewards.Add(new ChestReward { Nyang = rules.ChestFallbackNyang });
					continue;
				}
				CardData card = pool[PickWeightedIndex(pool)];
				GrantChestCard(card);
				rewards.Add(new ChestReward { Card = card });
			}
			return rewards;
		}

		private List<CardData> ChestCardPool()
		{
			List<CardData> pool = new();
			HashSet<int> seenIds = new();
			for (int i = 0; i < cardDataBuffers.Count; i++)
			{
				List<CardData> available = AvailableCards(i);
				for (int j = 0; j < available.Count; j++)
				{
					CardData card = available[j];
					if (seenIds.Add(card.ID))
						pool.Add(card);
				}
			}
			return pool;
		}

		// 개발자 창. 조건과 갈림길 없이 전용 무기 카드를 바로 받음. 확정 카드면 숙련 조각을 문턱까지 채움
		public bool TryGrantSignatureCard(int cardId, out CardData card)
		{
			EquipmentData signature = Loadout.Signature;
			card = skillTrees.CardsFor(signature).FirstOrDefault(candidate => candidate != null && candidate.ID == cardId);
			if (card == null || HeldCount(card) >= card.MaxStack)
				return false;
			string form = skillTrees.Find(signature.ID).NodeOf(card)?.Form;
			if (form != null)
			{
				int track = SOHelper.GetDoll(dataManager.CurDollID).FindForm(form).ConfirmMasteryTrack;
				// 줍는 연출과 숙련 완료 연출 없이. 변신 연출과 안 겹치게
				if (track != DollMastery.NO_TRACK && DollMasteryRun.IsTrackReady(track) == false)
					DollMasteryRun.AddShard(track, DollMasteryRun.Data.Tracks[track].Threshold);
			}
			GrantChestCard(card);
			return true;
		}

		private void GrantChestCard(CardData card)
		{
			soManager.SelectedCardBuffer.Add(card);
			SyncSynergyAndOverclockBonuses();
			ApplyCardForm(card);
			if (card.AwakeningEffectPrefab != null && awakeningEffect == null)
			{
				awakeningEffect = Instantiate(card.AwakeningEffectPrefab);
				awakeningEffect.Play(playerProvider.Current.transform, timeManager);
			}
		}

		private CardData FindReadyEvolution(SurvivalRunRules rules)
		{
			IReadOnlyList<CardData> selectedCards = soManager.SelectedCardBuffer.Data;
			foreach (CardData card in rules.EvolutionCards)
				if (CountSelected(card) < card.MaxStack && card.MeetsRequirements(selectedCards) && IsTreeUnlocked(card))
					return card;
			return null;
		}

		// 장착 장비 트리 전부에서 해금돼야 함
		private bool IsTreeUnlocked(CardData card)
		{
			foreach (SkillTree tree in deckTrees)
				if (tree != null && tree.IsUnlocked(card, soManager.SelectedCardBuffer.Data) == false)
					return false;
			return true;
		}

		private int CountSelected(CardData card) => soManager.SelectedCardBuffer.Data.Count(selected => selected.ID == card.ID);

		// 지금 장비로 조건을 채울 수 있는 진화만 포함
		public List<CardEvolutionProgress> GetEvolutionProgress()
		{
			HashSet<int> equippedCardIds = new();
			foreach (EquipmentData equipment in Loadout.Equipments())
			{
				if (equipment == null)
					continue;
				foreach (CardData card in skillTrees.CardsFor(equipment))
					if (card != null)
						equippedCardIds.Add(card.ID);
			}

			List<CardEvolutionProgress> progressList = new();
			IReadOnlyList<CardData> selectedCards = soManager.SelectedCardBuffer.Data;
			foreach (CardData evolution in RunRules.EvolutionCards)
			{
				if (evolution.Requirements.All(requirement => equippedCardIds.Contains(requirement.Card.ID)) == false)
					continue;

				int current = 0;
				int required = 0;
				bool isBlocked = false;
				foreach (CardData.Requirement requirement in evolution.Requirements)
				{
					int count = CountSelected(requirement.Card);
					current += Mathf.Min(count, requirement.Stack);
					required += requirement.Stack;
					isBlocked |= count < requirement.Stack && IsCardBanned(requirement.Card);
				}
				bool isOwned = CountSelected(evolution) >= evolution.MaxStack;
				progressList.Add(new CardEvolutionProgress(evolution, current, required, isOwned, isOwned == false && evolution.MeetsRequirements(selectedCards), isBlocked));
			}
			return progressList;
		}
	}
}

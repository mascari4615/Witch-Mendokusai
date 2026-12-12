using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using static WitchMendokusai.SOHelper;
using DG.Tweening;
using VContainer;

namespace WitchMendokusai
{
	public enum CardPanelType
	{
		None = -1,
		SelectDeck = 0,
		SelectCard = 1,
	}

	public partial class CardManager : UIPanelGroup<CardPanelType>
	{
		public override bool CanBeClosedByCancelInput => false;
		public override CardPanelType DefaultPanel => CardPanelType.None;

		private GameEventManager gameEventManager;
		private TimeManager timeManager;
		private SOManager soManager;
		private DataManager dataManager;
		private PlayerProvider playerProvider;
		private CardAwakeningEffect awakeningEffect;
		private ResourceManager resourceManager;
		private GameManager gameManager;
		private SkillTreeCatalog skillTrees;

		private RunLoadout Loadout => dataManager.RunLoadout;

		[Inject]
		public void Construct(GameEventManager gameEventManager, TimeManager timeManager, SOManager soManager, DataManager dataManager, UIManager uiManager, PlayerProvider playerProvider, ResourceManager resourceManager, GameManager gameManager, SkillTreeCatalog skillTrees)
		{
			this.gameManager = gameManager;
			this.resourceManager = resourceManager;
			this.skillTrees = skillTrees;
			this.gameEventManager = gameEventManager;
			this.timeManager = timeManager;
			this.soManager = soManager;
			this.dataManager = dataManager;
			this.playerProvider = playerProvider;
			SetUIManager(uiManager);
		}

		// 레벨업 선택과 상자 개봉 대기열
		private readonly SurvivalChoiceQueue choiceQueue = new();

		// Data
		private readonly List<List<CardData>> cardDataBuffers = new(4) { new(), new(), new(), new() };
		private readonly List<SkillTree> deckTrees = new();
		private readonly List<RunDeckOffer> deckOffers = new();
		private readonly List<CardData> offeredCards = new();
		private int curDeckIndex;
		[SerializeField] private float selectionDelay = 1f;
		[SerializeField] private int cardsPerChoice = 3;
		// 선택지 감소 제약 반영, 최소 1
		private int CardsPerChoice => DungeonManagerBridge.ConstraintEffect.ChoiceCount(cardsPerChoice);
		[SerializeField, Min(0f), Tooltip("선택 직후 무적 초")] private float postSelectionInvincibility = 1f;
		[SerializeField, Min(0), Tooltip("고를 카드가 없을 때 체력이 닳아 있으면 레벨업 하나당 회복량")] private int maxedLevelUpHeal = 5;
		[SerializeField, Min(0), Tooltip("고를 카드가 없고 체력이 가득이면 레벨업 하나당 냥")] private int maxedLevelUpNyang = 10;

		// TASK-WM-115 R1 — 카드 선택 UI = 던전전용 (사용자 확정: World 부재=정상).
		// 구: Init(World Awake) 이 eager Find → 미발견 LogError + Panels 에 null 저장
		//   → UIPanelGroup.Start 가 Panels.Values 순회 null.Init() NRE (#2/#3/#5).
		// 근본: eager → lazy. 사용 시점(던전 카드 흐름)에 Find→register→per-panel 셋업.
		// World 부재는 정상이라 무음(LogError X, null 저장 X). 던전인데 진짜 없으면
		// Panels[..] 직접 인덱스(line 118/199)가 자연 FastFail (방어코드 X).
		public override void Init()
		{
		}

		// 던전 카드 흐름 진입 시 패널 lazy 확정. UIPanelGroup.Start 의 per-panel
		// 셋업(Init(this)+SetActive(false))을 lazy-add 패널에 복제. 멱등.
		private void EnsureCardPanels()
		{
			if (Panels.ContainsKey(CardPanelType.SelectDeck) == false)
			{
				UISelectDeck selectDeckPanel = FindAnyObjectByType<UISelectDeck>(FindObjectsInactive.Include);
				if (selectDeckPanel != null)
				{
					Panels[CardPanelType.SelectDeck] = selectDeckPanel;
					selectDeckPanel.Init(this);
					selectDeckPanel.SetActive(false);
				}
			}

			if (Panels.ContainsKey(CardPanelType.SelectCard) == false)
			{
				UISelectCard selectCardPanel = FindAnyObjectByType<UISelectCard>(FindObjectsInactive.Include);
				if (selectCardPanel != null)
				{
					Panels[CardPanelType.SelectCard] = selectCardPanel;
					selectCardPanel.Init(this);
					selectCardPanel.SetActive(false);
				}
			}
		}

		protected override void Start()
		{
			base.Start();
			gameEventManager.RegisterCallback(GameEventType.OnLevelUp, LevelUp);
			EventBusBridge.Subscribe<ChestPickedUpEvent>(HandleChestPickedUp);
		}

		private void OnDisable() => CancelSelection();

		private void OnDestroy()
		{
			ResetSynergyAndOverclockBonuses();
			gameEventManager?.UnregisterCallback(GameEventType.OnLevelUp, LevelUp);
			EventBusBridge.Unsubscribe<ChestPickedUpEvent>(HandleChestPickedUp);
		}

		public void CancelSelection()
		{
			if (awakeningEffect != null)
			{
				Destroy(awakeningEffect.gameObject);
			}
			StopAllCoroutines();
			ClearOpenChest();
			choiceQueue.CancelSelection();
			curDeckIndex = 0;
			deckOffers.Clear();
			offeredCards.Clear();
			SetPanel(CardPanelType.None);
			if (timeManager != null)
			{
				timeManager.Resume(gameObject);
			}
		}

		public void Reset()
		{
			CancelSelection();
			// 첫 레벨업 전투 중 카드 패널 생성 멈춤(423ms 실측) 방지: 던전 입장 암전 구간에서 미리 확정
			using (CostLog.Measure("StartDungeon.Init.CardPanels"))
			{
				EnsureCardPanels();
			}
			ResetRunChoices();
			ResetSynergyAndOverclockBonuses();

			// ClearCardEffect
			CardBuffer selectedCardBuffer = soManager.SelectedCardBuffer;
			while (selectedCardBuffer.Data.Count > 0)
				selectedCardBuffer.Remove(selectedCardBuffer.Data[^1]);

			foreach (List<CardData> cardDataBuffer in cardDataBuffers)
				cardDataBuffer.Clear();

			// 덱 ID 매핑 초기화
			List<EquipmentData> equipments = Loadout.Equipments();
			while (cardDataBuffers.Count < equipments.Count)
			{
				cardDataBuffers.Add(new List<CardData>());
			}
			deckTrees.Clear();
			for (int i = 0; i < cardDataBuffers.Count; i++)
				deckTrees.Add(null);
			for (int i = 0; i < equipments.Count; i++)
			{
				if (equipments[i] == null)
					continue;
				cardDataBuffers[i].AddRange(skillTrees.CardsFor(equipments[i]));
				deckTrees[i] = skillTrees.Find(equipments[i].ID);
			}
		}

		private readonly HashSet<int> scratchSeenCardIds = new();
		private readonly List<CardData> scratchFormCards = new();
		private readonly List<CardData> scratchNonFormCards = new();

		private List<CardData> AvailableCards(int deckIndex)
		{
			SkillTree tree = deckTrees[deckIndex];
			List<CardData> selected = soManager.SelectedCardBuffer.Data;
			List<CardData> source = cardDataBuffers[deckIndex];
			List<CardData> result = new(source.Count);
			scratchSeenCardIds.Clear();

			for (int i = 0; i < source.Count; i++)
			{
				CardData card = source[i];
				if (card == null || card.MaxStack <= 0 || bannedCardIds.Contains(card.ID))
					continue;
				if (scratchSeenCardIds.Add(card.ID) == false)
					continue;
				if (card.MeetsRequirements(selected) == false)
					continue;
				if (tree != null && tree.IsUnlocked(card, selected) == false)
					continue;
				if (CountHeldById(selected, card.ID) >= card.MaxStack)
					continue;
				result.Add(card);
			}
			return result;
		}

		private static int CountHeldById(List<CardData> selected, int cardId)
		{
			int count = 0;
			for (int i = 0; i < selected.Count; i++)
			{
				if (selected[i].ID == cardId)
					count++;
			}
			return count;
		}

		// 이번 판에 이 장비 트리에서 받은 카드 수 (겹친 장 포함, 상자 보상 포함). 진화 카드는 트리 밖이라 안 셈
		// AvailableCards 와 같이 ID 로 비교. 트리 카드는 다시 만들어질 수 있어 참조 비교는 0 으로 셀 수 있음
		private int DeckPickCount(EquipmentData equipment) => RunLoadout.PickCount(skillTrees, equipment, soManager.SelectedCardBuffer.Data);

		private bool ShuffleDeck()
		{
			List<EquipmentData> equipments = Loadout.Equipments();
			List<int> ownedDecks = new();
			for (int i = 0; i < equipments.Count; i++)
			{
				if (equipments[i] != null && AvailableCards(i).Count > 0)
				{
					ownedDecks.Add(i);
				}
			}
			UISelectDeck deckPanel = Panels[CardPanelType.SelectDeck] as UISelectDeck;
			deckOffers.Clear();
			deckOffers.AddRange(Loadout.BuildDeckOffers(RunRules, ownedDecks, deckPanel.ChoiceCount, maxExclusive => Random.Range(0, maxExclusive), deckIndex => DeckPickCount(equipments[deckIndex])));
			if (deckOffers.Count == 0)
			{
				return false;
			}

			List<EquipmentData> offeredEquipments = new(deckOffers.Count);
			HashSet<EquipmentData> newEquipments = new();
			foreach (RunDeckOffer offer in deckOffers)
			{
				EquipmentData equipment = offer.IsNew ? RunLoadout.GetEquipment(offer.NewEquipmentId) : equipments[offer.DeckIndex];
				offeredEquipments.Add(equipment);
				if (offer.IsNew)
					newEquipments.Add(equipment);
			}

			deckPanel.SetDeckSelectButtons(offeredEquipments, soManager.SelectedCardBuffer.Data, newEquipments, skillTrees);
			return true;
		}

		public void LevelUp()
		{
			if (DungeonManagerBridge.IsEnding)
			{
				return;
			}
			if (choiceQueue.AddLevelUp() == false)
			{
				return;
			}

			StartCoroutine(StartSelectCard());
		}

		private IEnumerator StartSelectCard()
		{
			// 변신 연출이 끝날 때까지 다음 선택을 미룸. 이어지는 선택이면 앞 선택이 건 정지도 풂
			if (gameManager.IsFormMomentPlaying)
			{
				timeManager.Resume(gameObject);
				while (gameManager.IsFormMomentPlaying)
					yield return null;
			}
			timeManager.Pause(gameObject);
			yield return new WaitForSecondsRealtime(selectionDelay);
			EnsureCardPanels();
			if (ShuffleDeck() == false)
			{
				ConvertLevelUps();
				CancelSelection();
				TryOpenNextChest();
				yield break;
			}

			SetPanel(CardPanelType.SelectDeck);
		}

		public void SelectDeck(int selectIndex)
		{
			if (CurPanelType != CardPanelType.SelectDeck || selectIndex < 0 || selectIndex >= deckOffers.Count)
			{
				return;
			}
			RunDeckOffer offer = deckOffers[selectIndex];
			if (offer.IsNew == false)
				UiSfx.Play(UiSfxEvent.Confirm);
			if (offer.IsNew)
			{
				AcquireEquipment(RunLoadout.GetEquipment(offer.NewEquipmentId));
				return;
			}
			curDeckIndex = offer.DeckIndex;
			List<CardData> candidates = AvailableCards(curDeckIndex);
			if (candidates.Count == 0)
			{
				SetPanel(CardPanelType.None);
				StartCoroutine(StartSelectCard());
				return;
			}

			offeredCards.Clear();
			int choiceCount = RollChoiceCount(candidates.Count);
			DrawWithFormCardsFirst(candidates, choiceCount);
			ShowOfferedCards();
		}

		private void ShowOfferedCards()
		{
			List<EquipmentData> choiceEquipments = Loadout.Equipments();
			UISelectCard selectCardPanel = Panels[CardPanelType.SelectCard] as UISelectCard;
			selectCardPanel.SetCardSelectButtons(
				offeredCards, choiceEquipments[curDeckIndex], choiceEquipments, soManager.SelectedCardBuffer.Data, cardDataBuffers[curDeckIndex], skillTrees);

			SetPanel(CardPanelType.SelectCard);

			selectCardPanel.SetSkillTree(skillTrees.Find(choiceEquipments[curDeckIndex].ID), choiceEquipments[curDeckIndex], soManager.SelectedCardBuffer.Data, offeredCards);
		}

		public void SelectCard(CardData card)
		{
			if (CurPanelType != CardPanelType.SelectCard || card == null || offeredCards.Contains(card) == false)
			{
				return;
			}
			UiSfx.Play(card.UIKind == SurvivalUIKind.Advanced ? UiSfxEvent.Evolve : UiSfxEvent.CardSelect);
			offeredCards.Clear();
			SetPanel(CardPanelType.None);
			CardBuffer selectedCardBuffer = soManager.SelectedCardBuffer;

			selectedCardBuffer.Add(card);
			SyncSynergyAndOverclockBonuses();
			ApplyCardForm(card);
			if (card.AwakeningEffectPrefab != null)
			{
				awakeningEffect = Instantiate(card.AwakeningEffectPrefab);
				awakeningEffect.Play(playerProvider.Current.transform, timeManager);
			}

			int sameCardCount = HeldCount(card);
			if (card.MaxStack == sameCardCount)
			{
				List<CardData> curDeckBuffer = cardDataBuffers[curDeckIndex];
				int cardIndex = curDeckBuffer.IndexOf(card);
				curDeckBuffer.RemoveAt(cardIndex);
			}

			choiceQueue.ConsumeLevelUp();
			ContinueAfterChoice();
		}

		private void ConvertLevelUps()
		{
			UnitObject player = playerProvider.CurrentObject;
			int heal = 0;
			int nyang = 0;
			int levelUpCount = choiceQueue.TakeAllLevelUps();
			for (int i = 0; i < levelUpCount; i++)
			{
				if (player.UnitStat[UnitStatType.HP_CUR] + heal < player.UnitStat[UnitStatType.HP_MAX])
					heal += maxedLevelUpHeal;
				else
					nyang += maxedLevelUpNyang;
			}
			if (heal > 0)
				player.ReceiveHeal(heal);
			if (nyang > 0)
				dataManager.GameStat[GameStatType.NYANG] += nyang;
			GrantOverclock(levelUpCount);
			EventBusBridge.Publish(new LevelUpConvertedEvent { Heal = heal, Nyang = nyang });
		}

		// 스킬창 장비 레벨. 1 에 이번 판 고른 그 장비 카드 수를 더함
		public int EquipmentLevel(EquipmentData equipment)
		{
			IReadOnlyList<CardData> cards = skillTrees.CardsFor(equipment);
			scratchSeenCardIds.Clear();
			for (int i = 0; i < cards.Count; i++)
			{
				if (cards[i] != null)
					scratchSeenCardIds.Add(cards[i].ID);
			}
			int count = 0;
			List<CardData> selected = soManager.SelectedCardBuffer.Data;
			for (int i = 0; i < selected.Count; i++)
			{
				if (scratchSeenCardIds.Contains(selected[i].ID))
					count++;
			}
			return 1 + count;
		}

		private bool IsFormCard(CardData card) => FormOf(card) != null;

		// 형태 카드의 겉모습. 형태 카드가 아니거나 자산이 비면 null (일반 카드)
		public FormCardLook FormLookOf(CardData card)
		{
			string form = FormOf(card);
			if (form == null)
				return null;
			FormCardLook look = GetDoll(dataManager.CurDollID).FindForm(form).CardLook;
			// 빈 자산 칸은 진짜 null 로 (부르는 쪽이 ?. 를 씀)
			return look != null ? look : null;
		}

		// 형태는 인물 전용 무기 트리에만 둠. 다른 장비 트리의 form 칸은 SkillTreeCatalog.ValidateForms 가 막음
		private string FormOf(CardData card)
		{
			SkillTree signatureTree = deckTrees.Count > RunLoadout.SIGNATURE_DECK ? deckTrees[RunLoadout.SIGNATURE_DECK] : null;
			SkillTreeNode node = signatureTree != null ? signatureTree.NodeOf(card) : null;
			return node != null ? node.Form : null;
		}

		// 형태 카드 (갈래 확정, 최종) 는 열리면 먼저 보임. 처음 제시와 리롤이 같은 규칙
		private void DrawWithFormCardsFirst(List<CardData> candidates, int choiceCount)
		{
			scratchFormCards.Clear();
			for (int i = 0; i < candidates.Count; i++)
			{
				if (IsFormCard(candidates[i]))
					scratchFormCards.Add(candidates[i]);
			}
			DrawOfferedCards(scratchFormCards, choiceCount);

			scratchNonFormCards.Clear();
			for (int i = 0; i < candidates.Count; i++)
			{
				CardData card = candidates[i];
				if (offeredCards.Contains(card) == false)
					scratchNonFormCards.Add(card);
			}
			DrawOfferedCards(scratchNonFormCards, choiceCount);
		}

		// 형태 카드를 받으면 인물이 바뀜 (무기 동작, 몸 색, 숙련 확정)
		private void ApplyCardForm(CardData card)
		{
			string form = FormOf(card);
			if (form != null)
				gameManager.ApplyDollForm(form);
		}

		public int HeldCount(CardData card) => card != null ? CountHeldById(soManager.SelectedCardBuffer.Data, card.ID) : 0;

		public int SelectedCardCount => soManager.SelectedCardBuffer.Data.Count;

        // 희귀, 영웅은 운 배율. 영구 행운에 그 카드 장비 레벨 곱하기 계수를 더한 값 (mc16, mc18)
		private float RarityWeight(CardData card, float permanentLuck)
		{
			SurvivalRunRules rules = resourceManager.SurvivalRunRules;
			return card.Rarity switch
			{
				CardRarity.Rare => rules.RareCardWeight * rules.RarityLuckMultiplier(permanentLuck, DeckEquipmentLevel(card)),
				CardRarity.Epic => rules.EpicCardWeight * rules.RarityLuckMultiplier(permanentLuck, DeckEquipmentLevel(card)),
				_ => rules.CommonCardWeight,
			};
		}

		// 카드가 든 덱의 장비 레벨. 어느 덱에도 없는 카드 (진화) 는 0
		private int DeckEquipmentLevel(CardData card)
		{
			List<EquipmentData> equipments = Loadout.Equipments();
			int deckCount = Math.Min(equipments.Count, cardDataBuffers.Count);
			for (int i = 0; i < deckCount; i++)
			{
				if (equipments[i] != null && cardDataBuffers[i].Contains(card))
					return EquipmentLevel(equipments[i]);
			}
			return 0;
		}

		private float EffectiveLuck => UpgradeData.Luck + DungeonManagerBridge.SideEffect.ChoiceLuck + DungeonManagerBridge.ExtraCardLuck;

		private int RollChoiceCount(int candidateCount)
			=> Math.Min(RunRules.ChoiceCount(CardsPerChoice, EffectiveLuck, () => Random.value), candidateCount);

		private int PickWeightedIndex(List<CardData> candidates)
		{
			// 선택지 감소 제약의 고유 규칙: 희귀도 운
			float permanentLuck = EffectiveLuck;
			List<float> weights = new(candidates.Count);
			float total = 0f;
			foreach (CardData card in candidates)
			{
				float weight = RarityWeight(card, permanentLuck);
				weights.Add(weight);
				total += weight;
			}
			float roll = Random.value * total;
			for (int i = 0; i < candidates.Count; i++)
			{
				roll -= weights[i];
				if (roll <= 0f)
					return i;
			}
			return candidates.Count - 1;
		}
	}
}

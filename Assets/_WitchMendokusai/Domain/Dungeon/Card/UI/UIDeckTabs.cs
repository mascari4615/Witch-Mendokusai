using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 카드 선택 오른쪽 패널. 덱 전체 탭과 선택 장비의 스킬 트리 탭
	public class UIDeckTabs : MonoBehaviour
	{
		[SerializeField] private Button deckTabButton;
		[SerializeField] private Button treeTabButton;
		[SerializeField] private Image deckTabLine;
		[SerializeField] private Image treeTabLine;
		[SerializeField] private GameObject deckRoot;
		[SerializeField] private GameObject treeRoot;
		[SerializeField] private Transform rowsParent;
		[SerializeField] private GameObject rowTemplate;
		[SerializeField] private TextMeshProUGUI infoName;
		[SerializeField] private TextMeshProUGUI infoText;
		[SerializeField] private GameObject treeEmptyNotice;
		[SerializeField] private UISkillTreeTab skillTreeTab;
		[SerializeField] private int compactRowThreshold = 3;
		[SerializeField] private float normalRowHeight = 96f;
		[SerializeField] private float compactRowHeight = 76f;
		[SerializeField] private float normalCell = 62f;
		[SerializeField] private float compactCell = 54f;
		[SerializeField, Min(1), Tooltip("장비 한 줄의 칸 상한. 넘으면 받은 카드와 열린 카드만 (DeckMiniCards)")] private int maxMinisPerRow = 6;
		[SerializeField] private Color activeLine = Color.white;
		[SerializeField] private Color idleLine = Color.gray;

		private sealed class RowEntry
		{
			public GameObject Root;
			public RectTransform Rect;
			public Image EquipmentIcon;
			public TextMeshProUGUI EquipmentName;
			public Transform ListRoot;
			public GridLayoutGroup Grid;
			public UIMiniCard Template;
			public readonly List<UIMiniCard> MiniPool = new();
		}

		private readonly List<RowEntry> rows = new();
		private readonly Dictionary<int, UIMiniCard> miniCards = new();
		private readonly Dictionary<int, int> selectedCounts = new();
		private bool initialized;
		private bool isDeckTab = true;
		private Selectable cardNeighbor;

		private void Init()
		{
			if (initialized)
				return;
			initialized = true;
			deckTabButton.onClick.AddListener(() => SetTab(true));
			treeTabButton.onClick.AddListener(() => SetTab(false));
			rowTemplate.SetActive(false);
			SetTab(true);
		}

		private RowEntry RentRow(int index)
		{
			if (index < rows.Count)
			{
				RowEntry cached = rows[index];
				cached.Root.SetActive(true);
				return cached;
			}
			GameObject row = Instantiate(rowTemplate, rowsParent);
			row.SetActive(true);
			Transform list = row.transform.Find("[Block] List");
			UIMiniCard template = list.GetChild(0).GetComponent<UIMiniCard>();
			template.gameObject.SetActive(false);
			RowEntry entry = new()
			{
				Root = row,
				Rect = (RectTransform)row.transform,
				EquipmentIcon = row.transform.Find("[Image] EquipmentIcon").GetComponent<Image>(),
				EquipmentName = row.transform.Find("[Text] EquipmentName").GetComponent<TextMeshProUGUI>(),
				ListRoot = list,
				Grid = list.GetComponent<GridLayoutGroup>(),
				Template = template,
			};
			rows.Add(entry);
			return entry;
		}

		private static UIMiniCard RentMini(RowEntry row, int index)
		{
			UIMiniCard mini;
			if (index < row.MiniPool.Count)
			{
				mini = row.MiniPool[index];
			}
			else
			{
				mini = Instantiate(row.Template, row.ListRoot);
				row.MiniPool.Add(mini);
			}
			mini.gameObject.SetActive(true);
			return mini;
		}

		public void SetOverview(IReadOnlyList<EquipmentData> equipments, IReadOnlyList<CardData> selectedCards, SkillTreeCatalog skillTrees)
		{
			Init();
			miniCards.Clear();
			selectedCounts.Clear();
			for (int i = 0; i < selectedCards.Count; i++)
			{
				CardData selected = selectedCards[i];
				if (selected == null)
					continue;
				selectedCounts[selected.ID] = selectedCounts.TryGetValue(selected.ID, out int count) ? count + 1 : 1;
			}

			int validCount = 0;
			for (int i = 0; i < equipments.Count; i++)
				if (equipments[i] != null)
					validCount++;
			bool isCompact = validCount > compactRowThreshold;
			float rowHeight = isCompact ? compactRowHeight : normalRowHeight;
			float cell = isCompact ? compactCell : normalCell;

			int rowIndex = 0;
			for (int i = 0; i < equipments.Count; i++)
			{
				EquipmentData equipment = equipments[i];
				if (equipment == null)
					continue;
				RowEntry row = RentRow(rowIndex++);
				row.Rect.sizeDelta = new Vector2(row.Rect.sizeDelta.x, rowHeight);
				row.EquipmentIcon.sprite = equipment.Sprite;
				row.EquipmentName.text = equipment.Name;
				row.Grid.cellSize = new Vector2(cell, cell);

				int miniIndex = 0;
				foreach (CardData card in DeckMiniCards.Pick(skillTrees.CardsFor(equipment), selectedCards, skillTrees.Find(equipment.ID), maxMinisPerRow))
				{
					UIMiniCard mini = RentMini(row, miniIndex++);
					miniCards[card.ID] = mini;
					int heldCount = selectedCounts.TryGetValue(card.ID, out int count) ? count : 0;
					mini.SetCard(card, heldCount);
				}
				for (int m = miniIndex; m < row.MiniPool.Count; m++)
					row.MiniPool[m].gameObject.SetActive(false);
			}
			for (int r = rowIndex; r < rows.Count; r++)
				rows[r].Root.SetActive(false);
		}

		public RectTransform ReceiptTarget(CardData card)
		{
			if (isDeckTab && miniCards.TryGetValue(card.ID, out UIMiniCard mini))
				return (RectTransform)mini.transform;
			return (RectTransform)deckTabButton.transform;
		}

		public bool IsTabButton(GameObject selected) => selected == deckTabButton.gameObject || selected == treeTabButton.gameObject;

		public Selectable CurrentTabButton => isDeckTab ? deckTabButton : treeTabButton;

		public void SetCardNeighbor(Selectable neighbor)
		{
			cardNeighbor = neighbor;
			ApplyNavigation();
		}

		private void Update()
		{
			GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
			if (selected == deckTabButton.gameObject && isDeckTab == false)
				SetTab(true);
			else if (selected == treeTabButton.gameObject && isDeckTab)
				SetTab(false);
		}

		private void ApplyNavigation()
		{
			Selectable treeFocus = isDeckTab == false && skillTreeTab.IsInteractable() ? skillTreeTab : null;
			deckTabButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cardNeighbor, selectOnRight = treeTabButton };
			treeTabButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = deckTabButton, selectOnDown = treeFocus };
			skillTreeTab.SetNeighbors(treeTabButton, cardNeighbor);
		}

		public void SetSkillTree(SkillTree tree, EquipmentData equipment, IReadOnlyList<CardData> selectedCards, IReadOnlyList<CardData> offeredCards)
		{
			Init();
			treeEmptyNotice.SetActive(tree == null);
			skillTreeTab.Show(tree, equipment, selectedCards, offeredCards);
			ApplyNavigation();
		}

		public void ShowInfo(CardData card, string description)
		{
			if (card == null)
				return;
			infoName.text = card.Name;
			infoText.text = description;
			skillTreeTab.Preview(card);
		}

		private void SetTab(bool showDeck)
		{
			if (isDeckTab != showDeck)
				UiSfx.Play(UiSfxEvent.Tab);
			isDeckTab = showDeck;
			deckRoot.SetActive(showDeck);
			treeRoot.SetActive(showDeck == false);
			deckTabLine.color = showDeck ? activeLine : idleLine;
			treeTabLine.color = showDeck ? idleLine : activeLine;
			ApplyNavigation();
		}
	}
}

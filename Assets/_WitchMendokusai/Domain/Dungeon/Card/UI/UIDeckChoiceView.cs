using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 레벨업 장비 칸: 장비 색, 이번 판 강화 수, 카드 목록
	public class UIDeckChoiceView : MonoBehaviour
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private UIChoiceCard choiceCard;
		[SerializeField] private Image diamond;
		[SerializeField] private Image diamondLine;
		[SerializeField] private Image tile;
		[SerializeField] private Image panelTile;
		[SerializeField] private GridLayoutGroup miniGrid;
		[SerializeField] private int compactThreshold = 6;
		[SerializeField] private float normalCell = 62f;
		[SerializeField] private float compactCell = 56f;
		[SerializeField, Min(1), Tooltip("칸 상한. 넘으면 받은 카드와 열린 카드만 (DeckMiniCards)")] private int maxMinis = 12;
		[SerializeField] private TextMeshProUGUI totalText;
		[SerializeField] private Transform miniParent;
		[SerializeField] private UIMiniCard miniTemplate;
		[SerializeField] private string newEquipmentLabel = "새 장비";
		[SerializeField, Tooltip("켜면 카드 면에는 아이콘만 깔끔하게 두고 이름·설명·이번 판 강화는 호버/포커스 툴팁에 표시")] private bool iconOnlyCardMode = true;

		private readonly List<UIMiniCard> minis = new();
		private bool hasCachedCardGeometry;
		private float originalWrapperHeight;
		private Vector2 originalDiamondAnchorMin;
		private Vector2 originalDiamondAnchorMax;
		private Vector2 originalDiamondPivot;
		private Vector2 originalDiamondPos;
		private Vector2 originalDiamondSize;

		public UIChoiceCard ChoiceCard => choiceCard;
		public DeckChoiceTooltipData TooltipData { get; private set; }

		public void Set(EquipmentData equipment, IReadOnlyList<CardData> equipmentCards, IReadOnlyList<CardData> selectedCards, bool isNewEquipment, SkillTree tree)
		{
			SurvivalUITheme.KindStyle style = theme.Style(equipment.UIKind);
			choiceCard.SetKind(equipment.UIKind);
			diamond.color = style.Dark;
			diamondLine.color = style.Main;
			tile.sprite = style.Tile;
			panelTile.sprite = style.Tile;

			List<CardData> cards = DeckMiniCards.Pick(equipmentCards, selectedCards, tree, maxMinis);
			List<DeckChoiceTooltipData.UpgradeEntry> tooltipEntries = new(cards.Count);
			float cell = cards.Count > compactThreshold ? compactCell : normalCell;
			miniGrid.cellSize = new Vector2(cell, cell);
			int total = 0;
			for (int i = 0; i < cards.Count; i++)
			{
				int count = selectedCards.Count(selected => selected.ID == cards[i].ID);
				total += count;
				tooltipEntries.Add(new DeckChoiceTooltipData.UpgradeEntry(cards[i].Sprite, cards[i].Name, count));
				if (iconOnlyCardMode == false)
				{
					if (i >= minis.Count)
						minis.Add(Instantiate(miniTemplate, miniParent));
					minis[i].gameObject.SetActive(true);
					minis[i].SetCard(cards[i], count);
				}
			}
			for (int i = iconOnlyCardMode ? 0 : cards.Count; i < minis.Count; i++)
				minis[i].gameObject.SetActive(false);
			miniTemplate.gameObject.SetActive(false);
			totalText.text = isNewEquipment ? newEquipmentLabel : $"{total}회";

			TooltipData = new DeckChoiceTooltipData(equipment.Sprite, equipment.Name, equipment.Description, isNewEquipment, total, tooltipEntries);
			ApplyCardSurfaceMode();
		}

		// 아이콘 중심 메달 카드 모드: 불필요한 가로선·텍스트·하단 격자를 숨기고 정사각 메달 비율로 재정렬
		private void ApplyCardSurfaceMode()
		{
			bool showInlineDetails = iconOnlyCardMode == false;
			if (choiceCard != null)
				choiceCard.SetBandVisible(showInlineDetails);
			if (miniGrid != null)
				miniGrid.gameObject.SetActive(showInlineDetails);
			if (totalText != null)
				totalText.gameObject.SetActive(showInlineDetails);

			Transform sumLine = FindDeepChild(transform, "[Image] SumLine");
			if (sumLine != null)
				sumLine.gameObject.SetActive(showInlineDetails);

			TextMeshProUGUI[] labels = GetComponentsInChildren<TextMeshProUGUI>(true);
			for (int i = 0; i < labels.Length; i++)
			{
				if (labels[i] != null)
					labels[i].gameObject.SetActive(showInlineDetails);
			}

			ApplyMedallionProportions(iconOnlyCardMode);
		}

		private void ApplyMedallionProportions(bool compactMedallion)
		{
			RectTransform wrapper = transform.parent as RectTransform;
			RectTransform diamondRect = diamond != null ? diamond.rectTransform : null;
			if (hasCachedCardGeometry == false)
			{
				hasCachedCardGeometry = true;
				if (wrapper != null)
					originalWrapperHeight = wrapper.sizeDelta.y;
				if (diamondRect != null)
				{
					originalDiamondAnchorMin = diamondRect.anchorMin;
					originalDiamondAnchorMax = diamondRect.anchorMax;
					originalDiamondPivot = diamondRect.pivot;
					originalDiamondPos = diamondRect.anchoredPosition;
					originalDiamondSize = diamondRect.sizeDelta;
				}
			}

			if (wrapper != null && wrapper.sizeDelta.x > 0f)
			{
				float targetHeight = compactMedallion ? wrapper.sizeDelta.x * 1.04f : originalWrapperHeight;
				wrapper.sizeDelta = new Vector2(wrapper.sizeDelta.x, targetHeight);
				if (wrapper.TryGetComponent(out LayoutElement layoutElem))
					layoutElem.preferredHeight = targetHeight;
			}

			if (diamondRect != null)
			{
				if (compactMedallion)
				{
					diamondRect.anchorMin = new Vector2(0.5f, 0.5f);
					diamondRect.anchorMax = new Vector2(0.5f, 0.5f);
					diamondRect.pivot = new Vector2(0.5f, 0.5f);
					diamondRect.anchoredPosition = Vector2.zero;
					diamondRect.sizeDelta = originalDiamondSize * 1.12f;
				}
				else
				{
					diamondRect.anchorMin = originalDiamondAnchorMin;
					diamondRect.anchorMax = originalDiamondAnchorMax;
					diamondRect.pivot = originalDiamondPivot;
					diamondRect.anchoredPosition = originalDiamondPos;
					diamondRect.sizeDelta = originalDiamondSize;
				}
			}
		}

		private static Transform FindDeepChild(Transform root, string targetName)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (child.name == targetName)
					return child;
				Transform found = FindDeepChild(child, targetName);
				if (found != null)
					return found;
			}
			return null;
		}
	}
}

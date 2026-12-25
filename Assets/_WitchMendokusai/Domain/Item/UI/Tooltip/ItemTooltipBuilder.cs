using UnityEngine.UIElements;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	/// <summary>
	/// ItemData (및 하위 타입 — EquipmentData 등) 툴팁 빌더.
	/// Simple: 이름 + 설명.
	/// Detailed: stub. 추후 대열 방치 전투 계열식 상세 정보 (등급, 가격, 효과, 재료 등) 확장 예정.
	/// </summary>
	public class ItemTooltipBuilder : ITooltipBuilder
	{
		public const string ITEM_CLASS = "wm-tooltip__item";
		public const string GRADE_CLASS = "wm-tooltip__grade";
		public const string MODE_SIMPLE_CLASS = "wm-tooltip--simple";
		public const string MODE_DETAILED_CLASS = "wm-tooltip--detailed";

		public void Build(TooltipView view, object data, TooltipMode mode)
		{
			if (data is ItemData itemData == false)
				return;

			view.AddToClassList(ITEM_CLASS);
			view.AddToClassList(mode == TooltipMode.Detailed ? MODE_DETAILED_CLASS : MODE_SIMPLE_CLASS);

			TooltipText.AddNameAndDescription(view, itemData.Name, itemData.Description);

			if (mode == TooltipMode.Detailed)
				BuildDetailedSections(view, itemData);
		}

		private void BuildDetailedSections(TooltipView view, ItemData itemData)
		{
			string summary = FormatDetailSummary(itemData);
			if (string.IsNullOrEmpty(summary))
				return;

			Label detailLabel = new(summary);
			detailLabel.AddToClassList(GRADE_CLASS);
			detailLabel.pickingMode = PickingMode.Ignore;
			view.Add(detailLabel);
		}

		public static string FormatDetailSummary(ItemData itemData)
		{
			if (itemData == null)
				return string.Empty;

			System.Text.StringBuilder sb = new();
			sb.Append($"등급: {itemData.Grade}  |  분류: {itemData.Type}");
			if (itemData.IsCountable)
				sb.Append($"  |  최대 {itemData.MaxAmount}개");
			if (itemData.SalePrice > 0)
				sb.Append($"\n판매가: {itemData.SalePrice:N0} 냥");
			else if (itemData.PurchasePrice > 0)
				sb.Append($"\n구매가: {itemData.PurchasePrice:N0} 냥");
			if (itemData.Recipes != null && itemData.Recipes.Count > 0)
				sb.Append($"  |  조합식 {itemData.Recipes.Count}종");
			return sb.ToString();
		}
	}
}

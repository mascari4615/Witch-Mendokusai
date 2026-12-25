using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	/// <summary>
	/// Building 툴팁 빌더. Simple: 이름 + 설명.
	/// Detailed: 추후 Size/Cost/Mascot 노출.
	/// </summary>
	public class BuildingTooltipBuilder : ITooltipBuilder
	{
		public void Build(TooltipView view, object data, TooltipMode mode)
		{
			if (data is Building building == false)
				return;

			view.AddToClassList(ItemTooltipBuilder.ITEM_CLASS);
			view.AddToClassList(mode == TooltipMode.Detailed
				? ItemTooltipBuilder.MODE_DETAILED_CLASS
				: ItemTooltipBuilder.MODE_SIMPLE_CLASS);

			TooltipText.AddNameAndDescription(view, building.Name, building.Description);
		}
	}
}

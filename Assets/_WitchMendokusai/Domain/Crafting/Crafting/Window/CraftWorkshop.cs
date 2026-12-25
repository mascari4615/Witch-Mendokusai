using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	public enum CraftBlock
	{
		None = 0,
		Ingredient = 1,
		Nyang = 2,
		BagFull = 3
	}

	/// <summary>
	/// 제작 한 줄. 증류와 제련 (RecipeType.Distillation 부터) 은 레시피를 가진 물건이 재료이고 Items 가 결과, 나머지는 반대.
	/// 레시피의 Amount 가 0 이면 1개로 봄 (ItemCatalogExporter 와 같은 규칙)
	/// </summary>
	public class CraftOption
	{
		public const float PERCENT = 100f;

		public Recipe Recipe { get; }
		public List<ItemInfo> Ingredients { get; }
		public List<ItemInfo> Results { get; }

		public CraftOption(ItemData source)
		{
			Recipe = source.Recipes[0];
			List<ItemInfo> sourceSide = new() { new ItemInfo { ItemData = source, Amount = Math.Max(1, Recipe.Amount) } };
			bool isSourceIngredient = Recipe.Type >= RecipeType.Distillation;
			Ingredients = isSourceIngredient ? sourceSide : Recipe.Items;
			Results = isSourceIngredient ? Recipe.Items : sourceSide;
		}

		/// <summary>목록과 상세에 보일 물건</summary>
		public ItemData Result => Results[0].ItemData;

		/// <summary>실패했을 때 대신 받는 물건. 없으면 null</summary>
		public ItemData Byproduct => Recipe.FailureRewards
			.Where(reward => reward.Type == RewardType.Item)
			.Select(reward => reward.DataSO as ItemData)
			.FirstOrDefault();

		public bool CanFail => Recipe.Percentage < PERCENT;
	}

	/// <summary>제작 규칙. 가방과 냥을 보고 만들 수 있는지 판단하고, 재료를 쓰고 결과를 넣음. 화면은 CraftPanel</summary>
	public class CraftWorkshop
	{
		private readonly Inventory bag;
		private readonly GameStat gameStat;
		private readonly Func<float> roll;

		/// <param name="roll">0 부터 100. 성공 확률보다 작으면 성공</param>
		public CraftWorkshop(Inventory bag, GameStat gameStat, Func<float> roll)
		{
			this.bag = bag;
			this.gameStat = gameStat;
			this.roll = roll;
		}

		public static List<CraftOption> OptionsOf(IEnumerable<ItemData> items, RecipeType recipeType, Func<int, bool> isUnlocked)
		{
			return items
				.Where(item => item.Recipes.Count > 0 && item.Recipes[0].Type == recipeType && isUnlocked(item.ID))
				.OrderBy(item => item.ID)
				.Select(item => new CraftOption(item))
				.ToList();
		}

		public int CountOf(ItemData item) => bag.CountByID(item.ID);

		public CraftBlock BlockOf(CraftOption option)
		{
			if (option.Ingredients.Exists(need => CountOf(need.ItemData) < need.Amount))
				return CraftBlock.Ingredient;
			if (option.Recipe.PriceNyang > gameStat[GameStatType.NYANG])
				return CraftBlock.Nyang;
			// 재료 하나를 다 쓰면 그 칸이 빔
			bool freesSlot = option.Ingredients.Exists(need => CountOf(need.ItemData) == need.Amount);
			if (freesSlot == false && option.Results.Exists(result => bag.CanReceive(result.ItemData, result.Amount) == false))
				return CraftBlock.BagFull;
			return CraftBlock.None;
		}

		/// <summary>재료와 냥을 쓰고 성공 여부를 돌려줌. 막혀 있으면 부르지 않음</summary>
		public bool Craft(CraftOption option)
		{
			foreach (ItemInfo need in option.Ingredients)
				bag.Consume(need.ItemData.ID, need.Amount);
			gameStat[GameStatType.NYANG] -= option.Recipe.PriceNyang;

			bool isSuccess = option.CanFail == false || roll() < option.Recipe.Percentage;
			Reward.GetReward(isSuccess ? option.Recipe.SuccessRewards : option.Recipe.FailureRewards, bag, gameStat);
			if (isSuccess)
			{
				foreach (ItemInfo result in option.Results)
					bag.Add(result.ItemData, result.Amount);
			}
			return isSuccess;
		}
	}
}

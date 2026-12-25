using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	/// <summary>제작 규칙 (CraftWorkshop). 재료, 냥, 가방 자리, 성공 확률</summary>
	public sealed class CraftWorkshopTest
	{
		private const int PRICE = 30;

		private readonly List<Object> created = new();
		private Inventory bag;
		private GameStat gameStat;
		private ItemData ingredient;
		private ItemData product;
		private ItemData byproduct;

		[SetUp]
		public void SetUp()
		{
			bag = Create<Inventory>();
			bag.OnAfterDeserialize();
			gameStat = new GameStat();
			ingredient = NewItem(1);
			product = NewItem(2);
			byproduct = NewItem(3);
		}

		[TearDown]
		public void TearDown()
		{
			foreach (Object target in created)
				Object.DestroyImmediate(target);
			created.Clear();
		}

		[Test]
		public void Craft_consumes_ingredients_and_nyang_and_adds_the_product()
		{
			CraftOption option = OptionOf(product, ingredient, RecipeType.ItemCraft, 100f);
			bag.Add(ingredient, 5);
			gameStat[GameStatType.NYANG] = 100;

			Assert.That(NewWorkshop(99f).Craft(option), Is.True);

			Assert.That(bag.CountByID(ingredient.ID), Is.EqualTo(3));
			Assert.That(bag.CountByID(product.ID), Is.EqualTo(1));
			Assert.That(gameStat[GameStatType.NYANG], Is.EqualTo(100 - PRICE));
		}

		[TestCase(0f, true)]
		[TestCase(89.9f, true)]
		[TestCase(90f, false)]
		[TestCase(100f, false)]
		public void Roll_below_the_percentage_succeeds(float roll, bool isSuccess)
		{
			CraftOption option = OptionOf(product, ingredient, RecipeType.Reforge, 90f);
			bag.Add(ingredient, 2);
			gameStat[GameStatType.NYANG] = PRICE;

			Assert.That(NewWorkshop(roll).Craft(option), Is.EqualTo(isSuccess));

			Assert.That(bag.CountByID(ingredient.ID), Is.EqualTo(0));
			Assert.That(bag.CountByID(product.ID), Is.EqualTo(isSuccess ? 1 : 0));
			Assert.That(bag.CountByID(byproduct.ID), Is.EqualTo(isSuccess ? 0 : 1));
		}

		[Test]
		public void Smelting_turns_the_owner_into_its_items()
		{
			// 재료는 레시피를 가진 쪽, 결과는 Items
			CraftOption option = OptionOf(ingredient, product, RecipeType.Smelting, 100f);

			Assert.That(option.Ingredients.Single().ItemData, Is.EqualTo(ingredient));
			Assert.That(option.Ingredients.Single().Amount, Is.EqualTo(1), "Amount 0 은 1개");
			Assert.That(option.Result, Is.EqualTo(product));
		}

		[Test]
		public void Block_tells_what_is_missing()
		{
			CraftOption option = OptionOf(product, ingredient, RecipeType.ItemCraft, 100f);
			CraftWorkshop workshop = NewWorkshop(0f);
			Assert.That(workshop.BlockOf(option), Is.EqualTo(CraftBlock.Ingredient));

			bag.Add(ingredient, 3);
			gameStat[GameStatType.NYANG] = PRICE - 1;
			Assert.That(workshop.BlockOf(option), Is.EqualTo(CraftBlock.Nyang));

			gameStat[GameStatType.NYANG] = PRICE;
			Assert.That(workshop.BlockOf(option), Is.EqualTo(CraftBlock.None));

			for (int id = 100; bag.CanReceive(product, 1); id++)
				bag.Add(NewItem(id), 1);
			Assert.That(workshop.BlockOf(option), Is.EqualTo(CraftBlock.BagFull));

			// 재료를 다 쓰면 그 칸이 비어 들어감
			bag.Consume(ingredient.ID, 1);
			Assert.That(workshop.BlockOf(option), Is.EqualTo(CraftBlock.None));
		}

		[Test]
		public void Every_recipe_in_the_game_has_ingredients_and_a_result()
		{
			List<ItemData> items = AssetDatabase.FindAssets("t:" + nameof(ItemData))
				.Select(guid => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid)))
				.Where(item => item.Recipes.Count > 0)
				.ToList();

			Assert.That(items, Is.Not.Empty);
			foreach (ItemData item in items)
			{
				CraftOption option = new(item);
				Assert.That(option.Result, Is.Not.Null, item.name);
				Assert.That(option.Ingredients, Is.Not.Empty, item.name);
				Assert.That(option.Ingredients.Concat(option.Results).All(info => info.ItemData != null && info.Amount > 0), Is.True, item.name);
			}
		}

		private CraftWorkshop NewWorkshop(float roll) => new(bag, gameStat, () => roll);

		private CraftOption OptionOf(ItemData owner, ItemData other, RecipeType type, float percentage)
		{
			owner.Recipes.Add(new Recipe
			{
				Type = type,
				Items = new List<ItemInfo> { new() { ItemData = other, Amount = 2 } },
				PriceNyang = PRICE,
				Percentage = percentage,
				SuccessRewards = new List<RewardInfo>(),
				FailureRewards = new List<RewardInfo> { new() { Type = RewardType.Item, DataSO = byproduct, Amount = 1 } },
			});
			return new CraftOption(owner);
		}

		private ItemData NewItem(int id)
		{
			ItemData item = Create<ItemData>();
			item.ID = id;
			return item;
		}

		private T Create<T>() where T : ScriptableObject
		{
			T asset = ScriptableObject.CreateInstance<T>();
			created.Add(asset);
			return asset;
		}
	}
}

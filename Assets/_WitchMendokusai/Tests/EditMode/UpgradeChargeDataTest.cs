using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	public class UpgradeChargeDataTest
	{
		private const string UPGRADE_FOLDER = "Assets/_WitchMendokusai/Domain/Upgrade/ScriptableObject";
		private const string THEME_PATH = "Assets/_WitchMendokusai/Domain/UI/Survival/SurvivalUITheme.asset";

		private static readonly UpgradeType[] CHARGE_TYPES = { UpgradeType.RerollCharge, UpgradeType.SkipCharge, UpgradeType.BanCharge };

		private static List<UpgradeData> AllUpgrades() => AssetDatabase.FindAssets("t:" + nameof(UpgradeData), new[] { UPGRADE_FOLDER })
			.Select(guid => AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guid)))
			.ToList();

		private static int PolynomialPrice(int level) => 10 * level * level + 30;

		[Test]
		public void Charge_upgrades_use_polynomial_prices_and_add_one_per_level()
		{
			Dictionary<int, UpgradeData> upgrades = AllUpgrades().ToDictionary(upgrade => upgrade.ID);

			foreach (UpgradeType type in CHARGE_TYPES)
			{
				UpgradeData upgrade = upgrades[(int)type];

				Assert.AreEqual(type, upgrade.Type);
				Assert.AreEqual(UnitStatType.NONE, upgrade.UnitStatType);
				Assert.AreEqual(UpgradeCategory.Choice, upgrade.Category);
				for (int level = 1; level <= upgrade.MaxLevel; level++)
				{
					Assert.AreEqual(PolynomialPrice(level), upgrade.PricePerLevel[level - 1], upgrade.name);
					Assert.AreEqual(1f, upgrade.ValuePerLevel[level - 1], upgrade.name);
				}
			}
		}

		[Test]
		public void Upgrade_ids_match_their_type()
		{
			foreach (UpgradeData upgrade in AllUpgrades())
				Assert.AreEqual((int)upgrade.Type, upgrade.ID, upgrade.name);
		}

		[TestCase(UpgradeType.AttackPower, "0%", "+3%")]
		[TestCase(UpgradeType.HPMax, "0", "+2")]
		[TestCase(UpgradeType.CooldownReduction, "0%", "-1%")]
		[TestCase(UpgradeType.Knockback, "0%", "+10%")]
		[TestCase(UpgradeType.MoveSpeed, "0칸", "+0.1칸")]
		[TestCase(UpgradeType.InvincibilityTime, "0초", "+0.1초")]
		[TestCase(UpgradeType.Revive, "0회", "+1회")]
		public void Value_text_has_sign_and_unit(UpgradeType type, string atZero, string atOne)
		{
			UpgradeData upgrade = AllUpgrades().First(candidate => candidate.Type == type);

			Assert.AreEqual(atZero, upgrade.ValueTextAt(0));
			Assert.AreEqual(atOne, upgrade.ValueTextAt(1));
		}

		[Test]
		public void Theme_has_style_for_every_category()
		{
			SurvivalUITheme theme = AssetDatabase.LoadAssetAtPath<SurvivalUITheme>(THEME_PATH);

			foreach (UpgradeCategory category in System.Enum.GetValues(typeof(UpgradeCategory)))
				Assert.AreEqual(category, theme.Style(category).Category);
		}
	}
}

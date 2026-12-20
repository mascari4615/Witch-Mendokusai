using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace WitchMendokusai.Tests
{
	/// <summary>실제로 쓰는 리그 자산이 경기를 끝까지 치를 수 있는지</summary>
	public class LeagueShippedSettingsTests
	{
		private const string SETTINGS_PATH = "Assets/_WitchMendokusai/Domain/Arena/League/LeagueSettings.asset";

		[Test]
		public void Shipped_match_ends_with_a_winner()
		{
			LeagueMatchRecord record = LeagueSimulator.Run(LoadSettings().CreateSetup());

			TestContext.WriteLine($"outcome {record.Outcome}, actions {record.ActionCount}, events {record.Events.Count}");
			Assert.That(record.Outcome, Is.Not.EqualTo(LeagueOutcome.Draw));
		}

		[Test]
		public void Every_fighter_has_a_model_and_a_unique_key()
		{
			LeagueSettingsSO settings = LoadSettings();
			LeagueFighterSO[] fighters = settings.Home.Members.Concat(settings.Away.Members).Select(member => member.Source).ToArray();
			string[] models = PlayerAvatarModels.Load().Entries.Where(entry => entry.Prefab != null).Select(entry => entry.Id).ToArray();

			Assert.That(fighters.Select(fighter => fighter.Key), Is.Unique);
			Assert.That(fighters.Select(fighter => fighter.AvatarModelId), Is.SubsetOf(models));
		}

		[Test]
		public void Stage_and_hud_references_are_filled()
		{
			LeagueSettingsSO settings = LoadSettings();

			Assert.That(settings.Stage.FloorPrefab, Is.Not.Null);
			Assert.That(settings.Stage.HitEffect, Is.Not.Null);
			Assert.That(settings.Stage.SupportEffect, Is.Not.Null);
			Assert.That(settings.Hud.Styles, Is.Not.Empty.And.All.Not.Null);
			Assert.That(settings.Stage.LandingSeconds, Is.LessThan(settings.Stage.ActionSeconds));
		}

		private static LeagueSettingsSO LoadSettings()
		{
			LeagueSettingsSO settings = AssetDatabase.LoadAssetAtPath<LeagueSettingsSO>(SETTINGS_PATH);
			Assert.That(settings, Is.Not.Null);
			return settings;
		}
	}
}

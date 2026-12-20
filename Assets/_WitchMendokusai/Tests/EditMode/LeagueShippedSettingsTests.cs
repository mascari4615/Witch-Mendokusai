using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	/// <summary>실제로 쓰는 리그 자산이 경기를 끝까지 치를 수 있는지</summary>
	public class LeagueShippedSettingsTests
	{
		private const string SETTINGS_PATH = "Assets/_WitchMendokusai/Domain/Arena/League/LeagueSettings.asset";

		[Test]
		public void Club_can_play_two_full_seasons()
		{
			LeagueCatalog catalog = LoadSettings().CreateCatalog();
			LeagueClub club = new(catalog, LeagueClub.CreateState(catalog), string.Empty);
			int matchCount = 0;
			while (club.State.Season <= 2)
			{
				if (club.IsCompetitionOver == false)
				{
					LeagueOutcome outcome = LeagueSimulator.Run(club.CreateMatch()).Outcome;
					club.PrepareWeek();
					club.Settle(outcome);
					matchCount++;
				}
				else if (club.CanEnterUpper)
				{
					club.EnterUpper();
				}
				else
				{
					club.StartNextSeason();
				}
			}

			TestContext.WriteLine($"matches {matchCount}, funds {club.State.Funds}");
			Assert.That(LeagueClub.CanLoad(catalog, club.State), Is.True);
		}

		/// <summary>처음 팀이 손대지 않고도 지지 않으면 편성할 이유가 없고, 다 지면 막막함</summary>
		[Test]
		public void Starting_team_wins_some_and_loses_some()
		{
			LeagueCatalog catalog = LoadSettings().CreateCatalog();
			LeagueOutcome[] outcomes = catalog.RegionalOpponents.Select((_, round) =>
			{
				LeagueClubState state = LeagueClub.CreateState(catalog);
				state.Round = round;
				return LeagueSimulator.Run(new LeagueClub(catalog, state, string.Empty).CreateMatch()).Outcome;
			}).ToArray();

			TestContext.WriteLine(string.Join(", ", outcomes));
			Assert.That(outcomes, Does.Contain(LeagueOutcome.HomeWin).And.Contains(LeagueOutcome.AwayWin));
		}

		[Test]
		public void Every_role_has_enough_scout_candidates()
		{
			LeagueSettingsSO settings = LoadSettings();
			LeagueCatalog catalog = settings.CreateCatalog();
			LeagueClub club = new(catalog, LeagueClub.CreateState(catalog), string.Empty);

			Assert.That(System.Enum.GetValues(typeof(LeagueRole)).Cast<LeagueRole>().All(club.CanScout), Is.True);
		}

		[Test]
		public void Every_fighter_has_a_model_and_a_unique_key()
		{
			LeagueSettingsSO settings = LoadSettings();
			string[] models = PlayerAvatarModels.Load().Entries.Where(entry => entry.Prefab != null).Select(entry => entry.Id).ToArray();

			Assert.That(settings.Fighters.Select(fighter => fighter.Key), Is.Unique);
			Assert.That(settings.Fighters.Select(fighter => fighter.AvatarModelId).Distinct(), Is.SubsetOf(models));
		}

		/// <summary>얼굴 촬영이 머리 뼈를 보고 자리를 잡음</summary>
		[Test]
		public void Every_fighter_model_has_a_head_to_photograph()
		{
			foreach (string modelId in LoadSettings().Fighters.Select(fighter => fighter.AvatarModelId).Distinct())
			{
				PlayerAvatarModels.Entry entry = LeagueFighterModel.Find(modelId);
				Transform model = entry.Prefab.transform;

				Assert.That(AvatarHeadSocket.Find(model, model.GetComponent<Animator>(), entry.HeadBoneName, out string reason), Is.Not.Null, $"{modelId}: {reason}");
			}
		}

		[Test]
		public void Club_survives_a_save_round_trip()
		{
			LeagueCatalog catalog = LoadSettings().CreateCatalog();
			LeagueClub club = new(catalog, LeagueClub.CreateState(catalog), string.Empty);
			club.SetFocus(club.State.Roster[0].FighterKey, LeagueTrainingFocus.Attack);
			club.SendScout(LeagueRole.Healer);
			club.PrepareWeek();
			club.SavePlan("a");
			ArenaSaveSlice saved = new();
			saved.League.Club = club.State;
			saved.League.SetAsideClubs.Add(LeagueClub.CreateState(catalog));
			ArenaSaveSlice loaded = new();

			loaded.Restore(saved.Capture());

			Assert.That(loaded.Capture(), Is.EqualTo(saved.Capture()));
			Assert.That(LeagueClub.CanLoad(catalog, loaded.League.Club), Is.True);
			Assert.That(loaded.League.Club.Roster[0].Training.Attack, Is.EqualTo(club.State.Roster[0].Training.Attack).And.GreaterThan(0));
			Assert.That(loaded.League.SetAsideClubs.Count, Is.EqualTo(1));
		}

		[Test]
		public void Stage_and_hud_references_are_filled()
		{
			LeagueSettingsSO settings = LoadSettings();

			Assert.That(settings.Stage.FloorPrefab, Is.Not.Null);
			Assert.That(settings.Stage.HomeMarker, Is.Not.Null);
			Assert.That(settings.Stage.AwayMarker, Is.Not.Null.And.Not.EqualTo(settings.Stage.HomeMarker));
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

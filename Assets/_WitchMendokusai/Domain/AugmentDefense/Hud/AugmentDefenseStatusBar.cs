using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>위쪽 줄과 왼쪽 줄. 결계와 골드, 라운드 진행, 속성 시너지, 다음 적, 모은 증강</summary>
	public sealed class AugmentDefenseStatusBar
	{
		private sealed class Synergy
		{
			public AugmentDefenseSynergyDefinition Definition;
			public VisualElement Root;
			public Label Count;
		}

		private readonly AugmentDefenseHudContext context;
		private readonly Label lives;
		private readonly Label gold;
		private readonly Label round;
		private readonly VisualElement progress;
		private readonly VisualElement enemiesRow;
		private readonly Label enemies;
		private readonly VisualElement augmentTray;
		private readonly Label deployed;
		private readonly Synergy[] synergies;
		private readonly VisualElement nextEnemy;
		private readonly VisualElement nextPortraits;
		private int shownAugments;
		private int shownNextWave = -1;

		public AugmentDefenseStatusBar(VisualElement parent, AugmentDefenseHudContext context)
		{
			this.context = context;
			VisualElement top = AugmentDefenseHudKit.Box(parent, "ad-top");

			VisualElement resources = AugmentDefenseHudKit.Panel(AugmentDefenseHudKit.Box(top, "ad-top__side"), "ad-resources");
			VisualElement livesChip = AugmentDefenseHudKit.Box(resources, "ad-chip");
			AugmentDefenseHudKit.Icon(livesChip, "heart").AddToClassList("ad-icon--life");
			lives = AugmentDefenseHudKit.Text(livesChip, "ad-chip__number");
			VisualElement goldChip = AugmentDefenseHudKit.Box(resources, "ad-chip");
			AugmentDefenseHudKit.Icon(goldChip, "coin").AddToClassList("ad-icon--gold");
			gold = AugmentDefenseHudKit.Text(goldChip, "ad-chip__number");
			context.Card.Attach(livesChip, () => new AugmentDefenseInfoCard.Content { Title = "결계", Description = "적이 끝까지 가면 줄고, 0이 되면 끝남" });
			context.Card.Attach(goldChip, () => new AugmentDefenseInfoCard.Content { Title = "골드", Description = "영입과 새로고침에 씀" });

			VisualElement center = AugmentDefenseHudKit.Panel(top, "ad-round");
			round = AugmentDefenseHudKit.Text(center, "ad-round__number");
			progress = AugmentDefenseHudKit.Box(AugmentDefenseHudKit.Box(center, "ad-round__track"), "ad-round__fill");
			enemiesRow = AugmentDefenseHudKit.Box(center, "ad-round__enemies");
			AugmentDefenseHudKit.Icon(enemiesRow, "enemy").AddToClassList("ad-icon--small");
			enemies = AugmentDefenseHudKit.Text(enemiesRow, "ad-round__left");

			VisualElement right = AugmentDefenseHudKit.Box(top, "ad-top__side");
			right.AddToClassList("ad-top__side--right");
			augmentTray = AugmentDefenseHudKit.Box(right, "ad-augments");
			AugmentDefenseHudKit.IconButton(right, "menu", context.OpenMenu);

			VisualElement column = AugmentDefenseHudKit.Box(parent, "ad-left");
			VisualElement people = AugmentDefenseHudKit.Panel(column, "ad-left__item");
			AugmentDefenseHudKit.Icon(people, "people");
			deployed = AugmentDefenseHudKit.Text(people, "ad-left__number");
			context.Card.Attach(people, () => new AugmentDefenseInfoCard.Content { Title = "배치한 유닛" });
			synergies = Array.ConvertAll(context.Settings.Families.ToArray(), look => AddSynergy(column, look.Family));
			nextEnemy = AugmentDefenseHudKit.Panel(column, "ad-left__item");
			nextPortraits = AugmentDefenseHudKit.Box(nextEnemy, "ad-next");
			context.Card.Attach(nextEnemy, DescribeNextWave);
		}

		public void Refresh()
		{
			AugmentDefenseRun run = context.Run;
			AugmentDefenseBattle battle = run.Battle;
			bool isWave = run.Phase == AugmentDefensePhase.Wave;
			lives.text = run.Lives.ToString();
			lives.EnableInClassList("ad-chip__number--danger", run.Lives * 4 <= run.Content.Rules.MaxLives);
			gold.text = run.Gold.ToString();
			round.text = $"{(run.Phase == AugmentDefensePhase.Build ? run.Wave + 1 : run.Wave)} / {run.FinalWave}";

			int left = battle.Total - battle.Spawned + battle.Enemies.Count;
			float ratio = isWave && battle.Total > 0 ? 1f - (left / (float)battle.Total) : 0f;
			progress.style.width = Length.Percent(ratio * 100f);
			enemiesRow.style.visibility = isWave ? Visibility.Visible : Visibility.Hidden;
			enemies.text = left.ToString();

			deployed.text = run.Board.Units.Count.ToString();
			foreach (Synergy synergy in synergies)
				RefreshSynergy(run, synergy);
			RefreshNextWave(run, isWave);

			for (; shownAugments < run.Augments.Count; shownAugments++)
			{
				AugmentDefenseAugmentDefinition augment = run.Augments[shownAugments];
				VisualElement art = AugmentDefenseHudKit.AugmentArt(augmentTray, augment.Kind);
				context.Card.Attach(art, () => new AugmentDefenseInfoCard.Content { Title = augment.Name, Note = augment.Tag, Description = augment.Description });
			}
		}

		private Synergy AddSynergy(VisualElement column, AugmentDefenseFamily family)
		{
			Synergy synergy = new()
			{
				Definition = context.Run.Content.Synergy(family),
				Root = AugmentDefenseHudKit.Panel(column, "ad-left__item"),
			};
			VisualElement icon = AugmentDefenseHudKit.Icon(synergy.Root, AugmentDefenseHudKit.FamilyIcon(family));
			icon.style.unityBackgroundImageTintColor = context.Settings.Family(family);
			synergy.Count = AugmentDefenseHudKit.Text(synergy.Root, "ad-left__number");
			context.Card.Attach(synergy.Root, () => new AugmentDefenseInfoCard.Content
			{
				Title = synergy.Definition.Name,
				Note = $"서로 다른 {context.Run.Board.DistinctCount(family)}명",
				Description = synergy.Definition.Description,
			});
			return synergy;
		}

		private static void RefreshSynergy(AugmentDefenseRun run, Synergy synergy)
		{
			int count = run.Board.DistinctCount(synergy.Definition.Family);
			int tier = run.Board.SynergyTier(synergy.Definition.Family);
			int goal = tier == 0 ? synergy.Definition.FirstCount : synergy.Definition.SecondCount;
			synergy.Count.text = $"{count}/{goal}";
			synergy.Root.EnableInClassList("ad-left__item--on", tier > 0);
			synergy.Root.EnableInClassList("ad-left__item--full", tier > 1);
		}

		private void RefreshNextWave(AugmentDefenseRun run, bool isWave)
		{
			bool hasNext = isWave == false && run.Wave < run.FinalWave;
			AugmentDefenseHudKit.Show(nextEnemy, hasNext);
			if (hasNext == false || shownNextWave == run.Wave + 1)
				return;
			shownNextWave = run.Wave + 1;
			nextPortraits.Clear();
			foreach (AugmentDefenseEnemyKind kind in KindsIn(run, shownNextWave).Keys)
			{
				VisualElement portrait = AugmentDefenseHudKit.Box(nextPortraits, "ad-next__portrait");
				portrait.style.backgroundImage = new StyleBackground(context.Settings.Enemy(kind).Sprite);
			}
		}

		private AugmentDefenseInfoCard.Content DescribeNextWave()
		{
			System.Text.StringBuilder text = new();
			foreach (System.Collections.Generic.KeyValuePair<AugmentDefenseEnemyKind, int> pair in KindsIn(context.Run, shownNextWave))
				text.Append(text.Length > 0 ? ", " : "").Append(EnemyName(pair.Key)).Append(' ').Append(pair.Value);
			return new AugmentDefenseInfoCard.Content { Title = "다음에 오는 적", Description = text.ToString() };
		}

		private static System.Collections.Generic.SortedDictionary<AugmentDefenseEnemyKind, int> KindsIn(AugmentDefenseRun run, int wave)
		{
			System.Collections.Generic.SortedDictionary<AugmentDefenseEnemyKind, int> kinds = new();
			for (int i = 0; i < run.Battle.WaveSize(wave); i++)
			{
				AugmentDefenseEnemyKind kind = run.Battle.KindAt(wave, i);
				kinds.TryGetValue(kind, out int count);
				kinds[kind] = count + 1;
			}
			return kinds;
		}

		private static string EnemyName(AugmentDefenseEnemyKind kind) => kind switch
		{
			AugmentDefenseEnemyKind.Fast => "빠른 적",
			AugmentDefenseEnemyKind.Armored => "중갑",
			AugmentDefenseEnemyKind.Boss => "보스",
			_ => "보통",
		};
	}
}

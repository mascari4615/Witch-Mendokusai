using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>
	/// 증강 타워 디펜스 한 판. 화면은 여기 공개된 값을 읽고 여기 명령만 부름
	/// 국면 (준비, 전투, 보상, 증강, 끝) 과 영입, 배치, 합성의 허락을 쥠. 싸움은 <see cref="AugmentDefenseBattle"/>
	/// </summary>
	public sealed class AugmentDefenseRun
	{
		private readonly AugmentDefenseRandom random;
		private readonly AugmentDefenseLedger ledger;
		private List<AugmentDefenseReward> rewards = new();
		private List<AugmentDefenseAugmentDefinition> augmentChoices = new();

		// 아직 안 놓은 유닛이 어디서 왔나. 취소하면 그 자리로 되돌림
		private int pendingShopIndex;
		private List<AugmentDefenseReward> pendingRewards;

		private int killsAtStart;
		private int livesAtStart;
		private double timeAtStart;

		public AugmentDefenseRun(AugmentDefenseContent content, int seed)
		{
			Content = content;
			Seed = seed;
			random = new AugmentDefenseRandom(seed);
			ledger = new AugmentDefenseLedger(content);
			Field = new AugmentDefenseField(content.Field);
			Board = new AugmentDefenseBoard(content, Field);
			Shop = new AugmentDefenseShop(content, random);
			Battle = new AugmentDefenseBattle(content, Field, Board, ledger);
		}

		public AugmentDefenseContent Content { get; }
		public int Seed { get; }
		public AugmentDefenseField Field { get; }
		public AugmentDefenseBoard Board { get; }
		public AugmentDefenseShop Shop { get; }
		public AugmentDefenseBattle Battle { get; }

		public AugmentDefensePhase Phase { get; private set; } = AugmentDefensePhase.Build;
		public int Wave { get; private set; }
		public int FinalWave => Content.Rules.Waves.Count;
		public int Gold => ledger.Gold;
		public int Lives => ledger.Lives;
		public int Kills => ledger.Kills;
		public int RepositionsLeft { get; private set; }
		public bool IsOver => Phase == AugmentDefensePhase.Won || Phase == AugmentDefensePhase.Lost;

		/// <summary>영입했지만 아직 안 놓은 유닛. 없으면 null</summary>
		public AugmentDefenseUnit Pending { get; private set; }
		public IReadOnlyList<AugmentDefenseReward> Rewards => rewards;
		public IReadOnlyList<AugmentDefenseAugmentDefinition> AugmentChoices => augmentChoices;
		public IReadOnlyList<AugmentDefenseAugmentDefinition> Augments => ledger.Augments;
		public AugmentDefenseRoundResult LastRound { get; private set; }

		public bool CanStart => Phase == AugmentDefensePhase.Build && Pending == null && Board.Units.Count > 0 && Wave < FinalWave;
		public bool CanReroll => Phase == AugmentDefensePhase.Build && Pending == null && Gold >= Content.Rules.RerollCost;

		public bool CanBuy(int index)
		{
			if (Phase != AugmentDefensePhase.Build || Pending != null)
				return false;
			AugmentDefenseUnitDefinition offer = Shop.Offers[index];
			return offer != null && Gold >= offer.Cost;
		}

		public bool TryReroll()
		{
			if (CanReroll == false)
				return false;
			ledger.Gold -= Content.Rules.RerollCost;
			Shop.Refresh();
			return true;
		}

		public void ToggleShopLock()
		{
			if (Phase == AugmentDefensePhase.Build)
				Shop.IsLocked = Shop.IsLocked == false;
		}

		public bool TryBuy(int index)
		{
			if (CanBuy(index) == false)
				return false;
			AugmentDefenseUnitDefinition offer = Shop.Take(index);
			ledger.Gold -= offer.Cost;
			Pending = new AugmentDefenseUnit(ledger.NextId(), offer, offer.Cost);
			pendingShopIndex = index;
			pendingRewards = null;
			return true;
		}

		/// <summary>안 놓은 유닛을 무름. 골드와 상점 칸, 또는 보상 선택이 그대로 돌아옴</summary>
		public bool TryCancelPending()
		{
			if (Pending == null)
				return false;
			if (pendingRewards != null)
			{
				rewards = pendingRewards;
				Phase = AugmentDefensePhase.Reward;
			}
			else
			{
				ledger.Gold += Pending.Spent;
				Shop.PutBack(pendingShopIndex, Pending.Definition);
			}
			Pending = null;
			return true;
		}

		public AugmentDefenseUnit FindUnit(int id) => Pending != null && Pending.Id == id ? Pending : Board.FindUnit(id);

		public bool CanMerge(int sourceId, int targetId)
		{
			if (Phase != AugmentDefensePhase.Build || sourceId == targetId)
				return false;
			AugmentDefenseUnit source = FindUnit(sourceId);
			AugmentDefenseUnit target = FindUnit(targetId);
			return source != null && target != null && source.Definition == target.Definition
				&& source.Level == target.Level && source.Level < Content.Rules.MaxLevel;
		}

		/// <summary>source 를 target 에 합침. 남는 쪽은 target 이고 자리와 방향도 그대로</summary>
		public bool TryMerge(int sourceId, int targetId)
		{
			if (CanMerge(sourceId, targetId) == false)
				return false;
			AugmentDefenseUnit source = FindUnit(sourceId);
			AugmentDefenseUnit target = FindUnit(targetId);
			target.Level++;
			target.Spent += source.Spent;
			if (source == Pending)
				Pending = null;
			else
				Board.Remove(source);
			return true;
		}

		public AugmentDefensePlan PlanFor(AugmentDefenseUnitDefinition unit, double x, double y, int rotation) =>
			AugmentDefensePlan.Create(Field, unit.Cells, x, y, rotation);

		public AugmentDefensePlan PlanFor(AugmentDefenseTerrainDefinition terrain, double x, double y, int rotation) =>
			AugmentDefensePlan.Create(Field, terrain.Cells, x, y, rotation);

		public AugmentDefensePlacementFailure JudgeUnit(int id, double x, double y, int rotation)
		{
			bool isPlaced = Board.FindUnit(id) != null;
			if (Phase != AugmentDefensePhase.Build)
			{
				if (Phase != AugmentDefensePhase.Wave || isPlaced == false)
					return AugmentDefensePlacementFailure.NotBuildPhase;
				if (RepositionsLeft < 1)
					return AugmentDefensePlacementFailure.RepositionUsed;
			}
			AugmentDefenseUnit unit = FindUnit(id);
			if (unit == null)
				return AugmentDefensePlacementFailure.UnknownPiece;
			return Board.JudgeUnit(PlanFor(unit.Definition, x, y, rotation), id);
		}

		/// <summary>새로 놓거나 옮김. 전투 중에는 이미 놓인 유닛만, 정해진 횟수만</summary>
		public bool TryPlaceUnit(int id, double x, double y, int rotation)
		{
			if (JudgeUnit(id, x, y, rotation) != AugmentDefensePlacementFailure.None)
				return false;
			AugmentDefenseUnit unit = FindUnit(id);
			unit.Plan = PlanFor(unit.Definition, x, y, rotation);
			if (unit == Pending)
			{
				Board.Add(unit);
				Pending = null;
			}
			if (Phase == AugmentDefensePhase.Wave)
				RepositionsLeft--;
			return true;
		}

		public int SellPrice(AugmentDefenseUnit unit) => Math.Max(1, (int)Math.Floor(unit.Spent * Content.Rules.SellRatio));

		public bool TrySell(int id)
		{
			AugmentDefenseUnit unit = Board.FindUnit(id);
			if (Phase != AugmentDefensePhase.Build || unit == null)
				return false;
			ledger.Gold += SellPrice(unit);
			Board.Remove(unit);
			return true;
		}

		public AugmentDefensePlacementFailure JudgeTerrain(AugmentDefenseTerrainDefinition terrain, double x, double y, int rotation)
		{
			if (Phase != AugmentDefensePhase.Build)
				return AugmentDefensePlacementFailure.NotBuildPhase;
			return Board.JudgeTerrain(PlanFor(terrain, x, y, rotation), terrain);
		}

		public bool TryPlaceTerrain(AugmentDefenseTerrainDefinition terrain, double x, double y, int rotation)
		{
			if (JudgeTerrain(terrain, x, y, rotation) != AugmentDefensePlacementFailure.None)
				return false;
			Board.Add(new AugmentDefenseTerrain(ledger.NextId(), terrain, PlanFor(terrain, x, y, rotation)));
			return true;
		}

		public bool TryRemoveTerrain(int id) => Phase == AugmentDefensePhase.Build && Board.TryRemoveTerrain(id);

		public bool TryStartWave()
		{
			if (CanStart == false)
				return false;
			Wave++;
			Phase = AugmentDefensePhase.Wave;
			RepositionsLeft = Content.Rules.RepositionsPerWave;
			killsAtStart = Kills;
			livesAtStart = Lives;
			timeAtStart = Battle.Time;
			Battle.Begin(Wave);
			return true;
		}

		public void Step(double deltaTime)
		{
			if (Phase != AugmentDefensePhase.Wave)
				return;
			Battle.Step(deltaTime);
			if (Lives <= 0)
			{
				RecordRound();
				Phase = AugmentDefensePhase.Lost;
				return;
			}
			if (Battle.IsCleared)
				ClearWave();
		}

		public bool TryChooseAugment(AugmentDefenseAugmentKind kind)
		{
			AugmentDefenseAugmentDefinition choice = augmentChoices.Find(augment => augment.Kind == kind);
			if (Phase != AugmentDefensePhase.Augment || choice == null)
				return false;
			ledger.Take(choice);
			augmentChoices = new List<AugmentDefenseAugmentDefinition>();
			Phase = AugmentDefensePhase.Build;
			return true;
		}

		public bool TryChooseReward(int index)
		{
			if (Phase != AugmentDefensePhase.Reward || index < 0 || index >= rewards.Count)
				return false;
			AugmentDefenseReward reward = rewards[index];
			if (reward.Unit != null)
			{
				Pending = new AugmentDefenseUnit(ledger.NextId(), reward.Unit, 0);
				pendingRewards = rewards;
			}
			ledger.Gold += reward.Gold;
			rewards = new List<AugmentDefenseReward>();
			Phase = AugmentDefensePhase.Build;
			return true;
		}

		private void ClearWave()
		{
			RecordRound();
			Battle.End();
			ledger.Gold += Content.Rules.WaveIncome + Interest();
			if (Wave == FinalWave)
			{
				Phase = AugmentDefensePhase.Won;
				return;
			}

			if (Shop.IsLocked == false)
				Shop.Refresh();
			Phase = Content.Rules.Waves[Wave - 1].After;
			if (Phase == AugmentDefensePhase.Augment)
				augmentChoices = RollAugments();
			if (Phase == AugmentDefensePhase.Reward)
				rewards = RollRewards();
		}

		private int Interest()
		{
			AugmentDefenseAugmentDefinition interest = ledger.Find(AugmentDefenseAugmentKind.Interest);
			return interest == null ? 0 : Math.Min(interest.Cap, Gold / interest.Every);
		}

		private void RecordRound()
		{
			List<AugmentDefenseUnitResult> units = new();
			foreach (AugmentDefenseUnit unit in Board.Units)
				units.Add(new AugmentDefenseUnitResult(unit.Definition, unit.RoundDamage, unit.RoundKills));
			LastRound = new AugmentDefenseRoundResult(Wave, Kills - killsAtStart, Battle.Leaks, livesAtStart - Lives, Battle.Time - timeAtStart, units);
		}

		private List<AugmentDefenseAugmentDefinition> RollAugments()
		{
			List<AugmentDefenseAugmentDefinition> pool = Content.Augments.FindAll(augment => ledger.Has(augment.Kind) == false);
			for (int i = pool.Count - 1; i > 0; i--)
			{
				int other = random.Next(i + 1);
				(pool[i], pool[other]) = (pool[other], pool[i]);
			}
			return pool.GetRange(0, Math.Min(Content.Rules.AugmentChoiceCount, pool.Count));
		}

		/// <summary>첫 유닛은 지금 편성의 속성을 잇는 새 얼굴, 나머지는 아무나. 끝은 골드</summary>
		private List<AugmentDefenseReward> RollRewards()
		{
			List<AugmentDefenseUnitDefinition> pool = new(Content.Units);
			List<AugmentDefenseUnitDefinition> partners = pool.FindAll(IsPartner);
			List<AugmentDefenseReward> rolled = new();
			for (int i = 0; i < Content.Rules.RewardUnitCount; i++)
			{
				List<AugmentDefenseUnitDefinition> source = i == 0 && partners.Count > 0 ? partners : pool;
				AugmentDefenseUnitDefinition picked = source[random.Next(source.Count)];
				pool.Remove(picked);
				rolled.Add(new AugmentDefenseReward(picked, 0));
			}
			rolled.Add(new AugmentDefenseReward(null, Content.Rules.RewardGold));
			return rolled;
		}

		private bool IsPartner(AugmentDefenseUnitDefinition candidate)
		{
			bool sharesFamily = false;
			foreach (AugmentDefenseUnit unit in Board.Units)
			{
				if (unit.Definition == candidate)
					return false;
				if (unit.Definition.Family == candidate.Family)
					sharesFamily = true;
			}
			return sharesFamily;
		}
	}
}

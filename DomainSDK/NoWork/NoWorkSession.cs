using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>
	/// 한 판을 만지는 손. 시간과 조작을 받아 <see cref="NoWorkState"/> 를 고치고 일어난 일을 알림.
	/// Phase 가 Playing 이 아니면 (이사 고르기, 알람) 시간도 조작도 안 받음
	/// </summary>
	public sealed class NoWorkSession
	{
		private readonly NoWorkRandom random;
		private readonly NoWorkJobs jobs;
		private readonly NoWorkParcels parcels;

		public NoWorkSession(NoWorkContent content, NoWorkState state, NoWorkRandom random)
		{
			this.random = random;
			Content = content;
			State = state;
			Format = new NoWorkFormat(content);
			Formulas = new NoWorkFormulas(content, state);
			Shop = new NoWorkShop(content, state, Formulas, Format);
			Captions = new NoWorkCaptions(content, state, Formulas, Shop, Format);
			jobs = new NoWorkJobs(content, state, random, Formulas, Format, Raise);
			parcels = new NoWorkParcels(content, state, random, Formulas, Format, jobs, Raise);
		}

		public event Action<NoWorkNotice> Noticed = delegate { };

		public NoWorkContent Content { get; }
		public NoWorkState State { get; }
		public NoWorkFormulas Formulas { get; }
		public NoWorkShop Shop { get; }
		public NoWorkFormat Format { get; }
		public NoWorkCaptions Captions { get; }

		public bool IsPlaying => State.Phase == NoWorkPhase.Playing;
		/// <summary>룰렛의 돌려와 챙겨를 누를 수 있음</summary>
		public bool CanSpin => IsPlaying && parcels.IsRouletteWaiting;

		private NoWorkRules Rules => Content.Rules;

		/// <summary>실제로 흐른 시간. 잘게 나눠 화면 속도와 결과를 떼어 놓음</summary>
		public void Advance(double seconds)
		{
			double left = Math.Min(seconds, Rules.LongestAdvance);
			while (left > 0 && IsPlaying)
			{
				Step(Math.Min(left, Rules.MaxStep));
				left -= Rules.MaxStep;
			}
		}

		/// <summary>빨리</summary>
		public bool Tap()
		{
			if (IsPlaying == false)
				return false;
			State.Taps++;
			State.Combo++;
			State.ComboLeft = Rules.Tap.ComboSeconds;
			bool isCritical = random.Next() < Formulas.CriticalChance;
			double hours = Formulas.HoursPerTap * (isCritical ? Formulas.CriticalMultiplier : 1);
			State.Days += hours / Rules.HoursPerDay;
			Raise(new NoWorkNotice(NoWorkNoticeKind.Tapped, amount: hours, isBig: isCritical));

			HeatUp();
			jobs.Push((Formulas.IsFever ? Rules.Tap.FeverPush : 1) * Formulas.Hands);
			return true;
		}

		public bool TryBuy(NoWorkUpgradeKind kind)
		{
			if (IsPlaying == false || Shop.CanBuy(kind) == false)
				return false;
			string text = Shop.Buy(kind);
			Raise(new NoWorkNotice(NoWorkNoticeKind.Bought, amount: State.LevelOf(kind), text: text, upgrade: kind));
			return true;
		}

		/// <summary>출시</summary>
		public bool Release(int slot)
		{
			if (IsReady(slot) == false)
				return false;
			jobs.Release(slot);
			return true;
		}

		/// <summary>한 번 더 고쳐. 배수가 붙거나 날아감</summary>
		public bool Polish(int slot)
		{
			if (IsReady(slot) == false)
				return false;
			jobs.Retry(slot);
			return true;
		}

		/// <summary>일하는 AI 에게 말을 걸었을 때 카드의 한 줄. 글은 화면이 고름</summary>
		public bool Answer(int slot, string line)
		{
			if (IsPlaying == false || slot >= State.Jobs.Count || State.Jobs[slot].Phase != NoWorkJobPhase.Working)
				return false;
			State.Jobs[slot].Line = line;
			return true;
		}

		public bool OpenParcel()
		{
			if (IsPlaying == false || State.Parcel == null)
				return false;
			parcels.Open(isByHand: true);
			return true;
		}

		public bool Spin()
		{
			if (CanSpin == false)
				return false;
			parcels.Spin();
			return true;
		}

		public bool TakePot()
		{
			if (CanSpin == false)
				return false;
			parcels.TakePot();
			return true;
		}

		/// <summary>목표를 채웠으면 능력을 펼치고 멈춤. 다음은 <see cref="ChoosePerk"/></summary>
		public bool TryStartMove()
		{
			if (IsPlaying == false || Formulas.CanMove == false)
				return false;
			State.Offers = DrawOffers();
			State.Phase = NoWorkPhase.ChoosingPerk;
			Raise(new NoWorkNotice(NoWorkNoticeKind.PerksOffered));
			return true;
		}

		/// <summary>부른 즉시 새 집. 이사 연출이 있으면 옛 방이 다 날아간 순간에 부름</summary>
		public bool ChoosePerk(NoWorkPerkKind kind)
		{
			if (State.Phase != NoWorkPhase.ChoosingPerk || State.Offers.Contains(kind) == false)
				return false;
			State.Perks[kind] = State.LevelOf(kind) + 1;
			MoveOut();
			Raise(new NoWorkNotice(NoWorkNoticeKind.Moved, amount: State.House));
			return true;
		}

		/// <summary>알람을 끄고 다시 눕기</summary>
		public bool StopAlarm()
		{
			if (State.Phase != NoWorkPhase.Alarm)
				return false;
			State.Phase = NoWorkPhase.Playing;
			Raise(new NoWorkNotice(NoWorkNoticeKind.AlarmStopped));
			return true;
		}

		private void Step(double seconds)
		{
			State.Time += seconds;
			State.Days -= seconds / Rules.SecondsPerDay * Formulas.Unit;
			State.SuperLeft = Math.Max(0, State.SuperLeft - seconds);
			parcels.StepRoulette(seconds);
			StepAutoTaps(seconds);
			parcels.StepParcel(seconds);
			CoolDown(seconds);
			jobs.Step(seconds);
			if (State.Days <= 0)
				GoToWork();
		}

		private void StepAutoTaps(double seconds)
		{
			State.AutoTapCharge += seconds * Formulas.AutoTapsPerSecond;
			while (State.AutoTapCharge >= 1)
			{
				State.AutoTapCharge--;
				double hours = Formulas.Power * Formulas.FeverMultiplier * Rules.AutoTap.PowerRatio;
				State.Days += hours / Rules.HoursPerDay;
				jobs.Push(Rules.AutoTap.Push);
				Raise(new NoWorkNotice(NoWorkNoticeKind.AutoTapped, amount: hours));
			}
		}

		private void HeatUp()
		{
			NoWorkFeverRules rules = Rules.Fever;
			if (Formulas.IsFever == false)
			{
				State.Heat++;
				if (State.Heat < Formulas.FeverTaps)
					return;
				State.Heat = 0;
				State.SuperHeat = 0;
				State.FeverLeft = Formulas.FeverSeconds;
				Raise(new NoWorkNotice(NoWorkNoticeKind.FeverStarted));
				return;
			}
			if (State.House < rules.SuperHouse || Formulas.IsSuperFever)
				return;
			State.SuperHeat++;
			if (State.SuperHeat < rules.SuperTaps)
				return;
			State.SuperHeat = 0;
			State.SuperLeft = rules.SuperSeconds;
			State.FeverLeft = Math.Max(State.FeverLeft, rules.SuperMinimumFever);
			Raise(new NoWorkNotice(NoWorkNoticeKind.SuperFeverStarted, text: Content.Texts.SuperFeverToast));
		}

		private void CoolDown(double seconds)
		{
			State.FeverLeft = Math.Max(0, State.FeverLeft - seconds);
			State.ComboLeft -= seconds;
			if (State.ComboLeft >= 0)
				return;
			State.Combo = 0;
			State.Heat = Math.Max(0, State.Heat - (seconds * Rules.Fever.CoolingPerSecond));
		}

		private void GoToWork()
		{
			State.Days = Rules.WageDays * Formulas.Unit;
			State.WorkDays++;
			State.Phase = NoWorkPhase.Alarm;
			Raise(new NoWorkNotice(NoWorkNoticeKind.AlarmRang));
		}

		private List<NoWorkPerkKind> DrawOffers()
		{
			NoWorkHouseRules rules = Rules.House;
			int count = State.House + 1 >= rules.LateOfferHouse ? rules.LateOfferCount : rules.OfferCount;
			List<NoWorkPerkKind> open = Content.Perks.Where(perk => State.LevelOf(perk.Kind) < perk.Limit).Select(perk => perk.Kind).ToList();
			List<NoWorkPerkKind> offers = new List<NoWorkPerkKind>();
			while (offers.Count < count && open.Count > 0)
			{
				int index = random.Next(open.Count);
				offers.Add(open[index]);
				open.RemoveAt(index);
			}
			return offers;
		}

		/// <summary>날과 짐은 두고 감. 능력, 고양이와 어항, 누른 횟수 같은 기록만 남음</summary>
		private void MoveOut()
		{
			State.House++;
			State.Days = Rules.StartDays * Formulas.Unit;
			foreach (NoWorkUpgradeDefinition upgrade in Content.Upgrades.Where(upgrade => upgrade.KeptOnMove == false))
				State.Upgrades.Remove(upgrade.Kind);
			State.Made = 0;
			State.Jobs.Clear();
			State.Offers.Clear();
			State.Combo = 0;
			State.Heat = 0;
			State.SuperHeat = 0;
			State.FeverLeft = 0;
			State.SuperLeft = 0;
			State.Parcel = null;
			State.Roulette = null;
			State.NextParcelIn = Rules.Parcel.AfterMoveSeconds;
			State.Phase = NoWorkPhase.Playing;
		}

		private bool IsReady(int slot) => IsPlaying && slot < State.Jobs.Count && State.Jobs[slot].Phase == NoWorkJobPhase.Ready;

		private void Raise(NoWorkNotice notice) => Noticed(notice);
	}
}

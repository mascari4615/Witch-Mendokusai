using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>AI 들이 게임을 만들고 고치고 파는 자리. 난수를 꺼내는 순서가 원본 대조의 약속</summary>
	internal sealed class NoWorkJobs
	{
		private readonly NoWorkContent content;
		private readonly NoWorkState state;
		private readonly NoWorkRandom random;
		private readonly NoWorkFormulas formulas;
		private readonly NoWorkFormat format;
		private readonly Action<NoWorkNotice> raise;

		public NoWorkJobs(NoWorkContent content, NoWorkState state, NoWorkRandom random, NoWorkFormulas formulas, NoWorkFormat format, Action<NoWorkNotice> raise)
		{
			this.content = content;
			this.state = state;
			this.random = random;
			this.formulas = formulas;
			this.format = format;
			this.raise = raise;
		}

		private NoWorkRules Rules => content.Rules;

		public void Step(double seconds)
		{
			while (state.Jobs.Count < formulas.Slots)
				state.Jobs.Add(Create());
			for (int slot = 0; slot < state.Jobs.Count; slot++)
			{
				NoWorkJob job = state.Jobs[slot];
				job.Time += seconds;
				switch (job.Phase)
				{
					case NoWorkJobPhase.Working:
						Work(slot, job);
						break;
					case NoWorkJobPhase.Ready:
						if (job.Time >= Rules.Release.AutoSeconds)
							Release(slot);
						break;
					case NoWorkJobPhase.Retrying:
						if (job.Time >= Rules.Retry.Seconds)
							FinishRetry(slot, job);
						break;
					default:
						if (job.Time >= (job.Phase == NoWorkJobPhase.Lost ? Rules.Job.LostSeconds : Rules.Job.SoldSeconds))
							state.Jobs[slot] = CreateAfter(job);
						break;
				}
			}
		}

		/// <summary>누를 때마다 모든 AI 를 재촉. 결과를 보는 중이면 다음 게임이 빨라짐</summary>
		public void Push(double strength)
		{
			NoWorkJobRules rules = Rules.Job;
			for (int slot = 0; slot < state.Jobs.Count; slot++)
			{
				NoWorkJob job = state.Jobs[slot];
				if (job.Phase == NoWorkJobPhase.Working)
					job.Time += rules.PushWorking * strength;
				else if (job.Phase == NoWorkJobPhase.Ready)
					Polish(slot, job, strength);
				else if (job.Phase == NoWorkJobPhase.Retrying)
					job.Time += rules.PushRolling;
				else
					job.Time += job.Time < rules.ResultEarlySeconds ? rules.PushResultEarly : rules.PushResult;
			}
		}

		public void Release(int slot)
		{
			NoWorkJob job = state.Jobs[slot];
			NoWorkReleaseRules rules = Rules.Release;
			double drawn = random.Next();
			double factor = rules.Outcomes.First(outcome => drawn < outcome.Below).Factor;
			job.Gain = Math.Max(1, NoWorkFormat.Round(job.BaseDays * job.Multiplier * factor * (1 + state.LevelOf(NoWorkPerkKind.SellTwice))));
			state.Days += job.Gain;
			state.Made++;
			state.Sold++;
			state.Best = Math.Max(state.Best, job.Gain);

			if (state.House >= rules.SequelHouse && random.Next() < formulas.SequelChance)
				job.HasSequel = true;
			FinishOthers(job);

			job.IsBig = factor >= rules.BigFactor || job.Multiplier >= rules.BigMultiplier;
			bool isBad = factor < rules.BadFactor && job.Multiplier < rules.BadMultiplierLimit;
			job.Line = random.Pick(job.IsBig ? content.Lines.Hit : isBad ? content.Lines.Bad : content.Lines.Fine);
			Enter(job, NoWorkJobPhase.Sold);
			raise(new NoWorkNotice(NoWorkNoticeKind.JobSold, slot, job.Gain, job.IsBig));
		}

		public void Retry(int slot)
		{
			NoWorkJob job = state.Jobs[slot];
			Enter(job, NoWorkJobPhase.Retrying);
			job.Line = content.Lines.Retrying;
			raise(new NoWorkNotice(NoWorkNoticeKind.JobRetrying, slot));
		}

		/// <summary>만들던 것과 다 된 것 모두에 배수</summary>
		public void MultiplyUnsold(double multiplier)
		{
			foreach (NoWorkJob job in state.Jobs)
			{
				if (job.Phase == NoWorkJobPhase.Working || job.Phase == NoWorkJobPhase.Ready)
					job.Multiplier *= multiplier;
			}
		}

		private void Work(int slot, NoWorkJob job)
		{
			NoWorkJobRules rules = Rules.Job;
			if (state.LevelOf(NoWorkUpgradeKind.Cat) > 0 && job.Cat == NoWorkCatVisit.NotYet && job.Time > job.Length * rules.CatCheckRatio)
			{
				job.Cat = NoWorkCatVisit.PassedBy;
				if (random.Next() < rules.CatChance)
				{
					job.Cat = NoWorkCatVisit.Stepped;
					job.Multiplier *= rules.CatMultiplier;
					job.Line = content.Lines.CatStepped;
					raise(new NoWorkNotice(NoWorkNoticeKind.CatStepped, slot, rules.CatMultiplier));
				}
			}
			if (job.Time < job.Length)
				return;

			Enter(job, NoWorkJobPhase.Ready);
			if (job.Cat != NoWorkCatVisit.Stepped)
				job.Line = string.Format(content.Lines.Ready, job.Line);
			raise(new NoWorkNotice(NoWorkNoticeKind.JobReady, slot));
		}

		private void Polish(int slot, NoWorkJob job, double strength)
		{
			NoWorkReleaseRules rules = Rules.Release;
			double added = Math.Min(strength, rules.PolishGoal - job.Polish);
			if (added > 0)
			{
				job.Polish += added;
				job.Multiplier *= Math.Pow(rules.PolishGrowth, added);
			}
			// 고칠 틈을 주려고 다 다듬어도 잠깐은 안 팔림
			if (job.Polish >= rules.PolishGoal && job.Time >= rules.PolishMinimumSeconds)
				Release(slot);
		}

		private void FinishOthers(NoWorkJob released)
		{
			int chains = state.LevelOf(NoWorkPerkKind.ChainRelease);
			if (chains == 0)
				return;
			foreach (NoWorkJob other in state.Jobs)
			{
				if (other != released && other.Phase == NoWorkJobPhase.Working && random.Next() < Rules.Release.ChainChance * chains)
					other.Time = other.Length;
			}
		}

		private void FinishRetry(int slot, NoWorkJob job)
		{
			if (random.Next() < formulas.LoseChance(job))
			{
				Lose(slot, job);
				return;
			}
			bool isJackpot = random.Next() < formulas.JackpotChance;
			double multiplier = isJackpot ? Rules.Retry.JackpotMultiplier : Rules.Retry.Multiplier;
			job.Multiplier *= multiplier;
			job.Retries++;
			job.Polish = 0;
			Enter(job, NoWorkJobPhase.Ready);
			job.Line = isJackpot ? content.Lines.Jackpot : random.Pick(content.Lines.Improved);
			raise(new NoWorkNotice(NoWorkNoticeKind.JobImproved, slot, multiplier, isJackpot));
		}

		private void Lose(int slot, NoWorkJob job)
		{
			Enter(job, NoWorkJobPhase.Lost);
			job.Line = random.Pick(content.Lines.Lost);
			int insurances = state.LevelOf(NoWorkPerkKind.Insurance);
			if (insurances > 0)
			{
				job.Gain = NoWorkFormat.Round(job.BaseDays * job.Multiplier * (1 - Math.Pow(Rules.Retry.UninsuredFactor, insurances)));
				state.Days += job.Gain;
				job.Line = string.Format(content.Lines.Insured, format.Days(job.Gain));
			}
			raise(new NoWorkNotice(NoWorkNoticeKind.JobLost, slot, job.Gain));
		}

		private NoWorkJob Create()
		{
			NoWorkJobRules rules = Rules.Job;
			NoWorkTheme theme = random.Pick(OpenThemes());
			double length = (rules.LengthBase + (random.Next() * rules.LengthSpread)) / formulas.JobSpeed;
			string genre = random.Pick(content.Genres);
			double days = rules.BaseDays + (random.Next() * random.Next() * rules.BaseSpread);
			return new NoWorkJob
			{
				Length = length,
				Name = theme.Name + " " + genre,
				Line = theme.Line,
				BaseDays = days * (1 + (state.Made * rules.DaysPerMade)) * formulas.PromoterMultiplier * formulas.Income,
			};
		}

		/// <summary>지금 만드는 것과 겹치지 않는 소재. 집 전용 소재는 여러 번 담아 잘 뽑힘</summary>
		private List<NoWorkTheme> OpenThemes()
		{
			List<NoWorkTheme> themes = new List<NoWorkTheme>(content.Themes);
			for (int i = 0; i < Rules.Job.LocalThemeWeight; i++)
				themes.AddRange(formulas.House.Themes);
			themes.RemoveAll(theme => state.Jobs.Any(job => job.Name.StartsWith(theme.Name, StringComparison.Ordinal)));
			return themes;
		}

		private NoWorkJob CreateAfter(NoWorkJob previous)
		{
			NoWorkJob job = Create();
			if (previous.HasSequel == false)
				return job;

			NoWorkReleaseRules rules = Rules.Release;
			job.Name = previous.Name;
			job.Edition = previous.Edition + 1;
			job.Line = string.Format(content.Lines.Sequel, job.Edition > rules.LateSequelEdition ? content.Lines.SequelLate : content.Lines.SequelEarly);
			job.Multiplier = Math.Pow(rules.SequelMultiplier, Math.Min(previous.Edition, rules.SequelGrowthLimit));
			return job;
		}

		private static void Enter(NoWorkJob job, NoWorkJobPhase phase)
		{
			job.Phase = phase;
			job.Time = 0;
		}
	}
}

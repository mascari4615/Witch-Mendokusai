using System;

namespace WitchMendokusai
{
	// 예산 감독관의 수입과 상한. 몬스터 에셋 없이 시험할 수 있게 값만 둠
	public readonly struct BudgetSettings
	{
		// 초당 기본 수입
		public float IncomePerSecond { get; }
		// 경과 1분마다 늘어나는 초당 수입
		public float IncomeGrowthPerMinute { get; }
		// 쌓아 둘 수 있는 크레딧 상한. 이월이 끝없이 쌓여 한꺼번에 쏟아지는 것을 막음
		public float CreditCap { get; }
		public float StartCredits { get; }

		public BudgetSettings(float incomePerSecond, float incomeGrowthPerMinute, float creditCap, float startCredits)
		{
			IncomePerSecond = incomePerSecond;
			IncomeGrowthPerMinute = incomeGrowthPerMinute;
			CreditCap = creditCap;
			StartCredits = startCredits;
		}

		// 경과 분 시점의 초당 수입. 음수가 되지 않음
		public float IncomeAt(float elapsedMinutes) => Math.Max(0f, IncomePerSecond + IncomeGrowthPerMinute * Math.Max(0f, elapsedMinutes));
	}

	// 크레딧 예산으로 몬스터를 사는 순수 감독관. 무엇을 뽑을지와 어디에 낼지는 밖이 정함
	// 흐름: 수입이 지갑에 쌓이고, 뽑힌 것이 비싸면 차감 없이 쥔 채 기다리다가, 살 수 있으면 차감하고 내보냄
	public sealed class BudgetDirector
	{
		public const int NONE = -1;

		private readonly BudgetSettings settings;
		private int heldPick = NONE;

		public float Credits { get; private set; }

		public BudgetDirector(BudgetSettings settings)
		{
			if (settings.CreditCap <= 0f)
			{
				throw new ArgumentOutOfRangeException(nameof(settings), "크레딧 상한은 0 보다 커야 함. 상한이 없으면 이월이 끝없이 쌓임");
			}
			this.settings = settings;
			Credits = Math.Min(Math.Max(0f, settings.StartCredits), settings.CreditCap);
		}

		// 쥔 뽑기 번호. 없으면 NONE
		public int HeldPick => heldPick;

		// 수입을 지갑에 넣고 상한에서 자름. incomeMultiplier 는 위협 단계와 숨 고르기 배율
		public void Accrue(float deltaSeconds, float elapsedMinutes, float incomeMultiplier)
		{
			float income = settings.IncomeAt(elapsedMinutes) * Math.Max(0f, incomeMultiplier) * Math.Max(0f, deltaSeconds);
			Credits = Math.Min(settings.CreditCap, Credits + income);
		}

		// 샀는데 낼 곳이 없어 못 낸 값을 되돌려 줌. 상한은 넘지 않음
		public void Refund(float cost)
		{
			Credits = Math.Min(settings.CreditCap, Credits + Math.Max(0f, cost));
		}

		// 지금 내보낼 것의 번호. 없으면 NONE
		// pick: 새로 뽑기 (NONE 이면 뽑을 것이 없음). costOf: 번호의 값. canSpawn: 지금 낼 자리가 있는지 (상한 같은 것)
		// 못 사거나 낼 수 없으면 뽑은 것을 쥐고 그대로 기다림. 값이 싼 것으로 갈아타지 않아서 비싼 것이 굶지 않음
		public int Poll(Func<int> pick, Func<int, float> costOf, Func<int, bool> canSpawn)
		{
			if (heldPick == NONE)
			{
				heldPick = pick();
				if (heldPick == NONE)
				{
					return NONE;
				}
			}

			float cost = costOf(heldPick);
			if (cost <= 0f)
			{
				throw new InvalidOperationException($"뽑기 {heldPick} 의 값이 0 이하. 값이 없으면 예산이 의미 없음");
			}
			if (cost > settings.CreditCap)
			{
				throw new InvalidOperationException($"뽑기 {heldPick} 의 값 {cost} 이 상한 {settings.CreditCap} 보다 큼. 영영 못 삼");
			}
			if (Credits < cost || canSpawn(heldPick) == false)
			{
				return NONE;
			}

			Credits -= cost;
			int bought = heldPick;
			heldPick = NONE;
			return bought;
		}
	}
}

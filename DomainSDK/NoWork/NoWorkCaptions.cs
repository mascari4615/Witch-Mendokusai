namespace WitchMendokusai
{
	/// <summary>값을 끼운 화면 글. 값이 안 들어가는 글은 <see cref="NoWorkContent.Texts"/> 를 바로 씀</summary>
	public sealed class NoWorkCaptions
	{
		private readonly NoWorkContent content;
		private readonly NoWorkState state;
		private readonly NoWorkFormulas formulas;
		private readonly NoWorkShop shop;
		private readonly NoWorkFormat format;

		public NoWorkCaptions(NoWorkContent content, NoWorkState state, NoWorkFormulas formulas, NoWorkShop shop, NoWorkFormat format)
		{
			this.content = content;
			this.state = state;
			this.formulas = formulas;
			this.shop = shop;
			this.format = format;
		}

		private NoWorkTexts Texts => content.Texts;

		public string Days => format.Days(state.Days);

		/// <summary>맨 위 제목. 두 번째 생부터 몇 번째인지 붙음</summary>
		public string Home
		{
			get
			{
				string title = string.Format(Texts.HomeTitle, formulas.House.Name);
				return formulas.Life == 0 ? title : string.Format(Texts.LaterLifeTitle, formulas.Life + 1, title);
			}
		}

		/// <summary>이사할 수 있으면 빈 글. 그때는 이사 버튼을 보임</summary>
		public string Goal
		{
			get
			{
				if (formulas.CanMove)
					return "";
				string goal = string.Format(Texts.Goal, format.Days(formulas.Need));
				return HasNewUnlock ? goal + string.Format(Texts.GoalUnlock, formulas.NextHouse.Unlock) : goal;
			}
		}

		public string PerTap => string.Format(Texts.PerTap, format.Hours(formulas.HoursPerTap));

		public bool IsComboShown => state.Combo > content.Rules.Tap.ComboHiddenUntil;

		/// <summary>콤보 아래 한 줄. 보일 것이 없으면 빈 글</summary>
		public string Fever
		{
			get
			{
				string multiplier = NoWorkFormat.Number(formulas.FeverMultiplier);
				if (formulas.IsSuperFever)
					return string.Format(Texts.SuperFever, multiplier);
				if (formulas.IsFever)
					return string.Format(Texts.Fever, multiplier);
				return IsComboShown ? Texts.KeepTapping : "";
			}
		}

		/// <summary>누른 자리에서 튀는 글. 값은 <see cref="NoWorkNoticeKind.Tapped"/> 의 Amount</summary>
		public string TapGain(double hours) => string.Format(Texts.Gain, format.Hours(hours));

		public string Maker(int slot) => string.Format(Texts.MakerLabel, slot + 1);
		public string Estimate(NoWorkJob job) => string.Format(Texts.ReleaseEstimate, format.Days(formulas.Estimate(job)));
		public string RetryRisk(NoWorkJob job) => string.Format(Texts.RetryRisk, NoWorkFormat.Percent(formulas.LoseChance(job)));
		/// <summary>고치는 동안 번갈아 보일 배수. face 는 Rules.Retry.ReelFaces 에서</summary>
		public string RetryFace(NoWorkJob job, int face) => string.Format(Texts.Multiplier, NoWorkFormat.Number(NoWorkFormat.Round(job.Multiplier * face)));

		/// <summary>팔렸거나 날아간 칸의 큰 글. 다른 때는 빈 글</summary>
		public string Result(NoWorkJob job)
		{
			if (job.Phase == NoWorkJobPhase.Sold)
				return string.Format(Texts.Gain, format.Days(job.Gain));
			return job.Phase == NoWorkJobPhase.Lost ? Texts.Lost : "";
		}

		public string ShopName(NoWorkUpgradeKind kind) => shop.IsLocked(kind) ? Texts.ShopLockedName : content.Upgrade(kind).Name;
		public string ShopEffect(NoWorkUpgradeKind kind) => shop.IsLocked(kind) ? string.Format(Texts.ShopOpensIn, OpeningHouse(kind)) : content.Upgrade(kind).Effect;
		public string ShopTip(NoWorkUpgradeKind kind) => shop.IsLocked(kind) ? string.Format(Texts.ShopOpensInTip, OpeningHouse(kind)) : content.Upgrade(kind).Description;

		public string ShopPrice(NoWorkUpgradeKind kind)
		{
			if (shop.IsLocked(kind))
				return Texts.ShopLocked;
			return shop.IsSoldOut(kind) ? Texts.ShopSoldOut : format.Price(shop.Cost(kind));
		}

		/// <summary>가진 개수. 하나뿐인 물건은 빈 글</summary>
		public string ShopCount(NoWorkUpgradeKind kind)
		{
			int level = state.LevelOf(kind);
			return level > 0 && content.Upgrade(kind).Costs.Count > 1 ? string.Format(Texts.ShopCount, level) : "";
		}

		public string RouletteFace(int multiplier) => multiplier == 0 ? Texts.RouletteBust : string.Format(Texts.Multiplier, multiplier);
		public string RoulettePot(NoWorkRoulette roulette) => roulette.Phase == NoWorkRoulettePhase.Bust ? Texts.Lost : format.Days(roulette.Pot);
		public string RouletteRisk(NoWorkRoulette roulette) => string.Format(Texts.RouletteRisk, NoWorkFormat.Percent(formulas.BustChance(roulette)));

		public string MoveTitle
		{
			get
			{
				if (IsFirstMove)
					return Texts.MoveTitleFirst;
				return formulas.IsNextLife ? Texts.MoveTitleNextLife : string.Format(Texts.MoveTitle, formulas.NextHouse.TowardName);
			}
		}

		public string MoveBody
		{
			get
			{
				NoWorkHouseDefinition next = formulas.NextHouse;
				string body = IsFirstMove ? string.Format(Texts.MoveBodyFirst, next.TowardName) : "";
				body += formulas.IsNextLife ? Texts.MoveBodyNextLife : string.Format(Texts.MoveBodyLine, next.Line);
				if (HasNewUnlock)
					body += string.Format(Texts.MoveBodyUnlock, next.Unlock);
				return body + Texts.MoveBodyEnd;
			}
		}

		/// <summary>이미 가진 능력은 몇 번째인지 붙음</summary>
		public string PerkName(NoWorkPerkKind kind)
		{
			int level = state.LevelOf(kind);
			string name = content.Perk(kind).Name;
			return level == 0 ? name : string.Format(Texts.PerkOwned, name, level + 1);
		}

		private bool IsFirstMove => state.House == 0;
		private bool HasNewUnlock => formulas.Life == 0 && formulas.NextHouse.Unlock.Length > 0;
		private string OpeningHouse(NoWorkUpgradeKind kind) => content.HouseAt(content.Upgrade(kind).House).Name;
	}
}

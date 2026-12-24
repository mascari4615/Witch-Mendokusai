using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>놀이의 수치와 글 전부. 규칙 코드는 자기 숫자와 글을 두지 않음. 게임과 시험이 같은 파일을 읽음</summary>
	public sealed class NoWorkContent
	{
		public NoWorkRules Rules { get; set; } = new();
		public List<NoWorkHouseDefinition> Houses { get; set; } = new();
		public List<NoWorkUpgradeDefinition> Upgrades { get; set; } = new();
		/// <summary>순서가 능력 추첨 순서</summary>
		public List<NoWorkPerkDefinition> Perks { get; set; } = new();
		public List<NoWorkTheme> Themes { get; set; } = new();
		public List<string> Genres { get; set; } = new();
		public NoWorkLines Lines { get; set; } = new();
		public NoWorkTexts Texts { get; set; } = new();
		public NoWorkFormatTexts Format { get; set; } = new();
		public NoWorkRoomTexts Room { get; set; } = new();

		public NoWorkUpgradeDefinition Upgrade(NoWorkUpgradeKind kind) => Upgrades.Find(upgrade => upgrade.Kind == kind);
		public NoWorkPerkDefinition Perk(NoWorkPerkKind kind) => Perks.Find(perk => perk.Kind == kind);
		/// <summary>몇 번째 집이든 여섯을 돌아가며</summary>
		public NoWorkHouseDefinition HouseAt(int house) => Houses[house % Houses.Count];
	}

	public sealed class NoWorkTheme
	{
		public string Name { get; set; } = "";
		public string Line { get; set; } = "";
	}

	public sealed class NoWorkHouseDefinition
	{
		public string Name { get; set; } = "";
		/// <summary>조사를 붙인 이름 ("바닷가 집으로")</summary>
		public string TowardName { get; set; } = "";
		public string Line { get; set; } = "";
		/// <summary>새 집이 내려오는 동안의 글</summary>
		public string ArrivalLine { get; set; } = "";
		public string Wall { get; set; } = "";
		public string Floor { get; set; } = "";
		public string Background { get; set; } = "";
		public double Light { get; set; }
		/// <summary>이 집에서 열리는 것의 이름. 여는 조건은 Rules 와 Upgrades 의 House</summary>
		public string Unlock { get; set; } = "";
		/// <summary>이 집에서만 나오는 소재</summary>
		public List<NoWorkTheme> Themes { get; set; } = new();
	}

	public sealed class NoWorkUpgradeDefinition
	{
		public NoWorkUpgradeKind Kind { get; set; }
		public string Name { get; set; } = "";
		public string Description { get; set; } = "";
		/// <summary>가게 목록의 짧은 효과</summary>
		public string Effect { get; set; } = "";
		/// <summary>이 집부터 열림</summary>
		public int House { get; set; }
		public bool KeptOnMove { get; set; }
		/// <summary>산 직후 크게 뜨는 글. {0} 전, {1} 후</summary>
		public string BoughtText { get; set; } = "";
		public List<string> Shouts { get; set; } = new();
		/// <summary>단계별 값. 길이가 살 수 있는 개수</summary>
		public List<double> Costs { get; set; } = new();
	}

	public sealed class NoWorkPerkDefinition
	{
		public NoWorkPerkKind Kind { get; set; }
		public string Name { get; set; } = "";
		public string Description { get; set; } = "";
		public int Limit { get; set; }
	}
}

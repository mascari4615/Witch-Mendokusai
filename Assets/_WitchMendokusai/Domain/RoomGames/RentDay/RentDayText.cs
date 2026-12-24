using System;
using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>숫자와 기록을 글로. 돈은 만 원 단위, 전투는 숫자 그대로</summary>
	public static class RentDayText
	{
		private const double HUNDRED_MILLION = 1e8;
		private const double TEN_THOUSAND = 1e4;

		public static string Amount(double value, bool isFight)
		{
			if (isFight)
				return Short(value);
			return value >= TEN_THOUSAND ? $"{Math.Floor(value / 1000d) / 10d:0.#}억" : $"{Math.Round(value):N0}만";
		}

		public static string Short(double value)
		{
			if (value >= HUNDRED_MILLION)
				return $"{value / HUNDRED_MILLION:0.0}억";
			return value >= TEN_THOUSAND ? $"{value / TEN_THOUSAND:0.0}만" : $"{Math.Round(value):N0}";
		}

		public static string Signed(double value, bool isFight) => (value < 0d ? "-" : "+") + Amount(Math.Abs(Math.Round(value)), isFight);

		public static string When(int rent, int day) => day > 0 ? $"{rent}주 {day}일째" : $"{rent}번째 밤";

		public static bool IsTimes(RentDayEventKind kind) =>
			kind == RentDayEventKind.Multiply || kind == RentDayEventKind.Drink || kind == RentDayEventKind.Jackpot;

		/// <summary>일 하나의 크기. 새로 나온 것이면 그 이름</summary>
		public static string Effect(RentDayContent content, RentDayEventKind kind, double amount, RentDayItemKind made)
		{
			if (made != RentDayItemKind.None)
				return content.Item(made).Name;
			if (kind == RentDayEventKind.Bust || (IsTimes(kind) && amount == 0d))
				return "꽝";
			return IsTimes(kind) ? $"{amount:0.##}배" : $"{amount:+0.##;-0.##;0}";
		}

		/// <summary>값이 왜 그렇게 됐나. 같은 것이 여러 번 더한 몫은 한 번에</summary>
		public static string How(RentDayContent content, double own, IEnumerable<RentDayLogEntry> log)
		{
			List<string> parts = new() { $"기본 {own:0.#}" };
			List<RentDayLogEntry> entries = log.ToList();
			parts.AddRange(entries.Where(entry => entry.IsTimes == false).GroupBy(entry => entry.Source)
				.Select(group => $"{content.Item(group.Key).Name} +{group.Sum(entry => entry.Amount):0.#}"));
			parts.AddRange(entries.Where(entry => entry.IsTimes)
				.Select(entry => entry.Amount == 0d ? $"{content.Item(entry.Source).Name} 꽝" : $"{content.Item(entry.Source).Name} {entry.Amount:0.##}배"));
			return string.Join(", ", parts);
		}
	}
}

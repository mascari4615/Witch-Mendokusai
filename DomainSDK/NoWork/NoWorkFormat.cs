using System;
using System.Globalization;

namespace WitchMendokusai
{
	/// <summary>날과 시간을 글로. "35일", "1년 35일", "2.5만 년"</summary>
	public sealed class NoWorkFormat
	{
		private readonly NoWorkFormatTexts texts;
		private readonly double hoursPerDay;

		public NoWorkFormat(NoWorkContent content)
		{
			texts = content.Format;
			hoursPerDay = content.Rules.HoursPerDay;
		}

		public string Days(double days)
		{
			double whole = Math.Max(0, Math.Floor(days));
			double years = whole / texts.DaysPerYear;
			foreach (NoWorkNumberUnit unit in texts.Units)
			{
				if (years < unit.Years)
					continue;
				double amount = years / unit.Years;
				double shown = amount < texts.ShortNumberBelow ? Math.Floor(amount * 10) / 10 : Math.Floor(amount);
				return string.Format(texts.LargeYears, Number(shown), unit.Name);
			}
			if (years < 1)
				return string.Format(texts.Days, Number(whole));

			double rest = whole % texts.DaysPerYear;
			string wholeYears = Number(Math.Floor(years));
			return years >= texts.WholeYears || rest == 0
				? string.Format(texts.Years, wholeYears)
				: string.Format(texts.YearsAndDays, wholeYears, Number(rest));
		}

		/// <summary>하루가 안 되면 시간, 넘으면 날</summary>
		public string Hours(double hours)
		{
			if (hours >= hoursPerDay)
				return Days(hours / hoursPerDay);
			return string.Format(texts.Hours, Number(hours < texts.ShortHoursBelow ? Round(hours * 10) / 10 : Round(hours)));
		}

		/// <summary>가게의 좁은 칸. 한 해가 넘으면 남은 날을 뺌</summary>
		public string Price(double days)
		{
			double years = Math.Floor(Math.Floor(days) / texts.DaysPerYear);
			return years >= 1 && years < texts.WholeYears ? string.Format(texts.Years, Number(years)) : Days(days);
		}

		public static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
		public static string OneDecimal(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);
		public static string Percent(double chance) => Number(Round(chance * 100));

		/// <summary>반은 늘 위로. C# 기본 반올림은 짝수 쪽이라 원본과 다름</summary>
		public static double Round(double value) => Math.Floor(value + 0.5);
	}
}

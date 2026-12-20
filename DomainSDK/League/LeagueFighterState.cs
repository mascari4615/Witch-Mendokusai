using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>경기 도중의 선수. 시뮬레이터 안에서만 씀</summary>
	internal sealed class LeagueFighterState
	{
		public readonly int Id;
		public readonly bool IsHome;
		public readonly LeagueEntry Entry;
		// 붙은 순서를 지킴. 행동 전 피해가 이 순서로 들어감
		public readonly List<LeagueStatusTurns> Statuses = new();
		public int Health;
		public int Charge;
		public double Shield;
		public double NextActionTime;

		public LeagueFighterState(int id, bool isHome, LeagueEntry entry, LeagueRuleSettings rules)
		{
			Id = id;
			IsHome = isHome;
			Entry = entry;
			Health = entry.Fighter.MaxHealth;
			NextActionTime = rules.TurnLength / entry.Fighter.Speed;
		}

		public LeagueFighter Fighter => Entry.Fighter;
		public bool IsAlive => Health > 0;
		public bool IsShielded => Shield > 0d;
		public double HealthRatio => (double)Health / Fighter.MaxHealth;
		public bool IsAtOrBelow(int percent) => HealthRatio * 100d <= percent;

		public bool HasStatus(LeagueStatusKind kind) => IndexOf(kind) >= 0;

		public void SetStatus(LeagueStatusKind kind, int turns)
		{
			int index = IndexOf(kind);
			if (index >= 0)
			{
				Statuses[index] = new LeagueStatusTurns(kind, turns);
			}
			else
			{
				Statuses.Add(new LeagueStatusTurns(kind, turns));
			}
		}

		public void RemoveStatus(LeagueStatusKind kind) => Statuses.RemoveAt(IndexOf(kind));

		/// <summary>번호가 가장 앞선 상태를 지우고 돌려줌. 상태가 있을 때만 부름</summary>
		public LeagueStatusKind TakeFirstStatus()
		{
			LeagueStatusKind first = Statuses[0].Kind;
			foreach (LeagueStatusTurns status in Statuses)
			{
				if (status.Kind < first)
				{
					first = status.Kind;
				}
			}
			RemoveStatus(first);
			return first;
		}

		public LeagueFighterSnapshot Capture() => new()
		{
			Health = Health,
			Charge = Charge,
			IsShielded = IsShielded,
			NextActionTime = NextActionTime,
			Statuses = Statuses.ToArray(),
		};

		private int IndexOf(LeagueStatusKind kind)
		{
			for (int i = 0; i < Statuses.Count; i++)
			{
				if (Statuses[i].Kind == kind)
				{
					return i;
				}
			}
			return -1;
		}
	}
}

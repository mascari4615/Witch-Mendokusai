using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>입장 창에 보이는 적 하나. 던전에 처음 나오는 시각과 정예 여부</summary>
	public readonly struct DungeonFoe
	{
		public Monster Monster { get; }
		public float FirstSeconds { get; }
		public bool IsElite { get; }
		public bool IsBoss => Monster.Type == MonsterType.Boss;

		private DungeonFoe(DungeonAppearance appearance)
		{
			Monster = appearance.Monster;
			FirstSeconds = appearance.StartSeconds;
			IsElite = appearance.IsElite;
		}

		/// <summary>몬스터마다 하나. 처음 나오는 시각 순, 보스는 맨 뒤</summary>
		public static List<DungeonFoe> ListOf(Dungeon dungeon)
		{
			Dictionary<Monster, DungeonFoe> firstSeen = new();
			foreach (DungeonAppearance appearance in dungeon.Appearances())
			{
				// 웨이브 패턴이 부르는 종은 넣지 않음 (도감 서식지에는 들어감)
				if (appearance.Kind == DungeonAppearanceKind.Pattern || appearance.Monster == null)
					continue;
				if (firstSeen.TryGetValue(appearance.Monster, out DungeonFoe known) && known.FirstSeconds <= appearance.StartSeconds)
					continue;
				firstSeen[appearance.Monster] = new DungeonFoe(appearance);
			}

			List<DungeonFoe> foes = new(firstSeen.Values);
			foes.Sort((left, right) =>
			{
				int bossOrder = left.IsBoss.CompareTo(right.IsBoss);
				return bossOrder != 0 ? bossOrder : left.FirstSeconds.CompareTo(right.FirstSeconds);
			});
			return foes;
		}
	}
}

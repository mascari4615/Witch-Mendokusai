using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary>판 전체가 함께 쓰는 값. 골드, 결계, 처치 수, 고른 증강, 번호표</summary>
	public sealed class AugmentDefenseLedger
	{
		private readonly AugmentDefenseContent content;
		private readonly List<AugmentDefenseAugmentDefinition> augments = new();
		private int lastId;

		public AugmentDefenseLedger(AugmentDefenseContent content)
		{
			this.content = content;
			Gold = content.Rules.StartGold;
			Lives = content.Rules.MaxLives;
		}

		public int Gold { get; internal set; }
		public int Lives { get; private set; }
		public int Kills { get; internal set; }
		public IReadOnlyList<AugmentDefenseAugmentDefinition> Augments => augments;

		internal int NextId() => ++lastId;
		internal void LoseLives(int amount) => Lives = Math.Max(0, Lives - amount);
		internal void HealLives(int amount) => Lives = Math.Min(content.Rules.MaxLives, Lives + amount);

		public bool Has(AugmentDefenseAugmentKind kind) => Find(kind) != null;

		/// <summary>고른 증강의 자료. 안 골랐으면 null</summary>
		internal AugmentDefenseAugmentDefinition Find(AugmentDefenseAugmentKind kind) => augments.Find(augment => augment.Kind == kind);

		internal void Take(AugmentDefenseAugmentDefinition augment)
		{
			augments.Add(augment);
			if (augment.Kind == AugmentDefenseAugmentKind.Greed)
				Gold += augment.Count;
			if (augment.Kind == AugmentDefenseAugmentKind.Reserve)
				HealLives(augment.Count);
		}
	}
}

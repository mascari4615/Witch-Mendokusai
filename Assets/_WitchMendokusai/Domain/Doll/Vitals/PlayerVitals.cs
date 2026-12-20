using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 체력 묶음이 한 번에 받는 값
	public readonly struct PlayerVitals : IEquatable<PlayerVitals>
	{
		public readonly int Health;
		public readonly int HealthMax;
		public readonly int Level;
		public readonly int Exp;
		public readonly int ExpMax;

		public PlayerVitals(int health, int healthMax, int level, int exp, int expMax)
		{
			Health = health;
			HealthMax = healthMax;
			Level = level;
			Exp = exp;
			ExpMax = expMax;
		}

		public float HealthRatio => Ratio(Health, HealthMax);
		public float ExpRatio => Ratio(Exp, ExpMax);

		// 최대값은 스탯이 채워지기 전 0 일 수 있음
		private static float Ratio(int current, int max) => max <= 0 ? 0f : Mathf.Clamp01((float)current / max);

		public bool Equals(PlayerVitals other)
			=> Health == other.Health && HealthMax == other.HealthMax && Level == other.Level && Exp == other.Exp && ExpMax == other.ExpMax;

		public override bool Equals(object other) => other is PlayerVitals vitals && Equals(vitals);

		public override int GetHashCode() => HashCode.Combine(Health, HealthMax, Level, Exp, ExpMax);
	}
}

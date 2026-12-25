using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 공개 연출의 박자와 세기. 색과 소리는 테마의 공개 스킨 (CardRevealSkin)
	[Serializable]
	public class RewardRevealTiming
	{
		[field: SerializeField, Tooltip("터지는 시각 (초). 일반, 희귀, 영웅")] public Vector3 BurstAt { get; private set; } = new(0.24f, 0.34f, 0.5f);
		[field: SerializeField, Min(0f), Tooltip("터지기 직전 모든 움직임과 소리가 멎는 시간")] public float Hold { get; private set; } = 0.08f;
		[field: SerializeField, Min(0.01f)] public float Enter { get; private set; } = 0.12f;
		[field: SerializeField, Min(0), Tooltip("멈추기 전까지 점점 빨라지는 소리 수")] public int Ticks { get; private set; } = 3;
		[field: SerializeField, Min(0.01f), Tooltip("카드가 자리까지 날아가는 시간")] public float Fly { get; private set; } = 0.22f;
		[field: SerializeField, Min(0f)] public float Stagger { get; private set; } = 0.02f;
		[field: SerializeField, Min(0f), Tooltip("모두 자리 잡은 뒤 첫 뒤집기까지")] public float FlipDelay { get; private set; } = 0.03f;
		[field: SerializeField, Min(0.01f)] public float Flip { get; private set; } = 0.18f;
		[field: SerializeField, Min(0f), Tooltip("일반 카드 뒤 희귀 카드까지")] public float RareDelay { get; private set; } = 0.08f;
		[field: SerializeField, Min(0f), Tooltip("영웅 카드를 뒤집기 전에 뜸 들이는 시간")] public float EpicHold { get; private set; } = 0.3f;
		[field: SerializeField, Min(0f)] public float Settle { get; private set; } = 0.18f;
		[field: SerializeField, Tooltip("터질 때 흔들림. 일반, 희귀, 영웅")] public Vector3 Shake { get; private set; } = new(6f, 9f, 12f);
		[field: SerializeField, Tooltip("터질 때 불꽃 수. 일반, 희귀, 영웅")] public Vector3 Sparks { get; private set; } = new(25f, 45f, 65f);
		[field: SerializeField, Min(0), Tooltip("영웅 카드가 드러난 뒤 동전 소리 수")] public int CoinSounds { get; private set; } = 8;
		[field: SerializeField, Min(0.01f)] public float CoinSoundGap { get; private set; } = 0.055f;

		public static float ByTier(Vector3 values, CardRevealTier tier) => tier switch
		{
			CardRevealTier.Common => values.x,
			CardRevealTier.Rare => values.y,
			_ => values.z,
		};
	}
}

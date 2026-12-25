using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 보상 공개의 크기와 떨림. 박자는 RewardRevealTiming, 불꽃은 Reward.uss
	[Serializable]
	public class RewardRevealMotion
	{
		[field: SerializeField, Min(0f), Tooltip("카드가 날아오기 시작할 때 크기")] public float FlyStartScale { get; private set; } = 0.4f;
		[field: SerializeField, Min(0f), Tooltip("카드 층이 흔들리는 속도")] public float ShakeSpeed { get; private set; } = 74f;
		[field: SerializeField, Min(0f), Tooltip("빛을 모으는 동안 상자가 커지는 비율")] public float ChargeScale { get; private set; } = 0.14f;
		[field: SerializeField, Min(0f), Tooltip("빛을 모으는 동안 상자가 떠는 속도")] public float TrembleSpeed { get; private set; } = 62f;
		[field: SerializeField, Min(0f), Tooltip("멈춤 동안 움츠린 크기")] public float HoldScale { get; private set; } = 0.93f;
		[field: SerializeField, Min(0f), Tooltip("터지며 사라지는 상자의 끝 크기")] public float SourceOutScale { get; private set; } = 1.25f;
		[field: SerializeField, Min(0.1f), Tooltip("배치가 이 시간 (초) 안에 안 잡히면 연출을 버리고 카드를 보임. 상자 자동 닫기가 공개 끝을 기다리므로 끝나지 않으면 안 됨")] public float LayoutTimeoutSeconds { get; private set; } = 1f;
	}
}

using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 눈물 한 바퀴의 시간과 양. 맺힘 (Well) -> 흘러내림 (경로 시뮬레이션이 정하는 길이) -> 턱에 매달림 (Hang) -> 쉼 (Rest) 을 되풀이
	/// 기본값은 승인된 WebGL 미리보기 (facearch tools/tear_page.html) 의 값
	/// </summary>
	[Serializable]
	public sealed class TearTimelineSettings
	{
		[field: SerializeField, Min(0.1f), Tooltip("고임이 차오르고 방울이 맺히는 시간 (초)")] public float WellSeconds { get; private set; } = 2.4f;
		[field: SerializeField, Min(0.1f), Tooltip("경로 끝 (턱) 에서 방울이 매달렸다 떨어지는 시간 (초)")] public float HangSeconds { get; private set; } = 0.9f;
		[field: SerializeField, Min(0.1f), Tooltip("떨어진 뒤 다음 방울까지 쉬는 시간 (초)")] public float RestSeconds { get; private set; } = 1.4f;
		[field: SerializeField, Min(0.1f), Tooltip("젖은 자국이 마르는 시간 상수 (초)")] public float DrySeconds { get; private set; } = 2.4f;
		[field: SerializeField, Range(0.3f, 2f), Tooltip("눈물 양. 방울 반지름, 고임 길이와 높이에 곱함")] public float Amount { get; private set; } = 1f;
		[field: SerializeField, Range(0.3f, 2f), Tooltip("고임 높이 배율")] public float PoolHeight { get; private set; } = 1f;
		[field: SerializeField, Min(0.1f), Tooltip("경사를 따라 미는 가속 (경사 1 일 때, 경로 단위/초²)")] public float Acceleration { get; private set; } = 9f;
		[field: SerializeField, Min(0f), Tooltip("속도에 비례한 끌림 (1/초)")] public float Drag { get; private set; } = 2.1f;
		[field: SerializeField, Min(0.01f), Tooltip("양 1 일 때 방울 반지름 (경로 단위)")] public float DropRadius { get; private set; } = 0.68f;
		[field: SerializeField, Min(0.01f), Tooltip("양 1 일 때 고임 반 길이 (눈 폭 1 기준)")] public float PoolHalfLength { get; private set; } = 0.17f;

		public TearTimelineSettings()
		{
		}

		public TearTimelineSettings(float wellSeconds, float hangSeconds, float restSeconds, float drySeconds, float amount, float poolHeight, float acceleration, float drag)
		{
			WellSeconds = wellSeconds;
			HangSeconds = hangSeconds;
			RestSeconds = restSeconds;
			DrySeconds = drySeconds;
			Amount = amount;
			PoolHeight = poolHeight;
			Acceleration = acceleration;
			Drag = drag;
		}
	}
}

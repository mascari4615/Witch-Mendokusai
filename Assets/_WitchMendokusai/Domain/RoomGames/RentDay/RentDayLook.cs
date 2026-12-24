using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>월세 무대에서 손으로 맞추는 값. 방의 길이는 m, 화면은 패널 px</summary>
	[Serializable]
	public sealed class RentDayLook
	{
		[field: Header("물건")]
		[field: SerializeField, Tooltip("떨어지기 시작하는 높이")] public float FallHeight { get; private set; } = 11f;
		[field: SerializeField, Tooltip("한 일을 할 때 뛰는 높이")] public float HopHeight { get; private set; } = 0.75f;
		[field: SerializeField, Tooltip("쓰러져 누울 때 기우는 각도")] public float LyingAngle { get; private set; } = 77f;
		[field: SerializeField, Tooltip("단계 받침의 두께")] public float PadHeight { get; private set; } = 0.07f;
		[field: SerializeField, Tooltip("쏟아지는 방에서 첫 물건이 떨어지기까지 (초)")] public float ScatterDelay { get; private set; } = 0.22f;

		[field: Header("손")]
		[field: SerializeField, Tooltip("이만큼 움직이면 누른 것이 아니라 끄는 것")] public float DragDistance { get; private set; } = 8f;
		[field: SerializeField, Tooltip("끄는 물건이 뜨는 높이")] public float HeldHeight { get; private set; } = 0.7f;

		[field: Header("바닥")]
		[field: SerializeField, Tooltip("칸 표시가 바닥에서 뜬 높이")] public float TileHeight { get; private set; } = 0.03f;
		[field: SerializeField, Tooltip("닿는 곳 표시가 바닥에서 뜬 높이")] public float ReachHeight { get; private set; } = 0.07f;

		[field: Header("밤")]
		[field: SerializeField, Tooltip("쏘는 것이 나가는 높이")] public float MuzzleHeight { get; private set; } = 0.9f;
		[field: SerializeField, Tooltip("내 의지 막대가 뜨는 높이")] public float HealthHeight { get; private set; } = 2.35f;
		[field: SerializeField, Tooltip("막대의 두께")] public float BarHeight { get; private set; } = 0.13f;
	}
}

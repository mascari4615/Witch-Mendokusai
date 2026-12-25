using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 숙련 막대 HUD 의 움직임 수치. 시간은 실제 초, 길이는 패널 기준 (세로 800). DollMasteryData 가 들고 있음
	[Serializable]
	public class DollMasteryHudMotion
	{
		[Header("조각 하나")]
		[Tooltip("인물에서 칸까지 나는 시간"), Min(0.01f)] public float FlightSeconds = 0.24f;
		[Tooltip("한꺼번에 여럿 먹었을 때 사이 간격"), Min(0f)] public float FlightGapSeconds = 0.06f;
		[Tooltip("날아오는 조각 크기"), Min(0f)] public float ShardSize = 6f;
		[Tooltip("꽂힌 칸이 세로로 늘어나는 비율"), Min(0f)] public float HitStretch = 0.3f;
		[Tooltip("먼저 찬 칸이 같이 출렁이는 비율"), Min(0f)] public float NeighborStretch = 0.12f;
		[Tooltip("출렁임이 옆 칸으로 번지는 간격 (초)"), Min(0f)] public float NeighborDelaySeconds = 0.028f;
		[Tooltip("꽂힐 때 파편 수"), Min(0)] public int HitSparks = 5;
		[Tooltip("꽂힐 때 파편이 가는 거리"), Min(0f)] public float HitSparkDistance = 30f;

		[Header("다 참")]
		[Tooltip("터지기 전 움츠리는 시간"), Min(0.01f)] public float GatherSeconds = 0.07f;
		[Tooltip("움츠린 칸의 높이 배율"), Min(0f)] public float GatheredHeight = 0.45f;
		[Tooltip("칸이 차례로 솟는 간격"), Min(0f)] public float BurstCellGapSeconds = 0.02f;
		[Tooltip("솟는 비율"), Min(0f)] public float BurstStretch = 1.2f;
		[Tooltip("칸마다 파편 수"), Min(0)] public int BurstSparks = 5;
		[Tooltip("파편이 가는 거리"), Min(0f)] public float BurstSparkDistance = 63f;
		[Tooltip("아이콘 고리 끝 반지름"), Min(0f)] public float RingRadius = 27f;
		[Tooltip("찬 동안 번진 빛의 세기"), Range(0f, 1f)] public float ReadyGlow = 0.7f;
		[Tooltip("찬 동안 아이콘이 도는 속도 (초당 각도)")] public float ReadyIconSpin = 4.6f;
		[Tooltip("찬 동안 아이콘 크기 배율"), Min(0f)] public float ReadyIconScale = 1.35f;
		[Tooltip("아이콘 뒤 그늘의 크기, 아이콘 대비"), Min(0f)] public float IconShadeScale = 1.12f;
		[Tooltip("칸을 훑는 반짝임 간격"), Min(0.6f)] public float GlintGapSeconds = 6f;
		[Tooltip("반짝임이 칸을 지나는 속도 (초당 칸)"), Min(0f)] public float GlintSpeed = 14.5f;

		[Header("확정")]
		[Tooltip("반대쪽 칸의 힘이 떠나는 간격"), Min(0f)] public float DrainGapSeconds = 0.07f;
		[Tooltip("힘 한 줄기가 나는 시간"), Min(0.01f)] public float DrainSeconds = 0.32f;
		[Tooltip("힘을 다 받은 칸이 솟는 비율"), Min(0f)] public float WinStretch = 0.8f;
	}
}

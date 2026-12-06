using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 3D 몸이 지형에 붙는 정도. MonsterMeshBody 프리팹이 들고 종마다 다르게 줄 수 있음
	[Serializable]
	public sealed class GroundFitTuning
	{
		[Tooltip("끄면 몸이 발 자리 그대로 (경사에서 아래쪽이 뜰 수 있음)")] public bool Enabled = true;
		[Min(0.02f), Tooltip("지면 높이를 다시 재는 간격 (초). 사이는 보간. 몬스터마다 시작 시각이 어긋나 한 프레임에 몰리지 않음")] public float SampleInterval = 0.1f;
		[Range(0.1f, 1.5f), Tooltip("몸 렌더러 가로 반폭에 곱해 지면을 재는 발 둘레 반지름을 정함")] public float FootRadiusScale = 0.8f;
		[Range(0f, 60f), Tooltip("경사에 맞춰 기울 수 있는 최대 각도. 0 이면 기울지 않고 높이만 맞춤")] public float MaxTiltDegrees = 30f;
		[Min(0f), Tooltip("발 자리보다 이만큼 내려갈 수 있음 (미터)")] public float MaxDrop = 0.4f;
		[Min(0f), Tooltip("발 자리보다 이만큼 올라갈 수 있음 (미터)")] public float MaxRaise = 0.4f;
		[Min(0f), Tooltip("재는 광선을 발 위 이만큼에서 쏨 (미터)")] public float CastUp = 0.6f;
		[Min(0.1f), Tooltip("광선이 발 아래 이만큼까지 닿음 (미터). 못 닿으면 그 점은 발 높이로 침")] public float CastDown = 1.5f;
		[Min(0.1f), Tooltip("따라가는 빠르기 (초당). 클수록 빨리 붙음")] public float FollowRate = 14f;
	}
}

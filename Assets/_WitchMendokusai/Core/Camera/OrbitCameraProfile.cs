using System;
using UnityEngine;

namespace WitchMendokusai
{
	[Serializable]
	public sealed class OrbitCameraProfile
	{
		[field: SerializeField, Min(0.1f)] public float Distance { get; private set; } = 7f;
		[field: SerializeField] public float Pitch { get; private set; } = 15f;
		[field: SerializeField, Range(20f, 100f)] public float FieldOfView { get; private set; } = 60f;
		[field: SerializeField] public Vector3 TargetOffset { get; private set; } = new(0f, 0.5f, 0f);
		[field: SerializeField] public Vector3 FollowDamping { get; private set; } = new(0.12f, 0.2f, 0.12f);
		[field: SerializeField, Min(0f)] public float BlendTime { get; private set; } = 0.25f;
		[field: SerializeField] public bool AllowZoom { get; private set; }
		[field: SerializeField, Range(0.1f, 1f), Tooltip("휠 줌의 가장 가까운 비율 (Distance 대비). 인물 화면 높이는 거리에 반비례라 0.6 이면 기본 인물 높이의 약 1.7 배까지 확대")] public float ZoomMinRatio { get; private set; } = 0.4f;
		[field: SerializeField, Min(1f), Tooltip("휠 줌의 가장 먼 비율 (Distance 대비). 1.3 이면 인물 화면 높이가 기본의 약 77% 까지 축소")] public float ZoomMaxRatio { get; private set; } = 2f;
		[field: SerializeField, Tooltip("탐험 시점으로 쥘 때 사용자가 고른 전투 시야 (어깨 너머) 보다 이 값을 우선. 끄면 어깨 시점이 덮음 (연구소 안)")] public bool OverridesShoulder { get; private set; }
		public Func<Vector3, Vector3, float, float> LimitDistance { get; set; }
	}
}

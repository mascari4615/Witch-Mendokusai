using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 입자가 퍼지는 모양 </summary>
	public enum SpawnParticleShape
	{
		/// <summary> 발밑에서 위로 원뿔처럼 튐 (흙, 풀잎, 반짝임) </summary>
		Cone = 0,
		/// <summary> 발밑 원판에서 시작해 위로 피어오름 (안개, 먼지) </summary>
		Disc = 1,
	}

	/// <summary>
	/// 등장 연출의 입자 한 묶음 설정. 한 번 터뜨릴 때 Count 개를 Delay 뒤에 냄
	/// - 모든 길이는 월드 단위, 몸이 크면 SizeMultiplier 만큼 키워 냄
	/// - 입자 시스템은 묶음마다 하나를 구동기가 만들어 돌려 씀 (몬스터마다 만들지 않음)
	/// </summary>
	[Serializable]
	public class SpawnParticleBurst
	{
		[field: SerializeField, Tooltip("입자를 그릴 재질 (WM/SpawnParticle 셰이더). 비우면 이 묶음은 생략")]
		public Material Material { get; private set; }
		[field: SerializeField, Tooltip("퍼지는 모양")]
		public SpawnParticleShape Shape { get; private set; } = SpawnParticleShape.Cone;
		[field: SerializeField, Min(0), Tooltip("한 번에 내는 입자 수")]
		public int Count { get; private set; } = 6;
		[field: SerializeField, Min(0f), Tooltip("등장 순간부터 터지기까지 기다리는 시간 (초). 몸이 솟는 때에 맞춤")]
		public float Delay { get; private set; }
		[field: SerializeField, Tooltip("입자 수명 (초). 최소와 최대 사이 무작위")]
		public Vector2 Lifetime { get; private set; } = new(0.6f, 0.9f);
		[field: SerializeField, Tooltip("처음 속도. 최소와 최대 사이 무작위. 원뿔은 퍼지는 방향, 원판은 위쪽")]
		public Vector2 Speed { get; private set; } = new(2f, 4f);
		[field: SerializeField, Tooltip("입자 크기 (월드 단위). 최소와 최대 사이 무작위")]
		public Vector2 Size { get; private set; } = new(0.2f, 0.35f);
		[field: SerializeField, Range(0f, 89f), Tooltip("원뿔 각도 (위에서 벌어지는 정도). 원뿔 전용")]
		public float ConeAngle { get; private set; } = 35f;
		[field: SerializeField, Min(0f), Tooltip("시작 반지름. 입자가 이 원판 안에서 시작")]
		public float Radius { get; private set; } = 0.4f;
		[field: SerializeField, Tooltip("중력 배율. 양수는 떨어지고 음수는 떠오름")]
		public float Gravity { get; private set; } = 1.5f;
		[field: SerializeField, Tooltip("색. 알파는 최대 진하기")]
		public Color Color { get; private set; } = Color.white;
		[field: SerializeField, Range(0f, 1f), Tooltip("수명 앞 구간에서 나타나는 비율")]
		public float FadeIn { get; private set; } = 0.05f;
		[field: SerializeField, Range(0f, 1f), Tooltip("수명 뒤 구간에서 사라지는 비율")]
		public float FadeOut { get; private set; } = 0.4f;
		[field: SerializeField, Min(0f), Tooltip("수명 끝의 크기 비율. 1 이면 그대로, 1 보다 크면 퍼짐")]
		public float EndSize { get; private set; } = 1f;
		[field: SerializeField, Min(0f), Tooltip("빙글 도는 속도 (도/초). 0 이면 안 돔")]
		public float Spin { get; private set; }
	}
}

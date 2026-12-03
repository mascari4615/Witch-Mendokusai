using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 마디 사슬 3D 몸 (지네, 뱀 보스). 머리 마디는 부모 (몬스터) 가 옮기고, 나머지 마디가 앞마디를 따라옴
	/// - 거리와 꺾임 계산은 ChainFollowMath 가 맡고, 이 컴포넌트는 트랜스폼에 쓰는 일만 함
	/// - 마디가 몸 곡선을 따라 좌우로 굼실거림 (꼬리로 갈수록 폭이 커짐). 따라오는 계산에는 섞지 않고 그리는 위치에만 더함
	/// - MonsterMeshBody 와는 따로. 이 컴포넌트는 BodyPrefab3D 프리팹 안에서 마디를 묶는 것까지만 알고, 피격 색이나 사망 잔상은 모름
	/// - 켜질 때 마디를 머리 뒤로 한 줄로 폄 (풀에서 다시 쓸 때 옛 자리에서 끌려오지 않게)
	/// </summary>
	public sealed class MonsterChainBody : MonoBehaviour
	{
		private const float TAU = Mathf.PI * 2f;

		[SerializeField, Tooltip("마디 트랜스폼. 0번이 머리, 뒤로 꼬리 순서. 머리는 부모가 옮김")] private Transform[] segments;
		[SerializeField, Min(0.01f), Tooltip("앞마디와의 거리 (미터)")] private float spacing = 0.5f;
		[SerializeField, Range(1f, 180f), Tooltip("이웃한 두 구간이 꺾일 수 있는 최대 각도")] private float maxBendDegrees = 35f;
		[Header("Wiggle")]
		[SerializeField, Min(0f), Tooltip("꼬리 끝에서 좌우로 굼실거리는 폭 (미터). 0 이면 굼실거림 없음")] private float wiggleMeters = 0.08f;
		[SerializeField, Min(0f), Tooltip("초당 굼실거림 횟수")] private float wiggleHertz = 2f;
		[SerializeField, Min(0f), Tooltip("마디마다 밀리는 위상 (라디안). 클수록 물결이 촘촘함")] private float wigglePhaseStep = 0.6f;

		private Vector3[] chain;

		public int SegmentCount => segments.Length;

		private void OnEnable() => Initialize();

		/// <summary> 마디를 확인하고 사슬 버퍼를 만들어 머리 뒤로 폄. 켜질 때 불림 (EditMode 시험은 OnEnable 이 안 불려 직접 부름) </summary>
		public void Initialize()
		{
			if (segments == null || segments.Length < 2)
				throw new InvalidOperationException($"{name}: 마디가 2개 이상 있어야 함");
			chain = new Vector3[segments.Length];
			Layout();
		}

		private void LateUpdate() => Step(Time.time);

		/// <summary> 머리 뒤로 마디를 한 줄로 폄. 켜질 때와 순간이동 뒤에 부름 </summary>
		public void Layout()
		{
			Transform head = segments[0];
			ChainFollowMath.Lay(chain, head.position, -head.forward, spacing);
			Apply(0f);
		}

		/// <summary> 머리 위치를 읽어 사슬을 한 걸음 따라오게 하고 마디 트랜스폼에 씀. time 은 굼실거림 위상 </summary>
		public void Step(float time)
		{
			chain[0] = segments[0].position;
			ChainFollowMath.Follow(chain, spacing, maxBendDegrees);
			Apply(time);
		}

		private void Apply(float time)
		{
			int lastIndex = chain.Length - 1;
			for (int i = 1; i < chain.Length; i++)
			{
				Vector3 forward = chain[i - 1] - chain[i];
				Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
				float tailWeight = (float)i / lastIndex;
				float wave = Mathf.Sin(time * wiggleHertz * TAU - i * wigglePhaseStep);
				segments[i].position = chain[i] + right * (wave * wiggleMeters * tailWeight);
				if (forward.sqrMagnitude > 0f)
					segments[i].rotation = Quaternion.LookRotation(forward, Vector3.up);
			}
		}
	}
}

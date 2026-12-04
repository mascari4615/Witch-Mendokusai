using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 마디 사슬 3D 몸 (지네, 뱀 보스). 머리 마디는 부모 (몬스터) 가 옮기고, 나머지 마디가 앞마디를 따라옴
	/// - 거리와 꺾임 계산은 ChainFollowMath 가 맡고, 이 컴포넌트는 트랜스폼에 쓰는 일만 함
	/// - 마디가 몸 곡선을 따라 좌우로 굼실거림 (꼬리로 갈수록 폭이 커짐). 따라오는 계산에는 섞지 않고 그리는 위치에만 더함. 인스턴스마다 위상이 달라 여럿이 박자를 맞추지 않음
	/// - MonsterMeshBody 와는 따로. 이 컴포넌트는 BodyPrefab3D 프리팹 안에서 마디를 묶는 것까지만 알고, 피격 색이나 사망 잔상은 모름
	/// - 켜질 때 마디를 머리 뒤로 한 줄로 폄 (풀에서 다시 쓸 때 옛 자리에서 끌려오지 않게). 풀이 켠 뒤에 몬스터를 옮긴다면 옮긴 직후 Layout 을 불러야 함
	/// - 간격은 마디 월드 배율에 비례 (spacingFollowsScale). 굼실거림 폭은 월드 미터라 부모 크기가 바뀌는 몸에서는 폭이 어긋날 수 있음 (알려진 한계)
	/// </summary>
	// 몸 루트의 방향과 자리를 쓰는 MonsterMeshBody.LateUpdate 보다 뒤에 돌아야 머리 자리를 한 프레임 늦게 읽지 않음
	[DefaultExecutionOrder(100)]
	public sealed class MonsterChainBody : MonoBehaviour
	{
		private const float TAU = Mathf.PI * 2f;

		[SerializeField, Tooltip("마디 트랜스폼. 0번이 머리, 뒤로 꼬리 순서. 머리는 부모가 옮김")] private Transform[] segments;
		[SerializeField, Min(0.01f), Tooltip("머리 크기 기준 앞마디와의 거리 (미터)")] private float spacing = 0.5f;
		[SerializeField, Tooltip("켜면 마디 크기 (월드 배율) 에 비례해 간격이 줄어듦. 꼬리가 작아지는 몸에서 구슬이 떨어져 보이지 않게")] private bool spacingFollowsScale = true;
		[SerializeField, Range(1f, 180f), Tooltip("이웃한 두 구간이 꺾일 수 있는 최대 각도")] private float maxBendDegrees = 35f;
		[Header("Wiggle")]
		[SerializeField, Min(0f), Tooltip("꼬리 끝에서 좌우로 굼실거리는 폭 (미터). 0 이면 굼실거림 없음")] private float wiggleMeters = 0.08f;
		[SerializeField, Min(0f), Tooltip("초당 굼실거림 횟수")] private float wiggleHertz = 2f;
		[SerializeField, Min(0f), Tooltip("마디마다 밀리는 위상 (라디안). 클수록 물결이 촘촘함")] private float wigglePhaseStep = 0.6f;

		private Vector3[] chain;
		// spacings[i] 는 i-1번과 i번 사이 거리. 켜질 때와 Layout 때 마디 크기로 다시 계산
		private float[] spacings;
		// 인스턴스마다 다른 굼실거림 시작 위상. 켜질 때마다 새로 뽑음
		private float phaseOffset;

		public int SegmentCount => segments.Length;

		private void OnEnable() => Initialize();

		/// <summary> 마디를 확인하고 사슬 버퍼를 준비해 머리 뒤로 폄. 켜질 때 불림 (EditMode 시험은 OnEnable 이 안 불려 직접 부름) </summary>
		public void Initialize()
		{
			if (IsValid() == false)
			{
				// 켜 둔 채로 두면 LateUpdate 가 매 프레임 널 참조를 내 진짜 오류가 묻힘
				enabled = false;
				throw new InvalidOperationException($"{name}: 마디가 2개 이상, 모두 채워져 있고 간격이 0 보다 커야 함");
			}
			if (chain == null || chain.Length != segments.Length)
			{
				chain = new Vector3[segments.Length];
				spacings = new float[segments.Length];
			}
			phaseOffset = UnityEngine.Random.value * TAU;
			Layout();
		}

		private void LateUpdate() => Step(Time.time);

		/// <summary> 머리 뒤로 마디를 굼실거림 없이 한 줄로 폄. 켜질 때와 순간이동 뒤에 부름 </summary>
		public void Layout()
		{
			Transform head = segments[0];
			RefreshSpacings();
			ChainFollowMath.Lay(chain, head.position, -head.forward, spacings);
			Apply(0f, 0f);
		}

		/// <summary> 머리 위치를 읽어 사슬을 한 걸음 따라오게 하고 마디 트랜스폼에 씀. time 은 굼실거림 위상 </summary>
		public void Step(float time)
		{
			chain[0] = segments[0].position;
			RefreshSpacings();
			ChainFollowMath.Follow(chain, spacings, maxBendDegrees);
			Apply(time, wiggleMeters);
		}

		// 크기는 매 걸음 읽음 (정예 배율과 눌림으로 바뀜). 앞뒤 두 마디 크기의 평균을 머리 크기로 나눠 간격에 곱함
		private void RefreshSpacings()
		{
			float headScale = segments[0].lossyScale.x;
			for (int i = 1; i < spacings.Length; i++)
			{
				float ratio = spacingFollowsScale && headScale > 0f
					? (segments[i - 1].lossyScale.x + segments[i].lossyScale.x) * 0.5f / headScale
					: 1f;
				spacings[i] = spacing * ratio;
			}
		}

		private bool IsValid()
		{
			if (segments == null || segments.Length < 2 || spacing <= 0f)
				return false;
			foreach (Transform segment in segments)
			{
				if (segment == null)
					return false;
			}
			return true;
		}

		private void Apply(float time, float wiggleAmount)
		{
			int lastIndex = chain.Length - 1;
			for (int i = 1; i < chain.Length; i++)
			{
				Vector3 forward = chain[i - 1] - chain[i];
				Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
				float tailWeight = (float)i / lastIndex;
				float wave = Mathf.Sin(time * wiggleHertz * TAU - i * wigglePhaseStep + phaseOffset);
				segments[i].position = chain[i] + right * (wave * wiggleAmount * tailWeight);
				segments[i].rotation = Quaternion.LookRotation(forward, Vector3.up);
			}
		}
	}
}

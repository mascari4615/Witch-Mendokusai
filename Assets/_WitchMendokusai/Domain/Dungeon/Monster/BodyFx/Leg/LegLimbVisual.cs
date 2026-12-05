using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 발 디딤 (MonsterLegStepper) 이 움직이는 발에 몸의 엉덩이를 잇는 두 마디 다리 모양. 계산은 LegLimbMath, 이 컴포넌트는 마디 막대의 위치, 방향, 길이 쓰기만 함
	/// - 마디 막대는 높이 2 지름 1 의 기본 원기둥 (Unity 기본 Cylinder) 을 가정. 이 몸 루트의 자식이어야 함
	/// - 발이 움직인 뒤에 그려야 해서 걸음 컴포넌트 (110) 다음
	/// </summary>
	[DefaultExecutionOrder(120)]
	public sealed class LegLimbVisual : MonoBehaviour
	{
		[Serializable]
		public struct Limb
		{
			[Tooltip("다리가 붙은 몸 마디")] public Transform hip;
			[Tooltip("hip 기준 다리가 몸에서 나오는 자리 (로컬)")] public Vector3 hipLocal;
			[Tooltip("MonsterLegStepper 가 움직이는 발")] public Transform foot;
			[Tooltip("있으면 두 마디 막대 대신 엉덩이, 무릎, 발을 지나는 매끈한 관으로 그림")] public TubeLimb tube;
			[Tooltip("엉덩이에서 무릎까지의 막대")] public Transform upper;
			[Tooltip("무릎에서 발까지의 막대")] public Transform lower;
			[Tooltip("다리 크기 배율 (0 보다 커야 함). 몸 마디가 작으면 다리 길이와 굵기도 같이 줄임")] public float scale;
		}

		[SerializeField] private Limb[] limbs;
		[SerializeField, Min(0.01f), Tooltip("엉덩이에서 무릎까지 길이 (월드 미터, 배율 1 기준)")] private float upperLength = 0.3f;
		[SerializeField, Min(0.01f), Tooltip("무릎에서 발까지 길이 (월드 미터, 배율 1 기준)")] private float lowerLength = 0.3f;
		[SerializeField, Min(0.001f), Tooltip("다리 굵기 (월드 미터, 배율 1 기준)")] private float thickness = 0.05f;

		[SerializeField, Min(0f), Tooltip("무릎이 위로 굽는 정도 (굽는 방향의 위 성분)")] private float kneeUpWeight = 1f;
		[SerializeField, Tooltip("무릎이 다리 축에 수직인 수평 방향 (월드 앞쪽, 카메라에서 먼 쪽) 으로 굽는 정도. 카메라가 뒤에서 비스듬히 내려다볼 때 위 굽힘과 겹치지 않고 꺾임이 보이게 함. 0 이면 위로만")] private float kneeForwardWeight = 0.8f;

		[SerializeField, Range(0f, 0.5f), Tooltip("관 다리가 엉덩이와 발을 잇는 선에서 최소한 이 비율 (거리 기준) 만큼은 휨. 다리가 펴져도 일자 막대로 보이지 않게. 막대 다리에는 안 쓰임")] private float minBowRatio = 0.22f;

		private readonly Vector3[] kneePath = new Vector3[3];

		private void OnEnable()
		{
			if (IsValid() == false)
			{
				enabled = false;
				throw new InvalidOperationException($"{name}: 다리 모양이 1개 이상, 모든 칸이 채워지고 배율이 0 보다 커야 함");
			}
		}

		private void LateUpdate() => Place();

		/// <summary> 모든 다리를 지금 발 위치에 맞춰 놓음 </summary>
		public void Place()
		{
			Vector3 awayFromCamera = AwayFromCamera();
			foreach (Limb limb in limbs)
			{
				Vector3 hipPoint = limb.hip.TransformPoint(limb.hipLocal);
				Vector3 footPoint = limb.foot.position;
				// 위로만 굽으면 위에서 내려다볼 때 다리가 일자 막대로 보임. 몸 앞쪽으로도 굽혀 위에서도 꺾임이 보이게 함
				Vector3 outward = Vector3.ProjectOnPlane(hipPoint - limb.hip.position, Vector3.up);
				Vector3 bendDirection = LegLimbMath.VisibleBend(hipPoint, footPoint, awayFromCamera, outward, kneeUpWeight, kneeForwardWeight);
				Vector3 knee = LegLimbMath.Knee(hipPoint, footPoint, upperLength * limb.scale, lowerLength * limb.scale, bendDirection);
				if (limb.tube != null)
				{
					kneePath[0] = hipPoint;
					kneePath[1] = LegLimbMath.EnsureBow(hipPoint, footPoint, knee, bendDirection, minBowRatio);
					kneePath[2] = footPoint;
					limb.tube.Rebuild(kneePath);
					continue;
				}
				float limbThickness = thickness * limb.scale;
				Stretch(limb.upper, hipPoint, knee, limbThickness);
				Stretch(limb.lower, knee, footPoint, limbThickness);
			}
		}

		// 막대를 두 점 사이에 놓음. 기본 원기둥은 높이 2 라 길이의 절반이 y 배율
		private static void Stretch(Transform bar, Vector3 from, Vector3 to, float barThickness)
		{
			Vector3 delta = to - from;
			float length = delta.magnitude;
			if (length <= 0f)
				return;
			float parentScale = bar.parent != null ? bar.parent.lossyScale.x : 1f;
			bar.position = (from + to) * 0.5f;
			bar.rotation = Quaternion.FromToRotation(Vector3.up, delta / length);
			bar.localScale = new Vector3(barThickness, length * 0.5f, barThickness) / parentScale;
		}

		// 카메라 시선의 수평 성분 (카메라에서 먼 쪽). 카메라가 돌아도 무릎이 위 굽힘과 겹쳐 일자로 보이지 않게. 카메라가 없으면 월드 앞쪽
		private static Vector3 AwayFromCamera()
		{
			Camera view = Camera.main;
			if (view == null)
				return Vector3.forward;
			Vector3 flat = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
			return flat.sqrMagnitude > FLAT_VIEW_MIN_SQUARE ? flat.normalized : Vector3.forward;
		}

		// 카메라가 거의 수직으로 내려다보면 수평 시선이 없어 월드 앞쪽으로 대체 (조정값 아님)
		private static readonly float FLAT_VIEW_MIN_SQUARE = 0.0001f;

		private bool IsValid()
		{
			if (limbs == null || limbs.Length == 0)
				return false;
			foreach (Limb limb in limbs)
			{
				if (limb.hip == null || limb.foot == null || (limb.tube == null && (limb.upper == null || limb.lower == null)) || limb.scale <= 0f)
					return false;
			}
			return true;
		}
	}
}

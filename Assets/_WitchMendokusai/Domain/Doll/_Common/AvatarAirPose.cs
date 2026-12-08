using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 뛰거나 떨어지는 동안의 자세. 점프 클립이 없어 애니메이터가 쓴 뒤 (LateUpdate) 뼈를 덧돌림
	/// 오를 때는 다리를 접고 팔을 벌리며, 떨어질 때는 다리를 펴고 팔을 더 벌림. 뼈가 없는 모델은 아무것도 안 함
	/// </summary>
	public sealed class AvatarAirPose : MonoBehaviour
	{
		[Serializable]
		public sealed class Settings
		{
			[Min(0f), Tooltip("세로 속도가 이보다 크면 공중으로 봄 (u/s)")] public float AirSpeed = 1.5f;
			[Min(0.01f), Tooltip("자세로 들어가고 나오는 부드러움 (초)")] public float BlendTime = 0.08f;
			[Tooltip("오를 때 허벅지를 앞으로 드는 각. 왼, 오른")] public Vector2 RiseThigh = new(75f, 5f);
			[Tooltip("오를 때 무릎을 접는 각. 왼, 오른")] public Vector2 RiseKnee = new(110f, 55f);
			[Tooltip("오를 때 팔을 벌리는 각")] public float RiseArm = 40f;
			[Tooltip("떨어질 때 허벅지를 앞으로 드는 각. 왼, 오른")] public Vector2 FallThigh = new(40f, -25f);
			[Tooltip("떨어질 때 무릎을 접는 각. 왼, 오른")] public Vector2 FallKnee = new(45f, 30f);
			[Tooltip("떨어질 때 팔을 벌리는 각")] public float FallArm = 60f;
		}

		private Settings settings;
		private Func<float> verticalSpeed;
		private Transform upperLegLeft;
		private Transform upperLegRight;
		private Transform lowerLegLeft;
		private Transform lowerLegRight;
		private Transform upperArmLeft;
		private Transform upperArmRight;
		private float airWeight;
		private float fallWeight;

		public void Bind(Settings poseSettings, Func<float> verticalSpeedSource)
		{
			settings = poseSettings;
			verticalSpeed = verticalSpeedSource;
			foreach (Transform bone in GetComponentsInChildren<Transform>(true))
			{
				switch (bone.name)
				{
					case "UpperLeg_L": upperLegLeft = bone; break;
					case "UpperLeg_R": upperLegRight = bone; break;
					case "LowerLeg_L": lowerLegLeft = bone; break;
					case "LowerLeg_R": lowerLegRight = bone; break;
					case "UpperArm_L": upperArmLeft = bone; break;
					case "UpperArm_R": upperArmRight = bone; break;
				}
			}
		}

		private void LateUpdate()
		{
			if (settings == null || upperLegLeft == null || upperLegRight == null || lowerLegLeft == null || lowerLegRight == null || upperArmLeft == null || upperArmRight == null)
				return;

			float speed = verticalSpeed();
			float blend = 1f - Mathf.Exp(-Time.deltaTime / settings.BlendTime);
			airWeight = Mathf.Lerp(airWeight, Mathf.Abs(speed) > settings.AirSpeed ? 1f : 0f, blend);
			fallWeight = Mathf.Lerp(fallWeight, speed < 0f ? 1f : 0f, blend);
			if (airWeight < 0.001f)
				return;

			Vector2 thigh = Vector2.Lerp(settings.RiseThigh, settings.FallThigh, fallWeight) * airWeight;
			Vector2 knee = Vector2.Lerp(settings.RiseKnee, settings.FallKnee, fallWeight) * airWeight;
			float arm = Mathf.Lerp(settings.RiseArm, settings.FallArm, fallWeight) * airWeight;
			Vector3 right = transform.right;
			Vector3 forward = transform.forward;
			upperLegLeft.Rotate(right, -thigh.x, Space.World);
			upperLegRight.Rotate(right, -thigh.y, Space.World);
			lowerLegLeft.Rotate(right, knee.x, Space.World);
			lowerLegRight.Rotate(right, knee.y, Space.World);
			upperArmLeft.Rotate(forward, -arm, Space.World);
			upperArmRight.Rotate(forward, arm, Space.World);
		}
	}
}

using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 조준 중 다리의 목표. HipYaw 는 몸 정면에서 골반을 트는 각 (도, 오른쪽이 양수), IsBackward 면 걸음을 거꾸로 재생 </summary>
	public readonly struct AimLegPose
	{
		public readonly float HipYaw;
		public readonly bool IsBackward;

		public AimLegPose(float hipYaw, bool isBackward)
		{
			HipYaw = hipYaw;
			IsBackward = isBackward;
		}
	}

	/// <summary>
	/// 몸은 조준 방향을 보고 다리는 이동을 따르게 하는 계산. 옆걸음과 뒷걸음 클립이 없어 앞걸음 하나를 골반 각과 재생 방향으로 나눠 씀
	/// 앞쪽 이동은 골반을 이동 방향으로, 뒤쪽 이동은 골반을 이동의 반대 방향으로 틀고 거꾸로 재생
	/// </summary>
	public static class AimLegMath
	{
		/// <summary> 몸 정면에서 이동 방향까지의 수평 각 (도, 오른쪽이 양수). 거의 멈췄으면 false </summary>
		public static bool TryMoveAngle(Vector3 bodyForward, Vector3 velocity, float minSpeed, out float angle)
		{
			bodyForward.y = 0f;
			velocity.y = 0f;
			angle = 0f;
			if (velocity.magnitude < minSpeed || bodyForward.sqrMagnitude < 0.0001f)
				return false;
			angle = Vector3.SignedAngle(bodyForward, velocity, Vector3.up);
			return true;
		}

		/// <summary> 뒷걸음은 backwardEnterAngle 을 넘어야 시작하고 backwardExitAngle 아래로 내려와야 끝남. 정확히 옆으로 갈 때 앞뒤가 번갈아 바뀌지 않게 </summary>
		public static AimLegPose Resolve(float moveAngle, bool wasBackward, float maxHipYaw, float backwardEnterAngle, float backwardExitAngle)
		{
			float size = Mathf.Abs(moveAngle);
			bool isBackward = wasBackward ? size >= backwardExitAngle : size > backwardEnterAngle;
			float hipYaw = isBackward ? moveAngle - Mathf.Sign(moveAngle) * 180f : moveAngle;
			return new AimLegPose(Mathf.Clamp(hipYaw, -maxHipYaw, maxHipYaw), isBackward);
		}
	}
}

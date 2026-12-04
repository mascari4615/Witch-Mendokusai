using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 촉수의 두 가지 자연스러운 움직임의 순수 수학
	/// - 쉴 때 흔들림 (IdleSway): 뿌리는 거의 가만, 끝으로 갈수록 크게, 마디마다 위상이 늦어 파동이 뿌리에서 끝으로 흐름
	/// - 목표 따라가기 (SpringStep): 감쇠 스프링이라 목표를 살짝 지나쳤다 가라앉고, 가까워질수록 느려짐. 최고 속도 제한
	/// - 트랜스폼은 MonsterReachChain, MonsterReachTargeter 몫
	/// </summary>
	public static class TentacleMotionMath
	{
		/// <summary>
		/// 마디 jointIndex (0 이 뿌리) 의 흔들림 각도 (도). axis 0 과 1 은 90도 어긋나 끝이 타원을 그림.
		/// 진폭은 뿌리 쪽 0 에서 끝에서 amplitudeDegrees 까지 선형, 위상은 마디마다 phasePerJoint (라디안) 씩 늦음
		/// </summary>
		public static float IdleSway(float time, int jointIndex, int jointCount, int axis, float amplitudeDegrees, float periodSeconds, float phasePerJoint)
		{
			if (jointCount < 2 || periodSeconds <= 0f)
				return 0f;
			float along = (float)jointIndex / (jointCount - 1);
			float phase = time * Mathf.PI * 2f / periodSeconds - jointIndex * phasePerJoint + axis * Mathf.PI * 0.5f;
			return amplitudeDegrees * along * Mathf.Sin(phase);
		}

		/// <summary> 감쇠 스프링 한 걸음. 위치와 속도를 deltaTime 만큼 진행. maxSpeed 가 0 이하면 속도 제한 없음 </summary>
		public static void SpringStep(ref Vector3 position, ref Vector3 velocity, Vector3 target, float stiffness, float damping, float deltaTime, float maxSpeed)
		{
			velocity += ((target - position) * stiffness - velocity * damping) * deltaTime;
			if (maxSpeed > 0f)
				velocity = Vector3.ClampMagnitude(velocity, maxSpeed);
			position += velocity * deltaTime;
		}
	}
}

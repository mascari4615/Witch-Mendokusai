using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 조준 중 골반을 이동 쪽으로 틀고 허리와 가슴을 그만큼 되돌려, 상체는 조준 방향에 두고 다리만 이동을 따르게 함. 계산은 AimLegMath
	/// 애니메이터가 쓴 뒤 (LateUpdate) 뼈를 덧돌림. 뼈가 없는 모델은 아무것도 안 함
	/// </summary>
	// 공중 자세, 머리카락 스프링, 눈물처럼 뼈 자리를 읽는 LateUpdate (0 이상) 보다 먼저
	[DefaultExecutionOrder(-10)]
	public sealed class AvatarAimLegs : MonoBehaviour
	{
		[Serializable]
		public sealed class Settings
		{
			[Range(0f, 90f), Tooltip("골반을 트는 최대 각 (도). 크면 옆걸음이 이동과 잘 맞지만 허리와 외투가 비틀림")] public float MaxHipYaw = 50f;
			[Range(90f, 180f), Tooltip("이동이 몸 정면에서 이 각을 넘으면 뒷걸음 시작")] public float BackwardEnterAngle = 110f;
			[Range(0f, 90f), Tooltip("뒷걸음 중 이동이 이 각 아래로 오면 앞걸음으로")] public float BackwardExitAngle = 75f;
			[Range(0f, 1f), Tooltip("되돌림 중 허리 뼈의 몫. 나머지는 가슴 뼈")] public float SpineShare = 0.5f;
			[Min(0.01f), Tooltip("골반이 도는 부드러움 (초). 조준에 들어가고 나올 때도 같음")] public float TurnSmoothTime = 0.1f;
			[Min(0.01f), Tooltip("앞걸음과 뒷걸음이 서로 바뀌는 데 걸리는 시간 (초)")] public float ReverseSeconds = 0.15f;
			[Min(0f), Tooltip("이보다 느리면 이동 방향을 안 봄 (u/s)")] public float MinMoveSpeed = 0.1f;
		}

		// 화면 밖이라 애니메이터가 뼈를 안 쓴 프레임에 내 회전이 쌓이지 않게, 지난번에 쓴 값 그대로면 쓰기 전 자세로 되돌림
		private struct TwistBone
		{
			private readonly Transform transform;
			private Quaternion baseLocalRotation;
			private Quaternion writtenLocalRotation;

			public TwistBone(Transform bone)
			{
				transform = bone;
				baseLocalRotation = bone.localRotation;
				writtenLocalRotation = bone.localRotation;
			}

			public void Restore()
			{
				if (transform.localRotation.Equals(writtenLocalRotation))
					transform.localRotation = baseLocalRotation;
				baseLocalRotation = transform.localRotation;
			}

			public void Twist(Vector3 axis, float angle)
			{
				if (angle != 0f)
					transform.Rotate(axis, angle, Space.World);
				writtenLocalRotation = transform.localRotation;
			}
		}

		// 이보다 작은 골반 각은 0 으로 봄
		private const float NEGLIGIBLE_YAW = 0.01f;

		private Settings settings;
		private Func<bool> canSteer;
		private Func<Vector3> velocitySource;
		private TwistBone hips;
		private TwistBone spine;
		private TwistBone chest;
		private bool hasBones;
		private bool isBackward;
		private float hipYaw;

		/// <summary> 걷기와 달리기의 재생 방향. 1 앞걸음, -1 뒷걸음, 바뀌는 동안 그 사이 </summary>
		public float PlayDirection { get; private set; } = 1f;

		public void Bind(Settings legSettings, Func<bool> canSteerSource, Func<Vector3> worldVelocitySource)
		{
			settings = legSettings;
			canSteer = canSteerSource;
			velocitySource = worldVelocitySource;
			Transform hipsBone = null;
			Transform spineBone = null;
			Transform chestBone = null;
			foreach (Transform bone in GetComponentsInChildren<Transform>(true))
			{
				switch (bone.name)
				{
					case "Hips": hipsBone = bone; break;
					case "Spine": spineBone = bone; break;
					case "Chest": chestBone = bone; break;
				}
			}
			hasBones = hipsBone != null && spineBone != null && chestBone != null;
			if (hasBones == false)
				return;
			hips = new TwistBone(hipsBone);
			spine = new TwistBone(spineBone);
			chest = new TwistBone(chestBone);
		}

		private void LateUpdate()
		{
			if (settings != null)
				Step(Time.deltaTime);
		}

		/// <summary> deltaTime 만큼 다리 목표를 따라가고 뼈에 씀. 애니메이터가 이번 프레임 자세를 쓴 뒤에 부름 </summary>
		public void Step(float deltaTime)
		{
			AimLegPose target = default;
			if (canSteer() && AimLegMath.TryMoveAngle(transform.forward, velocitySource(), settings.MinMoveSpeed, out float moveAngle))
				target = AimLegMath.Resolve(moveAngle, isBackward, settings.MaxHipYaw, settings.BackwardEnterAngle, settings.BackwardExitAngle);
			isBackward = target.IsBackward;
			PlayDirection = Mathf.MoveTowards(PlayDirection, isBackward ? -1f : 1f, 2f * deltaTime / settings.ReverseSeconds);
			hipYaw = Mathf.Lerp(hipYaw, target.HipYaw, 1f - Mathf.Exp(-deltaTime / settings.TurnSmoothTime));
			if (hasBones)
				ApplyTwist(Mathf.Abs(hipYaw) < NEGLIGIBLE_YAW ? 0f : hipYaw);
		}

		private void ApplyTwist(float yaw)
		{
			hips.Restore();
			spine.Restore();
			chest.Restore();
			// 허리와 가슴은 골반의 자식이라 같이 돈 만큼 되돌리면 가슴 위는 원래 방향
			Vector3 up = transform.up;
			hips.Twist(up, yaw);
			spine.Twist(up, -yaw * settings.SpineShare);
			chest.Twist(up, -yaw * (1f - settings.SpineShare));
		}
	}
}

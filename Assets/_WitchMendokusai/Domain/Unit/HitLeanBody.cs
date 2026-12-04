using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 맞은 방향으로 몸이 기울었다가 돌아오는 공용 반응. 계산은 HitLeanState, 이 컴포넌트는 소유자의 체력 이벤트 구독과 회전 쓰기만 함
	/// - 기울일 몸 (이 트랜스폼) 의 위쪽 부모 어딘가에 UnitHealth 가 있어야 함. 회전 축은 이 트랜스폼 위치 (발)
	/// - 몸을 돌리는 다른 코드 (PlayerRotation 처럼 현재 회전에서 이어 돌리는 쪽) 가 기울기에 오염되지 않게,
	///   매 프레임 가장 먼저 지난 기울기를 벗기고 (Update) 마지막에 새 기울기를 입힘 (LateUpdate)
	/// - 지속 피해 (StatusTick) 는 반응하지 않음. 몬스터 3D 몸은 자기 기울기를 가진 MonsterMeshBody 를 씀 (둘을 같이 달지 않음)
	/// </summary>
	// 다른 컴포넌트의 Update 보다 먼저 지난 기울기를 벗김
	[DefaultExecutionOrder(-1000)]
	public sealed class HitLeanBody : MonoBehaviour
	{
		[SerializeField, Min(0f), Tooltip("맞은 방향으로 몸이 밀리는 기울기 속도. 0 이면 기울지 않음")] private float impulse = 6f;
		[SerializeField, Range(0f, 60f), Tooltip("가장 크게 기울 수 있는 각도")] private float maxDegrees = 25f;
		[SerializeField, Min(0f), Tooltip("바로 서려는 세기. 클수록 빨리 돌아오고 잘게 떪")] private float stiffness = 120f;
		[SerializeField, Min(0f), Tooltip("기울어 흔들림이 잦아드는 속도")] private float damping = 9f;

		private UnitHealth health;
		private HitLeanState state;
		private Quaternion applied = Quaternion.identity;

		private void OnEnable()
		{
			health = GetComponentInParent<UnitHealth>();
			if (health == null)
				throw new InvalidOperationException($"{name}: UnitHealth 가 있는 몸 아래에 붙어야 함");
			health.OnTakeDamage += HandleDamage;
		}

		private void OnDisable()
		{
			if (health != null)
				health.OnTakeDamage -= HandleDamage;
			Strip();
			state = default;
		}

		private void HandleDamage(DamageInfo damageInfo)
		{
			if (damageInfo.type == DamageType.StatusTick)
				return;
			Hit(DamageDirection.Resolve(damageInfo, transform.position));
		}

		/// <summary> 맞아서 밀린 방향 (월드, y 는 무시) 으로 기울기 속도를 더함 </summary>
		public void Hit(Vector3 pushDirection) => state.Impulse(pushDirection, impulse);

		/// <summary> 입혀 둔 기울기를 벗겨 기울기 없는 회전으로 되돌림. 입힌 게 없으면 아무것도 안 함 </summary>
		public void Strip()
		{
			if (applied == Quaternion.identity)
				return;
			transform.rotation = Quaternion.Inverse(applied) * transform.rotation;
			applied = Quaternion.identity;
		}

		/// <summary> deltaTime 만큼 스프링을 진행하고 현재 기울기를 몸에 입힘. 먼저 Strip 이 된 상태여야 함 </summary>
		public void Apply(float deltaTime)
		{
			state.Step(deltaTime, stiffness, damping);
			applied = state.Rotation(maxDegrees);
			if (applied != Quaternion.identity)
				transform.rotation = applied * transform.rotation;
		}

		private void Update() => Strip();

		private void LateUpdate() => Apply(Time.deltaTime);
	}
}

using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	public enum MotorGroundState
	{
		Airborne = 0,
		Grounded = 1,
		// 추후 확장: SlopeSliding, Swimming, Climbing
	}

	/// <summary>
	/// Motor가 매 tick 갱신·contributor가 읽고 쓰는 공유 상태.
	/// Tick 시작 시 ResetPerTick()으로 일회성 데이터 초기화.
	/// </summary>
	public class MotorContext
	{
		// 위치/속도
		public Vector3 Position;
		public Vector3 Velocity;

		// 지면 상태
		public MotorGroundState GroundState;
		public Vector3 GroundNormal;
		public bool HasGroundNormal;

		// 입력 (외부에서 매 tick 주입)
		public Vector3 MoveDirection;

		// 이번 tick 입력이 원하는 수평 속도 (방향 곱하기 속도). 가속 전 목표값. InputContributor 가 채우고 JumpContributor 가 점프 순간 수평 속도로 씀. 차단이면 0
		public Vector3 IntendedHorizontalVelocity;

		// 게임 컨디션 (typing / paused / dead 등) 으로 입력이 차단된 상태. InputContributor가 horizontal=0 set.
		public bool BlockedByExternal;
		public bool SuppressGrounding;
		public bool FullBodySweep;

		// ExternalImpulseContributor가 horizontal velocity를 채우는 중 (dash / knockback 등).
		// Input은 자기 기여 보류, Jump는 점프 차단. ExternalImpulseContributor가 매 tick set/clear.
		public bool IsExternallyDriven;

		// 이번 tick 발생한 벽 충돌 노멀들 (디버그/이벤트 송출용)
		public readonly List<Vector3> WallContactNormals = new();

		// ★ 이번 tick 이 *실제로* 옮긴 거리. Velocity 는 「가려던 속도」를 sweep 이 깎은 값이라
		//   0 이 아니어도 몸은 한 발도 못 나갈 수 있다 — 둘을 같이 봐야 「벽에 눌림」과 「왕복」이 갈린다
		//   (실측: 전속 1.60 인데 4초 동안 제자리인 개체가 있었다).
		public Vector3 LastMoveDelta;

		// ★ 이번 tick 에 앞을 막은 그 벽. 「격자는 갈 수 있다는데 몸은 못 간다」를 만난 자리에서
		//   *무엇이* 막았는지를 이름으로 물을 수 있어야 한다 — 없으면 지도와 씬 중 어느 쪽이 틀렸는지
		//   영영 못 가른다(실측: 판 가장자리에서 갈 수 있는 칸인데 벽에 닿아 실제이동 0 이었다).
		public Collider LastWallCollider;

		public System.Action<Collider> OnHitCollider = delegate { };

		public void ResetPerTick()
		{
			WallContactNormals.Clear();
			LastWallCollider = null;
		}
	}
}

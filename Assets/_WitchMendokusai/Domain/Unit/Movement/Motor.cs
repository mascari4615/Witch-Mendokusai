using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// Kinematic Character Motor — sweep 기반 위치 결정 엔진.
	/// 캐릭터는 자기 위치를 자기가 결정한다. Rigidbody는 isKinematic=true / useGravity=false 전제.
	///
	/// 구조 (TASK-WM-029 — vertical 을 horizontal slide-iterate 프레임워크에서 분리):
	/// - Horizontal: <see cref="SweepAndSlide"/> — capsule cast 기반 collide-and-slide.
	///   Step offset / crease handling / wall slide / floor tangent slide 포함.
	/// - Vertical descent: <see cref="SweepDescend"/> — 발 중심 raycast 로 walkable + stable floor 찾기.
	///   CapsuleCast 의 sphere edge 가 cliff face 모서리를 잡는 spurious contact 회피.
	/// - Vertical ascent: <see cref="SweepAscend"/> — 머리 중심 raycast 로 ceiling 찾기.
	/// - Depenetration via ComputePenetration (시작 + sweep 후).
	/// - Ground stick (직전 grounded면 발 아래 짧은 거리 sweep 으로 ground 찾아 snap).
	/// </summary>
	public partial class Motor
	{
		// 알고리즘 파라미터 — 디자인 조절값이 아니라 구현 상수라 여기 남는다 (TASK-WM-199).
		// 조작감을 정하는 수치는 MotorTuning 으로 나갔다.
		private const int MAX_SLIDE_ITERATIONS = 4;
		private const float CAPSULE_SHRINK = 0.99f;
		// 0.1mm 이하만 생략. 1cm 임계값은 느린 스틱 이동을 매 tick 버림
		private const float MIN_REMAINING_SQR = 0.00000001f;
		private const int MAX_DEPENETRATION_ITERATIONS = 4;
		private const float MIN_CREASE_SIN_SQR = 0.01f;      // 두 wall normal 외적 크기 제곱이 이 값 이상이면 crease 처리
		private const float MIN_FLAT_NORMAL_SQR = 0.01f;     // 유닛 몸 법선을 수평으로 편 길이 제곱이 이보다 작으면 (머리 꼭대기) 진행 반대 방향을 벽으로
		private const float HEAD_ON_TANGENT_SQR = 0.04f;      // 벽 접선 성분이 원래 이동량의 20% 미만이면 정면 충돌
		private const float MIN_STEP_MAGNITUDE = 0.001f;     // step offset 시도할 잔여 horizontal 이동 최소량

		// 조작감 수치 — 매 사용 시 read (캐싱하면 인스펙터 변경이 런타임에 안 먹는다).
		private float SkinWidth => tuning.SkinWidth;
		private float WallNormalYMax => tuning.WallNormalYMax;
		private float GroundNormalYMin => tuning.GroundNormalYMin;
		private float GroundSnapDistance => tuning.GroundSnapDistance;
		private float GroundTouchDistance => tuning.GroundTouchDistance;
		private float StepOffsetHeight => tuning.StepOffsetHeight;
		private float StabilityProbeDistance => tuning.StabilityProbeDistance;
		private float RoundObstacleSidestep => tuning.RoundObstacleSidestep;

		private static readonly RaycastHit[] HIT_BUFFER = new RaycastHit[8];
		private static RaycastHit[] rayHitBuffer = new RaycastHit[8];
		// 충돌 콜백에서 다른 모터를 갱신해도 현재 조회 결과 보존
		private readonly Collider[] overlapBuffer = new Collider[16];

		private readonly Transform unitTransform;
		private readonly Rigidbody unitRigidBody;
		private readonly CapsuleCollider unitCapsule;
		private readonly bool ownCapsuleIsOnRoot;
		private readonly MotorTuning tuning;
		private readonly List<IVelocityContributor> contributors = new();
		private readonly MotorContext context = new();
		private Vector3 capsuleCenterOffset;
		private float capsuleHalfSegment;
		private float capsuleRadius;
		// 정면 충돌에서 비껴 가는 쪽. 유닛마다 고정해 프레임마다 좌우가 바뀌며 떨지 않게 함
		private readonly float sidestepSide;

		public MotorContext Context => context;
		public System.Func<MotorContext, float, bool> OverrideVelocity { get; set; }

		public Motor(Transform unitTransform, Rigidbody unitRigidBody, CapsuleCollider unitCapsule, MotorTuning tuning)
		{
			this.unitTransform = unitTransform;
			this.unitRigidBody = unitRigidBody;
			this.unitCapsule = unitCapsule;
			// 다른 Transform의 캡슐을 받는 호출은 기존 계층 필터를 유지.
			ownCapsuleIsOnRoot = unitCapsule.transform == unitTransform;
			this.tuning = tuning;
			sidestepSide = (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(unitTransform) & 1) == 0 ? 1f : -1f;
		}

		public void AddContributor(IVelocityContributor contributor) => contributors.Add(contributor);

		public void Tick(float deltaTime)
		{
			// 한 tick의 모든 질의가 같은 충돌체 형상 사용. 다음 tick에서 자세와 배율 재반영.
			MotorQueryStats.CountTick();
			Vector3 scale = unitTransform.lossyScale;
			float radius = unitCapsule.radius;
			capsuleCenterOffset = unitTransform.TransformVector(unitCapsule.center);
			capsuleHalfSegment = Mathf.Max(0f, (unitCapsule.height * 0.5f - radius) * scale.y);
			capsuleRadius = radius * Mathf.Max(scale.x, scale.z);

			Vector3 position = unitRigidBody.position;
			Depenetrate(ref position);

			context.Position = position;
			context.ResetPerTick();

			// 직전 tick 이 남긴 접지 상태 = 이번 tick 에 「붙여도 되는지」의 유일한 근거.
			// (예전엔 wasGroundedPrevTick 이라는 별도 플래그가 이 일만 하고 있었다.)
			bool wasGrounded = context.GroundState == MotorGroundState.Grounded;
			ResolveGround(ref position, wasGrounded);
			bool groundedAtTickStart = context.GroundState == MotorGroundState.Grounded;

			if (OverrideVelocity == null || OverrideVelocity(context, deltaTime) == false)
			{
				for (int i = 0; i < contributors.Count; i++)
					contributors[i].Contribute(context, deltaTime);
			}

			Vector3 velocity = context.Velocity;
			Vector3 horizontalDelta = new(velocity.x * deltaTime, 0f, velocity.z * deltaTime);
			float verticalDeltaY = velocity.y * deltaTime;

			Vector3 newPosition = context.FullBodySweep
				? SweepTraversal(position, velocity * deltaTime) : SweepAndSlide(position, horizontalDelta);
			if (context.FullBodySweep == false && verticalDeltaY < 0f)
				newPosition = SweepDescend(newPosition, verticalDeltaY);
			else if (context.FullBodySweep == false && verticalDeltaY > 0f)
				newPosition = SweepAscend(newPosition, verticalDeltaY);

			// 이동이 끝난 *최종* 위치에서 같은 규칙으로 접지를 다시 결정한다.
			// 시작 위치 기준 판정만 쓰면 수평 이동 뒤 stale 이 된다 (TASK-WM-029-B).
			ResolveGround(ref newPosition, groundedAtTickStart);

			Depenetrate(ref newPosition);

			unitRigidBody.MovePosition(newPosition);
			context.LastMoveDelta = newPosition - position;
			context.Position = newPosition;
		}

		/// <summary>
		/// 접지 판정 단일 정본 (TASK-WM-029-B). 발 밑으로 한 번 훑어서 세 가지를 *같이* 결정한다:
		/// ① Grounded / Airborne ② ground normal ③ **표면에 붙이는 위치 보정**.
		///
		/// 왜 붙이기까지 여기서 하나 — 판정과 보정이 따로 놀면 「Grounded 인데 공중에 뜬」 상태가 생긴다.
		/// 예전 구조가 정확히 그랬다: 판정은 발 밑 0.2m 까지를 접지로 쳐주는데, Grounded 가 되는 순간
		/// 중력은 0 으로 눌리고 snap 은 Airborne 일 때만 돌았다 → 그 간격을 닫아주는 주체가 없었다.
		/// 실측(EditMode): 낮은 턱을 내려가면 0.1m 뜬 채로 걷고, 낙하 뒤엔 0.14m 위에 멈춰 섰다.
		///
		/// <paramref name="allowSnapDown"/> = 직전에 서 있었나. 서 있었다면 계단·낮은 턱을 따라
		/// <see cref="GroundSnapDistance"/> 까지 붙여 내려가고, 아니었다면(낙하 중) 발끝에 정말
		/// 닿았을 때만 접지로 친다 — 떨어지는 캐릭터를 공중에서 낚아채지 않도록.
		/// 위로 솟는 중(점프)이면 어떤 경우에도 안 붙인다. 붙이면 점프가 도로 땅에 눌러앉는다.
		/// </summary>
		private void ResolveGround(ref Vector3 position, bool allowSnapDown)
		{
			if (context.SuppressGrounding)
			{
				context.GroundState = MotorGroundState.Airborne;
				context.HasGroundNormal = false;
				return;
			}
			GetCapsuleEnds(position, out Vector3 capsuleBottom, out _, out float radius);
			Vector3 feet = capsuleBottom - Vector3.up * radius;
			Vector3 origin = feet + Vector3.up * SkinWidth;

			bool rising = context.Velocity.y > 0f;
			float reach = (allowSnapDown && rising == false) ? GroundSnapDistance : GroundTouchDistance;
			float castDistance = SkinWidth + reach;

			if (RaycastOutsideBody(origin, Vector3.down, castDistance, out RaycastHit hit) == false || IsWalkable(hit) == false)
			{
				context.GroundState = MotorGroundState.Airborne;
				context.HasGroundNormal = false;
				return;
			}

			// 표면 위로 내려놓는다 — 「떠 있는 Grounded」를 없애는 대목.
			//
			// ★ 얼마나 내려놓을지는 ray 가 아니라 *캡슐* 이 정한다. 발 중심 ray 거리만큼 내리면
			//   비탈에서 캡슐 아랫부분이 오르막 쪽 지면을 파고들고, 그걸 Depenetrate 가 법선
			//   방향(비탈에선 옆으로도 향한다)으로 밀어낸다 → 스냅과 밀어내기가 매 tick 싸우며
			//   흘러내린다. 실측: 30° 비탈에서 60 tick 에 2.3m.
			//   ray 는 「땅 위에 있나」를, 캡슐 sweep 은 「어디까지 내려갈 수 있나」를 답한다.
			float dropDistance = 0f;
			// 평지의 스킨 간격 안에서는 추가 하강 생략
			// 경사, 낮은 턱과 낙하는 기존 캡슐 질의로 가장자리 충돌 확인
			float restingRayDistance = SkinWidth + Mathf.Max(0f, SkinWidth - radius * (1f - CAPSULE_SHRINK));
			bool flatAtRest = Mathf.Approximately(hit.normal.y, 1f) &&
				(hit.distance <= restingRayDistance || Mathf.Approximately(hit.distance, restingRayDistance));
			if (flatAtRest == false && CapsuleSweep(position, Vector3.down, reach + SkinWidth, out RaycastHit capsuleHit))
				dropDistance = Mathf.Max(0f, capsuleHit.distance - SkinWidth);

			if (dropDistance > 0f)
				position += Vector3.down * dropDistance;

			context.GroundState = MotorGroundState.Grounded;
			context.GroundNormal = hit.normal;
			context.HasGroundNormal = true;
			if (context.Velocity.y < 0f)
				context.Velocity.y = 0f;
			context.Position = position;
		}

		/// <summary>
		/// 캡슐이 다른 collider와 겹쳐있으면 ComputePenetration으로 빼낸다. 최대 N회 수렴.
		/// </summary>
		private void Depenetrate(ref Vector3 position)
		{
			for (int iteration = 0; iteration < MAX_DEPENETRATION_ITERATIONS; iteration++)
			{
				GetCapsuleEnds(position, out Vector3 capsuleBottom, out Vector3 capsuleTop, out float radius);

				int overlapCount = Physics.OverlapCapsuleNonAlloc(
					capsuleBottom,
					capsuleTop,
					radius * CAPSULE_SHRINK,
					overlapBuffer,
					~0,
					QueryTriggerInteraction.Ignore);
				MotorQueryStats.CountOverlapCapsule(overlapCount, overlapBuffer.Length);

				if (overlapCount == 0)
					return;

				Vector3 totalCorrection = Vector3.zero;
				bool anyCorrection = false;

				for (int i = 0; i < overlapCount; i++)
				{
					Collider other = overlapBuffer[i];
					overlapBuffer[i] = null;
					if (other == null || (ownCapsuleIsOnRoot && other == unitCapsule))
						continue;
					Transform otherTransform = other.transform;
					if (otherTransform.IsChildOf(unitTransform))
						continue;

					MotorQueryStats.CountComputePenetration();
					if (Physics.ComputePenetration(
						unitCapsule,
						position,
						unitTransform.rotation,
						other,
						otherTransform.position,
						otherTransform.rotation,
						out Vector3 direction,
						out float distance))
					{
						context.OnHitCollider.Invoke(other);
						totalCorrection += direction * distance;
						anyCorrection = true;
					}
				}

				if (anyCorrection == false)
					return;

				position += totalCorrection;
			}
		}

		/// <summary>
		/// 발 정 직 아래로 짧은 raycast — walkable ground 있으면 stable. 절벽 끝 capsule 일부만 걸친 경우는
		/// capsule sweep은 hit이지만 정 직 아래 ray는 miss → unstable. 표준 KCC stability 기준.
		/// capsuleBottom은 capsule segment center(sphere center)이므로 실제 발은 그보다 radius만큼 아래.
		/// </summary>
		private bool IsStableGroundDirectlyBelow(Vector3 capsuleBottom, float radius)
		{
			Vector3 feet = capsuleBottom - Vector3.up * radius;
			Vector3 origin = feet + Vector3.up * SkinWidth;
			float distance = SkinWidth + StabilityProbeDistance;
			return RaycastOutsideBody(origin, Vector3.down, distance, out RaycastHit hit) && IsWalkable(hit);
		}

		private bool RaycastOutsideBody(Vector3 origin, Vector3 direction, float distance, out RaycastHit closestHit)
		{
			// 보통의 지면/천장은 최근접 한 건으로 판정. 자기 몸이 먼저 잡힌 경우만 전체 조회
			MotorQueryStats.CountRaycast();
			if (Physics.Raycast(origin, direction, out closestHit, distance, ~0, QueryTriggerInteraction.Ignore) == false)
				return false;
			if (closestHit.collider.transform.IsChildOf(unitTransform) == false)
				return true;

			int hitCount;
			do
			{
				hitCount = Physics.RaycastNonAlloc(origin, direction, rayHitBuffer, distance, ~0, QueryTriggerInteraction.Ignore);
				MotorQueryStats.CountRaycastAll(hitCount, rayHitBuffer.Length);
				if (hitCount < rayHitBuffer.Length)
					break;
				// 포화 결과의 순서는 최근접 보장 없음. 자기 충돌체가 많아도 외부 지면 누락 방지
				System.Array.Resize(ref rayHitBuffer, rayHitBuffer.Length * 2);
			} while (true);

			float closestDistance = float.PositiveInfinity;
			closestHit = default;
			for (int i = 0; i < hitCount; i++)
			{
				RaycastHit hit = rayHitBuffer[i];
				if (hit.collider == null)
					continue;
				if (hit.collider.transform.IsChildOf(unitTransform))
					continue;
				if (hit.distance < closestDistance)
				{
					closestDistance = hit.distance;
					closestHit = hit;
				}
			}

			return closestHit.collider != null;
		}

		private bool IsWalkable(RaycastHit hit)
		{
			return hit.normal.y >= GroundNormalYMin;
		}
	}
}

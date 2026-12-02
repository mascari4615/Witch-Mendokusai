using System;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 적 군중 Motor 비용 기준선 벤치. 평지 위 N 마리 캡슐이 가운데 플레이어를 향해 이동
	/// 판정은 느슨 (완주, 값 유한, 질의 계측 일치). 숫자는 로그 한 줄 ([ENEMY-PERF]) 로 기록
	///
	/// 한 단계는 Play 의 FixedUpdate 한 바퀴와 같은 순서.
	/// 모든 몸의 위치를 쓰고 동기화한 뒤, 각 모터가 Tick 한다 (서로 직전 단계의 자리를 봄).
	/// 측정 구간은 Motor.Tick 반복과 위치 동기화 둘, 따로 측정
	/// 에디터 값이라 Player 빌드 값과 섞어 해석 금지
	/// </summary>
	public sealed class MotorCrowdBenchTest
	{
		private static readonly int MEASURE_STEPS = 100;
		private static readonly int WARM_UP_ENEMY_COUNT = 100;
		private static readonly int WARM_UP_STEPS = 100;
		private static readonly float CHASE_SPEED = 3f;
		private static readonly float RING_INNER_RADIUS = 8f;
		private static readonly int RING_BAND_COUNT = 8;
		private static readonly float GOLDEN_ANGLE = 2.399963f;
		private static readonly float GROUND_HALF_EXTENT = 200f;
		private static readonly float START_HEIGHT = 0.01f;

		// 첫 케이스가 JIT 와 PhysX 첫 사용 비용을 떠안아 값이 부풀지 않게 버려지는 군중을 한 번 굴림
		[OneTimeSetUp]
		public void WarmUp()
		{
			using (Crowd crowd = new(WARM_UP_ENEMY_COUNT))
			{
				for (int step = 0; step < WARM_UP_STEPS; step++)
					crowd.Step();
			}
		}

		// 앞 셋은 접근 중 (짧은 예열), 뒤 둘은 플레이어 둘레에 뭉친 뒤 (긴 예열 8초) 의 밀집 상태
		[TestCase(100, 20)]
		[TestCase(300, 20)]
		[TestCase(500, 20)]
		[TestCase(300, 400)]
		[TestCase(500, 400)]
		public void Crowd_chases_player_and_reports_motor_cost(int enemyCount, int warmupSteps)
		{
			using (Crowd crowd = new(enemyCount))
			{
				float startMeanDistance = crowd.MeanDistanceToPlayer();
				for (int step = 0; step < warmupSteps; step++)
					crowd.Step();

				crowd.ResetTimers();
				MotorQueryStats.Snapshot before = MotorQueryStats.Capture();
				for (int step = 0; step < MEASURE_STEPS; step++)
					crowd.Step();
				MotorQueryStats.Snapshot window = MotorQueryStats.Capture().Since(before);

				Assert.That(crowd.AllFinite(), Is.True, "군중 위치에 NaN 이나 무한대가 생겼다");
				Assert.That(crowd.MeanDistanceToPlayer(), Is.LessThanOrEqualTo(startMeanDistance + 0.01f),
					"군중이 플레이어로 다가가지 않고 멀어졌다");
				if (MotorQueryStats.IsEnabled)
					Assert.That(window.Ticks, Is.EqualTo((long)enemyCount * MEASURE_STEPS), "Motor.Tick 횟수와 계측 횟수가 다르다");

				double motorTicks = (double)enemyCount * MEASURE_STEPS;
				double tickMilliseconds = crowd.TickMilliseconds();
				double syncMilliseconds = crowd.SyncMilliseconds();
				double perEnemyMicroseconds = tickMilliseconds * 1000d / motorTicks;
				double ticks = Math.Max(1L, window.Ticks);
				string line = FormattableString.Invariant($"[ENEMY-PERF] n={enemyCount} warmup={warmupSteps} steps={MEASURE_STEPS} ")
					+ FormattableString.Invariant($"stepTickMs={tickMilliseconds / MEASURE_STEPS:F3} stepSyncMs={syncMilliseconds / MEASURE_STEPS:F3} motorTickUs={perEnemyMicroseconds:F2} ")
					+ FormattableString.Invariant($"perTick capsuleCast={window.CapsuleCasts / ticks:F2} overlap={window.OverlapCapsules / ticks:F2} ")
					+ FormattableString.Invariant($"raycast={window.Raycasts / ticks:F2} rayAll={window.RaycastAllFallbacks / ticks:F3} ")
					+ FormattableString.Invariant($"penetration={window.ComputePenetrations / ticks:F2} total={window.TotalQueries / ticks:F2} ")
					+ FormattableString.Invariant($"saturation castBuf8={window.CapsuleCastSaturations} overlapBuf16={window.OverlapCapsuleSaturations} rayAllBuf={window.RaycastAllSaturations} ")
					+ FormattableString.Invariant($"statsEnabled={MotorQueryStats.IsEnabled} meanDistance={startMeanDistance:F2}->{crowd.MeanDistanceToPlayer():F2} editor={Application.isEditor}");
				UnityEngine.Debug.Log(line);
			}
		}

		/// <summary> 몸의 위치를 향해 수평으로 CHASE_SPEED 로 걷는 대역. 실물 적 AI 의 직진 추적과 같은 모양 </summary>
		private sealed class ChaseContributor : IVelocityContributor
		{
			private readonly Vector3 targetPosition;

			public ChaseContributor(Vector3 targetPosition)
			{
				this.targetPosition = targetPosition;
			}

			public void Contribute(MotorContext context, float deltaTime)
			{
				Vector3 toTarget = targetPosition - context.Position;
				toTarget.y = 0f;
				if (toTarget.sqrMagnitude < 0.0001f)
				{
					context.Velocity.x = 0f;
					context.Velocity.z = 0f;
					return;
				}
				Vector3 direction = toTarget.normalized;
				context.Velocity.x = direction.x * CHASE_SPEED;
				context.Velocity.z = direction.z * CHASE_SPEED;
			}
		}

		private sealed class Crowd : IDisposable
		{
			private readonly GameObject root;
			private readonly Transform[] transforms;
			private readonly Rigidbody[] rigidBodies;
			private readonly Motor[] motors;
			private readonly Vector3[] positions;
			private readonly Vector3 playerPosition;
			private long tickTimestamps;
			private long syncTimestamps;

			public Crowd(int enemyCount)
			{
				root = new GameObject("MotorCrowdBench.Root");

				GameObject ground = new("MotorCrowdBench.Ground");
				ground.transform.SetParent(root.transform, false);
				ground.transform.position = new Vector3(0f, -0.5f, 0f);
				ground.transform.localScale = new Vector3(GROUND_HALF_EXTENT * 2f, 1f, GROUND_HALF_EXTENT * 2f);
				ground.AddComponent<BoxCollider>();

				playerPosition = new Vector3(0f, START_HEIGHT, 0f);
				CreateBody("MotorCrowdBench.Player", playerPosition, out _, out _);

				transforms = new Transform[enemyCount];
				rigidBodies = new Rigidbody[enemyCount];
				motors = new Motor[enemyCount];
				positions = new Vector3[enemyCount];
				MotorTuning tuning = new();
				for (int index = 0; index < enemyCount; index++)
				{
					float angle = index * GOLDEN_ANGLE;
					float radius = RING_INNER_RADIUS + index % RING_BAND_COUNT;
					Vector3 position = new(Mathf.Cos(angle) * radius, START_HEIGHT, Mathf.Sin(angle) * radius);
					CapsuleCollider capsule = CreateBody("MotorCrowdBench.Enemy" + index, position, out transforms[index], out rigidBodies[index]);
					positions[index] = position;
					motors[index] = new Motor(transforms[index], rigidBodies[index], capsule, tuning);
					motors[index].AddContributor(new ChaseContributor(playerPosition));
					motors[index].AddContributor(new GravityContributor());
				}
				Physics.SyncTransforms();
			}

			private CapsuleCollider CreateBody(string bodyName, Vector3 position, out Transform bodyTransform, out Rigidbody bodyRigidBody)
			{
				GameObject body = new(bodyName);
				body.transform.SetParent(root.transform, false);
				body.transform.position = position;
				CapsuleCollider capsule = body.AddComponent<CapsuleCollider>();
				capsule.height = MotorTestHarness.CAPSULE_HEIGHT;
				capsule.radius = MotorTestHarness.CAPSULE_RADIUS;
				capsule.center = new Vector3(0f, MotorTestHarness.CAPSULE_HEIGHT * 0.5f, 0f);
				bodyRigidBody = body.AddComponent<Rigidbody>();
				bodyRigidBody.isKinematic = true;
				bodyRigidBody.useGravity = false;
				bodyRigidBody.position = position;
				bodyTransform = body.transform;
				return capsule;
			}

			public void ResetTimers()
			{
				tickTimestamps = 0;
				syncTimestamps = 0;
			}

			public double TickMilliseconds() => tickTimestamps * 1000d / Stopwatch.Frequency;

			public double SyncMilliseconds() => syncTimestamps * 1000d / Stopwatch.Frequency;

			public void Step()
			{
				long syncStart = Stopwatch.GetTimestamp();
				for (int index = 0; index < motors.Length; index++)
				{
					transforms[index].position = positions[index];
					rigidBodies[index].position = positions[index];
				}
				Physics.SyncTransforms();
				syncTimestamps += Stopwatch.GetTimestamp() - syncStart;

				long tickStart = Stopwatch.GetTimestamp();
				for (int index = 0; index < motors.Length; index++)
					motors[index].Tick(MotorTestHarness.FIXED_DELTA_TIME);
				tickTimestamps += Stopwatch.GetTimestamp() - tickStart;

				for (int index = 0; index < motors.Length; index++)
					positions[index] = motors[index].Context.Position;
			}

			public float MeanDistanceToPlayer()
			{
				float sum = 0f;
				for (int index = 0; index < positions.Length; index++)
				{
					Vector3 offset = positions[index] - playerPosition;
					offset.y = 0f;
					sum += offset.magnitude;
				}
				return sum / positions.Length;
			}

			public bool AllFinite()
			{
				for (int index = 0; index < positions.Length; index++)
				{
					Vector3 position = positions[index];
					if (float.IsFinite(position.x) == false || float.IsFinite(position.y) == false || float.IsFinite(position.z) == false)
						return false;
				}
				return true;
			}

			public void Dispose()
			{
				if (root != null)
					UnityEngine.Object.DestroyImmediate(root);
			}
		}
	}
}

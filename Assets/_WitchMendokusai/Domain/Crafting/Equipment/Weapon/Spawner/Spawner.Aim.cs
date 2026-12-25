using UnityEngine;

namespace WitchMendokusai
{
	// 조준 부품. 마지막 이동 방향, 적 밀집 지점, 회전 발사 각
	public partial class Spawner
	{
		[Header("Move aim")]
		[SerializeField, Min(0f), Tooltip("마지막 이동 방향을 따라 도는 빠르기 (초당). 0 이면 즉시")] private float moveAimFollowRate = 15f;
		[SerializeField, Tooltip("마지막 이동 방향의 반대쪽으로 냄")] private bool reverseAim = false;
		[SerializeField, Min(0f), Tooltip("플레이어 뒤 위치 전략에서 뒤로 떨어질 거리 (월드 단위)")] private float behindDistance = 1f;

		[Header("Dense cluster")]
		[SerializeField, Min(0.1f), Tooltip("한 무리로 보는 반지름 (월드 단위)")] private float clusterRadius = 2.5f;
		[SerializeField, Min(1), Tooltip("무리로 치는 최소 적 수. 이보다 적으면 이번 발은 건너뜀")] private int clusterMinCount = 1;

		[Header("Rotating angle")]
		[SerializeField, Tooltip("발마다 누적으로 더해지는 각도. 조준 방향과 고리 위치가 같이 돎. 0 이면 끔")] private float shotStepDegrees = 0f;
		[SerializeField, Tooltip("한 번 낼 때마다 시작각에 더하는 각도")] private float volleyStepDegrees = 0f;

		[Header("Center aim")]
		[SerializeField, Min(0f), Tooltip("중앙 조준 탄이 나가는 높이 (발 기준, 월드 단위). 어깨 높이. 위치 전략이 Player 일 때만")] private float muzzleHeight = 0.9f;
		[SerializeField, Min(0f), Tooltip("중앙 조준 탄이 몸에서 조준점 쪽으로 떨어진 거리 (월드 단위). 몸 앞에서 나가게. 위치 전략이 Player 일 때만")] private float muzzleForwardDistance = 0.4f;

		[Header("Slope")]
		[SerializeField, Min(0.1f), Tooltip("근접 판정을 눕힐 땅을 재는 거리 (몸 앞, 월드 단위)")] private float slopeReach = 2f;
		[SerializeField, Range(0f, 80f), Tooltip("이보다 가파른 땅은 벽으로 보고 수평으로 냄 (도)")] private float slopeMaxDegrees = 50f;

		// 몸을 떠나 날아가는 것 (탄, 던진 무기) 인지. 제자리 판정 (베기, 휘두르기) 은 거짓
		private bool FliesAway => prefabToSpawn.TryGetComponent(out BulletMovement _)
			|| prefabToSpawn.TryGetComponent(out ReturningMovement _)
			|| prefabToSpawn.TryGetComponent(out ShurikenMovement _);

		private readonly MoveAimTracker moveAim = new();
		private readonly System.Collections.Generic.List<IShotReceiver> shotReceiverBuffer = new();
		private float angleCursor;

		private bool UsesMoveAim => spawnAimStrategy == SpawnAimStrategy.LastMoveDirection || spawnPositionStrategy == SpawnPositionStrategy.BehindPlayer || silhouettePrefab != null;

		private struct ShotPlan
		{
			public bool HasPosition;
			public Vector3 Position;
			public float Angle;
		}

		private void Update()
		{
			if (UsesMoveAim && playerProvider.HasPlayer && playerProvider.HasObject)
				TickMoveAim(Time.deltaTime);
		}

		// 중앙 조준 전략의 발사 위치. 몸 앞 어깨 높이. 위치 전략이 Player 가 아니면 (고리, 적 위치 등) 정한 자리 그대로
		private Vector3 ApplyMuzzle(Vector3 position)
		{
			if (spawnAimStrategy != SpawnAimStrategy.CenterAim || spawnPositionStrategy != SpawnPositionStrategy.Player)
				return position;
			Player player = playerProvider.Current;
			return CenterAim.MuzzlePosition(position, player.AimPos, muzzleHeight, muzzleForwardDistance, player.transform.forward);
		}

		// 중앙 조준점이 정해진 상태 (전투 시야) 면 (조준점 - 발사 위치) 로 위아래 포함. 아니면 조준 (Aim) 과 같은 방향이고 땅 평면
		private Vector3 ResolveCenterAimDirection(Vector3 muzzle, out bool keepsPitch)
		{
			Player player = playerProvider.Current;
			keepsPitch = player.AimSource == AimSource.Center;
			return keepsPitch
				? CenterAim.ShotDirection(muzzle, player.AimPos, player.AimDirection)
				: player.AimDirection;
		}

		private void TickMoveAim(float deltaTime)
		{
			moveAim.Tick(playerProvider.CurrentObject.UnitMovement.LookDirection, moveAimFollowRate, deltaTime);
		}

		private bool TryGetDensePoint(Vector3 origin, out Vector3 point)
			=> DensityTargeting.TryFindDensestMonsters(origin, targetRange, clusterRadius, clusterMinCount, out point, out _);

		private void AdvanceAngle(int shotCount) => angleCursor = Mathf.Repeat(angleCursor + shotStepDegrees * shotCount + volleyStepDegrees, 360f);

		// 이번 번의 자리를 미리 정함. 발 i 의 각도는 시작각 + 발 간격 x i
		private ShotPlan[] PlanVolley()
		{
			transform.position = playerProvider.Current.transform.position;
			int count = SpawnCount;
			float baseAngle = angleCursor;
			AdvanceAngle(count);
			ShotPlan[] plan = new ShotPlan[count];
			for (int i = 0; i < count; i++)
			{
				float angle = baseAngle + shotStepDegrees * i;
				plan[i].Angle = angle;
				plan[i].HasPosition = TryGetSpawnPosition(i, count, angle, out plan[i].Position);
			}
			return plan;
		}
	}
}

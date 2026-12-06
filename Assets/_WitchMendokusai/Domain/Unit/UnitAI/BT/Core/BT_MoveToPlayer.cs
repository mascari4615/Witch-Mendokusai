using UnityEngine;
using UnityEngine.AI;
using static WitchMendokusai.NodeHelper;

namespace WitchMendokusai
{
	public class BT_MoveToPlayer : BTRunner
	{
		private Vector3 moveDest;
		private NavMeshPath path;
		private Vector3[] corners;
		private int cornerIndex;
		private int cornerCount;
		private float nextPathTime;
		private ChasePathQuality quality;
		private ChasePatience patience;

		public BT_MoveToPlayer(UnitObject unitObject, PlayerProvider playerProvider) : base(unitObject)
		{
			this.playerProvider = playerProvider;
		}

		protected override Node MakeNode()
		{
			return
				Selector
				(
					Sequence
					(
						Action(SetDestinationPlayer),
						Action(MoveToDestination),
						Action(UpdateSpriteFlip)
					)
				);
		}

		private BTState SetDestinationPlayer()
		{
			moveDest = playerProvider.Current.transform.position;
			return BTState.Success;
		}

		private BTState MoveToDestination()
		{
			Vector3 position = unitObject.transform.position;
			LayeredDungeonTerrain terrain = LayeredDungeonTerrain.Active;
			Vector3 direction = terrain != null
				? unitObject.transform.InverseTransformDirection(ChaseDirection(terrain, position))
				: moveDest - position;
			unitObject.UnitMovement.SetMoveDirection(direction.normalized);
			return BTState.Success;
		}

		// 길이 닿으면 모퉁이를 따라가고, 닿지 않으면 (플레이어가 공중이거나 높은 단) 멈추지 않고 수평으로 다가감.
		// 인내심 시간이 지나면 잠시 기다린 뒤 다시 시도
		private Vector3 ChaseDirection(LayeredDungeonTerrain terrain, Vector3 position)
		{
			RefreshPath(terrain, position);
			ChaseMode mode = patience.Update(Time.time, quality, cornerIndex < cornerCount, terrain.ChasePatienceSeconds, terrain.ChaseWaitSeconds);
			switch (mode)
			{
				case ChaseMode.FollowPath:
					return FollowCorners(terrain, position);
				case ChaseMode.Approach:
					Vector3 toPlayer = moveDest - position;
					toPlayer.y = 0f;
					return toPlayer;
				default:
					return Vector3.zero;
			}
		}

		private void RefreshPath(LayeredDungeonTerrain terrain, Vector3 position)
		{
			if (Time.time < nextPathTime)
				return;
			path ??= new NavMeshPath();
			corners ??= new Vector3[16];
			nextPathTime = Time.time + terrain.RepathSeconds;
			cornerIndex = 1;
			cornerCount = 0;
			quality = terrain.CalculateChasePath(position, moveDest, path);
			if (quality == ChasePathQuality.Lost)
				return;
			cornerCount = path.GetCornersNonAlloc(corners);
			if (cornerCount == corners.Length)
			{
				corners = path.corners;
				cornerCount = corners.Length;
			}
		}

		private Vector3 FollowCorners(LayeredDungeonTerrain terrain, Vector3 position)
		{
			while (cornerIndex < cornerCount)
			{
				Vector3 direction = corners[cornerIndex] - position;
				direction.y = 0f;
				if (direction.sqrMagnitude > terrain.CornerReachSquared)
					return direction;
				cornerIndex++;
			}
			return Vector3.zero;
		}

		private BTState UpdateSpriteFlip()
		{
			unitObject.SpriteRenderer.flipX = IsPlayerOnLeft();
			return BTState.Success;
		}

	}
}
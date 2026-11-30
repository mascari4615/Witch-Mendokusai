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
				? unitObject.transform.InverseTransformDirection(FollowTerrain(terrain, position))
				: moveDest - position;
			unitObject.UnitMovement.SetMoveDirection(direction.normalized);
			return BTState.Success;
		}

		private Vector3 FollowTerrain(LayeredDungeonTerrain terrain, Vector3 position)
		{
			if (Time.time >= nextPathTime)
			{
				path ??= new NavMeshPath();
				corners ??= new Vector3[16];
				nextPathTime = Time.time + terrain.RepathSeconds;
				cornerIndex = 1;
				cornerCount = 0;
				if (terrain.CalculatePath(position, moveDest, path))
				{
					cornerCount = path.GetCornersNonAlloc(corners);
					if (cornerCount == corners.Length)
					{
						corners = path.corners;
						cornerCount = corners.Length;
					}
				}
			}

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
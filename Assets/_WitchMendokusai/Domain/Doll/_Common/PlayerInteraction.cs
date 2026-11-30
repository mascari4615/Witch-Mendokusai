using UnityEngine;

namespace WitchMendokusai
{
	public class PlayerInteraction
	{
		public const float InteractionDistance = 1.5f;

		private readonly Transform player;
		public PlayerInteraction(Transform player)
		{
			this.player = player;
		}

		public bool TryInteraction()
		{
			InteractiveObject nearest = InteractiveObject.GetNearest(player.position, InteractionDistance);
			if (nearest == null)
				return false;
			nearest.Interact();
			return true;
		}
	}
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class EquipmentMagnet : MonoBehaviour
	{
		private PlayerProvider playerProvider;

		[Inject]
		public void Construct(PlayerProvider playerProvider)
		{
			this.playerProvider = playerProvider;
		}

		private UnitStat PlayerStat => playerProvider.Current.UnitStat;
		private UnitStat subscribedStat;

		private void Start()
		{
			subscribedStat = PlayerStat;
			subscribedStat.AddListener(UnitStatType.EXP_COLLIDER_SCALE, UpdateEquipment);
			UpdateEquipment();
		}

		private void OnDestroy()
		{
			subscribedStat?.RemoveListener(UnitStatType.EXP_COLLIDER_SCALE, UpdateEquipment);
			subscribedStat = null;
		}

		public void UpdateEquipment()
		{
			playerProvider.Current.UpdatePickupRange();
		}
	}
}

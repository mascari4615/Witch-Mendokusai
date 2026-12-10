using System;
using System.Collections;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

namespace WitchMendokusai
{
	public class MagnetObject : GameItemObject
	{
		private static readonly List<GameObject> drops = new();
		private static readonly List<MagnetObject> magnetObjects = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics()
		{
			drops.Clear();
			magnetObjects.Clear();
		}

		[SerializeField] private bool isImmediate = false;

		protected override void OnEffect()
		{
			CombatSfx.Play(CombatSfxEvent.MagnetPull);
			drops.Clear();
			drops.AddRange(ObjectBufferManager.GetObjects(ObjectType.Drop));
			magnetObjects.Clear();

			for (int i = 0; i < drops.Count; i++)
			{
				GameObject item = drops[i];
				if (item == null || item == gameObject || item.activeInHierarchy == false)
					continue;
				if (item.TryGetComponent(out LootObject lootObject) == false)
					continue;
				if (lootObject is MagnetObject otherMagnet)
				{
					magnetObjects.Add(otherMagnet);
					continue;
				}
				if (isImmediate)
					lootObject.Effect();
				else
					lootObject.Equip();
			}

			for (int i = 0; i < magnetObjects.Count; i++)
				if (magnetObjects[i] != null)
					magnetObjects[i].gameObject.SetActive(false);

			drops.Clear();
			magnetObjects.Clear();
		}
	}
}
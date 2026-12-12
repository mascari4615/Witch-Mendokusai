using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	public class UIDungeonConstraint : UIBase
	{
		private Dungeon dungeon;
		private readonly List<UISlot> constraintSlots = new();

		public override void Init()
		{
			constraintSlots.Clear();
			GetComponentsInChildren(true, constraintSlots);
			
			for (int i = 0; i < constraintSlots.Count; i++)
			{
				constraintSlots[i].SetSlotIndex(i);
				constraintSlots[i].Init();
				constraintSlots[i].SetClickAction((UISlot slot) => ToggleConstraint(slot.Index));
			}
		}

		public void SetDungeon(Dungeon dungeon)
		{
			this.dungeon = dungeon;
		}

		public override void UpdateUI()
		{
			for (int i = 0; i < constraintSlots.Count; i++)
			{
				if (i < dungeon.Constraints.Count)
				{
					DungeonConstraint constraint = dungeon.Constraints[i];

					constraintSlots[i].SetSlot(constraint);
					constraintSlots[i].SetDisable(dungeon.ConstraintSelected[constraint.ID] == false);
					constraintSlots[i].gameObject.SetActive(true);
				}
				else
				{
					constraintSlots[i].gameObject.SetActive(false);
				}
			}
		}

		public void ToggleConstraint(int index)
		{
			dungeon.ConstraintSelected[index] = !dungeon.ConstraintSelected[index];
			UpdateUI();
		}
	}
}
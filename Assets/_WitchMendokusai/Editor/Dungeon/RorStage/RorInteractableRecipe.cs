using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 설계도 칸의 상호작용 물체 종류. 맵 오브젝트 자산 연결은 RorInteractables.AssetName
	public enum RorInteractableKind
	{
		Teleporter = 0,
		SmallChest = 1,
		LargeChest = 2,
		BloodShrine = 3,
		LuckShrine = 4,
		HealSpring = 5,
		Challenge = 6,
		HoldZone = 7,
		Scanner = 8,
	}

	// 상호작용 물체 하나의 자리. 높이는 굽기가 지형에서 읽음
	[Serializable]
	public sealed class RorInteractableRecipe
	{
		public string Name = "interactable";
		public RorInteractableKind Kind;
		[Tooltip("지역 좌표 xz (m). 금지 자리면 굽기가 가까운 허용 자리로 옮김")] public Vector2 Position;
	}
}

using UnityEngine;

namespace WitchMendokusai
{
	[CreateAssetMenu(fileName = nameof(ShopUISettings), menuName = "WM/UI/ShopUISettings")]
	public class ShopUISettings : ScriptableObject
	{
		[field: SerializeField, Tooltip("NPC 메뉴에 보이는 이름")] public string PanelName { get; private set; } = "상점";
		[field: SerializeField] public Sprite PanelIcon { get; private set; }
		[field: SerializeField, Tooltip("한 줄의 최대 칸 수. 화면이 좁으면 줄고 칸이 넓어짐")] public int GridColumns { get; private set; } = 7;
		[field: SerializeField, Tooltip("칸 최소 너비")] public float CellWidth { get; private set; } = 126f;
		[field: SerializeField, Tooltip("칸 옆 틈")] public float CellGap { get; private set; } = 12f;
		[field: SerializeField, Tooltip("줄 끝에 남기는 여유. 배율 반올림으로 한 칸이 접히지 않게")] public float RowSlack { get; private set; } = 10f;
		[field: SerializeField, Tooltip("한 물건을 한 번에 담는 끝 수")] public int CartLineLimit { get; private set; } = 99;
		[field: SerializeField, Tooltip("장바구니에 한 번에 보이는 칸 수")] public int CartSlots { get; private set; } = 6;
		[field: SerializeField, Tooltip("결제했다는 글이 보이는 시간")] public int PaidMilliseconds { get; private set; } = 2000;
	}
}

using UnityEngine;

namespace WitchMendokusai
{
	// 전체 화면 창과 개척 화면의 수치. Resources 의 MenuWindowSettings 하나. 색, 간격, 글자 크기는 USS
	[CreateAssetMenu(fileName = nameof(MenuWindowSettings), menuName = "WM/UI/" + nameof(MenuWindowSettings))]
	public class MenuWindowSettings : ScriptableObject
	{
		[field: Header("물건 그림 배율 (원본 픽셀 대비)")]
		[field: SerializeField, Min(1f), Tooltip("가방과 단축 칸")] public float BagPictureScale { get; private set; } = 4f;
		[field: SerializeField, Min(1f), Tooltip("가방 상세의 큰 그림")] public float BagDetailPictureScale { get; private set; } = 9f;
		[field: SerializeField, Min(1f), Tooltip("인형 창의 장비 칸")] public float EquipmentPictureScale { get; private set; } = 4f;

		[field: Header("상점")]
		[field: SerializeField, Min(1), Tooltip("이보다 많은 개수는 작은 글자로")] public int LongAmount { get; private set; } = 999;

		[field: Header("던전 입장")]
		[field: SerializeField, Min(0f), Tooltip("적 줄을 이만큼 끌어야 넘기기로 봄 (px)")] public float FoeDragPixels { get; private set; } = 6f;

		[field: Header("NPC 메뉴")]
		[field: SerializeField, Tooltip("알림 글자를 띄우는 높이 (m)")] public float NpcNoticeHeight { get; private set; } = 1.6f;

		[field: Header("개척 화면")]
		[field: SerializeField, Tooltip("연구 설명 판. 폭은 USS 와 같음, 높이는 첫 배치 전에만 쓰는 어림값")] public Vector2 ResearchDetailSize { get; private set; } = new(250f, 120f);
		[field: SerializeField, Tooltip("화면 밖 알림 표식의 첫 배치 전 크기")] public Vector2 AlertSize { get; private set; } = new(120f, 24f);
		[field: SerializeField, Min(0f), Tooltip("방향 키 이동에서 겹침으로 봐 주는 폭 (px)")] public float OverlayNavOverlapTolerance { get; private set; } = 4f;
		[field: SerializeField, Min(0f), Tooltip("방향 키 이동에서 옆으로 벗어난 거리의 무게")] public float OverlayNavAcrossWeight { get; private set; } = 2f;

		private static MenuWindowSettings loaded;

		public static MenuWindowSettings Load()
		{
			if (loaded == null)
				loaded = Resources.Load<MenuWindowSettings>(nameof(MenuWindowSettings));
			if (loaded == null)
				throw new System.InvalidOperationException($"Resources/{nameof(MenuWindowSettings)} 없음");
			return loaded;
		}
	}
}

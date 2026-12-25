using UnityEngine;
// ★ 초점 좌표는 판정 쪽 (TASK-WM-214).
using Vector3 = WitchMendokusai.Numerics.Vector3;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 펼치는 지도 (TASK-WM-194) — 미니맵은 곁눈질용이고, 이건 *들여다보는* 지도다.
	///
	/// ★ 사용자 지시: "미니맵만 두지말고, 맵을 UI 열 수 있게. 맵에 범례가 들어가는게 맞음.
	///   맵에 이제 각 요소에 마우스 올리면 그거에 대한 정보가 나오고. 그런식으로."
	///
	/// ★ 왜 범례가 여기로 오나: 범례는 *판을 보면서* 읽는 글이 아니라 「저게 뭐였지」 할 때 찾는 글이다.
	///   판 옆에 상시로 펼쳐 두면 화면의 4분의 1을 먹으면서도 정작 급할 땐 안 읽힌다(사용자 실증:
	///   "범례 자체도 너무 많은 정보가 포함되어 있고"). 지도를 여는 행위가 곧 「알아보자」라서 짝이 맞는다.
	/// </summary>
	public sealed class TowerDefenseMapPanel
	{
		// 패널 기준 세로 800 안에 제목과 닫기까지 드는 크기
		private const float MAP_SIZE = 580f;

		/// <summary>펼친 지도의 표식 배수. 범례도 같은 크기로 그림</summary>
		public const float MARK_SCALE = 2f;

		private readonly VisualElement root;
		private readonly TowerDefenseMinimapView map;
		private readonly Button closeButton;

		private bool clickBound;

		public VisualElement Root => root;
		public bool IsOpen { get; private set; }

		/// <summary> 지도를 눌렀다 — 그 자리로 시점을 옮기라는 뜻(지도는 그대로 열려 있다). </summary>
		public event System.Action<Vector3> LookAtRequested = delegate { };

		public TowerDefenseMapPanel(VisualElement legend)
		{
			root = TowerDefenseOverlay.Create("MapPanel");
			VisualElement card = MenuWindow.Part(root, "wm-td-map");
			card.AddToClassList(MenuWindow.TILE_CLASS);

			VisualElement left = MenuWindow.Part(card, "wm-td-map__left");
			MenuWindow.Text(left, "wm-td-map__title").text = "지도";
			map = new TowerDefenseMinimapView(MAP_SIZE, floating: false) { ShowTooltips = true, MarkScale = MARK_SCALE };
			map.Clicked += focus => LookAtRequested(focus);
			left.Add(map.Root);

			VisualElement right = MenuWindow.Part(card, "wm-td-map__right");
			right.Add(legend);
			closeButton = MenuWindow.CreateCloseButton("닫기", () => SetOpen(false));
			closeButton.AddToClassList("wm-td-close");
			card.Add(closeButton);
		}

		public void SetOpen(bool open)
		{
			IsOpen = open;
			TowerDefenseOverlay.SetOpen(root, open, closeButton);
		}

		public void Toggle() => SetOpen(IsOpen == false);

		/// <summary> 열려 있을 때만 그린다 — 닫힌 지도를 매 프레임 다시 그릴 이유가 없다. </summary>
		public void Tick(TowerDefenseMatch match, TowerDefenseStageSO stage)
		{
			if (IsOpen == false || match == null)
				return;

			if (clickBound == false)
			{
				map.EnableClickToLook(match);
				clickBound = true;
			}
			map.RefreshTerrain(match.MapLayout, stage);
			map.Tick(match, stage);
		}
	}
}

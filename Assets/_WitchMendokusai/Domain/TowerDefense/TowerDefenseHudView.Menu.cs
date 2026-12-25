using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
// ★ 좌표는 판정 쪽 (TASK-WM-214) — 엔진으로 나갈 땐 자동, 엔진에서 받을 땐 캐스트.
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 Menu 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		private readonly VisualElement legendPanel;
		// 범례 줄이 실제로 들어가는 곳(래퍼는 접기 버튼까지 감싼다).
		private VisualElement legendRows;
		private TowerDefenseMinimapView minimap;

		/// <summary>
		/// 「처음부터 다시」 요청 — 소유 컨트롤러가 구독해 매치를 새로 시작한다.
		/// 키가 아니라 화면 버튼인 이유: 새 조작키는 입력 정의 3곳을 동시에 늘려야 하는데,
		/// 재시작은 *자주 안 쓰지만 반드시 보여야 하는* 기능이라 숨은 키보다 보이는 버튼이 맞다.
		/// </summary>
		public event System.Action RestartRequested = delegate { };

		/// <summary>
		/// 범례 — 좌하단, 접을 수 있다. 항상 펼쳐두면 판을 가리고, 아예 없으면 색이 무슨 뜻인지 알 방법이 없다.
		/// </summary>
		private VisualElement BuildLegendPanel()
		{
			VisualElement wrapper = new VisualElement { name = "LegendWrapper", pickingMode = PickingMode.Ignore };
			wrapper.AddToClassList("wm-td-legend");

			Button toggle = AddActionButton(wrapper, "범례 접기", () => { });
			VisualElement panel = MenuWindow.Part(wrapper, "wm-td-legend__rows");
			panel.name = "LegendPanel";
			toggle.clicked += () =>
			{
				bool visible = panel.style.display != DisplayStyle.None;
				panel.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
				toggle.text = visible ? "범례 펴기" : "범례 접기";
			};
			legendRows = panel;
			return wrapper;
		}

		// 스테이지가 정해지는 시점(진입)에 채운다 — 색 출처가 SO 라 하드코딩 색이 없다.
		private VisualElement BuildCornerRestartButton()
		{
			VisualElement wrapper = new VisualElement { pickingMode = PickingMode.Ignore };
			wrapper.AddToClassList("wm-td-corner");
			AddActionButton(wrapper, "지도", () => ToggleMap());
			rangeDebugButton = AddActionButton(wrapper, "사거리 전체", () => ToggleAllRangesRequested());
			// 손가락은 ESC 가 없어 이 버튼이 유일한 나가는 길
			AddActionButton(wrapper, "메뉴", () => MenuToggleRequested());
			return wrapper;
		}

		// 버튼은 반드시 pickingMode = Position — 부모들이 Ignore 라 눌리는 건 이 요소뿐이다.
		private static Button MakeActionButton(string text, System.Action onClick)
		{
			Button button = new Button(() => onClick()) { text = text };
			button.ClearClassList();
			button.AddToClassList("wm-td-button");
			return button;
		}

		private static Button AddActionButton(VisualElement parent, string text, System.Action onClick)
		{
			Button button = MakeActionButton(text, onClick);
			parent.Add(button);
			return button;
		}


		/// <summary>
		/// 범례 — **화면이 스스로 설명해야 한다**(사용자 지시: "구분이 어떻게 됐는지에 대한 안내가 화면에
		/// 표시되어야겠지"). 아트가 아직 없어 색이 곧 정체이므로, 색 견본 + 이름을 그대로 띄운다.
		/// 색은 스테이지 SO 를 읽어 채운다 — 화면의 유닛 색과 범례 색이 같은 소스여야 안내가 거짓말을 안 한다.
		/// </summary>
		private void FillLegend(TowerDefenseStageSO stage)
		{
			legendRows.Clear();
			if (stage == null)
				return;

			// 지도에 실제로 그려지는 것만, 지도와 같은 모양과 크기로. 벽과 함정 설명은 고르기 막대 툴팁에 있음
			AddLegendRow(TowerDefenseMapMark.Core(stage), "코어", "부서지면 끝, 연구하는 곳");
			AddLegendRow(TowerDefenseMapMark.Hero(stage), "영웅", "빈 땅을 누르면 간다");
			AddLegendRow(TowerDefenseMapMark.Outpost(stage), "전초기지", "보급과 시야를 넓힌다");
			if (stage.TowerArchetypes == null || stage.TowerArchetypes.Length == 0)
			{
				AddLegendRow(TowerDefenseMapMark.Doll(stage.TowerTint), "포탑 인형", "마수를 쏜다");
			}
			else
			{
				foreach (TowerDefenseTowerArchetype tower in stage.TowerArchetypes)
				{
					if (tower != null)
						AddLegendRow(TowerDefenseMapMark.Doll(tower.Tint), tower.DisplayName, tower.Note);
				}
			}
			AddLegendRow(TowerDefenseMapMark.Doll(stage.GeneratorTint), "발전 인형", "둘레 건물에 전기를 댄다");
			AddLegendRow(TowerDefenseMapMark.Doll(stage.HarvesterTint), "채집 인형",
				"멀수록 많이 캔다, 기본 +" + stage.Rules.IncomePerHarvester);
			AddLegendRow(TowerDefenseMapMark.StoppedDoll(), "멈춘 인형", "전기나 보급이 끊겼다");
			if (stage.EnemyArchetypes == null || stage.EnemyArchetypes.Length == 0)
			{
				AddLegendRow(TowerDefenseMapMark.Enemy(stage.EnemyTint), "마수", "코어로 온다, 잡으면 +" + stage.Rules.BountyPerKill);
			}
			else
			{
				// 종류별로 한 줄씩. 섞여 나오는데 한 줄이면 한 종류로 보임
				foreach (TowerDefenseEnemyArchetype archetype in stage.EnemyArchetypes)
				{
					if (archetype != null)
						AddLegendRow(TowerDefenseMapMark.Enemy(archetype.Tint), archetype.DisplayName, DescribeArchetype(archetype));
				}
			}
			AddLegendRow(TowerDefenseMapMark.Nest(stage), "둥지", "마수가 샌다, 부수면 닫힌다");
			AddLegendRow(TowerDefenseMapMark.SleepingLair(stage), "잠든 서식지", "가까이 가면 깬다");
			AddLegendRow(TowerDefenseMapMark.AwakeLair(stage), "깬 서식지", "그 둘레를 지킨다");
			AddLegendRow(TowerDefenseMapMark.Ground(TowerDefenseMinimapView.NodeColor), "광맥", "채집 인형 자리, 바깥은 정수도");
			AddLegendRow(TowerDefenseMapMark.Ground(TowerDefenseMinimapView.RockColor), "바위", "못 지나간다");
			MenuWindow.Part(AddLegendRow("지금 화면", "누른 곳으로 옮긴다"), "wm-td-legend__view");
		}

		private void AddLegendRow(TowerDefenseMapMark mark, string name, string note)
		{
			VisualElement picture = new() { pickingMode = PickingMode.Ignore };
			mark.Draw(picture, TowerDefenseMapPanel.MARK_SCALE);
			AddLegendRow(name, note).Add(picture);
		}

		/// <returns>표식이 들어갈 칸</returns>
		private VisualElement AddLegendRow(string name, string note)
		{
			VisualElement row = MenuWindow.Part(legendRows, "wm-td-legend__row");
			VisualElement box = MenuWindow.Part(row, "wm-td-legend__mark");
			MenuWindow.Text(row, "wm-td-legend__name").text = name;
			MenuWindow.Text(row, "wm-td-legend__note").text = note;
			return box;
		}

		private bool minimapClickBound;

		/// <summary> 펼치는 지도 — 지형·점·범례·설명이 한자리에. </summary>
		private TowerDefenseMapPanel mapPanel;

		/// <summary> 지도 열고 닫기 — 조작 쪽(M 키·버튼)이 부른다. </summary>
		public void ToggleMap() => mapPanel?.Toggle();

		/// <summary> 지도가 열려 있나 — 열려 있으면 클릭이 배치로 새면 안 된다. </summary>
		public bool IsMapOpen => mapPanel != null && mapPanel.IsOpen;

		private VisualElement menuPanel;
		private Button resumeButton;

		/// <summary> 메뉴창이 열려 있나. </summary>
		public bool IsMenuOpen => menuPanel != null && menuPanel.style.display == DisplayStyle.Flex;

		/// <summary>
		/// 메뉴창 여닫기 (TASK-WM-200 · 사용자 지시 "ESC로 메뉴창 열리게").
		///
		/// ★ 왜 판을 나가는 문을 여기 두나: 예전엔 취소 키 한 번이 곧 판을 끝냈다 — 되돌릴 수 없는 일이
		///   가장 누르기 쉬운 자리에 있었다. 나가기는 「나가겠다」고 두 번 말해야 하는 자리로 옮긴다.
		/// ★ 손가락에도 이 창이 필요하다: 폰엔 키가 없어서 「멈춤·나가기」로 가는 길이 화면 위밖에 없다.
		/// </summary>
		/// <summary>
		/// 메뉴를 열어/닫아 달라 — *멈춤까지 함께* 다뤄야 하므로 판단은 컨트롤러 한 곳에서 한다
		/// (화면이 직접 열면 「메뉴는 떠 있는데 판은 계속 돈다」가 생긴다).
		/// </summary>
		public event System.Action MenuToggleRequested = delegate { };

		public void SetMenuOpen(bool open)
		{
			EnsureMenuPanel();
			if (menuPanel == null)
				return;
			TowerDefenseOverlay.SetOpen(menuPanel, open, resumeButton);
		}

		/// <summary> 메뉴에서 「이어하기」를 눌렀다. </summary>
		public event System.Action MenuResumeRequested = delegate { };

		private void EnsureMenuPanel()
		{
			if (menuPanel != null || container == null)
				return;

			menuPanel = TowerDefenseOverlay.Create("TowerDefenseMenu");
			VisualElement card = MenuWindow.Part(menuPanel, "wm-td-menu");
			card.AddToClassList(MenuWindow.TILE_CLASS);
			MenuWindow.Text(card, "wm-td-menu__title").text = "잠깐 멈춤";
			resumeButton = AddActionButton(card, "이어하기", () =>
			{
				SetMenuOpen(false);
				MenuResumeRequested();
			});
			resumeButton.AddToClassList("wm-td-button--main");
			// 가끔 쓰는 것. 구석에 늘어놓으면 고르기 막대와 겹침
			difficultyButton = AddActionButton(card, "난이도", () => DifficultyCycleRequested());
			uiScaleButton = AddActionButton(card, string.Empty, () => UiScaleCycleRequested());
			RefreshUiScaleButton();
			AddActionButton(card, "처음부터", AskRestart);
			AddActionButton(card, "판 나가기", () =>
			{
				SetMenuOpen(false);
				ExitRequested();
			});
			container.Add(menuPanel);
		}

		/// <summary> 진행 중인 판이 사라지므로 한 번 확인. 결과 화면의 다시 도전은 잃을 판이 없어 바로 시작 </summary>
		private void AskRestart()
			=> uiRoot.MenuConfirmView.Ask("처음부터 할까요?", "지금 판은 사라집니다.", "처음부터", () => RestartRequested());

		/// <summary> 취소 키. 확인 창이 떠 있으면 그것만 닫고 메뉴로 복귀 </summary>
		public bool TryCancelConfirm()
		{
			if (uiRoot.MenuConfirmView.IsOpen == false)
				return false;
			uiRoot.MenuConfirmView.Cancel();
			return true;
		}

		public void DismissConfirm() => uiRoot.MenuConfirmView.Dismiss();


	}
}

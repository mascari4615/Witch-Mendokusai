using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
// ★ 좌표는 판정 쪽 (TASK-WM-214) — 엔진으로 나갈 땐 자동, 엔진에서 받을 땐 캐스트.
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 Hotbar 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		// 키 안내가 맨 아래, 고르기 막대는 그 위. 안내가 판을 가리지 않게
		private const int HOTBAR_BOTTOM = 40;

		private readonly VisualElement hintWrapper;
		private readonly KeyHintBar hintBar;

		// 화면 맨 아래 한 줄. 놓는 중이면 놓기 안내로 바뀜
		private static VisualElement BuildHintBar(out KeyHintBar bar)
		{
			VisualElement wrapper = new VisualElement { pickingMode = PickingMode.Ignore };
			wrapper.AddToClassList("wm-td-line");
			bar = new KeyHintBar();
			wrapper.Add(bar);
			return wrapper;
		}

		// 값이 바뀌면(할인 카드) 칸을 다시 그린다 — 안 그러면 화면이 옛 값을 계속 말한다.
		private int lastHotbarCostSignature = -1;

		private void FillHotbar(TowerDefenseStageSO stage, TowerDefenseMatch match)
		{
			if (stage == null || match == null)
				return;

			// ★ 칸의 주인은 규칙층이다 — 화면이 자기 손으로 목록을 다시 조립하면 해금이 바뀌는 순간
			//   「보이는 칸」과 「눌리는 칸」이 갈라진다(예전에 정확히 그렇게 돼 있었다).
			System.Collections.Generic.List<ModeSelectionBar.Entry> entries = new();
			foreach (TowerDefenseSlot slot in match.AvailableSlots)
				entries.Add(EntryFor(slot, stage, match));

			selectionBar.SetEntries(entries);
		}

		/// <summary> 칸 하나를 어떻게 그릴까 — 이름·값·색·아이콘·설명. </summary>
		private ModeSelectionBar.Entry EntryFor(TowerDefenseSlot slot, TowerDefenseStageSO stage, TowerDefenseMatch match)
		{
			int cost = match.CostOf(slot.Kind, slot.TowerIndex);
			switch (slot.Kind)
			{
				case TowerDefensePlaceableKind.Harvester:
					return new ModeSelectionBar.Entry("채집 인형", cost, stage.HarvesterTint,
						icon: UnitSprite(stage.HarvesterUnit),
						tooltip: SlotTip("채집 인형", "자원 노드 위에만 선다. 코어까지 보급이 이어져야 수입이 들어온다.\n바깥 노드는 정수를 낸다."));
				case TowerDefensePlaceableKind.Wall:
					return new ModeSelectionBar.Entry("벽", cost, stage.WallTint,
						tooltip: SlotTip("벽", "마수의 길을 휘게 한다. 길을 완전히 막는 자리에는 못 세운다."));
				case TowerDefensePlaceableKind.Trap:
					return new ModeSelectionBar.Entry("함정", cost, stage.TrapTint,
						tooltip: SlotTip("함정", "바닥에 깐다. 밟으면 터지고 " + stage.TrapCharges + "번 쓰면 사라진다."));
				case TowerDefensePlaceableKind.Outpost:
					return new ModeSelectionBar.Entry("전초기지", cost, stage.OutpostTint,
						tooltip: SlotTip("전초기지", "정수로 짓는다. 새 보급 원점이지만 마수가 그리로도 몰린다."));
				case TowerDefensePlaceableKind.Generator:
					return new ModeSelectionBar.Entry("발전 인형", cost, stage.GeneratorTint,
						icon: UnitSprite(stage.HarvesterUnit),
						tooltip: SlotTip("발전 인형", "범위 안 건물에 전기를 댄다. 전기를 못 받는 건물은 서 있기만 한다.\n코어도 처음부터 얼마간 대준다."));
				case TowerDefensePlaceableKind.Hero:
					// ★ 지금 이 칸은 목록에 안 나온다 — 영웅은 칸에서 뺐고(사용자 지시) 빈 땅을 눌러 보낸다.
					//   그런데 설명은 「고르고 땅을 찍으면」이라는 *없어진 조작*을 그대로 말하고 있었다.
					//   가지를 지우지는 않는다(칸이 돌아오면 기본 가지로 떨어져 포탑처럼 그려진다) —
					//   대신 지금 규칙과 같은 말을 하게 둔다.
					return new ModeSelectionBar.Entry("영웅 부르기", 0, stage.HeroTint,
						icon: UnitSprite(stage.HeroUnit),
						tooltip: SlotTip("영웅 부르기", "빈 땅을 누르면 영웅이 그리로 걸어간다."));
				default:
					TowerDefenseTowerArchetype tower = stage.TowerArchetypes != null && slot.TowerIndex < stage.TowerArchetypes.Length
						? stage.TowerArchetypes[slot.TowerIndex]
						: null;
					return tower != null
						? new ModeSelectionBar.Entry(tower.DisplayName, cost, tower.Tint,
							icon: UnitSprite(stage.TowerUnit), tooltip: SlotTip(tower.DisplayName, DescribeTower(tower)))
						: new ModeSelectionBar.Entry("포탑 인형", cost, stage.TowerTint,
							icon: UnitSprite(stage.TowerUnit), tooltip: SlotTip("포탑 인형", "사거리 안의 마수를 쏜다."));
			}
		}

		/// <summary> 고른 칸 표시 — 공용 바가 그린다. </summary>
		public void SetSelectedSlot(int selectedIndex)
		{
			selectionBar.SetSelected(selectedIndex);
		}

		/// <summary> 놓는 중인가. 클릭 한 번의 뜻이 갈리므로 안내 줄이 통째로 바뀜. 매 프레임 불림 </summary>
		public void SetArmed(bool armed, string what)
		{
			lastArmed = armed;
			lastArmedWhat = what;
			RefreshHint();
		}

		// TASK-WM-200 — 조작 안내는 *지금 쥔 장치*를 말해야 한다. 손가락으로 하는데 「우클릭」이라고
		// 적혀 있으면 그 줄은 안내가 아니라 거짓말이고, 화면 전체의 신뢰가 같이 떨어진다.
		private bool lastArmed;
		private string lastArmedWhat = string.Empty;

		// 칸의 숫자 키는 고르기 막대에 있음
		private void RefreshHint()
		{
			if (IsTouch)
			{
				if (lastArmed)
					hintBar.Show(lastArmedWhat, new KeyHintItem("놓기", "두 번 톡"), new KeyHintItem("그만두기", "창"));
				else
					hintBar.Show(string.Empty,
						new KeyHintItem("영웅 보내기", "빈 땅 톡"),
						new KeyHintItem("살펴보기", "건물 톡"),
						new KeyHintItem("시점", "끌기"),
						new KeyHintItem("확대", "오므리기"),
						new KeyHintItem("회전", "비틀기"));
				return;
			}

			string left = KeybindRegistry.GetCurrentPath(InputEventType.Click0);
			string right = KeybindRegistry.GetCurrentPath(InputEventType.Click1);
			if (lastArmed)
			{
				hintBar.Show(lastArmedWhat, new KeyHintItem("놓기", left), new KeyHintItem("그만두기", right, "ESC"));
				return;
			}
			hintBar.Show(string.Empty,
				new KeyHintItem("영웅 보내기", right),
				new KeyHintItem("건물 보기", left),
				new KeyHintItem("시점", "WASD"),
				new KeyHintItem("확대", KeybindRegistry.GetCurrentPath(InputEventType.Scroll)),
				new KeyHintItem("멈춤", KeybindRegistry.GetCurrentPath(InputEventType.Space)),
				new KeyHintItem("배속", KeybindRegistry.GetCurrentPath(InputEventType.CameraViewCycle)),
				new KeyHintItem("지도", KeybindRegistry.GetCurrentPath(InputEventType.MagicBookToggle)),
				new KeyHintItem("메뉴", "ESC"));
		}
	}
}

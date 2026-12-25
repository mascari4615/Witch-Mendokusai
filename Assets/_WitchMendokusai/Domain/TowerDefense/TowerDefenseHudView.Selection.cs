using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
// ★ 좌표는 판정 쪽 (TASK-WM-214) — 엔진으로 나갈 땐 자동, 엔진에서 받을 땐 캐스트.
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 Selection 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		// 커서가 얹힌 유닛 설명 — 「이게 뭐고 얼마나 버티나」를 물어볼 유일한 수단.
		private VisualElement unitTooltip;
		private Label unitTooltipLabel;
		// 고른 건물에 하는 일 — 지금은 코어의 「연구」 하나지만, 건물 레벨·선택지가 붙을 자리다.
		private VisualElement selectionPanel;
		private Label selectionNameLabel;
		private Label selectionNoteLabel;
		private Button selectionCloseButton;
		private VisualElement selectionActions;
		// 공용 선택 바 — 건설 모드의 건물 바와 같은 물건(개척 전용 툴바를 따로 두지 않는다).
		private readonly ModeSelectionBar selectionBar;
		public event System.Action SelectionCloseRequested = delegate { };

		// 화면을 덮지 않는 왼쪽 옆 판. 판이 도는 것이 보여야 고른 뒤에도 손이 멈추지 않음
		private VisualElement BuildSelectionPanel(out VisualElement panel, out Button research)
		{
			panel = new VisualElement { name = "SelectionPanel", pickingMode = PickingMode.Position };
			panel.AddToClassList("wm-td-selection");
			panel.AddToClassList(MenuWindow.TILE_CLASS);
			panel.style.display = DisplayStyle.None;
			TowerDefenseOverlay.KeepNavigationInside(panel);

			selectionNameLabel = MenuWindow.Text(panel, "wm-td-selection__name");
			selectionNoteLabel = MenuWindow.Text(panel, "wm-td-selection__note");

			unlockPathBox = MenuWindow.Part(panel, "wm-td-unlock");
			unlockPathBox.style.display = DisplayStyle.None;

			coreCardRow = MenuWindow.Part(panel, "wm-td-button-row");
			perkRow = MenuWindow.Part(panel, "wm-td-button-row");

			selectionActions = MenuWindow.Part(panel, "wm-td-selection__actions");
			research = AddActionButton(selectionActions, "연구", () => ResearchPanelRequested());
			research.AddToClassList("wm-td-button--big");
			research.AddToClassList("wm-td-button--main");
			research.style.display = DisplayStyle.None;
			sellButton = AddActionButton(selectionActions, "팔기", () => SellSelectedRequested());
			sellButton.AddToClassList("wm-td-button--big");
			sellButton.style.display = DisplayStyle.None;
			selectionCloseButton = MenuWindow.CreateCloseButton("닫기", () => SelectionCloseRequested());
			selectionCloseButton.AddToClassList("wm-td-close");
			panel.Add(selectionCloseButton);
			return panel;
		}

		/// <summary> 고른 건물을 보여준다 — 아무것도 안 골랐으면 패널 자체를 감춘다. </summary>
		public void ShowSelection(string description, bool canResearch, int researchLevel, int researchCost,
			bool researchUsesEssence = true,
			System.Collections.Generic.IReadOnlyList<TowerDefenseBuildingPerk> perkOffers = null,
			System.Collections.Generic.IReadOnlyList<TowerDefenseBoon> coreCards = null)
		{
			if (selectionPanel == null)
				return;

			if (string.IsNullOrEmpty(description))
			{
				TowerDefenseOverlay.SetOpen(selectionPanel, false, selectionCloseButton);
				return;
			}

			// 연구 길은 연구할 수 있는 것(코어)에만 뜻이 있다 — 벽을 보면서 연구 길이 펼쳐지면 헷갈린다.
			if (canResearch == false && unlockPathBox != null)
				unlockPathBox.style.display = DisplayStyle.None;

			TowerDefenseOverlay.SetOpen(selectionPanel, true, canResearch ? researchButton : selectionCloseButton);
			// 첫 줄이 이름
			int nameEnd = description.IndexOf('\n');
			selectionNameLabel.text = nameEnd < 0 ? description : description.Substring(0, nameEnd);
			selectionNoteLabel.text = nameEnd < 0 ? string.Empty : description.Substring(nameEnd + 1);
			researchButton.style.display = canResearch ? DisplayStyle.Flex : DisplayStyle.None;
			selectionActions.style.display = canResearch ? DisplayStyle.Flex : DisplayStyle.None;
			// ★ 팔기는 지금 화면에서 뺀다 (사용자 지시: "제거는 우선 기능 빼봐").
			//   오른쪽 단추로 파는 길을 뺐는데 이 단추만 남아 있으면 「없앴다」와 「있다」가 한 화면에서 갈린다.
			//   배선은 남겨 둔다 — 되살릴 땐 이 한 줄만 되돌리면 된다(다시 만들 이유가 없다).
			if (sellButton != null)
				sellButton.style.display = DisplayStyle.None;
			if (canResearch)
				// ★ 이 단추는 이제 *성좌를 연다* — 곧바로 한 단계를 사지 않는다. 그래서 값을 안 적는다.
				//   값은 성좌 안에서 마디마다 다르고, 여기 적힌 값은 아무도 안 걷는 거짓말이 된다.
				//   (화면이 잘못 알려주면 플레이어는 엉뚱한 것을 모으러 간다 — 예전에 실제로 그랬다.)
				researchButton.text = "연구 성좌 " + researchLevel + "단계";

			// 코어 카드 — 개수가 바뀔 때만 다시 그린다(매 프레임 새로 만들면 클릭이 안 먹는다).
			int cardCount = coreCards != null ? coreCards.Count : 0;
			if (cardCount == 0)
			{
				if (coreCardRow.childCount > 0)
					coreCardRow.Clear();
			}
			else if (coreCardRow.childCount != cardCount)
			{
				coreCardRow.Clear();
				for (int index = 0; index < cardCount; index++)
				{
					int cardIndex = index;
					coreCardRow.Add(MakeBoonCard(coreCards[index], () => CoreCardChosen(cardIndex)));
				}
			}

			// 고를 것이 없으면 줄 자체를 비운다 — 빈 상자가 떠 있으면 그게 더 방해된다.
			int offerCount = perkOffers != null ? perkOffers.Count : 0;
			if (offerCount == 0)
			{
				if (perkRow.childCount > 0)
					perkRow.Clear();
				return;
			}

			if (perkRow.childCount != offerCount || perkKeys.Count != offerCount || PerksChanged(perkOffers))
			{
				perkRow.Clear();
				perkKeys.Clear();
				for (int index = 0; index < offerCount; index++)
				{
					TowerDefenseBuildingPerk perk = perkOffers[index];
					perkKeys.Add(perk);
					AddActionButton(perkRow, TowerDefenseBuildingProgress.NameOf(perk), () => BuildingPerkChosen(perk));
				}
			}
		}

		private bool PerksChanged(System.Collections.Generic.IReadOnlyList<TowerDefenseBuildingPerk> offers)
		{
			for (int index = 0; index < offers.Count && index < perkKeys.Count; index++)
			{
				if (offers[index] != perkKeys[index])
					return true;
			}
			return false;
		}

		/// <summary>
		/// 커서가 얹힌 유닛 설명 — 커서를 따라다닌다. 화면 밖으로 새지 않게 가장자리에서 뒤집는다.
		/// 빈 문자열이면 감춘다(가리킬 게 없는데 상자만 떠 있으면 그게 더 방해된다).
		/// </summary>
		private const float TOOLTIP_MIN_WIDTH = 200f;
		private const float TOOLTIP_MIN_HEIGHT = 60f;

		public void ShowUnitTooltip(string text, Vector2 screenPosition)
		{
			if (unitTooltip == null)
				return;

			if (string.IsNullOrEmpty(text))
			{
				unitTooltip.style.display = DisplayStyle.None;
				return;
			}

			unitTooltip.style.display = DisplayStyle.Flex;
			unitTooltipLabel.text = text;

			// 어디에 놓을지는 순수 계산이 정한다 — 커서 없이도 증명할 수 있게 밖으로 꺼내 뒀다.
			// 상자 크기는 *실제로 잡힌 크기*를 쓴다(아직 배치 전이면 최소 크기로 가정).
			const float OFFSET = 18f;
			Vector2 tooltipSize = new Vector2(
				Mathf.Max(unitTooltip.resolvedStyle.width, TOOLTIP_MIN_WIDTH),
				Mathf.Max(unitTooltip.resolvedStyle.height, TOOLTIP_MIN_HEIGHT));
			Vector2 placed = TowerDefenseTooltipPlacement.Resolve(
				screenPosition, new Vector2(Screen.width, Screen.height), tooltipSize, OFFSET);

			unitTooltip.style.left = placed.x;
			unitTooltip.style.top = placed.y;
		}

		private VisualElement BuildUnitTooltip(out Label label)
		{
			// 누름을 받지 않음. 받으면 그 자리에 못 지음
			VisualElement box = new VisualElement { name = "UnitTooltip", pickingMode = PickingMode.Ignore };
			box.AddToClassList("wm-td-tooltip");
			box.AddToClassList(MenuWindow.TILE_CLASS);
			box.style.display = DisplayStyle.None;
			label = MenuWindow.Text(box, "wm-td-tooltip__text");
			return box;
		}


		/// <summary>
		/// 설치 핫바 — 기존 건설 모드의 BuildingBarView 와 같은 자리(하단 중앙)·같은 문법(슬롯 선택 → 클릭 설치).
		/// 조작이 게임 전체에서 하나로 통일되고, 설치 종류가 늘어도 슬롯만 늘리면 된다
		/// (가챠로 방어 인형이 늘어나는 방향과 정합).
		/// </summary>

		/// <summary> 선택 표시 갱신 — 컨트롤러가 선택 변경 시 호출. </summary>
		/// <summary> 고른 슬롯 표시 — 포탑 종류가 늘어도 이 함수는 그대로다(슬롯 = 선택의 단위). </summary>
		/// <summary> 고를 수 있는 것들을 공용 바에 넘긴다 — 목록이 바뀌는 시점(진입·재시작)에만. </summary>
		/// <summary>
		/// 칸 툴팁 데이터 — 본편 툴팁이 *이미 그릴 줄 아는* 형식(SlotData)으로 넘긴다.
		///
		/// ★ 실패 사례(사용자 실증 "유닛 툴팁 어딨는데"): 포탑 데이터 객체를 그대로 넘겼더니 툴팁 쪽에
		///   그 타입을 그릴 방법이 없어 *조용히 아무것도 안 떴다*. 툴팁은 아는 형식만 그린다.
		/// </summary>
		/// <summary>
		/// 그 유닛의 *실제 모습* — 프리팹의 스프라이트를 그대로 칸에 넣는다(사용자 지시: "아이콘 말고 건물 모습").
		///
		/// ★ 왜 그림을 따로 안 만드나: 아이콘을 새로 그리면 화면의 인형과 칸의 그림이 갈라지고, 인형이
		///   바뀔 때마다 아이콘도 따로 고쳐야 한다. 같은 스프라이트를 쓰면 영원히 어긋나지 않는다.
		/// </summary>
		/// <summary>
		/// 칸에 그릴 그림 — 데이터가 들고 있는 그림이 정본이다.
		///
		/// ★ 예전엔 *프리팹의 SpriteRenderer* 를 뒤져 꺼냈다. 그 그림은 애니메이터가 실행 중에 갈아끼우는
		///   자리라 프리팹 상태에선 비어 있기 일쑤고, 그래서 칸이 빈 상자로 떴다(사용자 실증: "핫바 슬롯
		///   아이콘 뭐 보이지도 않음"). 데이터가 「이게 내 그림」이라고 말하는 자리를 쓴다.
		/// 데이터에 그림이 없으면 프리팹을 뒤지는 옛 길로 물러선다 — 없는 것보다는 낫다.
		/// </summary>
		private static Sprite UnitSprite(Unit unit)
		{
			if (unit == null)
				return null;
			if (unit.Sprite != null)
				return unit.Sprite;
			if (unit.Prefab == null)
				return null;

			SpriteRenderer renderer = unit.Prefab.GetComponentInChildren<SpriteRenderer>(true);
			return renderer != null ? renderer.sprite : null;
		}

		private static SlotData SlotTip(string name, string description)
		{
			SlotData data = new();
			data.SetData(null, name, description);
			return data;
		}

		private static string DescribeTower(TowerDefenseTowerArchetype tower)
		{
			string text = tower.Note + "\n사거리 " + tower.Range.ToString("0.#") + ", 피해 " + tower.Damage
				+ ", " + tower.Cooldown.ToString("0.##") + "초마다";
			if (tower.Pierce > 1)
				text += "\n한 발이 " + tower.Pierce + "기를 꿰뚫는다";
			if (tower.SplashRadius > 0f)
				text += "\n착탄 주변 " + tower.SplashRadius.ToString("0.#") + "까지 함께 맞는다";
			if (tower.SlowFactor > 0f)
				text += "\n맞은 마수가 " + (int)(tower.SlowFactor * 100f) + "% 느려진다";
			if (tower.SlowedTargetBonus > 0f)
				text += "\n느려진 마수에겐 +" + (int)(tower.SlowedTargetBonus * 100f) + "% 더 아프게";
			return text;
		}

		/// <summary>
		/// 칸에 적을 값 — *규칙이 실제로 떼는 값*을 매치에 묻는다.
		/// ★ 예전엔 화면이 스테이지 원값을 그대로 적었다. 건설 할인 카드를 고르면 화면은 40 이라
		///   말하는데 지갑에선 34 가 빠졌다 — 화면이 거짓말하면 그 화면을 보고 한 판단이 전부 어긋난다.
		/// 매치가 아직 없으면(첫 그리기) 원값으로 둔다 — 곧 다음 갱신에서 맞춰진다.
		/// </summary>
		private static int CostOf(TowerDefenseMatch match, TowerDefensePlaceableKind kind, int towerIndex, int fallback)
		{
			return match != null ? match.CostOf(kind, towerIndex) : fallback;
		}

		/// <summary> 종류 설명 — 체력·속도가 「어떻게 다른지」를 말로 준다(숫자만 보면 감이 안 온다). </summary>
		private static string DescribeArchetype(TowerDefenseEnemyArchetype archetype)
		{
			// 보통인 것은 말하지 않음
			string toughness = archetype.HealthMultiplier >= 1.5f ? "단단함, "
				: archetype.HealthMultiplier <= 0.7f ? "물렁함, "
				: string.Empty;
			string pace = archetype.SpeedMultiplier >= 1.3f ? "빠름, "
				: archetype.SpeedMultiplier <= 0.8f ? "느림, "
				: string.Empty;
			string traits = toughness + pace;
			return (traits.Length > 0 ? traits : "평범함, ") + "잡으면 +" + archetype.Bounty;
		}
	}
}

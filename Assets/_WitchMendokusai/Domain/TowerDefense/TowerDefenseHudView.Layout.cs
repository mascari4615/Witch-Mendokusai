using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 칸 짜기 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		/// <summary>
		/// HUD 덩어리에 이름을 붙인다 — 「겹치나」를 눈이 아니라 *좌표로* 물을 수 있게.
		/// ★ 이름이 없으면 화면 검사가 「사람이 봐야 안다」에 영원히 묶인다. 붙는 순간 자동 확인이 가능해진다.
		/// </summary>
		private static VisualElement Named(VisualElement element, string name)
		{
			if (element != null)
				element.name = name;
			return element;
		}

		// 좌상단 컴팩트 스탯 — 폭을 내용에 맞춰 좁게(전폭 바 금지).
		/// <summary>
		/// 자원 띠 — 상단 가운데 독립. 자원 종류가 늘어나면 이 띠에 칸만 가로로 붙인다
		/// (다른 정보와 섞어두면 종류가 늘 때마다 화면 전체를 다시 짜야 한다).
		/// </summary>
		private static VisualElement BuildResourceBar(out Label resource, out Label income, out Label essence, out Label livesCell)
		{
			VisualElement bar = new VisualElement { name = "ResourceBar", pickingMode = PickingMode.Ignore };
			bar.AddToClassList("wm-td-top");
			VisualElement inner = MenuWindow.Part(bar, "wm-td-resources");
			inner.AddToClassList(MenuWindow.TILE_CLASS);
			resource = AddResourceCell(inner, TowerDefenseIcon.Resource(RESOURCE_ICON));
			income = MakeHiddenStat();
			essence = AddResourceCell(inner, TowerDefenseIcon.Essence(RESOURCE_ICON));
			livesCell = AddResourceCell(inner, TowerDefenseIcon.Make(TowerDefenseIcon.Kind.Burst, new Color(1f, 0.45f, 0.45f, 1f), RESOURCE_ICON));
			return bar;
		}

		private const int RESOURCE_ICON = 18;

		private static Label AddResourceCell(VisualElement bar, VisualElement icon)
		{
			VisualElement cell = MenuWindow.Part(bar, "wm-td-resource");
			cell.Add(icon);
			return MenuWindow.Text(cell, "wm-td-resource__value");
		}

		/// <summary> 진행 정보 — 우상단. 「지금 무슨 일이 일어나는가」만 모은다. </summary>
		/// <summary> 화면에 안 붙는 값 그릇 — 계산은 계속 흐르되 판이 도는 동안 눈에 띄지 않는다. </summary>
		private static Label MakeHiddenStat() => new Label(string.Empty) { style = { display = DisplayStyle.None } };

		private VisualElement BuildProgressPanel(
			out Label lives, out Label wave, out Label phase, out Label nextWave, out Label enemies, out Label best,
			out Button modeButton, out Button callButton)
		{
			VisualElement panel = new VisualElement { name = "ProgressPanel" };
			panel.AddToClassList("wm-td-progress");
			panel.AddToClassList(MenuWindow.TILE_CLASS);
			panel.pickingMode = PickingMode.Ignore;

			// 목숨이 맨 위 — 유출제에서는 이게 곧 남은 판의 길이다.
			// ★ 판이 도는 동안 *숫자를 늘어놓지 않는다* (사용자 지시: "다음 웨이브 정보, 지난 시간
			//   이런거 내부적으로 계산하고 런타임에 표시 안했으면 좋겠음. … 게임 끝났을때 통계처럼
			//   공개하는게 맞음. Like RiskofRain 2"). 계산은 그대로 돌고, *보여주기만* 결과 화면으로 옮긴다.
			//   그래서 라벨은 만들되(코드가 계속 값을 넣는다) 화면에는 안 붙인다 — 결과 화면이 이 값을 읽는다.
			lives = MakeHiddenStat();
			wave = MakeHiddenStat();
			phase = MakeHiddenStat();
			nextWave = MakeHiddenStat();
			enemies = MakeHiddenStat();
			best = MakeHiddenStat();

			VisualElement waveButtons = MenuWindow.Part(panel, "wm-td-button-row");
			modeButton = AddActionButton(waveButtons, string.Empty, () => WaveModeToggleRequested());
			callButton = AddActionButton(waveButtons, "다음 웨이브", () => NextWaveRequested());

			VisualElement timeButtons = MenuWindow.Part(panel, "wm-td-button-row");
			pauseButton = AddActionButton(timeButtons, "멈춤", () => PauseToggleRequested());
			speedButton = AddActionButton(timeButtons, "배속 ×1", () => SpeedCycleRequested());
			return panel;
		}

		// ── UI 배율 ───────────────────────────────────────────────────────────────
		// ★ 왜 필요한가 (사용자 지시: "UI 배율 설정할 수 있으면 좋겠음"): 화면 해상도에 따라 글자가
		//   지나치게 작거나 커진다. 배율은 취향이 아니라 *읽을 수 있느냐*의 문제다.
		// ★ 왜 개척 것만인가 (사용자 지시: "당장은 다른 UI 모두 건들 수 없으니 그건 TODO"): 본편 UI 전체는
		//   패널 설정(PanelSettings) 층에서 한 번에 걸어야 하고 그건 화면 전부를 다시 봐야 하는 일이다.
		//   여기서는 개척 HUD 조각들만 각자 *자기가 붙은 모서리*를 기준으로 키운다 —
		//   기준점을 안 맞추면 키우는 순간 화면 밖으로 밀려난다.
		// TODO(WM 전역): 본편 UI 배율은 UIRoot 의 PanelSettings.scale 로 올려야 한다(별도 작업).
		private static readonly float[] UiScaleSteps = { 0.85f, 1f, 1.2f, 1.45f };
		private int uiScaleStep = 1;

		/// <summary> 지금 배율(화면 버튼이 보여준다). </summary>
		public float UiScale => UiScaleSteps[Mathf.Clamp(uiScaleStep, 0, UiScaleSteps.Length - 1)];

		public void CycleUiScale()
		{
			uiScaleStep = (uiScaleStep + 1) % UiScaleSteps.Length;
			ApplyUiScale();
		}

		private void ApplyUiScale()
		{
			float scale = UiScale;

			foreach (VisualElement child in container.Children())
			{
				// 화면을 덮는 판은 키우면 화면 밖으로 나감
				if (child.ClassListContains(TowerDefenseOverlay.USS_CLASS))
					continue;

				// 커서를 따라다니는 것(툴팁·월드 이름표)은 좌표를 직접 계산하므로 배율에서 뺀다 —
				// 키우면 가리키는 자리가 어긋난다.
				if (child == unitTooltip || child == worldLabelLayer)
					continue;

				child.style.transformOrigin = new StyleTransformOrigin(OriginFor(child.name));
				// 키 안내는 화면 너비를 거의 쓰므로 키우지 않음
				float childScale = child == hintWrapper ? Mathf.Min(scale, 1f) : scale;
				child.style.scale = new StyleScale(new Scale(new Vector2(childScale, childScale).ToUnity()));
			}

			RefreshUiScaleButton();
		}

		private void RefreshUiScaleButton()
		{
			if (uiScaleButton != null)
				uiScaleButton.text = "글자와 버튼 크기: " + UiScale.ToString("0.##") + "배";
		}

		// 붙은 모서리를 기준점으로 — 안 맞추면 키우는 순간 화면 밖으로 밀려난다.
		private static TransformOrigin OriginFor(string panelName)
		{
			return panelName switch
			{
				"ProgressPanel" => new TransformOrigin(Length.Percent(100f), Length.Percent(0f)),
				"LegendWrapper" => new TransformOrigin(Length.Percent(0f), Length.Percent(100f)),
				"SelectionPanel" => new TransformOrigin(Length.Percent(0f), Length.Percent(0f)),
				"RestartButton" or "Minimap" => new TransformOrigin(Length.Percent(100f), Length.Percent(100f)),
				"TowerDefenseSelectionBar" or "HintBar" => new TransformOrigin(Length.Percent(50f), Length.Percent(100f)),
				_ => new TransformOrigin(Length.Percent(50f), Length.Percent(0f)),
			};
		}
	}
}

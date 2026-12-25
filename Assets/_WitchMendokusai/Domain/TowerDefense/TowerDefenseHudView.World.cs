using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
// ★ 좌표는 판정 쪽 (TASK-WM-214) — 엔진으로 나갈 땐 자동, 엔진에서 받을 땐 캐스트.
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 World 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		// 인형 이름표 — 노드 배수표와 같은 방식(월드→화면 투영)이지만 대상이 다르므로 목록을 나눈다.
		private readonly System.Collections.Generic.List<Label> dollLabelViews = new();

		/// <summary> 「다음 웨이브: 돌진 3 · 방패 1」 — 매치가 실제 스폰에 쓰는 그 계산을 그대로 부른다. </summary>
		private string BuildWavePreview(TowerDefenseMatch match)
		{
			int previewWave = match.Phase == TowerDefensePhase.Assault ? match.WaveIndex + 1 : match.WaveIndex;
			match.ComposeWave(previewWave, compositionBuffer);

			// 웨이브 성격은 색까지 바꿔 예고한다 — 「무엇이 오는가」를 한눈에 알아야 대비가 성립한다.
			TowerDefenseWaveEventKind previewEvent = match.WaveEventAt(previewWave);
			// 판정 색 → 엔진 색 → 스타일 색. 사용자 정의 변환은 두 번 연달아 안 걸리므로 가운데를 명시한다 (TASK-WM-214).
			nextWaveValue.style.color = TowerDefenseWaveEvent.DisplayColor(previewEvent).ToUnity();
			string eventPrefix = previewEvent == TowerDefenseWaveEventKind.None
				? string.Empty
				: "《" + TowerDefenseWaveEvent.DisplayName(previewEvent) + "》 ";

			// 적응은 반드시 보여야 한다 — 안 보이면 플레이어는 자기 포탑이 고장 났다고 여긴다.
			string adaptationNote = TowerDefenseAdaptation.Describe(match.Adaptation);
			if (adaptationNote.Length > 0)
				eventPrefix += "[" + adaptationNote + "] ";

			int archetypeCount = match.EnemyArchetypeCount;
			if (archetypeCount <= 0)
				return eventPrefix + compositionBuffer.Count + "기";

			if (archetypeCountBuffer.Length < archetypeCount)
				archetypeCountBuffer = new int[archetypeCount];

			TowerDefenseWaveComposer.CountByArchetype(compositionBuffer, archetypeCount, archetypeCountBuffer);

			string preview = string.Empty;
			for (int index = 0; index < archetypeCount; index++)
			{
				if (archetypeCountBuffer[index] <= 0)
					continue;
				TowerDefenseEnemyArchetype archetype = match.EnemyArchetypeAt(index);
				if (archetype == null)
					continue;
				if (preview.Length > 0)
					preview += "  ";
				preview += archetype.DisplayName + " " + archetypeCountBuffer[index];
			}

			return eventPrefix + (preview.Length > 0 ? preview : compositionBuffer.Count + "기");
		}

		/// <summary>
		/// 월드에 붙는 UI 를 그린다 — **카메라가 그 프레임의 자리로 옮겨간 뒤에** 불려야 한다.
		///
		/// ★ 사용자 실증: "WASD로 움직이면 특히 심하다 위치 차이가". 카메라는 LateUpdate 에 움직이는데
		///   UI 를 Update 에서 그리면 *한 프레임 전 카메라*로 자리를 계산한다 — 멈춰 있으면 안 보이고,
		///   화면을 밀수록 그 한 프레임만큼 이름표가 뒤로 끌린다. 좌표 변환을 아무리 고쳐도
		///   **읽는 시점이 틀리면** 계속 어긋난다(그래서 앞 고침만으로는 안 잡혔다).
		/// </summary>
		public void TickWorldAnchored()
		{
			HideCoveredHud();
			if (worldTickMatch == null)
				return;

			// 덮는 판의 글과 섞이지 않게
			worldLabelLayer.style.display = IsCovered ? DisplayStyle.None : DisplayStyle.Flex;
			if (IsCovered)
				return;
			CollectHudBlocks();

			UpdateNodeLabels(worldTickMatch, worldTickStage);
			UpdateDollLabels(worldTickMatch);
			UpdateInvasionWarning(worldTickMatch);
			UpdateAlerts(worldTickMatch);
		}

		private const float MARK_EDGE = 24f;
		private const float MARK_GAP = 6f;
		// 여백까지. 그림 크기는 USS
		private const float MARK_SIZE = 32f;
		private const float SIDE_MARK_SIZE = 16f;

		/// <summary> 화면을 덮는 판 (지도, 메뉴, 결과) 이 떠 있나 </summary>
		public bool IsCovered => IsMapOpen || IsMenuOpen || IsBannerOpen;

		// 지도, 메뉴, 결과가 뜨면 그 아래 HUD 를 감춤. 결과에서 나가는 길은 결과 판 안에 있음
		private void HideCoveredHud()
		{
			foreach (VisualElement part in container.Children())
			{
				if (part == bannerWrapper || part.ClassListContains(TowerDefenseOverlay.USS_CLASS))
					continue;
				part.style.visibility = IsCovered ? Visibility.Hidden : StyleKeyword.Null;
			}
		}

		// 이번 프레임에 HUD 판이 차지한 자리. 세계 위의 표식과 이름표가 비킬 곳
		private readonly System.Collections.Generic.List<Rect> hudBlocks = new();

		private void CollectHudBlocks()
		{
			hudBlocks.Clear();
			foreach (VisualElement part in container.Children())
			{
				if (part != worldLabelLayer && part.ClassListContains(TowerDefenseOverlay.USS_CLASS) == false)
					AddHudBlock(part);
			}
		}

		// 화면 너비를 다 쓰는 껍데기는 보이는 자식들로
		private void AddHudBlock(VisualElement part)
		{
			if (part.resolvedStyle.display == DisplayStyle.None)
				return;
			Rect bound = part.worldBound;
			if (bound.width >= container.worldBound.width)
			{
				foreach (VisualElement child in part.Children())
					AddHudBlock(child);
				return;
			}
			if (bound.width > 1f && bound.height > 1f)
				hudBlocks.Add(bound);
		}

		private static Rect MarkArea(Rect panelBox) => Rect.MinMaxRect(MARK_EDGE, MARK_EDGE, panelBox.width - MARK_EDGE, panelBox.height - MARK_EDGE);

		// 글 크기는 한 번 그려진 뒤에야 앎
		private static UnityEngine.Vector2 TextSize(Label label, float width, float height) =>
			new(Mathf.Max(label.worldBound.width, width), Mathf.Max(label.worldBound.height, height));

		private Rect PlaceMark(UnityEngine.Vector2 center, UnityEngine.Vector2 size, Rect panelBox)
		{
			Rect mark = new(center - size * 0.5f, size);
			return panelBox.width <= 0f ? mark : TowerDefenseMarkPlacement.Place(mark, MarkArea(panelBox), hudBlocks, MARK_GAP);
		}

		// 화면 밖에서 난 일을 가장자리에 붙여 알리는 표식.
		private readonly System.Collections.Generic.List<Label> alertMarks = new();
		private const float ALERT_WIDTH = 120f;
		private const float ALERT_HEIGHT = 24f;
		// USS 의 wm-td-doll-label 폭
		private const float DOLL_LABEL_WIDTH = 96f;

		/// <summary>
		/// 「지금 어디서 무슨 일이 났나」를 화면에 세운다 (TASK-WM-194).
		///
		/// ★ 이 장르 최대 불만이 「무슨 일이 났는지 안 알려준다」였다(레퍼런스 조사). 자리가 화면 밖이면
		///   가장자리에 붙인다 — 그래야 「그쪽을 봐야 한다」가 전달된다. 안 붙이면 카메라를 이미 그쪽에
		///   두고 있던 사람만 알림을 본다 = 알림이 필요 없는 사람만 본다.
		/// </summary>
		private void UpdateAlerts(TowerDefenseMatch match)
		{
			Camera camera = ViewCameraResolver.Current;
			System.Collections.Generic.IReadOnlyList<TowerDefenseAlerts.Alert> active = match.Alerts;

			while (alertMarks.Count < TowerDefenseAlerts.MAX_ALERTS)
			{
				Label mark = MenuWindow.Text(worldLabelLayer, "wm-td-alert");
				mark.name = "AlertMark"; // 플레이 검증이 이 이름으로 셈
				alertMarks.Add(mark);
			}

			Rect panelBox = worldLabelLayer.panel != null && worldLabelLayer.panel.visualTree != null
				? worldLabelLayer.panel.visualTree.worldBound
				: Rect.zero;

			for (int index = 0; index < alertMarks.Count; index++)
			{
				Label mark = alertMarks[index];
				if (camera == null || index >= active.Count)
				{
					mark.style.display = DisplayStyle.None;
					continue;
				}

				Vector3 screenPosition = camera.WorldToScreenPoint(active[index].Position.ToUnity()).ToSim();
				if (screenPosition.z <= 0f)
				{
					// 카메라 뒤쪽이면 그대로 두면 반대편에 찍힌다 — 좌우만 뒤집어 가장자리에 붙인다.
					screenPosition.x = Screen.width - screenPosition.x;
					screenPosition.y = Screen.height - screenPosition.y;
				}

				mark.style.display = DisplayStyle.Flex;
				mark.text = active[index].Label;
				Rect placed = PlaceMark(ToPanel(mark, screenPosition).ToUnity(), TextSize(mark, ALERT_WIDTH, ALERT_HEIGHT), panelBox);
				mark.style.left = placed.x;
				mark.style.top = placed.y;
				// 다음 알림이 이 위에 얹히지 않게
				hudBlocks.Add(placed);
			}
		}

		// 다음 파도가 들어올 자리에 세우는 경고 표식 + 그 방향을 말하는 글자 하나.
		private readonly System.Collections.Generic.List<VisualElement> invasionMarks = new();
		private readonly System.Collections.Generic.List<Vector3> invasionPoints = new();
		private Label invasionDirectionLabel;

		/// <summary>
		/// 다음 파도가 **어디로** 오는지 미리 보여준다 (TASK-WM-194, 데아빌 레퍼런스).
		///
		/// ★ 왜 이 방식인가: 파도 번호·남은 시간 같은 숫자를 판 위에 늘어놓지 않기로 했으므로
		///   (사용자 지시), 예고는 *자리*와 *말*로만 한다 — 들어올 테두리에 표식이 서고 방위를 말한다.
		///   표식이 서는 자리는 스폰과 **같은 함수**가 계산하므로 화면과 실제가 갈라질 수 없다.
		/// ★ 화면 밖으로 나가면 가장자리에 붙인다 — 안 그러면 카메라를 그쪽으로 돌린 사람만 예고를 본다.
		/// </summary>
		private void UpdateInvasionWarning(TowerDefenseMatch match)
		{
			Camera camera = ViewCameraResolver.Current;
			match.CollectNextInvasionPoints(invasionPoints);

			bool show = camera != null && invasionPoints.Count > 0 && match.Outcome == TowerDefenseOutcome.InProgress;

			while (invasionMarks.Count < invasionPoints.Count)
			{
				VisualElement mark = MenuWindow.Part(worldLabelLayer, "wm-td-invasion");
				mark.name = "InvasionMark"; // 플레이 검증이 이 이름으로 셈
				invasionMarks.Add(mark);
			}

			if (invasionDirectionLabel == null)
			{
				invasionDirectionLabel = MenuWindow.Text(worldLabelLayer, "wm-td-invasion-text");
			}

			// 숨쉬듯 밝아졌다 어두워진다 — 가만히 있는 표식은 지형 장식으로 읽혀 경고가 안 된다.
			float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.2f));
			Color warning = new Color(1f, 0.35f, 0.32f, pulse);

			Rect panelBox = worldLabelLayer.panel != null && worldLabelLayer.panel.visualTree != null
				? worldLabelLayer.panel.visualTree.worldBound
				: Rect.zero;

			PlaceInvasionText(match, camera, panelBox, warning, show);

			// 전선의 가운데가 알리는 방향이라 먼저 자리를 잡음. 나머지는 전선의 폭이라 작고 흐리게
			int middle = invasionPoints.Count / 2;
			for (int order = 0; order < invasionMarks.Count; order++)
			{
				bool isMiddle = order == 0;
				int index = isMiddle ? middle : order <= middle ? order - 1 : order;
				VisualElement mark = invasionMarks[index];
				if (show == false || index >= invasionPoints.Count)
				{
					mark.style.display = DisplayStyle.None;
					continue;
				}

				Vector3 screenPosition = camera.WorldToScreenPoint(invasionPoints[index].ToUnity()).ToSim();
				if (screenPosition.z <= 0f)
				{
					mark.style.display = DisplayStyle.None;
					continue;
				}

				Rect placed = PlaceMark(ToPanel(mark, screenPosition).ToUnity(), UnityEngine.Vector2.one * (isMiddle ? MARK_SIZE : SIDE_MARK_SIZE), panelBox);
				mark.style.display = DisplayStyle.Flex;
				mark.EnableInClassList("wm-td-invasion--side", isMiddle == false);
				mark.style.backgroundColor = isMiddle ? warning : StyleKeyword.Null;
				mark.style.left = placed.x;
				mark.style.top = placed.y;
				if (isMiddle)
					hudBlocks.Add(placed);
			}
		}

		// 글은 가운데 표식 위에 하나만. 표식보다 먼저 자리를 잡고 표식이 비킴
		private void PlaceInvasionText(TowerDefenseMatch match, Camera camera, Rect panelBox, Color color, bool show)
		{
			const float TEXT_WIDTH = 130f;
			const float TEXT_HEIGHT = 30f;
			const float TEXT_RISE = 32f;

			Vector3 screenPosition = show ? camera.WorldToScreenPoint(invasionPoints[invasionPoints.Count / 2].ToUnity()).ToSim() : Vector3.zero;
			if (show == false || screenPosition.z <= 0f)
			{
				invasionDirectionLabel.style.display = DisplayStyle.None;
				return;
			}

			// 「무엇이」 + 「어디서」. 방향만으로는 어떤 대비를 할지 못 정함
			invasionDirectionLabel.style.display = DisplayStyle.Flex;
			invasionDirectionLabel.text = match.NextWaveEventPhrase() + match.NextInvasionDirectionName() + "에서 온다";
			invasionDirectionLabel.style.color = color;
			UnityEngine.Vector2 center = ToPanel(invasionDirectionLabel, screenPosition).ToUnity();
			center.y -= TEXT_RISE;
			Rect placed = PlaceMark(center, TextSize(invasionDirectionLabel, TEXT_WIDTH, TEXT_HEIGHT), panelBox);
			invasionDirectionLabel.style.left = placed.x;
			invasionDirectionLabel.style.top = placed.y;
			hudBlocks.Add(placed);
		}

		private void UpdateNodeLabels(TowerDefenseMatch match, TowerDefenseStageSO stage)
		{
			System.Collections.Generic.IReadOnlyList<Vector3> nodes = match.ActiveResourceNodeLocalPositions;
			Camera camera = ViewCameraResolver.Current;
			Transform stageRoot = match.StageRoot;

			while (worldLabels.Count < nodes.Count)
			{
				Label label = MenuWindow.Text(worldLabelLayer, "wm-td-node-label");
				worldLabels.Add(label);
			}

			for (int index = 0; index < worldLabels.Count; index++)
			{
				Label label = worldLabels[index];
				if (index >= nodes.Count || camera == null || stageRoot == null)
				{
					label.style.display = DisplayStyle.None;
					continue;
				}

				Vector3 worldPosition = stageRoot.TransformPoint(nodes[index].ToUnity()).ToSim();

				// 아직 못 가본 자리의 벌이를 알려주면 시야가 무의미해진다 — 밝혔던 곳만 숫자를 보여준다.
				if (match.IsExploredAt(worldPosition) == false)
				{
					label.style.display = DisplayStyle.None;
					continue;
				}

				Vector3 screenPosition = camera.WorldToScreenPoint(worldPosition.ToUnity()).ToSim();
				if (screenPosition.z <= 0f)
				{
					label.style.display = DisplayStyle.None;
					continue;
				}

				label.style.display = DisplayStyle.Flex;
				label.text = "×" + match.NodeIncomeMultiplierAt(index).ToString("0.0");
				Vector2 panelPoint = ToPanel(label, screenPosition);
				label.style.left = panelPoint.x - 22f;
				label.style.top = panelPoint.y - 34f;
				label.visible = TowerDefenseMarkPlacement.IsFree(new Rect(panelPoint.x - 22f, panelPoint.y - 34f, 44f, 20f), hudBlocks);
			}
		}

		/// <summary>
		/// 화면 좌표(카메라가 준 것)를 *UI 판 좌표*로 옮긴다.
		///
		/// ★ 이걸 안 거치면 월드 UI 가 유닛에서 어긋난다 (사용자 실증: "영웅 유닛 위치랑 영웅 유닛
		///   UI 위치 다르다고"). 카메라는 **화면 픽셀**(1920×1080)로 답하는데 UI 는 자기
		///   **논리 픽셀**(배율이 1 이 아니면 1422×800 같은 값)로 자리를 잡는다. 두 자를 섞으면
		///   배율만큼 밀리고, 원점에서 멀수록 더 벌어진다 — 「전체적으로 밀렸다」가 그 그림이다.
		///   화면 크기로 y 를 뒤집던 것도 여기서 함께 처리된다(판이 알아서 뒤집는다).
		/// </summary>
		private static Vector2 ToPanel(VisualElement element, Vector3 screenPosition)
		{
			// ★ 판의 크기로 재고 세로는 뒤집는다. 카메라는 **아래가 0**인 화면 좌표를 주는데
			//   `style.top` 은 **위가 0**이다. 뒤집지 않으면 이름표가 세로로 거울처럼 반대편에 붙는다.
			//   실측(같은 점): 화면 985,561 → 뒤집기 전 729,416 / 뒤집은 뒤 729,384 — 416+384 = 800(판 높이).
			//   즉 딱 판 높이만큼 대칭된 자리였다. 가로는 맞으니 「전체적으로 밀렸다」로 보였다.
			// ★ 변환 함수(ScreenToPanel)도 아래가 0인 값을 돌려준다 — 그걸 그대로 top 에 넣은 것이 병이었다.
			Rect box = element?.panel?.visualTree != null ? element.panel.visualTree.worldBound : Rect.zero;
			float panelWidth = box.width > 0f ? box.width : Screen.width;
			float panelHeight = box.height > 0f ? box.height : Screen.height;
			float screenWidth = Mathf.Max(1f, Screen.width);
			float screenHeight = Mathf.Max(1f, Screen.height);

			return new Vector2(
				screenPosition.x * panelWidth / screenWidth,
				(screenHeight - screenPosition.y) * panelHeight / screenHeight);
		}

		/// <summary>
		/// 인형 머리 위 이름표 — 「광역 포탑」이 아니라 「비올라」가 서 있어야 판다·잃는다에 무게가 생긴다.
		/// 안 밝힌 자리는 띄우지 않는다(시야 밖의 것을 화면이 알려주면 시야가 무의미해진다).
		/// </summary>
		private void UpdateDollLabels(TowerDefenseMatch match)
		{
			System.Collections.Generic.IReadOnlyList<TowerDefenseDollLabel> dolls = match.DollLabels;
			Camera camera = ViewCameraResolver.Current;

			while (dollLabelViews.Count < dolls.Count)
			{
				Label label = MenuWindow.Text(worldLabelLayer, "wm-td-doll-label");
				dollLabelViews.Add(label);

				VisualElement bar = TowerDefenseProgressBar.Create();
				worldLabelLayer.Add(bar);
				dollBarViews.Add(bar);
			}

			for (int index = 0; index < dollLabelViews.Count; index++)
			{
				Label label = dollLabelViews[index];
				VisualElement bar = dollBarViews[index];
				if (index >= dolls.Count || camera == null)
				{
					label.style.display = DisplayStyle.None;
					bar.style.display = DisplayStyle.None;
					continue;
				}

				TowerDefenseDollLabel doll = dolls[index];
				Vector3 screenPosition = camera.WorldToScreenPoint(doll.Anchor.position).ToSim();
				if (screenPosition.z <= 0f || match.IsExploredAt(doll.Anchor.position.ToSim()) == false)
				{
					label.style.display = DisplayStyle.None;
					bar.style.display = DisplayStyle.None;
					continue;
				}

				label.style.display = DisplayStyle.Flex;
				label.text = doll.Text;
				label.style.color = doll.Tint;
				Vector2 panelPoint = ToPanel(label, screenPosition);
				label.style.left = panelPoint.x - DOLL_LABEL_WIDTH * 0.5f;
				label.style.top = panelPoint.y + 12f;

				bar.style.display = DisplayStyle.Flex;
				Vector2 barPoint = ToPanel(bar, screenPosition);
				bar.style.left = barPoint.x - TowerDefenseProgressBar.WIDTH * 0.5f;
				bar.style.top = barPoint.y + 4f;
				TowerDefenseProgressBar.SetRatio(bar, doll.ReadyRatio, doll.Working);

				// HUD 판 뒤로 들어간 이름표는 반투명 판에 비쳐 글이 겹침
				bool isFree = TowerDefenseMarkPlacement.IsFree(new Rect(panelPoint.x - DOLL_LABEL_WIDTH * 0.5f, panelPoint.y, DOLL_LABEL_WIDTH, 32f), hudBlocks);
				label.visible = isFree;
				bar.visible = isFree;
			}
		}
	}
}

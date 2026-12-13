using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 카드 선택창에서 여는 전체화면 덱 / 드래그·줌 스킬 트리 오버레이 (마도서와 공용 GraphPanZoomCanvas 사용)
	public static class UIDeckTreeFullscreenOverlay
	{
		private const float NODE_SIZE = 84f;
		private const float COLUMN_PITCH = 172f;
		private const float ROW_PITCH = 138f;
		// 열 때는 노드가 읽히는 배율. 전체 보기는 ZOOM_MIN 까지 줄여 트리 전부를 담음
		private const float OPEN_ZOOM = 0.9f;
		private const float ZOOM_MIN = 0.25f;
		private const float OPEN_TOP_MARGIN = 40f;
		private const long OFFER_PULSE_MS = 520;
		private const float OPEN_SPAN_PADDING_ROWS = 1.6f;

		private static VisualElement activeOverlay;
		private static Action onClosedCallback;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatic()
		{
			activeOverlay = null;
			onClosedCallback = null;
		}

		public static bool IsOpen => activeOverlay != null;

		public static void Close()
		{
			if (activeOverlay == null)
				return;
			activeOverlay.RemoveFromHierarchy();
			activeOverlay = null;
			Action cb = onClosedCallback;
			onClosedCallback = null;
			cb?.Invoke();
		}

		public static void Show(
			SkillTree skillTree,
			EquipmentData activeEquipment,
			IReadOnlyList<EquipmentData> equipments,
			IReadOnlyList<CardData> selectedCards,
			IReadOnlyList<CardData> offeredCards,
			SkillTreeCatalog skillTrees,
			Action onClosed = null)
		{
			VisualElement targetLayer = UIRoot.Instance != null ? (UIRoot.Instance.ScreenLayer ?? UIRoot.Instance.HudLayer) : null;
			if (targetLayer == null)
				return;

			Close();
			onClosedCallback = onClosed;

			HashSet<int> offeredIds = new();
			if (offeredCards != null)
			{
				for (int i = 0; i < offeredCards.Count; i++)
				{
					if (offeredCards[i] != null)
						offeredIds.Add(offeredCards[i].ID);
				}
			}

			VisualElement overlay = new() { name = "DeckTreeFullscreenOverlay" };
			overlay.AddToClassList("wm-decktree-overlay");
			BlurPanel.AttachBehind(overlay);
			overlay.RegisterCallback<NavigationCancelEvent>(evt =>
			{
				UiSfx.Play(UiSfxEvent.Cancel);
				Close();
				evt.StopPropagation();
			}, TrickleDown.TrickleDown);

			// 1. 상단 바: 장비 제목 + 탭(스킬 트리 / 덱 현황) + 줌 버튼 + 닫기
			VisualElement topbar = new();
			topbar.AddToClassList("wm-decktree__topbar");

			VisualElement brand = new();
			brand.AddToClassList("wm-decktree__brand");
			if (activeEquipment != null && activeEquipment.Sprite != null)
			{
				VisualElement equipIcon = new();
				equipIcon.AddToClassList("wm-decktree__equip-icon");
				equipIcon.style.backgroundImage = new StyleBackground(activeEquipment.Sprite);
				brand.Add(equipIcon);
			}
			Label title = new(activeEquipment != null ? $"{activeEquipment.Name}  스킬 트리 / 덱" : "스킬 트리 / 덱");
			title.AddToClassList("wm-decktree__title");
			brand.Add(title);
			topbar.Add(brand);

			VisualElement tabs = new();
			tabs.AddToClassList("wm-decktree__tabs");
			Button treeTabBtn = new() { text = "스킬 트리" };
			treeTabBtn.AddToClassList("wm-decktree__tab");
			Button deckTabBtn = new() { text = "덱 현황" };
			deckTabBtn.AddToClassList("wm-decktree__tab");
			tabs.Add(treeTabBtn);
			tabs.Add(deckTabBtn);
			topbar.Add(tabs);

			VisualElement controls = new();
			controls.AddToClassList("wm-decktree__controls");
			Button zoomOutBtn = new() { text = "-" };
			zoomOutBtn.AddToClassList("wm-decktree__btn");
			Button fitBtn = new() { text = "전체 보기" };
			fitBtn.AddToClassList("wm-decktree__btn");
			Button zoomInBtn = new() { text = "+" };
			zoomInBtn.AddToClassList("wm-decktree__btn");
			Button closeBtn = new(() =>
			{
				UiSfx.Play(UiSfxEvent.Cancel);
				Close();
			}) { text = "닫기 [ESC]" };
			closeBtn.AddToClassList("wm-decktree__btn");
			closeBtn.AddToClassList("wm-decktree__btn--close");
			controls.Add(zoomOutBtn);
			controls.Add(fitBtn);
			controls.Add(zoomInBtn);
			controls.Add(closeBtn);
			topbar.Add(controls);
			overlay.Add(topbar);

			// 3. 본문 컨테이너 (스킬 트리 드래그 캔버스 / 덱 스크롤 뷰)
			VisualElement content = new();
			content.AddToClassList("wm-decktree__content");
			overlay.Add(content);

			// 4. 하단 상세 정보 독
			VisualElement detail = new();
			detail.AddToClassList("wm-decktree__detail");
			VisualElement detailLeft = new();
			detailLeft.AddToClassList("wm-decktree__detail-left");
			VisualElement detailHead = new();
			detailHead.AddToClassList("wm-decktree__detail-head");
			Label detailName = new();
			detailName.AddToClassList("wm-decktree__detail-name");
			Label detailState = new();
			detailState.AddToClassList("wm-decktree__detail-state");
			detailHead.Add(detailName);
			detailHead.Add(detailState);
			Label detailDesc = new();
			detailDesc.AddToClassList("wm-decktree__detail-desc");
			Label detailCond = new();
			detailCond.AddToClassList("wm-decktree__detail-cond");
			detailLeft.Add(detailHead);
			detailLeft.Add(detailDesc);
			detailLeft.Add(detailCond);
			Label detailHint = new("빈 화면 드래그: 이동  |  마우스 휠: 확대/축소  |  ESC: 닫기");
			detailHint.AddToClassList("wm-decktree__detail-hint");
			detail.Add(detailLeft);
			detail.Add(detailHint);
			overlay.Add(detail);

			// 스킬 트리 드래그·줌 그래프 구성
			GraphPanZoomCanvas canvas = new(
				zoomMin: ZOOM_MIN,
				zoomMax: 1.9f,
				zoomStep: 1.16f,
				followSharpness: 14f,
				isInteractiveNode: IsSkillNodeTarget);
			canvas.AddToClassList("wm-decktree__canvas");
			content.Add(canvas);

			Dictionary<string, SkillTreeNodeElement> nodeElements = new();
			Dictionary<string, Vector2> nodeCenters = new();
			Dictionary<int, SkillTreeNode> nodeByCardId = new();
			List<SkillTreeNodeElement> offeredElements = new();
			Rect graphBounds = new(-200f, -150f, 400f, 300f);
			string focusedNodeId = null;
			// 후보 노드가 걸친 세로 범위. 열 때 후보 전부가 보이게 맞춤
			float offeredMinY = float.MaxValue;
			float offeredMaxY = float.MinValue;

			void ShowNodeInfo(SkillTreeNode node)
			{
				if (focusedNodeId != null && nodeElements.TryGetValue(focusedNodeId, out SkillTreeNodeElement prev))
					prev.SetFocused(false);
				focusedNodeId = node != null ? node.Id : null;
				if (focusedNodeId != null && nodeElements.TryGetValue(focusedNodeId, out SkillTreeNodeElement next))
					next.SetFocused(true);

				if (node == null)
				{
					detailName.text = activeEquipment != null ? activeEquipment.Name : "스킬 트리";
					detailState.text = string.Empty;
					detailDesc.text = "노드에 마우스를 올리거나 클릭하면 상세 정보와 해금 조건이 표시됩니다.";
					detailCond.text = string.Empty;
					return;
				}
				int count = SkillTree.Count(node.Card, selectedCards);
				string stateText = node.State(selectedCards) switch
				{
					SkillTreeNodeState.Locked => "잠김",
					SkillTreeNodeState.Maxed => "최대",
					SkillTreeNodeState.Open => "해금됨",
					_ => $"강화 {count} / {node.Card.MaxStack}회"
				};
				if (offeredIds.Contains(node.Card.ID))
					stateText = $"이번 후보  |  {stateText}";
				detailName.text = node.Card.Name;
				detailState.text = stateText;
				detailDesc.text = node.Card.DescriptionText;
				detailCond.text = FormatCondition(node, selectedCards);
			}

			if (skillTree != null && skillTree.Nodes.Count > 0)
			{
				Dictionary<string, SkillTreeCell> cells = SkillTreeLayout.Compute(skillTree, 6);
				SkillTreeEdges edges = new();
				edges.AddToClassList("wm-skilltree__edges");
				canvas.World.Add(edges);

				float minX = float.MaxValue;
				float maxX = float.MinValue;
				float minY = float.MaxValue;
				float maxY = float.MinValue;

				for (int i = 0; i < skillTree.Nodes.Count; i++)
				{
					SkillTreeNode node = skillTree.Nodes[i];
					SkillTreeCell cell = cells[node.Id];
					Vector2 center = new(cell.Column * COLUMN_PITCH, cell.Row * ROW_PITCH);
					nodeCenters[node.Id] = center;
					if (node.Card != null)
						nodeByCardId[node.Card.ID] = node;

					minX = Mathf.Min(minX, center.x - NODE_SIZE * 0.5f);
					maxX = Mathf.Max(maxX, center.x + NODE_SIZE * 0.5f);
					minY = Mathf.Min(minY, center.y - NODE_SIZE * 0.5f);
					maxY = Mathf.Max(maxY, center.y + NODE_SIZE * 0.5f);

					SkillTreeNodeElement elem = new(node, NODE_SIZE);
					elem.style.left = center.x - NODE_SIZE * 0.5f;
					elem.style.top = center.y - NODE_SIZE * 0.5f;
					bool isOffered = node.Card != null && offeredIds.Contains(node.Card.ID);
					elem.SetState(node, node.State(selectedCards), isOffered, selectedCards);
					if (isOffered)
					{
						DecorateOffered(elem, node.Card);
						offeredElements.Add(elem);
						offeredMinY = Mathf.Min(offeredMinY, center.y);
						offeredMaxY = Mathf.Max(offeredMaxY, center.y);
					}
					SkillTreeNode captured = node;
					// 키보드로도 노드에 닿음. 초점이 온 노드로 카메라 이동
					elem.focusable = true;
					elem.RegisterCallback<FocusInEvent>(_ =>
					{
						ShowNodeInfo(captured);
						canvas.Follow(center, 0.16f);
					});
					elem.RegisterCallback<PointerEnterEvent>(_ => ShowNodeInfo(captured));
					elem.RegisterCallback<PointerDownEvent>(evt =>
					{
						ShowNodeInfo(captured);
						canvas.Follow(center, 0.16f);
						evt.StopPropagation();
					});
					nodeElements[node.Id] = elem;
					canvas.World.Add(elem);
				}

				edges.SetEdges(skillTree, nodeCenters, NODE_SIZE, Mathf.Max(12f, (ROW_PITCH - NODE_SIZE) * 0.5f), selectedCards);
				graphBounds = Rect.MinMaxRect(minX, minY, maxX, maxY);

				// 첫 번째 이번 후보 노드를 기본 포커스
				SkillTreeNode initialNode = null;
				if (offeredCards != null)
				{
					for (int i = 0; i < offeredCards.Count; i++)
					{
						if (offeredCards[i] != null && nodeByCardId.TryGetValue(offeredCards[i].ID, out SkillTreeNode found))
						{
							initialNode = found;
							break;
						}
					}
				}
				ShowNodeInfo(initialNode);
			}
			else
			{
				Label empty = new("이 장비의 스킬 트리가 없습니다.");
				empty.AddToClassList("wm-decktree__empty");
				canvas.Add(empty);
				ShowNodeInfo(null);
			}

			bool isPulseOn = false;
			overlay.schedule.Execute(() =>
			{
				isPulseOn = isPulseOn == false;
				for (int i = 0; i < offeredElements.Count; i++)
					offeredElements[i].SetPulse(isPulseOn);
			}).Every(OFFER_PULSE_MS);

			// 덱 현황 스크롤 뷰 구성
			ScrollView deckScroll = BuildDeckOverview(equipments, selectedCards, offeredIds, skillTrees, card =>
			{
				detailName.text = card.Name;
				int count = SkillTree.Count(card, selectedCards);
				detailState.text = offeredIds.Contains(card.ID) ? $"이번 후보  |  보유 {count}회" : $"보유 {count}회";
				detailDesc.text = card.DescriptionText;
				detailCond.text = string.Empty;
			});
			deckScroll.AddToClassList("wm-decktree__deck-scroll");
			content.Add(deckScroll);

			bool showTreeTab = skillTree != null && skillTree.Nodes.Count > 0;
			// 캔버스 크기는 배치가 끝나야 생김. 크기가 없으면 첫 배치 때 맞춤
			bool needsFit = false;
			// 첫 화면은 한 번만. 탭을 오가도 보던 위치와 배율 유지
			bool hasOpened = false;
			bool FitGraph(bool instant) => canvas.FitBounds(graphBounds, new Vector2(96f, 80f), 0.92f, 0f, 0f, instant);
			// 첫 화면: 가로는 가운데, 세로는 후보들의 가운데. 후보가 멀리 떨어지면 다 들어갈 만큼 줄임. 트리 위쪽에 빈칸이 생기지 않게 자름
			bool ShowOpeningView()
			{
				float viewHeight = canvas.contentRect.height;
				if ((viewHeight > 0f) == false)
					return false;
				float zoom = OPEN_ZOOM;
				float focusY = 0f;
				if (offeredElements.Count > 0)
				{
					float offeredSpan = offeredMaxY - offeredMinY + ROW_PITCH * OPEN_SPAN_PADDING_ROWS;
					zoom = Mathf.Clamp(viewHeight / offeredSpan, ZOOM_MIN, OPEN_ZOOM);
					focusY = (offeredMinY + offeredMaxY) * 0.5f;
				}
				float topAlignedY = graphBounds.yMin - OPEN_TOP_MARGIN + viewHeight * 0.5f / zoom;
				canvas.MoveTo(new Vector2(graphBounds.center.x, Mathf.Max(focusY, topAlignedY)), zoom, true);
				hasOpened = true;
				return true;
			}
			canvas.RegisterCallback<GeometryChangedEvent>(_ =>
			{
				if (needsFit && ShowOpeningView())
					needsFit = false;
			});
			void ApplyTab(bool isTree)
			{
				showTreeTab = isTree;
				treeTabBtn.EnableInClassList("wm-decktree__tab--active", isTree);
				deckTabBtn.EnableInClassList("wm-decktree__tab--active", isTree == false);
				canvas.style.display = isTree ? DisplayStyle.Flex : DisplayStyle.None;
				deckScroll.style.display = isTree ? DisplayStyle.None : DisplayStyle.Flex;
				zoomOutBtn.style.display = isTree ? DisplayStyle.Flex : DisplayStyle.None;
				fitBtn.style.display = isTree ? DisplayStyle.Flex : DisplayStyle.None;
				zoomInBtn.style.display = isTree ? DisplayStyle.Flex : DisplayStyle.None;
				needsFit = isTree && hasOpened == false && ShowOpeningView() == false;
			}

			treeTabBtn.clicked += () =>
			{
				UiSfx.Play(UiSfxEvent.Tab);
				ApplyTab(true);
			};
			deckTabBtn.clicked += () =>
			{
				UiSfx.Play(UiSfxEvent.Tab);
				ApplyTab(false);
			};
			zoomInBtn.clicked += () => canvas.ZoomByStep(true);
			zoomOutBtn.clicked += () => canvas.ZoomByStep(false);
			fitBtn.clicked += () => FitGraph(false);

			activeOverlay = overlay;
			targetLayer.Add(overlay);
			ApplyTab(showTreeTab);
			overlay.schedule.Execute(() => closeBtn.Focus());
		}

		// 이번 선택지 후보 표시: 바깥 마름모 테두리와 카드 이름
		private static void DecorateOffered(SkillTreeNodeElement element, CardData card)
		{
			VisualElement frame = new() { pickingMode = PickingMode.Ignore };
			frame.AddToClassList("wm-decktree__offer-frame");
			element.Add(frame);
			Label label = new(card.Name) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("wm-decktree__offer-name");
			element.Add(label);
		}

		private static ScrollView BuildDeckOverview(
			IReadOnlyList<EquipmentData> equipments,
			IReadOnlyList<CardData> selectedCards,
			HashSet<int> offeredIds,
			SkillTreeCatalog skillTrees,
			Action<CardData> onInspectCard)
		{
			ScrollView scroll = new(ScrollViewMode.Vertical);
			if (equipments == null)
				return scroll;

			for (int i = 0; i < equipments.Count; i++)
			{
				EquipmentData equipment = equipments[i];
				if (equipment == null)
					continue;
				IReadOnlyList<CardData> equipCards = skillTrees != null ? skillTrees.CardsFor(equipment) : Array.Empty<CardData>();
				int totalHeld = 0;
				for (int c = 0; c < equipCards.Count; c++)
					totalHeld += SkillTree.Count(equipCards[c], selectedCards);

				VisualElement section = new();
				section.AddToClassList("wm-decktree__equip-section");

				VisualElement header = new();
				header.AddToClassList("wm-decktree__equip-header");
				if (equipment.Sprite != null)
				{
					VisualElement icon = new();
					icon.AddToClassList("wm-decktree__equip-icon");
					icon.style.backgroundImage = new StyleBackground(equipment.Sprite);
					header.Add(icon);
				}
				Label equipName = new(equipment.Name);
				equipName.AddToClassList("wm-decktree__equip-name");
				Label equipCount = new($"강화 {totalHeld}회");
				equipCount.AddToClassList("wm-decktree__equip-count");
				header.Add(equipName);
				header.Add(equipCount);
				section.Add(header);

				VisualElement grid = new();
				grid.AddToClassList("wm-decktree__card-grid");
				for (int c = 0; c < equipCards.Count; c++)
				{
					CardData card = equipCards[c];
					if (card == null)
						continue;
					int held = SkillTree.Count(card, selectedCards);
					bool isOffered = offeredIds.Contains(card.ID);
					if (held <= 0 && isOffered == false)
						continue;

					VisualElement tile = new();
					tile.AddToClassList("wm-decktree__card-tile");
					if (held > 0)
						tile.AddToClassList("wm-decktree__card-tile--owned");
					if (isOffered)
						tile.AddToClassList("wm-decktree__card-tile--offered");

					if (card.Sprite != null)
					{
						VisualElement cardIcon = new();
						cardIcon.AddToClassList("wm-decktree__card-tile-icon");
						cardIcon.style.backgroundImage = new StyleBackground(card.Sprite);
						tile.Add(cardIcon);
					}
					VisualElement col = new();
					col.AddToClassList("wm-decktree__card-tile-col");
					Label cardName = new(card.Name);
					cardName.AddToClassList("wm-decktree__card-tile-name");
					string metaText = isOffered ? (held > 0 ? $"이번 후보 · x{held}" : "이번 후보") : $"x{held}";
					Label cardMeta = new(metaText);
					cardMeta.AddToClassList("wm-decktree__card-tile-meta");
					col.Add(cardName);
					col.Add(cardMeta);
					tile.Add(col);

					CardData captured = card;
					tile.RegisterCallback<PointerEnterEvent>(_ => onInspectCard?.Invoke(captured));
					grid.Add(tile);
				}
				section.Add(grid);
				scroll.Add(section);
			}
			return scroll;
		}

		private static bool IsSkillNodeTarget(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current is SkillTreeNodeElement)
					return true;
			}
			return false;
		}

		private static string FormatCondition(SkillTreeNode node, IReadOnlyList<CardData> selectedCards)
		{
			IReadOnlyList<SkillTreeRequirement> requirements = node.ChoiceRequirements;
			if (requirements.Count == 0)
				return string.Empty;

			StringBuilder builder = new("해금 조건  ");
			for (int i = 0; i < requirements.Count; i++)
			{
				SkillTreeRequirement requirement = requirements[i];
				string owner = requirement.IsExternal ? " (다른 장비)" : string.Empty;
				string separator = i > 0 ? ", " : string.Empty;
				builder.Append($"{separator}{requirement.Card.Name}{owner} {Mathf.Min(requirement.Current(selectedCards), requirement.Stack)}/{requirement.Stack}");
			}
			return builder.ToString();
		}
	}
}

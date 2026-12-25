using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 연구 성좌 화면(TASK-WM-194) — **전체화면** · 선으로 이어진 그래프 · 끌어서 보기.
	///
	/// ★ 사용자 지시 두 가지를 한 화면에서 만족시킨다: 「연구 UI 전체화면」 + 「리니어 말고
	///   여러 갈래로 뻗는 그래프 형식」. 예전 연구 표시는 작은 패널에 한 줄짜리 목록이었다 —
	///   갈래가 없으니 고를 게 없고, 작으니 전체 모양이 안 보였다. 둘 다 「연구가 판의 중심」이라는
	///   감각을 못 준다.
	/// ★ 배치 좌표는 규칙층(TowerDefenseResearchGraph)이 준 것을 그대로 옮긴다 — 여기서 다시
	///   배치를 정하면 두 곳이 갈라져서, 규칙이 이웃이라 말하는 마디가 화면에선 멀어진다.
	/// ★ 선은 mesh 로 직접 긋는다(생성 API 로 사각형을 회전시키지 않는다) — 갈래가 늘면 요소 수가
	///   폭발하고, 회전한 사각형은 굵기가 배율에 따라 어긋난다.
	/// </summary>
	public sealed class TowerDefenseResearchView
	{
		private readonly List<TowerDefenseResearchGraph.Node> nodes = new();
		private readonly HashSet<int> taken = new();
		private readonly Dictionary<int, VisualElement> nodeElements = new();

		private VisualElement root;
		private VisualElement canvas;
		private Button closeButton;
		private Vector2 panOffset;
		private float zoom = 1f;
		private bool dragging;
		private Vector2 dragStart;
		private Vector2 panAtDragStart;

		// 성좌 좌표 기준. 화면에서는 배율만큼 줄어듦
		private const float NODE_MAJOR = 88f;
		private const float NODE_MINOR = 62f;
		private const int ICON_MAJOR = 36;
		private const int ICON_MINOR = 26;
		// 규칙층의 갈라진 두 길은 이웃 갈래와 8도까지 붙어 그림과 글이 들어갈 틈이 없음. 화면에서만 좁힘
		private const float FORK_SPREAD = 0.6f;
		// 큰 마디 이름이 화면 안에 들 자리
		private const float LABEL_ROOM_X = 70f;
		private const float LABEL_ROOM_Y = 36f;
		private const float ZOOM_MIN = 0.45f;
		private const float ZOOM_MAX = 1.8f;

		public bool IsOpen => root != null && root.style.display == DisplayStyle.Flex;

		/// <summary> 지금 화면에서 실제로 차지한 사각형 — 「전체화면으로 만들어달라」를 잴 유일한 근거다. </summary>
		public Rect ScreenRect => root != null ? root.worldBound : Rect.zero;

		/// <summary> 마디를 찍었다 — 값 치르기·효과 적용은 바깥(매치)이 한다. </summary>
		public event System.Action<int> NodeChosen = delegate { };

		public event System.Action CloseRequested = delegate { };

		public void Build(VisualElement parent, int branchCount, int ringCount, float majorAmount, float minorAmount,
			int nodeCost, int essenceFromRing, int resourceNodeCost, string[] branchNames = null)
		{
			TowerDefenseResearchGraph.Build(branchCount, ringCount, majorAmount, minorAmount, nodeCost,
				essenceFromRing, resourceNodeCost, nodes);
			this.branchNames = branchNames;
			taken.Clear();
			taken.Add(TowerDefenseResearchGraph.CORE_ID); // 코어는 이미 있는 것 — 여기서 길이 시작한다.

			root = TowerDefenseOverlay.Create("ResearchScreen");
			root.AddToClassList("wm-td-overlay--solid"); // 뒤가 비치지 않게 (사용자 지시)
			parent.Add(root);

			canvas = new VisualElement { name = "ResearchCanvas" };
			canvas.AddToClassList("wm-td__cover");
			canvas.generateVisualContent += DrawEdges;
			root.Add(canvas);

			MenuWindow.Text(root, "wm-td-research__title").text = "연구 성좌";
			KeyHintBar help = KeyHint.KeyOnly(new KeyHintBar());
			help.AddToClassList("wm-td-research__help");
			help.Show(string.Empty, new KeyHintItem("이동", "끌기"), new KeyHintItem("확대", KeybindRegistry.GetCurrentPath(InputEventType.Scroll)));
			root.Add(help);
			BuildStateKey();
			BuildDetail();
			BuildWallet();
			closeButton = MenuWindow.CreateCloseButton("닫기", () => CloseRequested());
			closeButton.AddToClassList("wm-td-close");
			closeButton.AddToClassList("wm-td-research__close");
			root.Add(closeButton);

			LayNodes();
			BuildBranchLabels();
			BuildNodeElements();
			RegisterPanZoom();
		}

		private readonly List<(Label Label, Vector2 Position)> branchLabels = new();
		private readonly Dictionary<int, Vector2> positions = new();

		private void LayNodes()
		{
			positions.Clear();
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				Vector2 position = node.Position.ToUnity();
				if (node.Requires != null && node.Requires.Length == 1
					&& TryFind(node.Requires[0], out TowerDefenseResearchGraph.Node from) && from.Id != TowerDefenseResearchGraph.CORE_ID)
				{
					float offset = Vector2.SignedAngle(from.Position.ToUnity(), position);
					position = Quaternion.Euler(0f, 0f, offset * (FORK_SPREAD - 1f)) * position;
				}
				positions[node.Id] = position;
			}
		}

		/// <summary>
		/// 갈래 끝에 그 갈래의 이름을 붙인다.
		///
		/// ★ 픽셀 확인에서 드러난 것: 마디가 전부 똑같이 생겨서 **어느 방향이 무엇을 주는지 화면에
		///   한 글자도 없었다**. 마우스를 올려야만 알 수 있으면 「어디로 뚫을까」를 눈으로 못 고른다 —
		///   성좌의 값어치가 그 한눈에 있는데 그게 없던 셈이다.
		/// </summary>
		private void BuildBranchLabels()
		{
			branchLabels.Clear();
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (node.IsMajor == false || node.Id == TowerDefenseResearchGraph.CORE_ID)
					continue;

				Label label = MenuWindow.Text(canvas, "wm-td-research__branch");
				label.text = DisplayNameOf(node.Effect) + " " + AmountText(node);
				// 위쪽 갈래는 마디 위, 아래쪽은 마디 아래, 옆 갈래는 마디 바깥 옆. 안쪽에는 선이 지나감
				Vector2 position = positions[node.Id];
				label.EnableInClassList("wm-td-research__branch--above", IsUpper(position));
				label.EnableInClassList("wm-td-research__branch--left", IsSide(position) && position.x < 0f);
				label.EnableInClassList("wm-td-research__branch--right", IsSide(position) && position.x > 0f);
				branchLabels.Add((label, position));
			}
		}

		private static string AmountText(in TowerDefenseResearchGraph.Node node) => "+" + Mathf.RoundToInt(node.Amount * 100f) + "%";

		// 옆 갈래는 계산 오차로 0 이 아닐 수 있음
		private static bool IsUpper(Vector2 position) => position.y < -1f;

		private static bool IsSide(Vector2 position) => Mathf.Abs(position.y) <= 1f;

		private string[] branchNames;

		/// <summary> 화면에 쓸 갈래 이름 — 자산이 정한 것이 있으면 그것, 없으면 규칙층의 기본 이름. </summary>
		private string DisplayNameOf(TowerDefenseResearchEffect effect)
		{
			int index = (int)effect;
			if (branchNames != null && index >= 0 && index < branchNames.Length
				&& string.IsNullOrWhiteSpace(branchNames[index]) == false)
				return branchNames[index];
			return TowerDefenseResearchGraph.NameOf(effect);
		}

		private void BuildNodeElements()
		{
			nodeElements.Clear();
			shownStates.Clear();
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				VisualElement dot = new VisualElement { name = "node-" + node.Id, focusable = true };
				dot.AddToClassList("wm-td-node");
				float size = node.IsMajor ? NODE_MAJOR : NODE_MINOR;
				dot.style.width = size;
				dot.style.height = size;
				MenuWindow.Part(dot, "wm-td-node__shape");
				MenuWindow.Part(dot, "wm-td-node__icon");
				// 큰 마디는 갈래 이름 옆에 적음
				if (node.IsMajor == false)
					MenuWindow.Text(MenuWindow.Part(dot, "wm-td-node__caption"), "wm-td-node__amount").text = AmountText(node);

				int id = node.Id;
				dot.RegisterCallback<ClickEvent>(_ => OnNodeClicked(id));
				dot.RegisterCallback<NavigationSubmitEvent>(evt =>
				{
					OnNodeClicked(id);
					evt.StopPropagation();
				});
				dot.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(id));
				dot.RegisterCallback<FocusInEvent>(_ => ShowDetail(id));

				canvas.Add(dot);
				nodeElements[node.Id] = dot;
			}
			RefreshNodes();
		}

		private void OnNodeClicked(int id)
		{
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (node.Id != id)
					continue;
				if (taken.Contains(id))
					return;
				if (TowerDefenseResearchGraph.IsReachable(node, taken) == false)
				{
					ShowDetail(id);
					return;
				}
				taken.Add(id);
				RefreshNodes();
				canvas.MarkDirtyRepaint();
				NodeChosen(id);
				// 값이 모자라면 Undo 가 이미 까닭을 적음
				if (taken.Contains(id))
					ShowDetail(id);
				return;
			}
		}

		private void ShowDetail(int id)
		{
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (node.Id != id)
					continue;
				detailId = id;
				// 설명에 이름이 이미 들어 있음. 무대가 정한 이름이 있으면 그것으로
				effectLabel.text = node.Description.Replace(TowerDefenseResearchGraph.NameOf(node.Effect), DisplayNameOf(node.Effect));
				bool isTaken = taken.Contains(id);
				stateLabel.text = isTaken ? "이미 찍음"
					: TowerDefenseResearchGraph.IsReachable(node, taken) ? "지금 찍을 수 있다"
					: "이어진 앞 마디를 먼저 찍는다";
				levelLabel.style.display = node.IsMajor && id != TowerDefenseResearchGraph.CORE_ID ? DisplayStyle.Flex : DisplayStyle.None;
				priceRow.style.display = isTaken ? DisplayStyle.None : DisplayStyle.Flex;
				priceIcon.Clear();
				priceIcon.Add(node.UsesEssence ? TowerDefenseIcon.Essence(PRICE_ICON) : TowerDefenseIcon.Resource(PRICE_ICON));
				priceLabel.text = node.Cost.ToString();
				System.Func<int> wallet = node.UsesEssence ? essenceProvider : resourceProvider;
				priceLabel.EnableInClassList("wm-td-research__price--short", wallet != null && wallet() < node.Cost);
				detail.style.display = DisplayStyle.Flex;
				PlaceDetail();
				return;
			}
		}

		private const int PRICE_ICON = 22;
		private const int WALLET_ICON = 18;
		// 설명 판. 폭은 USS 와 같음, 높이는 첫 배치 전에만 쓰는 어림값
		private const float DETAIL_WIDTH = 250f;
		private const float DETAIL_HEIGHT = 120f;
		private const float DETAIL_EDGE = 16f;
		private const float DETAIL_TOP = 110f;
		private const float DETAIL_BOTTOM = 64f;
		private const float DETAIL_GAP = 10f;
		private const float MAJOR_LABEL_WIDTH = 140f;

		private VisualElement detail;
		private Label effectLabel;
		private Label stateLabel;
		private Label levelLabel;
		private VisualElement priceRow;
		private VisualElement priceIcon;
		private Label priceLabel;
		private int detailId = -1;
		private readonly List<Rect> detailBlocks = new();

		private void BuildDetail()
		{
			detail = MenuWindow.Part(root, "wm-td-research__detail");
			detail.AddToClassList(MenuWindow.TILE_CLASS);
			detail.style.display = DisplayStyle.None;
			effectLabel = MenuWindow.Text(detail, "wm-td-research__effect");
			levelLabel = MenuWindow.Text(detail, "wm-td-research__level");
			levelLabel.text = "연구 단계가 하나 오른다";
			priceRow = MenuWindow.Part(detail, "wm-td-research__price-row");
			priceIcon = MenuWindow.Part(priceRow, "wm-td-research__price-icon");
			priceLabel = MenuWindow.Text(priceRow, "wm-td-research__price");
			stateLabel = MenuWindow.Text(detail, "wm-td-research__state");
			// 글이 바뀌면 높이가 다음 배치에야 나옴
			detail.RegisterCallback<GeometryChangedEvent>(_ => PlaceDetail());
		}

		// 보는 마디와 같은 높이, 성좌 바깥의 빈 옆자리. 마디 바로 옆이면 다음 마디를 가림
		private void PlaceDetail()
		{
			if (positions.TryGetValue(detailId, out Vector2 position) == false)
				return;

			Rect area = canvas.contentRect;
			Vector2 size = new(Mathf.Max(detail.layout.width, DETAIL_WIDTH), Mathf.Max(detail.layout.height, DETAIL_HEIGHT));
			float left = position.x < 0f ? DETAIL_EDGE : area.width - DETAIL_EDGE - size.x;

			// 화면이 좁으면 옆 갈래 끝이 이 자리까지 나옴
			detailBlocks.Clear();
			float half = NODE_MAJOR * 0.5f * zoom;
			foreach ((Label _, Vector2 major) in branchLabels)
			{
				Vector2 center = ToScreen(major);
				if (IsSide(major))
				{
					float outer = half + MAJOR_LABEL_WIDTH;
					detailBlocks.Add(new Rect(center.x - (major.x < 0f ? outer : half), center.y - half, half + outer, half * 2f));
					continue;
				}
				float width = Mathf.Max(half * 2f, MAJOR_LABEL_WIDTH);
				float top = center.y - half - (IsUpper(major) ? LABEL_ROOM_Y : 0f);
				detailBlocks.Add(new Rect(center.x - width * 0.5f, top, width, half * 2f + LABEL_ROOM_Y));
			}

			Rect wanted = new(new Vector2(left, ToScreen(position).y - size.y * 0.5f), size);
			Rect inside = Rect.MinMaxRect(DETAIL_EDGE, DETAIL_TOP, area.width - DETAIL_EDGE, area.height - DETAIL_BOTTOM);
			Rect placed = TowerDefenseMarkPlacement.Place(wanted, inside, detailBlocks, DETAIL_GAP);
			detail.style.left = placed.x;
			detail.style.top = placed.y;
		}

		// 마디 색이 무슨 뜻인지
		private void BuildStateKey()
		{
			VisualElement key = MenuWindow.Part(root, "wm-td-research__key");
			AddStateKey(key, "wm-td-node--taken", "찍음");
			AddStateKey(key, "wm-td-node--open", "찍을 수 있음");
			AddStateKey(key, "wm-td-node--locked", "잠김");
		}

		private static void AddStateKey(VisualElement key, string stateClass, string text)
		{
			VisualElement swatch = MenuWindow.Part(key, "wm-td-research__swatch");
			swatch.AddToClassList(stateClass);
			MenuWindow.Part(swatch, "wm-td-node__shape");
			MenuWindow.Text(key, "wm-td-research__key-text").text = text;
		}

		private Label resourceLabel;
		private Label essenceLabel;
		private System.Func<int> resourceProvider;

		private void BuildWallet()
		{
			VisualElement wallet = MenuWindow.Part(root, "wm-td-research__wallet");
			resourceLabel = AddWalletCell(wallet, TowerDefenseIcon.Resource(WALLET_ICON));
			essenceLabel = AddWalletCell(wallet, TowerDefenseIcon.Essence(WALLET_ICON));
		}

		private static Label AddWalletCell(VisualElement wallet, VisualElement icon)
		{
			VisualElement cell = MenuWindow.Part(wallet, "wm-td-resource");
			cell.Add(icon);
			return MenuWindow.Text(cell, "wm-td-resource__value");
		}

		private static readonly Color IconOnLight = new(0.08f, 0.07f, 0.04f, 1f);
		private static readonly Color IconOnDark = new(0.55f, 0.57f, 0.62f, 1f);

		// 마지막으로 그린 상태 (밝은 바탕인가). 끌 때마다 그림을 다시 만들지 않게
		private readonly Dictionary<int, bool> shownStates = new();

		private void RefreshIcon(in TowerDefenseResearchGraph.Node node, VisualElement dot, bool isLight)
		{
			if (shownStates.TryGetValue(node.Id, out bool shown) && shown == isLight)
				return;
			shownStates[node.Id] = isLight;
			VisualElement holder = dot.Q(className: "wm-td-node__icon");
			holder.Clear();
			TowerDefenseIcon.Kind kind = node.Id == TowerDefenseResearchGraph.CORE_ID ? TowerDefenseIcon.Kind.Core : IconOf(node.Effect);
			holder.Add(TowerDefenseIcon.Make(kind, isLight ? IconOnLight : IconOnDark, node.IsMajor ? ICON_MAJOR : ICON_MINOR));
		}

		private static TowerDefenseIcon.Kind IconOf(TowerDefenseResearchEffect effect)
		{
			return effect switch
			{
				TowerDefenseResearchEffect.TowerDamage => TowerDefenseIcon.Kind.Burst,
				TowerDefenseResearchEffect.TowerRange => TowerDefenseIcon.Kind.Ring,
				TowerDefenseResearchEffect.HarvestYield => TowerDefenseIcon.Kind.Leaf,
				TowerDefenseResearchEffect.SupplyReach => TowerDefenseIcon.Kind.Beam,
				TowerDefenseResearchEffect.CoreArmor => TowerDefenseIcon.Kind.Core,
				_ => TowerDefenseIcon.Kind.Dot,
			};
		}

		/// <summary> 마디 색·자리 갱신 — 찍은 것/찍을 수 있는 것/잠긴 것이 한눈에 갈려야 한다. </summary>
		private void RefreshNodes()
		{
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (nodeElements.TryGetValue(node.Id, out VisualElement dot) == false)
					continue;

				bool isTaken = taken.Contains(node.Id);
				bool reachable = TowerDefenseResearchGraph.IsReachable(node, taken);

				dot.EnableInClassList("wm-td-node--taken", isTaken);
				dot.EnableInClassList("wm-td-node--open", isTaken == false && reachable);
				RefreshIcon(node, dot, isTaken || reachable);
				PlaceNode(node, dot);
			}

			float half = NODE_MAJOR * 0.5f * zoom;
			foreach ((Label label, Vector2 position) in branchLabels)
			{
				Vector2 center = ToScreen(position);
				if (IsSide(position))
				{
					label.style.left = position.x < 0f ? center.x - half : center.x + half;
					label.style.top = center.y;
					continue;
				}
				label.style.left = center.x;
				label.style.top = IsUpper(position) ? center.y - half : center.y + half;
			}
			PlaceDetail();

			RefreshEssence();
		}

		private System.Func<int> essenceProvider;
		private IVisualElementScheduledItem essenceTicker;

		/// <summary>
		/// 정수 잔량을 다시 적는다.
		///
		/// ★ 왜 따로 도나: 예전엔 마디를 누르거나 화면을 끌 때만 갱신됐다. 성좌를 열어둔 채로도
		///   판은 계속 돌아 정수가 들어오는데, 화면 숫자는 열었을 때 그대로 굳어 있었다 —
		///   「모자란 줄 알고 안 찍는」 상태가 생긴다. 열려 있는 동안은 스스로 따라가야 한다.
		/// </summary>
		private void RefreshEssence()
		{
			if (essenceLabel == null)
				return;
			essenceLabel.text = essenceProvider != null ? essenceProvider().ToString() : "-";
			resourceLabel.text = resourceProvider != null ? resourceProvider().ToString() : "-";
		}

		/// <summary> 지금 정수가 얼마인지 묻는 통로 — 값을 치르는 화면인데 잔량이 안 보이면 고를 수가 없다. </summary>
		public void SetEssenceProvider(System.Func<int> provider)
		{
			essenceProvider = provider;
		}

		/// <summary>자원 잔량을 묻는 통로. 안쪽 마디는 자원으로 삼</summary>
		public void SetResourceProvider(System.Func<int> provider)
		{
			resourceProvider = provider;
		}

		private void PlaceNode(in TowerDefenseResearchGraph.Node node, VisualElement dot)
		{
			// 그림과 글이 같이 줄도록 크기 대신 배율로
			float size = node.IsMajor ? NODE_MAJOR : NODE_MINOR;
			Vector2 center = ToScreen(positions[node.Id]);
			dot.style.scale = new StyleScale(new Scale(new Vector2(zoom, zoom)));
			dot.style.left = center.x - size * 0.5f;
			dot.style.top = center.y - size * 0.5f;
		}

		/// <summary> 성좌 좌표 → 화면 좌표. 화면 한가운데가 코어다. </summary>
		private Vector2 ToScreen(Vector2 graphPosition)
		{
			Rect area = canvas.contentRect;
			Vector2 middle = new Vector2(area.width * 0.5f, area.height * 0.5f);
			return middle + panOffset + graphPosition * zoom;
		}

		private void DrawEdges(MeshGenerationContext context)
		{
			Painter2D painter = context.painter2D;
			painter.lineWidth = Mathf.Max(1.5f, 3f * zoom);
			painter.lineCap = LineCap.Round;

			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (node.Requires == null)
					continue;
				foreach (int requiredId in node.Requires)
				{
					if (TryFind(requiredId, out TowerDefenseResearchGraph.Node from) == false)
						continue;

					// 이미 이어진 길은 밝게 — 「내가 어디까지 뚫었나」가 선으로 읽혀야 성좌가 된다.
					bool lit = taken.Contains(requiredId) && taken.Contains(node.Id);
					painter.strokeColor = lit
						? new Color(0.95f, 0.7f, 0.23f, 0.95f)
						: new Color(1f, 1f, 1f, 0.16f);
					painter.BeginPath();
					painter.MoveTo(ToScreen(positions[from.Id]));
					painter.LineTo(ToScreen(positions[node.Id]));
					painter.Stroke();
				}
			}
		}

		private bool TryFind(int id, out TowerDefenseResearchGraph.Node found)
		{
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (node.Id != id)
					continue;
				found = node;
				return true;
			}
			found = default;
			return false;
		}

		private void RegisterPanZoom()
		{
			canvas.RegisterCallback<PointerDownEvent>(evt =>
			{
				dragging = true;
				dragStart = evt.position;
				panAtDragStart = panOffset;
			});
			canvas.RegisterCallback<PointerMoveEvent>(evt =>
			{
				if (dragging == false)
					return;
				panOffset = panAtDragStart + ((Vector2)evt.position - dragStart);
				RefreshNodes();
				canvas.MarkDirtyRepaint();
			});
			canvas.RegisterCallback<PointerUpEvent>(_ => dragging = false);
			canvas.RegisterCallback<PointerLeaveEvent>(_ => dragging = false);
			canvas.RegisterCallback<WheelEvent>(evt =>
			{
				zoom = Mathf.Clamp(zoom - evt.delta.y * 0.06f, ZOOM_MIN, ZOOM_MAX);
				RefreshNodes();
				canvas.MarkDirtyRepaint();
				evt.StopPropagation();
			});
			// 창 크기가 바뀌면 한가운데가 옮겨진다 — 다시 앉히지 않으면 성좌가 구석으로 밀린다.
			canvas.RegisterCallback<GeometryChangedEvent>(_ =>
			{
				FitToView();
				RefreshNodes();
				canvas.MarkDirtyRepaint();
			});
		}

		/// <summary> 마디 조회 — 바깥이 값·효과를 읽는다. </summary>
		public bool TryGetNode(int id, out TowerDefenseResearchGraph.Node node) => TryFind(id, out node);

		/// <summary> 값을 못 치렀다 — 찍은 것을 도로 지운다. </summary>
		public void Undo(int id)
		{
			if (taken.Remove(id) == false)
				return;
			RefreshNodes();
			ShowDetail(id);
			stateLabel.text = "값이 모자라다";
			canvas.MarkDirtyRepaint();
		}

		/// <summary> 처음으로 — 새 판이 열렸다. 찍은 것을 전부 지운다(코어만 남는다). </summary>
		public void ResetTaken()
		{
			taken.Clear();
			taken.Add(TowerDefenseResearchGraph.CORE_ID);
			if (canvas == null)
				return;
			RefreshNodes();
			canvas.MarkDirtyRepaint();
		}

		/// <summary> 지금 찍혀 있는 마디 번호들을 담아 준다(코어는 뺀다 — 그건 늘 있는 것이다). </summary>
		public void CollectTaken(List<int> into)
		{
			if (into == null)
				return;
			foreach (int id in taken)
			{
				if (id != TowerDefenseResearchGraph.CORE_ID)
					into.Add(id);
			}
		}

		/// <summary> 이어하기 — 적힌 마디를 다시 찍은 것으로 한다. 값은 이미 치른 것이라 다시 안 받는다. </summary>
		public void RestoreTaken(List<int> ids)
		{
			ResetTaken();
			if (ids == null)
				return;
			foreach (int id in ids)
				taken.Add(id);
			if (canvas == null)
				return;
			RefreshNodes();
			canvas.MarkDirtyRepaint();
		}

		public void SetOpen(bool open)
		{
			if (root == null)
				return;
			TowerDefenseOverlay.SetOpen(root, open, FirstOpenNode());
			if (open == false)
			{
				essenceTicker?.Pause(); // 닫힌 화면을 계속 갱신할 이유가 없다.
				return;
			}

			// 열려 있는 동안만 잔량을 따라간다.
			essenceTicker ??= root.schedule.Execute(RefreshEssence).Every(250);
			essenceTicker.Resume();

			// 열 때마다 코어를 화면 가운데로 되돌린다 — 지난번에 끌어둔 자리에서 열리면 「어디지」가 된다.
			panOffset = Vector2.zero;
			FitToView();
			RefreshNodes();
			canvas.MarkDirtyRepaint();
		}

		/// <summary>
		/// 성좌 전체가 화면에 들어오도록 배율을 맞춘다.
		///
		/// ★ 픽셀 확인에서 드러난 것: 기본 배율이 1이라 성좌가 화면 밖으로 넘쳤다. 전체 모양이
		///   안 보이면 「어디로 뚫을까」를 고를 수가 없다 — 성좌의 값어치가 그 한눈에 있다.
		/// </summary>
		private void FitToView()
		{
			if (canvas == null || nodes.Count == 0)
				return;

			Rect area = canvas.contentRect;
			if (area.width <= 1f || area.height <= 1f)
				return; // 아직 자리가 안 잡혔다 — 자리가 잡히면 다시 부른다.

			Vector2 reach = Vector2.zero;
			foreach (Vector2 position in positions.Values)
				reach = Vector2.Max(reach, new Vector2(Mathf.Abs(position.x), Mathf.Abs(position.y)));
			reach += Vector2.one * (NODE_MAJOR * 0.5f);

			// 가로와 세로를 따로 재 남는 쪽을 버리지 않음
			float fitX = (area.width * 0.5f - LABEL_ROOM_X) / reach.x;
			float fitY = (area.height * 0.5f - LABEL_ROOM_Y) / reach.y;
			zoom = Mathf.Clamp(Mathf.Min(fitX, fitY), ZOOM_MIN, ZOOM_MAX);
		}

		// 지금 찍을 수 있는 첫 마디
		private VisualElement FirstOpenNode()
		{
			foreach (TowerDefenseResearchGraph.Node node in nodes)
			{
				if (taken.Contains(node.Id) == false && TowerDefenseResearchGraph.IsReachable(node, taken))
					return nodeElements[node.Id];
			}
			return closeButton;
		}

		public void Toggle() => SetOpen(IsOpen == false);
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VContainer;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	/// <summary>
	/// 글로벌 툴팁 컨트롤러. UIRoot.TooltipLayer(최상단)에 단일 TooltipView 마운트.
	/// 데이터 타입 → ITooltipBuilder 매핑으로 컨텐츠 위임.
	/// 등록되지 않은 타입은 base type을 거슬러 올라가며 검색.
	/// </summary>
	[DefaultExecutionOrder(-40)]
	public class TooltipController : MonoBehaviour
	{
		// TASK-WM-133 — static Instance/TryGetExistingInstance 삭제. RegisterLeaf
		// prefab + DontDestroyOnLoad 가 단일성 보장(DI 소유), Slot/DevItemSlot 은
		// UIRoot panel-root owner-push 된 UIServices.Tooltip 경유 획득.
		// 툴팁이 커서 옆에 서는 자리 — 커서에 가려지지도, 너무 떨어져 딴 것처럼 보이지도 않는
		// 거리를 눈으로 맞춰야 한다(TASK-WM-155). 화면 가장자리 여백은 잘림 방지.
		[Header("Placement")]
		[Tooltip("커서 오른쪽으로 띄우는 거리(px).")]
		[SerializeField] private float offsetX = 16f;
		[Tooltip("커서 아래로 띄우는 거리(px).")]
		[SerializeField] private float offsetY = 16f;
		[Tooltip("화면 가장자리에서 최소한 남기는 여백(px). 이보다 좁아지면 반대쪽으로 뒤집는다.")]
		[SerializeField] private float edgePadding = 8f;

		private InputManager inputManager;
		private UIRoot uiRoot;

		[Inject]
		public void Construct(InputManager inputManager, UIRoot uiRoot)
		{
			this.inputManager = inputManager;
			this.uiRoot = uiRoot;
		}

		private readonly Dictionary<Type, ITooltipBuilder> builders = new();

		private TooltipView view;
		private bool isShowing;
		private VisualElement hoverOwner;

		// 둘 다 비면 마우스를 따라다님
		private bool isAnchoredRect;
		private Rect anchorScreenRect;
		// 있으면 이 칸 바로 아래에 섬. 칸과 같은 줄의 이웃을 덮지 않음
		private VisualElement anchorTarget;

		private void Awake()
		{
			RegisterBuilder(typeof(ItemData), new ItemTooltipBuilder());
			RegisterBuilder(typeof(Building), new BuildingTooltipBuilder());
			RegisterBuilder(typeof(SlotData), new SlotDataTooltipBuilder());
			RegisterBuilder(typeof(DeckChoiceTooltipData), new DeckChoiceTooltipBuilder());
		}

		private void OnEnable()
		{
			Mount();
			SceneManager.sceneUnloaded += OnSceneUnloaded;
		}

		private void OnDisable()
		{
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
		}

		private void OnSceneUnloaded(Scene scene) => Hide();

		private void Mount()
		{
			if (view != null)
				return;
			if (uiRoot == null || uiRoot.TooltipLayer == null)
				return;

			view = new TooltipView();
			// 툴팁은 최상단 층 — 무엇 위에 얹히든 가려지면 안 된다(핫바 뒤로 가던 사고).
			uiRoot.TooltipLayer.Add(view);
			uiRoot.MarkPersistent(view);
			view.SetVisible(false);
		}

		public void RegisterBuilder(Type dataType, ITooltipBuilder builder)
		{
			builders[dataType] = builder;
		}

		/// <summary>
		/// hover 팝업 (역할① — 마우스 추종, pointer-exit 시 caller 가 Hide). 기존 동작.
		/// </summary>
		public void Show(object data, TooltipMode mode = TooltipMode.Simple, VisualElement owner = null)
		{
			isAnchoredRect = false;
			anchorTarget = null;
			BuildAndShow(data, mode);
			if (isShowing)
				hoverOwner = owner;
		}

		/// <summary>
		/// 카드 등 사각 영역 바깥쪽(기본 오른쪽, 화면 넘치면 왼쪽 바깥)에 가리지 않게 고정 배치
		/// </summary>
		public void ShowAnchoredOutsideRect(object data, Rect screenRect, TooltipMode mode = TooltipMode.Simple)
		{
			isAnchoredRect = true;
			anchorTarget = null;
			anchorScreenRect = screenRect;
			BuildAndShow(data, mode);
		}

		/// <summary>
		/// 키로 고른 칸의 바로 아래 (화면 넘치면 바로 위). 툴팁과 같은 패널에 붙은 칸만
		/// </summary>
		public void ShowBelow(object data, VisualElement target, TooltipMode mode = TooltipMode.Simple)
		{
			isAnchoredRect = false;
			anchorTarget = target;
			BuildAndShow(data, mode);
		}

		private void BuildAndShow(object data, TooltipMode mode)
		{
			if (data == null)
			{
				Hide();
				return;
			}

			Mount();
			if (view == null)
				return;

			ITooltipBuilder builder = ResolveBuilder(data.GetType());
			if (builder == null)
			{
				Hide();
				return;
			}

			view.Clear();
			builder.Build(view, data, mode);
			view.SetVisible(true);
			isShowing = true;
		}

		public void Hide()
		{
			isShowing = false;
			isAnchoredRect = false;
			anchorTarget = null;
			hoverOwner = null;
			if (view != null)
				view.SetVisible(false);
		}

		private ITooltipBuilder ResolveBuilder(Type dataType)
		{
			for (Type type = dataType; type != null; type = type.BaseType)
			{
				if (builders.TryGetValue(type, out ITooltipBuilder builder))
					return builder;
			}
			return null;
		}

		private static bool IsOnScreen(VisualElement element)
		{
			if (element.panel == null)
				return false;
			for (VisualElement current = element; current != null; current = current.parent)
			{
				IResolvedStyle style = current.resolvedStyle;
				if (style.display == DisplayStyle.None || style.visibility == Visibility.Hidden)
					return false;
			}
			return true;
		}

		private void Update()
		{
			if (isShowing == false || view == null || view.panel == null)
				return;

			// 닫힌 패널: 포인터 이탈 이벤트 없음
			if (hoverOwner != null && IsOnScreen(hoverOwner) == false)
			{
				Hide();
				return;
			}

			float panelWidth = view.panel.visualTree.layout.width;
			float panelHeight = view.panel.visualTree.layout.height;
			float viewWidth = view.layout.width;
			float viewHeight = view.layout.height;

			float left;
			float top;
			if (anchorTarget != null)
			{
				Rect bound = anchorTarget.worldBound;
				left = Mathf.Min(bound.xMin, panelWidth - viewWidth - edgePadding);
				top = bound.yMax + edgePadding;
				if (top + viewHeight + edgePadding > panelHeight)
					top = bound.yMin - viewHeight - edgePadding;
			}
			else if (isAnchoredRect)
			{
				Vector2 topRightPanel = RuntimePanelUtils.ScreenToPanel(view.panel, new Vector2(anchorScreenRect.xMax, Screen.height - anchorScreenRect.yMax));
				Vector2 topLeftPanel = RuntimePanelUtils.ScreenToPanel(view.panel, new Vector2(anchorScreenRect.xMin, Screen.height - anchorScreenRect.yMax));
				left = topRightPanel.x + offsetX;
				if (left + viewWidth + edgePadding > panelWidth)
					left = topLeftPanel.x - viewWidth - offsetX;
				top = topRightPanel.y;
			}
			else
			{
				if (inputManager.IsMouseAvailable == false)
					return;
				Vector2 screen = inputManager.MouseScreenPosition;
				screen.y = Screen.height - screen.y;
				Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(view.panel, screen);
				left = panelPosition.x + offsetX;
				top = panelPosition.y + offsetY;
				if (left + viewWidth + edgePadding > panelWidth)
					left = panelPosition.x - viewWidth - offsetX;
			}
			if (top + viewHeight + edgePadding > panelHeight)
				top = panelHeight - viewHeight - edgePadding;
			if (left < edgePadding)
				left = edgePadding;
			if (top < edgePadding)
				top = edgePadding;

			view.style.left = left;
			view.style.top = top;
		}
	}
}

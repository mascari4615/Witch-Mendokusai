using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 마도서(MagicBookSky)와 전체화면 스킬 트리 그래프가 공용으로 쓰는 드래그·휠 확대/축소·자동 맞춤 UI Toolkit 캔버스
	public sealed class GraphPanZoomCanvas : VisualElement
	{
		private const long TICK_MILLISECONDS = 16;

		public readonly VisualElement World;

		private readonly float zoomMin;
		private readonly float zoomMax;
		private readonly float zoomStep;
		private readonly float followSharpness;
		private readonly Func<VisualElement, bool> isInteractiveNode;

		private Vector2 cameraCenter;
		private float cameraZoom = 1f;
		private Vector2 targetCenter;
		private float targetZoom = 1f;
		private bool isDragging;
		private Vector2 dragStartPointer;
		private Vector2 dragStartCenter;
		private IVisualElementScheduledItem tick;
		private Focusable focusBeforeDrag;

		public bool IsPointerHeld { get; private set; }
		public float Zoom => cameraZoom;
		public Vector2 CameraCenter => cameraCenter;
		public event Action CameraMoved = delegate { };

		public GraphPanZoomCanvas(
			float zoomMin = 0.45f,
			float zoomMax = 2.0f,
			float zoomStep = 1.15f,
			float followSharpness = 14f,
			Func<VisualElement, bool> isInteractiveNode = null)
		{
			this.zoomMin = zoomMin;
			this.zoomMax = zoomMax;
			this.zoomStep = zoomStep;
			this.followSharpness = followSharpness;
			this.isInteractiveNode = isInteractiveNode;

			style.overflow = Overflow.Hidden;
			style.position = Position.Relative;

			World = new VisualElement { name = "GraphWorld", pickingMode = PickingMode.Ignore };
			World.style.position = Position.Absolute;
			World.style.left = 0;
			World.style.top = 0;
			World.style.transformOrigin = new TransformOrigin(0, 0);
			Add(World);

			RegisterCallback<WheelEvent>(OnWheel);
			RegisterCallback<PointerDownEvent>(_ => IsPointerHeld = true, TrickleDown.TrickleDown);
			RegisterCallback<PointerUpEvent>(_ => IsPointerHeld = false, TrickleDown.TrickleDown);
			RegisterCallback<PointerDownEvent>(OnDragDown);
			RegisterCallback<PointerMoveEvent>(OnDragMove);
			RegisterCallback<PointerUpEvent>(OnDragUp);
			RegisterCallback<PointerCaptureOutEvent>(_ =>
			{
				isDragging = false;
				IsPointerHeld = false;
			});
			RegisterCallback<GeometryChangedEvent>(_ => ApplyCamera());
		}

		private Vector2 ViewCenter => new(contentRect.width * 0.5f, contentRect.height * 0.5f);

		public Vector2 WorldToLocal(Vector2 worldPos) => ViewCenter + (worldPos - cameraCenter) * cameraZoom;

		// 배치 전 contentRect 는 NaN. "0 이하" 비교는 NaN 을 통과시켜 카메라가 NaN 이 되므로 "0 초과" 로 확인
		private static bool HasSize(Vector2 size) => size.x > 0f && size.y > 0f;

		public bool FitBounds(Rect bounds, Vector2 padding, float fitMargin, float coveredTop, float coveredBottom, bool instant)
		{
			Vector2 view = contentRect.size;
			if (HasSize(view) == false)
				return false;

			float zoom = ComputeFitZoom(bounds, padding, view, coveredTop, coveredBottom, fitMargin, zoomMin, zoomMax);
			Vector2 center = ComputeFitCenter(bounds, coveredTop, coveredBottom, zoom);
			MoveTo(center, zoom, instant);
			return true;
		}

		public void ZoomByStep(bool zoomIn)
		{
			float nextZoom = Mathf.Clamp(targetZoom * (zoomIn ? zoomStep : 1f / zoomStep), zoomMin, zoomMax);
			MoveTo(targetCenter, nextZoom, false);
		}

		public void ResetZoom(Vector2 center) => MoveTo(center, Mathf.Clamp(1f, zoomMin, zoomMax), false);

		public void MoveTo(Vector2 center, float zoom, bool instant)
		{
			targetCenter = center;
			targetZoom = Mathf.Clamp(zoom, zoomMin, zoomMax);
			if (instant)
			{
				cameraCenter = targetCenter;
				cameraZoom = targetZoom;
				ApplyCamera();
				return;
			}
			tick ??= schedule.Execute(Tick).Every(TICK_MILLISECONDS);
			tick.Resume();
		}

		public void Follow(Vector2 worldPos, float followInset)
		{
			Vector2 view = contentRect.size;
			if (HasSize(view) == false)
				return;
			Vector2 shift = ComputeFollowShift(worldPos, targetCenter, view, targetZoom, followInset);
			if (shift != Vector2.zero)
				MoveTo(targetCenter + shift, targetZoom, false);
		}

		public static float ComputeFitZoom(Rect bounds, Vector2 padding, Vector2 viewSize, float coveredTop, float coveredBottom, float fitMargin, float minZoom, float maxZoom)
		{
			float paddedWidth = Mathf.Max(1f, bounds.width + padding.x * 2f);
			float paddedHeight = Mathf.Max(1f, bounds.height + padding.y * 2f);
			float openHeight = Mathf.Max(1f, viewSize.y - coveredTop - coveredBottom);
			return Mathf.Clamp(Mathf.Min(viewSize.x / paddedWidth, openHeight / paddedHeight) * fitMargin, minZoom, maxZoom);
		}

		public static Vector2 ComputeFitCenter(Rect bounds, float coveredTop, float coveredBottom, float zoom)
		{
			float safeZoom = Mathf.Max(0.01f, zoom);
			return bounds.center - new Vector2(0f, (coveredTop - coveredBottom) * 0.5f / safeZoom);
		}

		public static Vector2 ComputeCursorZoomCenter(Vector2 currentCenter, Vector2 cursorLocal, Vector2 viewCenter, float currentZoom, float nextZoom)
		{
			Vector2 worldUnderCursor = currentCenter + (cursorLocal - viewCenter) / Mathf.Max(0.01f, currentZoom);
			return worldUnderCursor - (cursorLocal - viewCenter) / Mathf.Max(0.01f, nextZoom);
		}

		public static Vector2 ComputeFollowShift(Vector2 worldPos, Vector2 currentCenter, Vector2 viewSize, float currentZoom, float followInset)
		{
			Vector2 half = viewSize * (0.5f - followInset) / Mathf.Max(0.01f, currentZoom);
			Vector2 offset = worldPos - currentCenter;
			float shiftX = offset.x > half.x ? offset.x - half.x : (offset.x < -half.x ? offset.x + half.x : 0f);
			float shiftY = offset.y > half.y ? offset.y - half.y : (offset.y < -half.y ? offset.y + half.y : 0f);
			return new Vector2(shiftX, shiftY);
		}

		private void Tick()
		{
			float blend = 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime);
			cameraCenter = Vector2.Lerp(cameraCenter, targetCenter, blend);
			cameraZoom = Mathf.Lerp(cameraZoom, targetZoom, blend);
			bool settled = Vector2.Distance(cameraCenter, targetCenter) * cameraZoom < 0.5f && Mathf.Abs(cameraZoom - targetZoom) < 0.002f;
			if (settled)
			{
				cameraCenter = targetCenter;
				cameraZoom = targetZoom;
				tick.Pause();
			}
			ApplyCamera();
		}

		private void ApplyCamera()
		{
			Vector2 translate = ViewCenter - cameraCenter * cameraZoom;
			World.style.translate = new Translate(translate.x, translate.y);
			World.style.scale = new Scale(new Vector3(cameraZoom, cameraZoom, 1f));
			CameraMoved();
		}

		private void OnWheel(WheelEvent evt)
		{
			if (Mathf.Approximately(evt.delta.y, 0f))
				return;
			float nextZoom = Mathf.Clamp(targetZoom * (evt.delta.y < 0f ? zoomStep : 1f / zoomStep), zoomMin, zoomMax);
			Vector2 nextCenter = ComputeCursorZoomCenter(targetCenter, evt.localMousePosition, ViewCenter, targetZoom, nextZoom);
			MoveTo(nextCenter, nextZoom, false);
			evt.StopPropagation();
		}

		private void OnDragDown(PointerDownEvent evt)
		{
			if (evt.button != 0)
				return;
			if (isInteractiveNode != null && evt.target is VisualElement target && isInteractiveNode(target))
				return;

			isDragging = true;
			dragStartPointer = evt.position;
			targetCenter = cameraCenter;
			targetZoom = cameraZoom;
			dragStartCenter = cameraCenter;
			focusBeforeDrag = focusController?.focusedElement;
			this.CapturePointer(evt.pointerId);
		}

		private void OnDragMove(PointerMoveEvent evt)
		{
			if (isDragging == false)
				return;
			Vector2 delta = (Vector2)evt.position - dragStartPointer;
			float panelScale = worldBound.width > 0f && contentRect.width > 0f ? worldBound.width / contentRect.width : 1f;
			MoveTo(dragStartCenter - delta / (panelScale * cameraZoom), targetZoom, true);
		}

		private void OnDragUp(PointerUpEvent evt)
		{
			if (isDragging == false)
				return;
			isDragging = false;
			this.ReleasePointer(evt.pointerId);
			Focusable restore = focusBeforeDrag;
			focusBeforeDrag = null;
			if (restore is VisualElement element && element.panel != null)
				schedule.Execute(() => element.Focus());
		}
	}
}

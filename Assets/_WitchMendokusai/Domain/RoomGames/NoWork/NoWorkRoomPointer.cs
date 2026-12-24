using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>방을 누르는 손. 택배, 물건, 바닥 순서로 맞춤. 시선은 카메라가 자리를 잡은 뒤에만 맞아 LateTick 에서 처리</summary>
	public sealed class NoWorkRoomPointer
	{
		private const float PARCEL_REACH = 50f;
		private const float HOVER_STEP = 0.05f;
		private const float ROOM_HALF_WIDTH = 5.2f;
		private const float ROOM_HALF_DEPTH = 4.6f;

		// 살짝 빗나가도 옆 물건을 잡아 줌
		private static readonly Vector2[] NEAR = { new(0f, 0f), new(12f, 0f), new(-12f, 0f), new(0f, 12f), new(0f, -12f) };

		private readonly NoWorkHud hud;
		private readonly NoWorkStage stage;
		private readonly NoWorkRoomActions actions;
		private readonly NoWorkSession session;
		private Vector2? pressed;
		private Vector2? hovered;
		private float hoverWait;

		public NoWorkRoomPointer(NoWorkHud hud, NoWorkStage stage, NoWorkRoomActions actions, NoWorkSession session)
		{
			this.hud = hud;
			this.stage = stage;
			this.actions = actions;
			this.session = session;
			hud.Field.RegisterCallback<PointerDownEvent>(input =>
			{
				if (input.button == 0)
					pressed = input.position;
			});
			// 이름표는 마우스만. 손가락은 누르는 순간 이미 씀
			hud.Field.RegisterCallback<PointerMoveEvent>(input =>
			{
				if (input.pointerType == UnityEngine.UIElements.PointerType.mouse)
					hovered = input.position;
			});
			hud.Field.RegisterCallback<PointerLeaveEvent>(_ =>
			{
				hovered = null;
				hud.Tips.HideThing();
			});
		}

		public void Tick(float seconds, Camera camera, bool isReady)
		{
			hoverWait -= seconds;
			if (isReady == false)
			{
				pressed = null;
				hud.Tips.HideThing();
				return;
			}
			if (pressed.HasValue)
			{
				Press(pressed.Value, camera);
				pressed = null;
				hovered = null;
				hud.Tips.HideThing();
			}
			else if (hovered.HasValue && hoverWait <= 0f)
			{
				hoverWait = HOVER_STEP;
				Hover(hovered.Value, camera);
			}
		}

		private void Press(Vector2 point, Camera camera)
		{
			if (IsOnParcel(point, camera))
			{
				session.OpenParcel();
				return;
			}
			if (TryPick(point, camera, out NoWorkThing thing, out int slot))
			{
				actions.Use(thing, slot);
				return;
			}
			Vector3 floor = stage.PointOnFloor(RoomHudKit.RayFrom(hud.Field, point, camera));
			if (Mathf.Abs(floor.x) < ROOM_HALF_WIDTH && Mathf.Abs(floor.z) < ROOM_HALF_DEPTH)
				actions.WalkTo(floor);
		}

		private void Hover(Vector2 point, Camera camera)
		{
			if (TryPick(point, camera, out NoWorkThing thing, out int _))
				hud.Tips.ShowThing(actions.LabelOf(thing), point);
			else
				hud.Tips.HideThing();
		}

		private bool TryPick(Vector2 point, Camera camera, out NoWorkThing thing, out int slot)
		{
			foreach (Vector2 near in NEAR)
			{
				if (stage.TryPick(RoomHudKit.RayFrom(hud.Field, point + near, camera), out thing, out slot))
					return true;
			}
			thing = default;
			slot = NoWorkNotice.NO_SLOT;
			return false;
		}

		private bool IsOnParcel(Vector2 point, Camera camera)
		{
			NoWorkParcel parcel = session.State.Parcel;
			if (parcel == null)
				return false;
			Vector3 middle = stage.ToWorld(new Vector3((float)parcel.Spot.X, 0.5f, -(float)parcel.Spot.Z));
			return Vector2.Distance(RoomHudKit.PanelPoint(hud.Field, middle, camera), hud.Field.WorldToLocal(point)) < PARCEL_REACH;
		}
	}
}

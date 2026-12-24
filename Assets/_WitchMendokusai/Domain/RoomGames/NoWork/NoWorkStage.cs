using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>무대 위의 방 전부. 모형을 세우고, 산 것을 떨어뜨리고, 누른 물건을 찾음. 좌표는 전부 방 기준</summary>
	public sealed class NoWorkStage : IDisposable
	{
		private const float LANDING = 0.45f;
		private const float DROP_SECONDS = 0.95f;
		private const float DROP_FROM = 7f;
		private const float WIGGLE_SECONDS = 0.5f;
		private const float BOX_FROM = 6f;
		private const float PUNCH_ZOOM = 0.012f;
		private const float FEVER_ZOOM = 0.03f;
		private const float TALL_ROOM_PER_MAKER = 0.05f;
		private const int DEFAULT_MAKERS = 2;

		private static readonly Vector3 FOCUS = new(0f, 1.7f, 0f);
		private static readonly Color FEVER_BACKDROP = new Color32(58, 24, 48, 255);

		private sealed class Drop
		{
			public Transform Root;
			public float Rest;
			public float Age;
			public bool HasLanded;
		}

		private sealed class Wiggle
		{
			public Transform Root;
			public float Age;
		}

		private readonly RoomGameContext context;
		private readonly Transform room;
		private readonly NoWorkLight light = new();
		private readonly NoWorkWeather weather;
		private readonly NoWorkMonitor[] monitors = new NoWorkMonitor[NoWorkArt.MAKERS];
		private readonly RoomModel box;
		private readonly RoomCamera camera;
		private readonly List<Drop> drops = new();
		private readonly List<Wiggle> wiggles = new();
		private readonly Vector3 screenUp;
		private Color backdrop;
		private Color shownBackdrop;
		private int makers;

		public NoWorkStage(RoomGameContext context)
		{
			this.context = context;
			RoomGameSettings settings = context.Settings;
			room = NoWorkRig.Group(context.Stage, "NoWorkRoom");
			Pieces = new NoWorkPieces(room, settings.Plain, settings.Pitch);
			weather = new NoWorkWeather(room, settings.Plain, settings.Pitch);
			Furniture = new NoWorkFurniture(context, room, light, Pieces);
			Props = new NoWorkProps(context.Models, room, light);
			for (int i = 0; i < monitors.Length; i++)
				monitors[i] = new NoWorkMonitor(context.Models, context.Icons, room, i, light);
			box = context.Models.Create("nowork/box", room);
			light.Add(box.Root);
			Cat = new NoWorkCat(context.Models, room, light);
			Person = new NoWorkPerson(context.Models, room, NoWorkRoomActions.BED);
			Person.AddTo(light);
			camera = new RoomCamera(context.Stage, settings.NoWorkFraming, settings);
			screenUp = context.Stage.InverseTransformDirection(Quaternion.Euler(settings.Pitch, 0f, 0f) * Vector3.up);
		}

		public NoWorkPieces Pieces { get; }
		public NoWorkFurniture Furniture { get; }
		public NoWorkProps Props { get; }
		public NoWorkCat Cat { get; }
		public NoWorkPerson Person { get; }
		public IReadOnlyList<NoWorkMonitor> Monitors => monitors;

		/// <summary>화면을 흔드는 세기. 저절로 줄어듦</summary>
		public float Shake { get; set; }

		/// <summary>마지막 택배가 놓인 자리</summary>
		public Vector3 BoxPosition => box.Root.localPosition;

		public Vector3 ToWorld(Vector3 position) => room.TransformPoint(position);
		public Ray ToRoom(Ray world) => new(room.InverseTransformPoint(world.origin), room.InverseTransformDirection(world.direction).normalized);

		public void ShowHouse(NoWorkState state, NoWorkHouseDefinition definition)
		{
			int index = state.House % NoWorkArt.HOUSES;
			drops.Clear();
			wiggles.Clear();
			Furniture.ShowHouse(index);
			weather.ShowHouse(index);
			if (ColorUtility.TryParseHtmlString(definition.Background, out backdrop) == false)
				throw new FormatException($"{definition.Name} 의 바탕색을 읽을 수 없음, {definition.Background}");
			PaintBackdrop(backdrop);
		}

		/// <summary>가진 것과 보이는 것을 맞춤</summary>
		public void Sync(NoWorkState state, int slots)
		{
			makers = slots;
			Props.Sync(state);
			for (int i = 0; i < monitors.Length; i++)
				monitors[i].Show(i < slots);
			Cat.Show(state.LevelOf(NoWorkUpgradeKind.Cat) > 0);
			Furniture.ShowTank(state.LevelOf(NoWorkUpgradeKind.FishTank) > 0);
			Furniture.ShowCards(state.LevelOf(NoWorkUpgradeKind.GraphicsCard));
		}

		/// <summary>방금 산 것이 위에서 떨어짐</summary>
		public void DropBought(NoWorkUpgradeKind kind, int level)
		{
			Transform root = kind switch
			{
				NoWorkUpgradeKind.Cat => Cat.Root,
				NoWorkUpgradeKind.FishTank => Furniture.Tank,
				NoWorkUpgradeKind.Maker => monitors[Mathf.Min(makers, monitors.Length) - 1].Body,
				_ => Props.TryGet(kind, level, out Transform prop) ? prop : null,
			};
			if (root == null)
				return;
			FinishDrop(root);
			drops.Add(new Drop { Root = root, Rest = root.localPosition.y });
		}

		public void WiggleThing(Transform root)
		{
			if (wiggles.Exists(wiggle => wiggle.Root == root) == false)
				wiggles.Add(new Wiggle { Root = root });
		}

		public void Tick(float seconds, NoWorkState state, NoWorkRoomMood mood, bool isSuperFever)
		{
			for (int i = 0; i < state.Jobs.Count && i < monitors.Length; i++)
				monitors[i].Watch(state.Jobs[i].Phase, mood.Clock);
			Furniture.Tick(seconds, mood, isSuperFever);
			Props.Tick(seconds, mood.IsFever);
			weather.Tick(seconds, mood.IsFever);
			if (Cat.IsShown)
				Cat.Tick(seconds, mood.Clock, mood.Pet > 0f || mood.Act == NoWorkAct.Cat);
			TickBox(state.Parcel, mood.Clock);
			TickDrops(seconds);
			TickWiggles(seconds);
			Pieces.Tick(seconds);
			Shake = Mathf.Max(0f, Shake - seconds);
			PaintBackdrop(mood.IsFever ? FEVER_BACKDROP : backdrop);
		}

		/// <summary>lift 는 이사할 때 방이 떠오른 높이, punch 는 방금 누른 세기</summary>
		public void Frame(float lift, float punch, bool isFever)
		{
			camera.Apply(lift, Shake * 0.25f);
			// 시점에는 확대가 없어 방을 조금 키워 같은 모습. 세로 화면은 카드가 늘수록 방이 위로
			float size = 1f + (punch * PUNCH_ZOOM) + (isFever ? FEVER_ZOOM : 0f);
			float rise = Screen.width < Screen.height ? (makers - DEFAULT_MAKERS) * TALL_ROOM_PER_MAKER * camera.Span : 0f;
			room.localScale = Vector3.one * size;
			room.localPosition = (FOCUS * (1f - size)) + (screenUp * rise);
		}

		/// <summary>시선에 처음 닿는 물건. slot 은 모니터일 때만</summary>
		public bool TryPick(Ray world, out NoWorkThing picked, out int slot)
		{
			Ray ray = ToRoom(world);
			float nearest = float.MaxValue;
			slot = NoWorkNotice.NO_SLOT;
			bool isFound = Furniture.TryPick(ray, ref nearest, out picked);
			if (Cat.IsShown && Cat.Body.IntersectRay(ray, out float toCat) && toCat < nearest)
			{
				nearest = toCat;
				picked = NoWorkThing.Cat;
				isFound = true;
			}
			for (int i = 0; i < monitors.Length; i++)
			{
				if (monitors[i].IsShown == false || monitors[i].Bounds.IntersectRay(ray, out float toMonitor) == false || toMonitor >= nearest)
					continue;
				nearest = toMonitor;
				picked = NoWorkThing.Monitor;
				slot = i;
				isFound = true;
			}
			return isFound;
		}

		/// <summary>시선이 바닥에 닿는 자리</summary>
		public Vector3 PointOnFloor(Ray world)
		{
			Ray ray = ToRoom(world);
			return ray.GetPoint(-ray.origin.y / ray.direction.y);
		}

		public void Dispose()
		{
			camera.Release();
			Pieces.Dispose();
			weather.Dispose();
		}

		private void PaintBackdrop(Color color)
		{
			if (color == shownBackdrop)
				return;
			shownBackdrop = color;
			camera.SetBackdrop(context.Shapes, context.Settings.Plain, color);
		}

		private void TickBox(NoWorkParcel parcel, float clock)
		{
			box.Show(parcel != null);
			if (parcel == null)
				return;
			float age = (float)parcel.Age;
			float hop = age > 0.5f ? Mathf.Abs(Mathf.Sin(clock * 7f)) * 0.16f : 0f;
			box.Root.localPosition = new Vector3((float)parcel.Spot.X, Mathf.Max(0f, BOX_FROM - (age * 14f)) + hop, -(float)parcel.Spot.Z);
			box.Root.localRotation = NoWorkRig.Turn(0f, Mathf.Sin(clock * 7f) * 0.12f);
		}

		private void TickDrops(float seconds)
		{
			for (int i = drops.Count - 1; i >= 0; i--)
			{
				Drop drop = drops[i];
				drop.Age += seconds;
				bool isDone = drop.Age >= DROP_SECONDS;
				SetHeight(drop.Root, drop.Rest + (isDone ? 0f : HeightAt(drop.Age)));
				if (drop.Age >= LANDING && drop.HasLanded == false)
				{
					drop.HasLanded = true;
					Shake = LANDING;
					Pieces.FromLanding(NoWorkRig.BoundsIn(room, drop.Root).center);
				}
				if (isDone)
					drops.RemoveAt(i);
			}
		}

		/// <summary>같은 것을 또 사면 앞의 낙하를 제자리로 끝냄. 떠 있는 높이가 제자리로 굳지 않게</summary>
		private void FinishDrop(Transform root)
		{
			foreach (Drop drop in drops)
			{
				if (drop.Root == root)
					SetHeight(root, drop.Rest);
			}
			drops.RemoveAll(drop => drop.Root == root);
		}

		/// <summary>떨어진 뒤 두 번 튐</summary>
		private static float HeightAt(float age)
		{
			if (age < LANDING)
				return DROP_FROM * (1f - (age / LANDING * (age / LANDING)));
			if (age < 0.75f)
				return Mathf.Sin((age - LANDING) / 0.3f * Mathf.PI) * 0.7f;
			return age < 0.93f ? Mathf.Sin((age - 0.75f) / 0.18f * Mathf.PI) * 0.2f : 0f;
		}

		private static void SetHeight(Transform root, float height)
		{
			Vector3 position = root.localPosition;
			position.y = height;
			root.localPosition = position;
		}

		private void TickWiggles(float seconds)
		{
			for (int i = wiggles.Count - 1; i >= 0; i--)
			{
				Wiggle wiggle = wiggles[i];
				wiggle.Age += seconds;
				float left = Mathf.Max(0f, 1f - (wiggle.Age / WIGGLE_SECONDS));
				float swell = Mathf.Sin(wiggle.Age * 30f) * left * 0.025f;
				wiggle.Root.localScale = new Vector3(1f + swell, 1f - swell, 1f + swell);
				if (left <= 0f)
					wiggles.RemoveAt(i);
			}
		}
	}
}

using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>집과 가구. 여닫고 켜고 끄는 모습까지. 집이 바뀌면 여섯 가구만 새로 섬</summary>
	public sealed class NoWorkFurniture
	{
		private const float SETTLING = 7f;
		private const float LAMP_SETTLING = 14f;
		private const float DOOR_SWING = 1.9f;
		private const float DOOR_SEEN = 0.03f;
		private const float CURTAIN_FOLD = 0.86f;
		private const float BED_TOP = 1.3f;
		private const float DARK = 0.4f;
		private const float DAYLIGHT_DARK = 0.62f;

		private static readonly Vector3 CAN = new(-3.75f, 1.75f, -3.5f);
		private static readonly Vector3 WATER = new(-4.1f, 1.6f, -3.6f);
		private static readonly Vector3 COLD_AIR = new(-2.3f, 1.9f, 2.8f);
		private static readonly Bounds WINDOW = new(new Vector3(1.65f, 3.15f, 3.95f), new Vector3(6.4f, 3.1f, 0.4f));

		private readonly RoomGameContext context;
		private readonly Transform room;
		private readonly NoWorkLight light;
		private readonly NoWorkPieces pieces;
		private readonly Dictionary<NoWorkThing, Transform> things = new();
		private readonly Dictionary<NoWorkThing, List<Bounds>> bodies = new();
		private readonly List<RoomModel> housed = new();
		private readonly List<Transform> cards = new();
		private readonly Transform leaves;
		private readonly Renderer shade;
		private readonly RoomModel tank;
		private readonly List<Transform> fish = new();
		private readonly List<Vector3> fishRests = new();
		private readonly RoomModel can;
		private readonly RoomModel shelves;
		private readonly Transform leftCurtain;
		private readonly Transform rightCurtain;

		private Transform door;
		private bool hasDoor;
		private bool isDaylit;
		private float fridge;
		private float curtain = 1f;
		private float lamp = 1f;

		public NoWorkFurniture(RoomGameContext context, Transform room, NoWorkLight light, NoWorkPieces pieces)
		{
			this.context = context;
			this.room = room;
			this.light = light;
			this.pieces = pieces;

			RoomModel plant = Add("nowork/plant");
			leaves = plant.Node("leaves");
			Register(NoWorkThing.Plant, plant.Node("plant"));

			RoomModel stand = Add("nowork/lamp");
			shade = stand.Node("shade").GetComponentInChildren<Renderer>();
			things[NoWorkThing.Lamp] = stand.Node("lamp");
			// 갓과 기둥을 따로. 통째로 감싸면 기둥 옆 빈 곳까지 눌림
			Bounds whole = NoWorkRig.BoundsIn(room, stand.Root);
			bodies[NoWorkThing.Lamp] = new List<Bounds> { NoWorkRig.BoundsIn(room, stand.Node("shade")), new(whole.center, new Vector3(0.4f, whole.size.y, 0.4f)) };

			tank = Add("nowork/fish");
			for (int i = 0; tank.TryGetNode($"fish{i}", out Transform one); i++)
			{
				fish.Add(one);
				fishRests.Add(one.localPosition);
			}
			Register(NoWorkThing.Fish, tank.Root);

			can = Add("nowork/can");
			can.Root.localPosition = CAN;
			can.Root.localRotation = NoWorkRig.Turn(0f, 0f, 0.5f);
			// 안쪽 불빛은 스스로 빛나 방의 밝기와 무관
			shelves = context.Models.Create("nowork/fridge-in", room);
			RoomModel curtains = Add("nowork/curtain");
			leftCurtain = curtains.Node("left");
			rightCurtain = curtains.Node("right");
			bodies[NoWorkThing.Window] = new List<Bounds> { WINDOW };
		}

		public Transform Tank => tank.Root;

		public void ShowTank(bool isShown) => tank.Show(isShown);

		/// <summary>그래픽카드 수만큼 책상 밑 불빛</summary>
		public void ShowCards(int level)
		{
			for (int i = 0; i < cards.Count; i++)
				cards[i].gameObject.SetActive(i <= level);
		}

		public void ShowHouse(int index)
		{
			foreach (RoomModel model in housed)
				model.Destroy();
			housed.Clear();
			cards.Clear();

			RoomModel house = AddHoused($"nowork/house/{index}");
			for (int i = 0; house.TryGetNode($"gpuled{i}", out Transform card); i++)
				cards.Add(card);
			AddHoused($"nowork/window/{index}");
			Register(NoWorkThing.Fridge, AddHoused($"nowork/fridge/{index}").Root);
			Register(NoWorkThing.Table, AddHoused($"nowork/tbl/{index}").Root);
			Register(NoWorkThing.Bed, AddHoused($"nowork/bed/{index}").Root);
			// 기둥 달린 침대가 뒤의 창까지 가리지 않게 눕는 높이까지만
			Bounds bed = bodies[NoWorkThing.Bed][0];
			bed.max = new Vector3(bed.max.x, Mathf.Min(bed.max.y, BED_TOP), bed.max.z);
			bodies[NoWorkThing.Bed][0] = bed;

			string doorName = $"nowork/door/{index}";
			hasDoor = context.Models.Has(doorName);
			if (hasDoor)
				door = AddHoused(doorName).Node("door");
			// 바닷가와 꽃밭은 불을 꺼도 낮
			isDaylit = index == 2 || index == 3;
		}

		public bool TryGet(NoWorkThing thing, out Transform root) => things.TryGetValue(thing, out root);

		/// <summary>시선에 처음 닿는 가구. 숨은 어항은 빠짐</summary>
		public bool TryPick(Ray ray, ref float nearest, out NoWorkThing picked)
		{
			picked = default;
			bool isFound = false;
			foreach (KeyValuePair<NoWorkThing, List<Bounds>> body in bodies)
			{
				if (body.Key == NoWorkThing.Fish && tank.Root.gameObject.activeSelf == false)
					continue;
				foreach (Bounds part in body.Value)
				{
					if (part.IntersectRay(ray, out float distance) == false || distance >= nearest)
						continue;
					nearest = distance;
					picked = body.Key;
					isFound = true;
				}
			}
			return isFound;
		}

		public void Tick(float seconds, NoWorkRoomMood mood, bool isSuperFever)
		{
			fridge = Settle(fridge, mood.IsFridgeOpen, seconds * SETTLING);
			curtain = Settle(curtain, mood.IsCurtainOpen, seconds * SETTLING);
			lamp = Settle(lamp, mood.IsLampOn, seconds * LAMP_SETTLING);

			bool isDoorSeen = hasDoor && fridge > DOOR_SEEN;
			shelves.Show(isDoorSeen);
			if (hasDoor)
			{
				door.gameObject.SetActive(isDoorSeen);
				door.localRotation = NoWorkRig.Turn(0f, -DOOR_SWING * fridge);
			}
			else if (mood.IsFridgeOpen && Random.value < seconds * 9f)
			{
				pieces.Puff(COLD_AIR, 1, NoWorkPieces.WHITE);
			}

			Vector3 fold = new(1f - (CURTAIN_FOLD * curtain), 1f, 1f);
			leftCurtain.localScale = fold;
			rightCurtain.localScale = fold;
			RoomModel.Tint(shade, Color.white * (0.35f + (0.65f * lamp)));
			light.Tick(seconds, mood.Clock, lamp, curtain, isDaylit ? DAYLIGHT_DARK : DARK, mood.IsFever, isSuperFever);

			can.Show(mood.Wet > 0f);
			if (mood.Wet > 0f && Random.value < seconds * 30f)
				pieces.Puff(WATER, 1, NoWorkPieces.WATER);
			leaves.localRotation = NoWorkRig.Turn(0f, 0f, Mathf.Sin(mood.Clock * 7f) * 0.09f * mood.Wet);
			Swim(mood);
		}

		private static float Settle(float value, bool isOn, float amount) => Mathf.Lerp(value, isOn ? 1f : 0f, Mathf.Min(1f, amount));

		private void Swim(NoWorkRoomMood mood)
		{
			for (int i = 0; i < fish.Count; i++)
			{
				float angle = (mood.Clock * (0.6f + (i * 0.2f))) + (i * 2f);
				Vector3 position = fishRests[i];
				position.x += Mathf.Sin(angle) * 0.36f;
				if (mood.Feed > 0f)
					position.y += (0.16f * Mathf.Min(1f, mood.Feed)) + (Mathf.Sin((mood.Clock * 9f) + i) * 0.03f);
				fish[i].localPosition = position;
				fish[i].localRotation = NoWorkRig.Turn(0f, Mathf.Cos(angle) > 0f ? 0f : Mathf.PI);
			}
		}

		private void Register(NoWorkThing thing, Transform root)
		{
			things[thing] = root;
			bodies[thing] = new List<Bounds> { NoWorkRig.BoundsIn(room, root) };
		}

		private RoomModel Add(string name)
		{
			RoomModel model = context.Models.Create(name, room);
			light.Add(model.Root);
			return model;
		}

		private RoomModel AddHoused(string name)
		{
			RoomModel model = Add(name);
			housed.Add(model);
			return model;
		}
	}
}

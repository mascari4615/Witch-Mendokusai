using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>산 것이 방에 쌓이는 물건들과 그 움직임</summary>
	public sealed class NoWorkProps
	{
		private const float THIRD = Mathf.PI * 2f / 3f;
		private const float FEVER_RUSH = 3f;
		private const float LED_STEP = 0.18f;

		private static readonly NoWorkUpgradeKind[] KINDS =
		{
			NoWorkUpgradeKind.Keyboard, NoWorkUpgradeKind.WristSnap, NoWorkUpgradeKind.EnergyDrink, NoWorkUpgradeKind.GraphicsCard,
			NoWorkUpgradeKind.Promoter, NoWorkUpgradeKind.RobotCleaner, NoWorkUpgradeKind.ServerRoom, NoWorkUpgradeKind.GoldenToilet, NoWorkUpgradeKind.Satellite,
		};

		private readonly RoomModelLibrary models;
		private readonly Transform room;
		private readonly NoWorkLight light;
		private readonly Dictionary<NoWorkUpgradeKind, List<RoomModel>> made = new();
		private readonly List<Action> motions = new();
		private readonly List<Action> flickers = new();

		private float clock;
		private float flameClock;
		private float ledWait;
		private float step;

		public NoWorkProps(RoomModelLibrary models, Transform room, NoWorkLight light)
		{
			this.models = models;
			this.room = room;
			this.light = light;
			foreach (NoWorkUpgradeKind kind in KINDS)
				made.Add(kind, new List<RoomModel>());
		}

		/// <summary>N 단계면 1 부터 N 까지 다 보이고, 손목 스냅만 그 단계 하나</summary>
		public void Sync(NoWorkState state)
		{
			foreach (NoWorkUpgradeKind kind in KINDS)
			{
				int level = state.LevelOf(kind);
				List<RoomModel> stack = made[kind];
				while (stack.Count < level && models.Has(NameOf(kind, stack.Count + 1)))
					stack.Add(Build(kind, stack.Count + 1));
				for (int i = 0; i < stack.Count; i++)
				{
					bool isTop = i == Mathf.Min(level, stack.Count) - 1;
					stack[i].Show(kind == NoWorkUpgradeKind.WristSnap ? isTop : i < level);
				}
			}
		}

		public bool TryGet(NoWorkUpgradeKind kind, int level, out Transform prop)
		{
			prop = made.TryGetValue(kind, out List<RoomModel> stack) && level <= stack.Count ? stack[level - 1].Root : null;
			return prop != null;
		}

		public void Tick(float seconds, bool isFever)
		{
			step = seconds * (isFever ? FEVER_RUSH : 1f);
			clock += step;
			flameClock += seconds;
			foreach (Action motion in motions)
				motion();
			ledWait -= step;
			if (ledWait > 0f)
				return;
			ledWait = LED_STEP;
			foreach (Action flicker in flickers)
				flicker();
		}

		private static string NameOf(NoWorkUpgradeKind kind, int level) => $"nowork/prop/{NoWorkArt.Id(kind)}/{level}";

		private RoomModel Build(NoWorkUpgradeKind kind, int level)
		{
			RoomModel model = models.Create(NameOf(kind, level), room);
			int order = level - 1;
			switch (kind)
			{
				case NoWorkUpgradeKind.Keyboard:
					if (model.TryGetNode("board0", out Transform board))
						Wobble(board, order);
					break;
				case NoWorkUpgradeKind.GraphicsCard:
					AddFans(model);
					AddFires(model, level);
					break;
				case NoWorkUpgradeKind.Promoter:
					AddSign(model, level);
					if (model.TryGetNode("horn0", out Transform horn))
						Pulse(horn, order);
					break;
				case NoWorkUpgradeKind.RobotCleaner:
					Drive(model, order);
					break;
				case NoWorkUpgradeKind.ServerRoom:
					AddFans(model);
					AddLeds(model);
					break;
				case NoWorkUpgradeKind.Satellite:
					Orbit(model, order);
					break;
			}
			AddStars(model);
			light.Add(model.Root);
			return model;
		}

		private void Wobble(Transform board, int order)
		{
			Quaternion rest = board.localRotation;
			motions.Add(() => board.localRotation = rest * NoWorkRig.Turn(0f, Mathf.Sin((clock * 1.3f) + (order * 0.5f)) * 0.012f * order));
		}

		private void AddFans(RoomModel model)
		{
			for (int i = 0; model.TryGetNode($"fan{i}", out Transform fan); i++)
			{
				float speed = i % 2 == 0 ? -7f : 7f;
				Transform blades = fan;
				motions.Add(() => blades.localRotation *= NoWorkRig.Turn(0f, 0f, step * speed));
			}
		}

		private void AddFires(RoomModel model, int level)
		{
			for (int i = 0; model.TryGetNode($"fire{i}", out Transform fire); i++)
			{
				List<Transform> frames = Frames(model, NoWorkUpgradeKind.GraphicsCard, level, $"fire{i}", fire);
				int order = i;
				motions.Add(() =>
				{
					ShowFrame(frames, (int)((flameClock * 7f) + order));
					foreach (Transform frame in frames)
						frame.localScale = new Vector3(1f, 0.75f + (Mathf.Sin((flameClock * 11f) + (order * 2f)) * 0.12f), 1f);
				});
			}
		}

		private void AddSign(RoomModel model, int level)
		{
			List<Transform> frames = Frames(model, NoWorkUpgradeKind.Promoter, level, "sign0", model.Node("sign0"));
			float speed = frames.Count > 2 ? 6f : 2.5f + (0.4f * (level - 1));
			motions.Add(() => ShowFrame(frames, (int)(clock * speed)));
		}

		/// <summary>첫 장은 물건에 붙은 것, 나머지는 따로 구운 모형</summary>
		private List<Transform> Frames(RoomModel model, NoWorkUpgradeKind kind, int level, string node, Transform first)
		{
			string name = $"nowork/alt/{NoWorkArt.Id(kind)}/{level}/{node}";
			List<Transform> frames = new() { first };
			while (models.Has($"{name}/{frames.Count}"))
				frames.Add(models.Create($"{name}/{frames.Count}", model.Root).Node(node));
			return frames;
		}

		private static void ShowFrame(List<Transform> frames, int index)
		{
			for (int i = 0; i < frames.Count; i++)
				frames[i].gameObject.SetActive(i == index % frames.Count);
		}

		private void Pulse(Transform horn, int order)
		{
			Vector3 rest = horn.localScale;
			motions.Add(() => horn.localScale = rest * (1f + (Mathf.Max(0f, Mathf.Sin((clock * 7f) + (order * 1.3f))) * 0.12f)));
		}

		private void AddStars(RoomModel model)
		{
			for (int i = 0; model.TryGetNode($"star{i}", out Transform star); i++)
			{
				Transform shining = star;
				float phase = i * 2.1f;
				motions.Add(() => shining.localScale = Vector3.one * Mathf.Max(0f, Mathf.Sin((clock * 2.4f) + phase)));
			}
		}

		/// <summary>서버 불빛. 구워진 그림 한 장이라 밝기만 깜빡임</summary>
		private void AddLeds(RoomModel model)
		{
			for (int i = 0; model.TryGetNode($"led{i}", out Transform led); i++)
			{
				Renderer renderer = led.GetComponentInChildren<Renderer>(true);
				flickers.Add(() => RoomModel.Tint(renderer, Color.white * UnityEngine.Random.Range(0.72f, 1.15f)));
			}
		}

		/// <summary>셋은 방 가운데를 돌고, 넷째와 다섯째는 곧은 길을 오감</summary>
		private void Drive(RoomModel model, int order)
		{
			Transform body = model.Node("bot0");
			Transform flag = model.Node("flag0");
			GameObject siren = model.Node("siren0").gameObject;
			motions.Add(() =>
			{
				(Vector3 position, float heading) = order < 3 ? Circle(order) : Shuttle(order);
				position.y = (Mathf.Abs(Mathf.Sin((clock * 9f) + order)) * 0.015f) + 0.02f;
				body.localPosition = position;
				body.localRotation = NoWorkRig.Turn(0f, heading);
				flag.localRotation = NoWorkRig.Turn(0f, Mathf.Sin((clock * 5f) + order) * 0.35f);
				siren.SetActive(Mathf.Sin((clock * 8f) + order) > -0.2f);
			});
		}

		private (Vector3 Position, float Heading) Circle(int order)
		{
			float angle = (clock * 0.55f) + (order * THIRD);
			return (new Vector3(-1.35f + (Mathf.Cos(angle) * 0.95f), 0f, -0.8f - (Mathf.Sin(angle) * 0.95f)), -angle - (Mathf.PI / 2f));
		}

		private (Vector3 Position, float Heading) Shuttle(int order)
		{
			float angle = (clock * 0.385f) + order;
			float along = Mathf.Sin(angle);
			float pace = Mathf.Cos(angle);
			bool isForward = pace > 0f;
			// 끝에서 도는 동안
			float turning = Mathf.Max(0f, 1f - (Mathf.Abs(pace) / 0.25f)) * Mathf.PI / 2f;
			if (order == 3)
				return (new Vector3(1.1f + (along * 2.1f), 0f, 1.2f), (isForward ? 0f : Mathf.PI) + turning);
			return (new Vector3(3.62f, 0f, -1f - (along * 1.35f)), (isForward ? -Mathf.PI / 2f : Mathf.PI / 2f) + turning);
		}

		private void Orbit(RoomModel model, int order)
		{
			Transform orbit = model.Node("sat0");
			Transform body = model.Node("body0");
			GameObject lamp = model.Node("light0").gameObject;
			motions.Add(() =>
			{
				float angle = (clock * 0.4f) + (order * THIRD);
				orbit.localPosition = new Vector3(0.4f + (Mathf.Cos(angle) * 2.3f), 6.1f + (Mathf.Sin((clock * 0.9f) + order) * 0.15f), -0.2f - (Mathf.Sin(angle) * 2.3f));
				body.localRotation = NoWorkRig.Turn(0f, (Mathf.PI / 4f) + (Mathf.Sin((clock * 0.6f) + order) * 0.5f), 0.2f);
				lamp.SetActive(Mathf.Sin((clock * 6f) + (order * 2f)) > 0f);
			});
		}
	}
}

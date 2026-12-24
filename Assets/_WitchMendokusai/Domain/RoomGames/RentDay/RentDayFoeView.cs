using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>머리 위 막대</summary>
	public sealed class RentDayBar
	{
		private static readonly Color BACK = new(0.07f, 0.09f, 0.11f, 1f);

		private readonly Transform root;
		private readonly Transform fill;
		private readonly float thickness;

		public RentDayBar(Transform parent, RoomGameContext context, float height, float size, Color color)
		{
			thickness = context.Settings.RentDayLook.BarHeight;
			root = new GameObject("Bar").transform;
			root.SetParent(parent, false);
			root.localPosition = Vector3.up * height;
			root.localScale = Vector3.one * size;
			MeshRenderer back = RoomShapes.AddRenderer(root, context.Shapes.Plate, context.Settings.Bar);
			back.transform.localScale = new Vector3(1.08f, 1f, thickness * 1.7f);
			RoomModel.Tint(back, BACK);
			MeshRenderer front = RoomShapes.AddRenderer(root, context.Shapes.Plate, context.Settings.Bar);
			front.sortingOrder = 1;
			fill = front.transform;
			RoomModel.Tint(front, color);
			root.gameObject.SetActive(false);
		}

		public void Refresh(bool isShown, float share, Camera camera)
		{
			root.gameObject.SetActive(isShown);
			if (isShown == false)
				return;
			share = Mathf.Clamp01(share);
			fill.localScale = new Vector3(Mathf.Max(0.001f, share), 1f, thickness);
			fill.localPosition = new Vector3((share - 1f) / 2f, 0f, 0f);
			// 눕힌 판을 세워 화면과 나란하게
			root.rotation = camera.transform.rotation * Quaternion.Euler(-90f, 0f, 0f);
		}
	}

	/// <summary>적 하나의 몸</summary>
	public sealed class RentDayFoeView
	{
		private const float SIZE = 0.92f;
		private const float BOSS_SIZE = 1.15f;
		private const float FOLLOW = 14f;
		private const float NUMBER_SECONDS = 0.34f;
		private const float COLD_SECONDS = 1.6f;
		private const float LUNGE = 0.6f;
		private const float YARD_DROP = 1.1f;
		private static readonly Color BAR = new(1f, 0.35f, 0.4f, 1f);
		private static readonly Color ICE = new(0.56f, 0.89f, 1f, 0.35f);

		private readonly RoomModel body;
		private readonly RentDayBar bar;
		private readonly Transform ice;
		private float time;
		private float hit;
		private float attack;
		private float cold;
		private float numberAge;
		private float dying;
		private double pending;

		public RentDayFoeView(RoomGameContext context, RentDayFoe foe)
		{
			Foe = foe;
			time = Random.value * 9f;
			Root = new GameObject($"Foe_{foe.Definition.Art}").transform;
			Root.SetParent(context.Stage, false);
			body = context.Models.Create($"foe/{foe.Definition.Art}", Root);
			float barHeight = foe.Definition.IsBoss ? 3.5f : foe.Definition.IsFlying ? 2.3f : 2f;
			bar = new RentDayBar(Root, context, barHeight, foe.Definition.IsBoss ? 2f : 1f, BAR);
			MeshRenderer cube = RoomShapes.AddRenderer(Root, context.Shapes.Cube, context.Settings.Overlay);
			RoomModel.Tint(cube, ICE);
			ice = cube.transform;
			ice.localScale = new Vector3(1.1f, 0.5f, 1.1f);
			ice.localPosition = Vector3.up * 0.25f;
			ice.gameObject.SetActive(false);
			Root.localPosition = Spot();
		}

		public RentDayFoe Foe { get; }
		public Transform Root { get; }
		public bool IsDying => dying > 0f;
		public bool IsGone => dying >= 1f;

		/// <summary>몸 가운데. 맞는 자리</summary>
		public Vector3 Target => Spot() + (Vector3.up * (Foe.Definition.IsFlying ? 1.5f : 0.8f));

		public void Hurt(double amount, bool isCold)
		{
			pending += amount;
			hit = 1f;
			if (isCold)
				cold = COLD_SECONDS;
		}

		public void Lunge() => attack = 1f;
		public void Die() => dying = 0.001f;
		public void Destroy() => Object.Destroy(Root.gameObject);

		/// <summary>쌓인 피해를 한 번에 숫자로 낼 때가 됐으면 그 값, 아니면 0</summary>
		public double TakeNumber()
		{
			if (pending <= 0d || (IsDying == false && numberAge < NUMBER_SECONDS))
				return 0d;
			double taken = pending;
			pending = 0d;
			numberAge = 0f;
			return taken;
		}

		public void Tick(float seconds, bool isNight, Vector3 me)
		{
			time += seconds;
			numberAge += seconds;
			if (IsDying)
			{
				dying += seconds * 4f;
				Root.localScale = Vector3.one * Mathf.Max(0.01f, 1f - dying);
				Root.localRotation = Quaternion.Euler(0f, 0f, dying * 69f);
				return;
			}

			Vector3 spot = Spot();
			Vector3 position = Vector3.Lerp(Root.localPosition, spot, Mathf.Min(1f, seconds * FOLLOW));
			position.y = spot.y + Bob(isNight);
			Root.localPosition = position;

			Vector3 toMe = me - spot;
			toMe.y = 0f;
			// 모형의 앞은 -z. 기다리는 동안은 반쯤만 돌아봄
			float turn = Mathf.Atan2(-toMe.x, -toMe.z) * Mathf.Rad2Deg;
			body.Root.localRotation = Quaternion.Euler(0f, isNight ? turn : (turn * 0.55f) - 20f, 0f);
			attack = Mathf.Max(0f, attack - (seconds * 5f));
			body.Root.localPosition = toMe.normalized * (Mathf.Sin(attack * Mathf.PI) * LUNGE);
			hit = Mathf.Max(0f, hit - (seconds * 6f));
			float size = (Foe.Definition.IsBoss ? BOSS_SIZE : SIZE) * (1f + (hit * 0.18f));
			body.Root.localScale = new Vector3(size, size * (1f - (hit * 0.22f)), size);
			cold = Mathf.Max(0f, cold - seconds);
			ice.gameObject.SetActive(cold > 0f);
		}

		public void Face(Camera camera) => bar.Refresh(IsDying == false && Foe.Health < Foe.MaxHealth, (float)(Foe.Health / Foe.MaxHealth), camera);

		private float Bob(bool isNight)
		{
			if (Foe.Definition.IsFlying)
				return 0.1f + (Mathf.Sin(time * 7f) * 0.14f);
			bool isWalking = isNight && Foe.AttackDelay <= 0d;
			float pace = Foe.Definition.Kind == RentDayFoeKind.Alarm ? 13f : 7f;
			return isWalking ? Mathf.Abs(Mathf.Sin(time * pace)) * 0.16f : Mathf.Abs(Mathf.Sin(time * 2.4f)) * 0.05f;
		}

		// 방 밖은 마당이라 바닥이 낮음
		private Vector3 Spot()
		{
			float outside = Mathf.Clamp01((float)System.Math.Max(Foe.X - 4.35d, Foe.Y - 3.35d) / 0.5f);
			return new Vector3(RentDayFloor.ToX(Foe.X), Foe.Definition.IsFlying ? 0f : -YARD_DROP * outside, RentDayFloor.ToZ(Foe.Y));
		}
	}
}

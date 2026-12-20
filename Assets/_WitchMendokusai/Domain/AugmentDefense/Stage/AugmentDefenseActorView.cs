using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>세워 둔 몸. 유닛과 적. 판에 있는 것만큼 만들고 사라진 것은 지움</summary>
	public sealed class AugmentDefenseActorView
	{
		private sealed class Actor
		{
			public AugmentDefenseModel Model;
			public int Shots;
			public float PunchLeft;
			public double Health;
			public float HitLeft;
			public float BarHeight;
			public float Yaw;
			public float AimYaw;
			public float AimLeft;
			public bool IsSeen;
		}

		private readonly AugmentDefenseSettings settings;
		private readonly Transform root;
		private readonly Dictionary<int, Actor> actors = new();
		private readonly List<int> gone = new();

		public AugmentDefenseActorView(Transform root, AugmentDefenseSettings settings)
		{
			this.root = root;
			this.settings = settings;
		}

		/// <summary>보이는 유닛의 발과 머리. 누르기 판정과 이름표 자리가 같이 봄</summary>
		public bool TryGetUnitTop(int unitId, out Vector3 feet, out Vector3 head)
		{
			feet = Vector3.zero;
			head = Vector3.zero;
			if (actors.TryGetValue(unitId, out Actor actor) == false || actor.Model.IsShown == false)
				return false;
			feet = actor.Model.Feet;
			head = feet + (Vector3.up * actor.Model.Height);
			return true;
		}

		public void Clear()
		{
			foreach (Actor actor in actors.Values)
				actor.Model.Destroy();
			actors.Clear();
		}

		public void Draw(AugmentDefenseSession session, float deltaTime, Quaternion facing, AugmentDefenseMeshPen shadow, AugmentDefenseMeshPen air)
		{
			foreach (Actor actor in actors.Values)
				actor.IsSeen = false;
			foreach (AugmentDefenseUnit unit in session.Run.Board.Units)
				DrawUnit(session, unit, deltaTime, shadow);
			foreach (AugmentDefenseEnemy enemy in session.Run.Battle.Enemies)
				DrawEnemy(session, enemy, deltaTime, facing, shadow, air);

			gone.Clear();
			foreach (KeyValuePair<int, Actor> pair in actors)
			{
				if (pair.Value.IsSeen == false)
					gone.Add(pair.Key);
			}
			foreach (int id in gone)
			{
				actors[id].Model.Destroy();
				actors.Remove(id);
			}
		}

		private void DrawUnit(AugmentDefenseSession session, AugmentDefenseUnit unit, float deltaTime, AugmentDefenseMeshPen shadow)
		{
			float ground = AugmentDefensePieceView.GroundHeight(session.Run, unit.Plan) + settings.UnitBaseHeight;
			Vector3 position = settings.ToStage(session.Run.Field, unit.Position, ground);
			Actor actor = Find(unit.Id, settings.Unit(unit.Definition.Id), position);
			if (unit.Shots > actor.Shots)
			{
				actor.PunchLeft = settings.AttackSeconds;
				actor.Model.Attack();
				actor.AimYaw = YawToNearest(session.Run, unit.Position);
				actor.AimLeft = settings.UnitAimSeconds;
			}
			actor.Shots = unit.Shots;
			actor.PunchLeft = Mathf.Max(0f, actor.PunchLeft - deltaTime);

			// 쏘지 않을 때는 얼굴이 보이게 카메라 쪽으로
			actor.AimLeft = Mathf.Max(0f, actor.AimLeft - deltaTime);
			actor.Yaw = Mathf.MoveTowardsAngle(actor.Yaw, actor.AimLeft > 0f ? actor.AimYaw : settings.UnitIdleYaw, settings.UnitTurnSpeed * deltaTime);
			actor.Model.Face(actor.Yaw);
			actor.Model.Punch(1f + (settings.AttackPunch * actor.PunchLeft / settings.AttackSeconds));
			actor.Model.Place(position);
			actor.Model.Show(session.IsPlacing == false);
			if (actor.Model.IsShown)
				Blob(shadow, position, actor.Model.Width * 0.45f);
		}

		// 공격한 대상은 판이 따로 알려 주지 않으므로 가장 가까운 적을 봄
		private float YawToNearest(AugmentDefenseRun run, AugmentDefensePoint from)
		{
			float yaw = settings.UnitIdleYaw;
			double nearest = double.MaxValue;
			foreach (AugmentDefenseEnemy enemy in run.Battle.Enemies)
			{
				double right = enemy.Position.X - from.X;
				// 전장의 y 는 화면 아래로 자람
				double forward = from.Y - enemy.Position.Y;
				double distance = (right * right) + (forward * forward);
				if (distance >= nearest)
					continue;
				nearest = distance;
				yaw = Mathf.Atan2((float)right, (float)forward) * Mathf.Rad2Deg;
			}
			return yaw;
		}

		private void DrawEnemy(AugmentDefenseSession session, AugmentDefenseEnemy enemy, float deltaTime, Quaternion facing, AugmentDefenseMeshPen shadow, AugmentDefenseMeshPen air)
		{
			AugmentDefenseSettings.EnemyArt art = settings.Enemy(enemy.Definition.Kind);
			Vector3 position = settings.ToStage(session.Run.Field, enemy.Position, settings.FloorLevels.y);
			Actor actor = Find(enemy.Id, art, position);
			if (enemy.Health < actor.Health)
				actor.HitLeft = settings.HitSeconds;
			actor.Health = enemy.Health;
			actor.HitLeft = Mathf.Max(0f, actor.HitLeft - deltaTime);
			actor.Model.Place(position);
			actor.Model.Tint(actor.HitLeft > 0f ? settings.HitColor : StatusColor(enemy, session.Run.Battle.Time));

			Blob(shadow, position, actor.Model.Width * 0.45f);
			// 튀며 늘어난 몸이 막대를 덮지 않게 가장 높았던 곳 위에. 내려오지 않아 막대가 흔들리지 않음
			actor.BarHeight = Mathf.Max(actor.BarHeight, actor.Model.Measure().max.y - actor.Model.Feet.y);
			Vector3 above = position + (Vector3.up * (actor.BarHeight + 0.16f));
			Bar(air, above, enemy, facing);
		}

		private Color StatusColor(AugmentDefenseEnemy enemy, double now)
		{
			if (enemy.Freeze > 0)
				return settings.Status.Freeze;
			if (enemy.VulnerableUntil > now)
				return settings.Status.Vulnerable;
			if (enemy.ArmorBreakUntil > now)
				return settings.Status.ArmorBreak;
			if (enemy.WetUntil > now)
				return settings.Status.Wet;
			if (enemy.Slow > 0)
				return settings.Status.Slow;
			return enemy.Burn > 0 ? settings.Status.Burn : Color.white;
		}

		private void Bar(AugmentDefenseMeshPen pen, Vector3 center, AugmentDefenseEnemy enemy, Quaternion facing)
		{
			Vector2 size = enemy.IsBoss ? settings.BossBarSize : settings.HealthBarSize;
			float ratio = Mathf.Clamp01((float)(enemy.Health / enemy.MaxHealth));
			Vector2 frame = size + (Vector2.one * size.y * 0.6f);
			pen.Billboard(center, frame, settings.HealthBack, facing);
			Vector3 left = facing * Vector3.left * (size.x * (1f - ratio) / 2f);
			pen.Billboard(center + left, new Vector2(size.x * ratio, size.y), enemy.IsBoss ? settings.BossFill : settings.HealthFill, facing);
		}

		private void Blob(AugmentDefenseMeshPen pen, Vector3 position, float radius)
		{
			Vector3 lift = Vector3.up * 0.03f;
			pen.Disk(position + lift, radius, 16, settings.ShadowColor, settings.ShadowColor);
		}

		private Actor Find(int id, AugmentDefenseModelArt art, Vector3 position)
		{
			if (actors.TryGetValue(id, out Actor actor) == false)
			{
				actor = new Actor { Model = new AugmentDefenseModel(root, position, art, settings.UnitMaxWidth), Yaw = settings.UnitIdleYaw };
				actors[id] = actor;
			}
			actor.IsSeen = true;
			return actor;
		}
	}
}

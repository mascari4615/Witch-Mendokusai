using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>전장 화면 한 벌. 판을 읽어 그리기만 하고 판을 바꾸지 않음</summary>
	public sealed class AugmentDefenseStage
	{
		private readonly AugmentDefenseSettings settings;
		private readonly Transform root;
		private readonly AugmentDefenseFieldView field;
		private readonly AugmentDefensePieceView pieces;
		private readonly AugmentDefenseActorView actors;
		private readonly AugmentDefenseEffectView effects;
		private readonly AugmentDefenseCombatSound sound = new();

		public AugmentDefenseStage(Transform root, AugmentDefenseSettings settings, AugmentDefenseField layout)
		{
			this.root = root;
			this.settings = settings;
			field = new AugmentDefenseFieldView(root, settings, layout);
			pieces = new AugmentDefensePieceView(root, settings);
			actors = new AugmentDefenseActorView(root, settings);
			effects = new AugmentDefenseEffectView(root, settings);
		}

		public AugmentDefenseActorView Actors => actors;

		public void Draw(AugmentDefenseSession session, Camera camera, float deltaTime)
		{
			Quaternion facing = camera.transform.rotation;
			pieces.Clear();
			effects.Pen.Clear();
			pieces.Draw(session);
			actors.Draw(session, deltaTime, facing, pieces.ShadowPen, effects.Pen);
			effects.Draw(session.Run, pieces.FloorPen, facing * Vector3.forward);
			sound.Play(session.Run, camera.transform.position);
			pieces.Apply();
			effects.Apply();
		}

		/// <summary>화면의 한 점이 가리키는 전장 좌표. 바닥을 안 보면 false</summary>
		public bool TryPoint(AugmentDefenseField layout, Camera camera, Vector2 screen, out AugmentDefensePoint point)
		{
			Ray ray = camera.ScreenPointToRay(screen);
			Plane ground = new(Vector3.up, root.position);
			point = default;
			if (ground.Raycast(ray, out float distance) == false)
				return false;
			point = settings.ToField(layout, ray.GetPoint(distance) - root.position);
			return true;
		}

		/// <summary>세워 둔 그림을 눌렀을 때의 유닛. 겹치면 앞에 선 쪽</summary>
		public AugmentDefenseUnit UnitUnder(AugmentDefenseRun run, Camera camera, Vector2 screen)
		{
			AugmentDefenseUnit nearest = null;
			float nearestDepth = float.MaxValue;
			foreach (AugmentDefenseUnit unit in run.Board.Units)
			{
				if (actors.TryGetUnitTop(unit.Id, out Vector3 feet, out Vector3 head) == false)
					continue;
				Vector3 low = camera.WorldToScreenPoint(feet);
				Vector3 high = camera.WorldToScreenPoint(head);
				float half = (high.y - low.y) * 0.32f;
				bool isInside = Mathf.Abs(screen.x - low.x) <= half && screen.y >= low.y && screen.y <= high.y;
				if (isInside == false || low.z >= nearestDepth)
					continue;
				nearest = unit;
				nearestDepth = low.z;
			}
			return nearest;
		}

		public void Dispose()
		{
			field.Dispose();
			pieces.Dispose();
			effects.Dispose();
			actors.Clear();
			foreach (Transform child in root)
				Object.Destroy(child.gameObject);
		}
	}
}

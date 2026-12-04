using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace WitchMendokusai.EditorTools
{
	public enum RorPropRole
	{
		Landmark,
		Cover,
		Decor,
	}

	// 소품 하나의 자리와 메시. 장면 없이 시험이 읽는 순수 자료
	public sealed class RorPropPlacement
	{
		public string Name;
		public RorPropRole Role;
		public RorPropShape Shape;
		public RorPropTint Tint;
		public RorPropTint SecondTint;
		public string MeshName;
		public int MeshSeed;
		[Tooltip("메시를 지을 크기. 공유 메시는 1, 랜드마크는 실제 크기")] public Vector3 MeshSize;
		public float Damage;
		public Vector3 Position;
		public Quaternion Rotation;
		public Vector3 Scale;
		[Tooltip("발자국 가운데 땅 높이 (m)")] public float GroundHeight;
		[Tooltip("땅 위로 보이는 높이 (m)")] public float VisibleHeight;
		public bool Floating;
		public bool Collide;
		[Tooltip("월드 xz 발자국")] public RorFootprint[] Footprints;
	}

	// 설계도의 소품 목록을 높이 함수 위에 결정적으로 배치. 같은 설계도는 늘 같은 결과
	public static class RorPropLayout
	{
		private const int ATTEMPTS_PER_PROP = 40;
		private const int RELIEF_SAMPLES = 6;
		private const float RELIEF_SAMPLE_RADIUS = 0.8f;
		private const float SLOPE_STEP = 1f;
		private const float SEARCH_STEP = 1.5f;
		private const float COVER_MAX_TILT = 4f;
		private const float DECOR_GAP = 0.3f;
		private const int COVER_SALT = 7919;
		private const int DECOR_SALT = 15485863;
		private const int GROUP_PRIME = 104729;

		public static List<RorPropPlacement> Layout(IRorStageField field)
		{
			RorPropRecipe props = field.Recipe.Props;
			List<RorPropPlacement> placements = new();
			for (int i = 0; i < props.Landmarks.Length; i++)
				placements.Add(PlaceLandmark(field, props, props.Landmarks[i], i, placements));
			for (int i = 0; i < props.Cover.Length; i++)
				PlaceCover(field, props, props.Cover[i], i, placements);
			for (int i = 0; i < props.Decor.Length; i++)
				PlaceDecor(field, props, props.Decor[i], i, placements);
			if (placements.Count > props.MaxObjects)
				throw new InvalidOperationException($"{field.Recipe.StageName}: 소품 {placements.Count} 개가 상한 {props.MaxObjects} 를 넘습니다.");
			return placements;
		}

		public static string SharedMeshName(RorPropShape shape, int variant) => shape + "_" + variant;

		private static int SharedMeshSeed(RorPropRecipe props, RorPropShape shape, int variant) => props.Seed * 1000 + (int)shape * 37 + variant * 7 + 1;

		private static float Next(Random random) => (float)random.NextDouble();

		private static float Between(Vector2 range, Random random) => Mathf.Lerp(range.x, range.y, Next(random));

		private static Vector2 InsideDisc(Random random)
		{
			float angle = Next(random) * Mathf.PI * 2f;
			float distance = Mathf.Sqrt(Next(random));
			return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
		}

		private static RorFootprint[] ToWorld(RorFootprint[] local, Vector2 center, Quaternion yaw)
		{
			RorFootprint[] world = new RorFootprint[local.Length];
			for (int i = 0; i < local.Length; i++)
			{
				Vector3 offset = yaw * new Vector3(local[i].Center.x, 0f, local[i].Center.y);
				world[i] = new RorFootprint(center + new Vector2(offset.x, offset.z), local[i].Radius);
			}
			return world;
		}

		// 처음 자리부터 바깥으로 도는 후보. 순서가 고정이라 결과가 결정적
		private static IEnumerable<Vector2> Spiral(Vector2 origin, float searchRadius)
		{
			yield return origin;
			for (float distance = SEARCH_STEP; distance <= searchRadius; distance += SEARCH_STEP)
			{
				int count = Mathf.Max(6, Mathf.CeilToInt(Mathf.PI * 2f * distance / SEARCH_STEP));
				for (int i = 0; i < count; i++)
				{
					float angle = Mathf.PI * 2f * i / count;
					yield return origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
				}
			}
		}

		private static Vector2 Around(RorFootprint footprint, int index, int count, float fraction)
		{
			float angle = Mathf.PI * 2f * index / count;
			return footprint.Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (footprint.Radius * fraction);
		}

		// 진입 자리, 생성 자리, 상호작용 물체 자리 둘레를 비움
		public static bool IsClear(RorStageRecipe recipe, RorFootprint[] footprints)
		{
			RorPropRecipe props = recipe.Props;
			foreach (RorFootprint footprint in footprints)
			{
				if (footprint.Center.magnitude < props.EntryClearRadius + footprint.Radius)
					return false;
				foreach (Vector2 spawn in recipe.SpawnPoints)
				{
					if (Vector2.Distance(spawn, footprint.Center) < props.SpawnClearRadius + footprint.Radius)
						return false;
				}
				foreach (RorInteractableRecipe interactable in recipe.Interactables)
				{
					if (Vector2.Distance(interactable.Position, footprint.Center) < props.InteractableClearRadius + footprint.Radius)
						return false;
				}
			}
			return true;
		}

		private static bool OffRamp(IRorStageField field, RorFootprint[] footprints)
		{
			foreach (RorFootprint footprint in footprints)
			{
				if (field.RampWeight(footprint.Center, out float _, out float _) > 0f)
					return false;
				for (int i = 0; i < 4; i++)
				{
					if (field.RampWeight(Around(footprint, i, 4, 1f), out float _, out float _) > 0f)
						return false;
				}
			}
			return true;
		}

		// 바닥 격자는 둘레 벽 밖, 뜬 섬은 어디든
		private static bool OnPlayGround(IRorStageField field, RorFootprint[] footprints)
		{
			if (field is RorGridField grid)
			{
				foreach (RorFootprint footprint in footprints)
				{
					if (grid.RimFactor(footprint.Center) > 0f)
						return false;
				}
			}
			return true;
		}

		private static bool Overlaps(RorFootprint[] footprints, List<RorPropPlacement> placements, float gap)
		{
			foreach (RorPropPlacement other in placements)
			{
				if (other.Role == RorPropRole.Decor || other.Floating)
					continue;
				foreach (RorFootprint mine in footprints)
				{
					foreach (RorFootprint theirs in other.Footprints)
					{
						if (Vector2.Distance(mine.Center, theirs.Center) < mine.Radius + theirs.Radius + gap)
							return true;
					}
				}
			}
			return false;
		}

		// 발자국 안 표본의 땅 높이. 한 곳이라도 땅이 없으면 false. middle 은 발자국 가운데들의 평균
		private static bool TryGround(IRorStageField field, RorFootprint[] footprints, out float lowest, out float highest, out float middle)
		{
			lowest = float.PositiveInfinity;
			highest = float.NegativeInfinity;
			middle = 0f;
			foreach (RorFootprint footprint in footprints)
			{
				if (field.TrySurface(footprint.Center, out float center, out float _) == false)
					return false;
				middle += center;
				lowest = Mathf.Min(lowest, center);
				highest = Mathf.Max(highest, center);
				for (int i = 0; i < RELIEF_SAMPLES; i++)
				{
					if (field.TrySurface(Around(footprint, i, RELIEF_SAMPLES, RELIEF_SAMPLE_RADIUS), out float height, out float _) == false)
						return false;
					lowest = Mathf.Min(lowest, height);
					highest = Mathf.Max(highest, height);
				}
			}
			middle /= footprints.Length;
			return true;
		}

		private static RorPropPlacement PlaceLandmark(IRorStageField field, RorPropRecipe props, RorLandmark landmark, int index, List<RorPropPlacement> placements)
		{
			Quaternion yaw = Quaternion.Euler(0f, landmark.Yaw, 0f);
			RorFootprint[] local = RorPropMeshes.Footprints(landmark.Shape, landmark.Size);
			bool floating = landmark.Lift > 0f;
			foreach (Vector2 candidate in Spiral(landmark.Position, landmark.SearchRadius))
			{
				RorFootprint[] world = ToWorld(local, candidate, yaw);
				float groundHeight;
				float baseHeight;
				if (floating)
				{
					groundHeight = field.TrySurface(candidate, out float surface, out float _) ? surface : 0f;
					baseHeight = groundHeight + landmark.Lift;
				}
				else
				{
					if (IsClear(field.Recipe, world) == false || OffRamp(field, world) == false || Overlaps(world, placements, props.Gap))
						continue;
					if (TryGround(field, world, out float lowest, out float _, out float middle) == false)
						continue;
					groundHeight = middle;
					baseHeight = lowest - props.LandmarkSink;
				}
				float buried = floating ? 0f : groundHeight - baseHeight;
				return new RorPropPlacement
				{
					Name = landmark.Name,
					Role = RorPropRole.Landmark,
					Shape = landmark.Shape,
					Tint = landmark.Tint,
					SecondTint = landmark.SecondTint,
					MeshName = $"Landmark{index:00}_{landmark.Shape}",
					MeshSeed = props.Seed * 1009 + landmark.Seed * 31 + index,
					MeshSize = new Vector3(landmark.Size.x, landmark.Size.y + buried, landmark.Size.z),
					Damage = landmark.Damage,
					Position = new Vector3(candidate.x, baseHeight, candidate.y),
					Rotation = yaw * Quaternion.Euler(landmark.Tilt, 0f, 0f),
					Scale = Vector3.one,
					GroundHeight = groundHeight,
					VisibleHeight = landmark.Size.y,
					Floating = floating,
					Collide = floating == false,
					Footprints = world,
				};
			}
			throw new InvalidOperationException($"{field.Recipe.StageName}: 랜드마크 {landmark.Name} 를 {landmark.Position} 둘레 {landmark.SearchRadius} m 안에 놓을 자리가 없습니다.");
		}

		private static float DepthRatio(RorPropShape shape, Random random) => shape == RorPropShape.WallChunk
			? Mathf.Lerp(0.35f, 0.5f, Next(random))
			: Mathf.Lerp(0.8f, 1.1f, Next(random));

		private static void PlaceCover(IRorStageField field, RorPropRecipe props, RorCoverGroup group, int index, List<RorPropPlacement> placements)
		{
			Random random = new(props.Seed * COVER_SALT + index * GROUP_PRIME + 17);
			float tierHeight = field.Recipe.Tiers[group.Tier].Height;
			int placedCount = 0;
			for (int attempt = 0; attempt < group.Count * ATTEMPTS_PER_PROP && placedCount < group.Count; attempt++)
			{
				Vector2 point = group.Center + InsideDisc(random) * group.Radius;
				float width = Between(group.WidthRange, random);
				float depth = width * DepthRatio(group.Shape, random);
				float height = Between(group.HeightRange, random);
				Quaternion yaw = Quaternion.Euler(0f, Next(random) * 360f, 0f);
				float tilt = (Next(random) * 2f - 1f) * COVER_MAX_TILT;
				int variant = random.Next(props.Variants);

				RorFootprint[] world = ToWorld(RorPropMeshes.Footprints(group.Shape, new Vector3(width, height, depth)), point, yaw);
				if (field.TrySurface(point, out float center, out float _) == false || Mathf.Abs(center - tierHeight) > props.TierTolerance)
					continue;
				if (field.Slope(point, SLOPE_STEP) > props.CoverMaxSlope)
					continue;
				if (IsClear(field.Recipe, world) == false || OnPlayGround(field, world) == false || OffRamp(field, world) == false)
					continue;
				if (TryGround(field, world, out float lowest, out float highest, out float _) == false || highest - lowest > props.CoverMaxRelief)
					continue;
				if (Overlaps(world, placements, props.Gap))
					continue;

				float baseHeight = lowest - props.CoverSink;
				placements.Add(new RorPropPlacement
				{
					Name = group.Name + " " + placedCount,
					Role = RorPropRole.Cover,
					Shape = group.Shape,
					Tint = group.Tint,
					SecondTint = group.Tint,
					MeshName = SharedMeshName(group.Shape, variant),
					MeshSeed = SharedMeshSeed(props, group.Shape, variant),
					MeshSize = Vector3.one,
					Position = new Vector3(point.x, baseHeight, point.y),
					Rotation = yaw * Quaternion.Euler(tilt, 0f, 0f),
					Scale = new Vector3(width, height + center - baseHeight, depth),
					GroundHeight = center,
					VisibleHeight = height,
					Collide = true,
					Footprints = world,
				});
				placedCount++;
			}
		}

		// 바닥 격자는 놀이 구역 타원을 감싸는 사각, 뜬 섬은 섬 전체
		private static Rect PlayArea(IRorStageField field)
		{
			if (field is RorGridField grid)
			{
				RorGround ground = grid.Ground;
				return new Rect(ground.Center - ground.PlayRadii, ground.PlayRadii * 2f);
			}
			return field.WorldRect(0f);
		}

		private static void PlaceDecor(IRorStageField field, RorPropRecipe props, RorDecorScatter scatter, int index, List<RorPropPlacement> placements)
		{
			Random random = new(props.Seed * DECOR_SALT + index * GROUP_PRIME + 29);
			Rect area = PlayArea(field);
			int placedCount = 0;
			for (int attempt = 0; attempt < scatter.Count * ATTEMPTS_PER_PROP && placedCount < scatter.Count; attempt++)
			{
				Vector2 point = new(area.xMin + Next(random) * area.width, area.yMin + Next(random) * area.height);
				float width = Between(scatter.WidthRange, random);
				float height = Between(scatter.HeightRange, random);
				Quaternion yaw = Quaternion.Euler(0f, Next(random) * 360f, 0f);
				int variant = random.Next(props.Variants);

				RorFootprint[] world = { new(point, width * 0.5f) };
				if (field.TrySurface(point, out float center, out float _) == false || field.Slope(point, SLOPE_STEP) > scatter.MaxSlope)
					continue;
				if (IsClear(field.Recipe, world) == false || OnPlayGround(field, world) == false || OffRamp(field, world) == false)
					continue;
				if (Overlaps(world, placements, DECOR_GAP))
					continue;

				float sink = height * props.DecorSinkRatio;
				placements.Add(new RorPropPlacement
				{
					Name = scatter.Name + " " + placedCount,
					Role = RorPropRole.Decor,
					Shape = scatter.Shape,
					Tint = scatter.Tint,
					SecondTint = scatter.Tint,
					MeshName = SharedMeshName(scatter.Shape, variant),
					MeshSeed = SharedMeshSeed(props, scatter.Shape, variant),
					MeshSize = Vector3.one,
					Position = new Vector3(point.x, center - sink, point.y),
					Rotation = yaw,
					Scale = new Vector3(width, height + sink, width),
					GroundHeight = center,
					VisibleHeight = height,
					Collide = false,
					Footprints = world,
				});
				placedCount++;
			}
		}
	}
}

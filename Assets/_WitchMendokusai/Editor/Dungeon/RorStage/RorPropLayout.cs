using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace WitchMendokusai.EditorTools
{
	public enum RorPropRole
	{
		Landmark = 0,
		Cover = 1,
		Detail = 2,
		Decor = 3,
	}

	// 소품 하나의 자리와 메시. 장면 없이 시험이 읽는 순수 자료
	public sealed class RorPropPlacement
	{
		public string Name;
		public RorPropRole Role;
		public RorPropShape Shape;
		public RorPropTint Tint;
		public RorPropTint SecondTint;
		public RorPropAnchor Anchor;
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
		private const int ATTEMPTS_PER_SLOT = 8;
		private const int RELIEF_SAMPLES = 12;
		private const int CANOPY_SAMPLES = 8;
		private const int ANCHOR_YAW_STEPS = 8;
		private const float ANCHOR_VOID_DROP = 8f;
		private const float ANCHOR_PENALTY = 100f;
		private const float CANOPY_OFF_LAND_PENALTY = 10f;
		private const float SLOPE_STEP = 1f;
		private const float NORMAL_STEP = 0.75f;
		private const float SEARCH_STEP = 1.5f;
		private const float COVER_MAX_TILT = 4f;
		private const float DECOR_GAP = 0.3f;
		private const float SLOT_NUDGE = 1.2f;
		private const int COVER_SALT = 7919;
		private const int CLUSTER_SALT = 49979687;
		private const int DECOR_SALT = 15485863;
		private const int GROUP_PRIME = 104729;

		// 무리 소품 한 자리. 줄과 고리는 방향이 정해짐
		private readonly struct ClusterSlot
		{
			public readonly Vector2 Point;
			public readonly float Yaw;
			public readonly bool FixedYaw;

			public ClusterSlot(Vector2 point, float yaw, bool fixedYaw)
			{
				Point = point;
				Yaw = yaw;
				FixedYaw = fixedYaw;
			}
		}

		// 랜드마크 후보 하나. 벌점이 0 이면 바로 씀
		private struct LandmarkCandidate
		{
			public Vector2 Point;
			public float Yaw;
			public RorFootprint[] Footprints;
			public float Lowest;
			public float Middle;
			public float Penalty;
		}

		public static List<RorPropPlacement> Layout(IRorStageField field)
		{
			RorPropRecipe props = field.Recipe.Props;
			List<RorPropPlacement> placements = new();
			for (int i = 0; i < props.Landmarks.Length; i++)
				placements.Add(PlaceLandmark(field, props, props.Landmarks[i], i, placements));
			for (int i = 0; i < props.Cover.Length; i++)
				PlaceCover(field, props, props.Cover[i], i, placements);
			for (int i = 0; i < props.Clusters.Length; i++)
				PlaceCluster(field, props, props.Clusters[i], i, placements);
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

		private static Vector2 ToWorld(Vector2 local, Vector2 center, Quaternion yaw)
		{
			Vector3 offset = yaw * new Vector3(local.x, 0f, local.y);
			return center + new Vector2(offset.x, offset.z);
		}

		// 지역 +x 가 월드 방향 direction 을 보게 하는 세로축 회전 (도)
		private static float YawAlong(Vector2 direction) => Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg;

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
		public static bool OnPlayGround(IRorStageField field, Vector2 point) => OnPlayGround(field, new[] { new RorFootprint(point, 0f) });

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

		// 발자국 가운데, 테두리, 노이즈로 부푼 테두리 바깥의 땅 높이. 한 곳이라도 땅이 없으면 false
		// lowest 는 바깥까지, highest 는 테두리까지 (높이 차 판정용), middle 은 발자국 가운데들의 평균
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
					if (field.TrySurface(Around(footprint, i, RELIEF_SAMPLES, 1f), out float rim, out float _) == false)
						return false;
					if (field.TrySurface(Around(footprint, i, RELIEF_SAMPLES, field.Recipe.Props.ReliefOuterRadius), out float outer, out float _) == false)
						return false;
					lowest = Mathf.Min(lowest, Mathf.Min(rim, outer));
					highest = Mathf.Max(highest, rim);
				}
			}
			middle /= footprints.Length;
			return true;
		}

		// 기울인 소품 밑 테두리가 들리는 높이
		private static float TiltLift(RorFootprint[] footprints, Vector2 center, float tiltDegrees)
		{
			float reach = 0f;
			foreach (RorFootprint footprint in footprints)
				reach = Mathf.Max(reach, Vector2.Distance(footprint.Center, center) + footprint.Radius);
			return reach * Mathf.Sin(Mathf.Abs(tiltDegrees) * Mathf.Deg2Rad);
		}

		// 지면 법선 쪽으로 align 만큼 기울이는 회전. 법선을 못 재면 기울이지 않음
		private static Quaternion GroundTilt(IRorStageField field, Vector2 point, float align, out float tiltDegrees)
		{
			tiltDegrees = 0f;
			if (align <= 0f)
				return Quaternion.identity;
			if (field.TrySurface(point + Vector2.right * NORMAL_STEP, out float east, out float _) == false
				|| field.TrySurface(point - Vector2.right * NORMAL_STEP, out float west, out float _) == false
				|| field.TrySurface(point + Vector2.up * NORMAL_STEP, out float north, out float _) == false
				|| field.TrySurface(point - Vector2.up * NORMAL_STEP, out float south, out float _) == false)
				return Quaternion.identity;
			Vector3 normal = new Vector3(-(east - west) / (2f * NORMAL_STEP), 1f, -(north - south) / (2f * NORMAL_STEP)).normalized;
			Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), align);
			tiltDegrees = Quaternion.Angle(Quaternion.identity, tilt);
			return tilt;
		}

		// 수관 둘레 땅이 없거나 줄기 밑보다 많이 낮으면 벌점. 섬 끝이나 단 끝에 수관이 걸치지 않게
		private static float CanopyPenalty(IRorStageField field, RorPropRecipe props, RorLandmark landmark, Vector2 point, float lowest)
		{
			float radius = RorPropMeshes.CanopyRadius(landmark.Shape, landmark.Size);
			if (radius <= 0f)
				return 0f;
			float penalty = 0f;
			for (int i = 0; i < CANOPY_SAMPLES; i++)
			{
				float angle = Mathf.PI * 2f * i / CANOPY_SAMPLES;
				Vector2 sample = point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
				if (field.TrySurface(sample, out float height, out float _) == false)
					penalty += CANOPY_OFF_LAND_PENALTY;
				else
					penalty += Mathf.Max(0f, lowest - props.CanopyMaxDrop - height);
			}
			return penalty;
		}

		// 가장자리 꼴의 허공 쪽 끝 밑에 땅이 있으면 벌점
		private static float AnchorPenalty(IRorStageField field, RorLandmark landmark, Vector2 point, Quaternion yaw, float lowest)
		{
			if (landmark.Anchor == RorPropAnchor.Ground)
				return 0f;
			Vector2 tip = ToWorld(RorPropMeshes.OverhangTip(landmark.Size), point, yaw);
			if (field.TrySurface(tip, out float height, out float _) && height > lowest - ANCHOR_VOID_DROP)
				return ANCHOR_PENALTY;
			return 0f;
		}

		// 둘레를 돌며 막히지 않은 자리 중 벌점 0 인 첫 자리, 없으면 벌점이 가장 작은 자리. 가장자리 꼴은 방향도 돌려 봄
		private static RorPropPlacement PlaceLandmark(IRorStageField field, RorPropRecipe props, RorLandmark landmark, int index, List<RorPropPlacement> placements)
		{
			RorFootprint[] local = RorPropMeshes.Footprints(landmark.Shape, landmark.Size);
			if (landmark.Lift > 0f)
			{
				Quaternion yaw = Quaternion.Euler(0f, landmark.Yaw, 0f);
				float groundHeight = field.TrySurface(landmark.Position, out float surface, out float _) ? surface : 0f;
				return FloatingLandmark(props, landmark, index, landmark.Position, yaw, ToWorld(local, landmark.Position, yaw), groundHeight);
			}

			int yawSteps = landmark.Anchor == RorPropAnchor.Ground ? 1 : ANCHOR_YAW_STEPS;
			LandmarkCandidate best = new() { Penalty = float.PositiveInfinity };
			foreach (Vector2 point in Spiral(landmark.Position, landmark.SearchRadius))
			{
				for (int step = 0; step < yawSteps; step++)
				{
					float yawDegrees = landmark.Yaw + 360f * step / yawSteps;
					Quaternion yaw = Quaternion.Euler(0f, yawDegrees, 0f);
					RorFootprint[] world = ToWorld(local, point, yaw);
					if (IsClear(field.Recipe, world) == false || OffRamp(field, world) == false || Overlaps(world, placements, props.Gap))
						continue;
					if (TryGround(field, world, out float lowest, out float highest, out float middle) == false)
						continue;
					float penalty = Mathf.Max(0f, highest - lowest - props.LandmarkMaxRelief)
						+ CanopyPenalty(field, props, landmark, point, lowest)
						+ AnchorPenalty(field, landmark, point, yaw, lowest);
					if (penalty >= best.Penalty)
						continue;
					best = new LandmarkCandidate { Point = point, Yaw = yawDegrees, Footprints = world, Lowest = lowest, Middle = middle, Penalty = penalty };
					if (penalty <= 0f)
						return GroundedLandmark(props, landmark, index, best);
				}
			}
			if (best.Footprints != null)
				return GroundedLandmark(props, landmark, index, best);
			throw new InvalidOperationException($"{field.Recipe.StageName}: 랜드마크 {landmark.Name} 를 {landmark.Position} 둘레 {landmark.SearchRadius} m 안에 놓을 자리가 없습니다.");
		}

		private static RorPropPlacement LandmarkBase(RorPropRecipe props, RorLandmark landmark, int index) => new()
		{
			Name = landmark.Name,
			Role = RorPropRole.Landmark,
			Shape = landmark.Shape,
			Tint = landmark.Tint,
			SecondTint = landmark.SecondTint,
			Anchor = landmark.Anchor,
			MeshName = $"Landmark{index:00}_{landmark.Shape}",
			MeshSeed = props.Seed * 1009 + landmark.Seed * 31 + index,
			Damage = landmark.Damage,
			Scale = Vector3.one,
		};

		private static RorPropPlacement FloatingLandmark(RorPropRecipe props, RorLandmark landmark, int index, Vector2 point, Quaternion yaw, RorFootprint[] world, float groundHeight)
		{
			RorPropPlacement placement = LandmarkBase(props, landmark, index);
			placement.MeshSize = landmark.Size;
			placement.Position = new Vector3(point.x, groundHeight + landmark.Lift, point.y);
			placement.Rotation = yaw * Quaternion.Euler(landmark.Tilt, 0f, 0f);
			placement.GroundHeight = groundHeight;
			placement.VisibleHeight = landmark.Size.y;
			placement.Floating = true;
			placement.Collide = false;
			placement.Footprints = world;
			return placement;
		}

		// 땅 꼴은 발밑 최저점보다 묻고 기울기만큼 더 묻음. 다리는 판자가 땅 높이에 오게, 뿌리는 꼭대기만 섬 끝 위로
		private static RorPropPlacement GroundedLandmark(RorPropRecipe props, RorLandmark landmark, int index, LandmarkCandidate candidate)
		{
			RorPropPlacement placement = LandmarkBase(props, landmark, index);
			float baseHeight;
			Vector3 meshSize = landmark.Size;
			switch (landmark.Anchor)
			{
				case RorPropAnchor.Overhang:
					baseHeight = candidate.Lowest - props.LandmarkSink;
					break;
				case RorPropAnchor.Hang:
					baseHeight = candidate.Lowest + props.HangLip - landmark.Size.y;
					break;
				default:
					baseHeight = candidate.Lowest - props.LandmarkSink - TiltLift(candidate.Footprints, candidate.Point, landmark.Tilt);
					meshSize.y += candidate.Middle - baseHeight;
					break;
			}
			placement.MeshSize = meshSize;
			placement.Position = new Vector3(candidate.Point.x, baseHeight, candidate.Point.y);
			placement.Rotation = Quaternion.Euler(0f, candidate.Yaw, 0f) * Quaternion.Euler(landmark.Tilt, 0f, 0f);
			placement.GroundHeight = candidate.Middle;
			placement.VisibleHeight = baseHeight + meshSize.y - candidate.Middle;
			placement.Collide = landmark.Anchor != RorPropAnchor.Hang;
			placement.Footprints = candidate.Footprints;
			return placement;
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

				float baseHeight = lowest - props.CoverSink - TiltLift(world, point, tilt);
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

		// 꺾은선 위 travelled 거리 자리와 진행 방향
		private static Vector2 AlongPath(Vector2[] path, float travelled, out Vector2 direction)
		{
			for (int i = 1; i < path.Length; i++)
			{
				Vector2 segment = path[i] - path[i - 1];
				float length = segment.magnitude;
				direction = segment / length;
				if (travelled <= length || i == path.Length - 1)
					return path[i - 1] + direction * Mathf.Min(travelled, length);
				travelled -= length;
			}
			direction = Vector2.right;
			return path[0];
		}

		private static float PathLength(Vector2[] path)
		{
			float total = 0f;
			for (int i = 1; i < path.Length; i++)
				total += Vector2.Distance(path[i - 1], path[i]);
			return total;
		}

		// 무리 꼴마다 자리 목록. 덩이는 가운데 둘레 고르게, 고리는 둘레에 고른 각, 줄은 길 옆 고른 간격
		private static List<ClusterSlot> ClusterSlots(RorStageRecipe recipe, RorPropCluster cluster, Random random)
		{
			List<ClusterSlot> slots = new();
			switch (cluster.Pattern)
			{
				case RorClusterPattern.Clump:
					foreach (Vector2 center in cluster.Points)
					{
						for (int i = 0; i < cluster.Count; i++)
							slots.Add(new ClusterSlot(center + InsideDisc(random) * cluster.Radius, Next(random) * 360f, false));
					}
					break;
				case RorClusterPattern.Circle:
					foreach (Vector2 center in cluster.Points)
					{
						float offset = Next(random) * Mathf.PI * 2f;
						for (int i = 0; i < cluster.Count; i++)
						{
							float angle = offset + Mathf.PI * 2f * i / cluster.Count;
							Vector2 outward = new(Mathf.Cos(angle), Mathf.Sin(angle));
							float yaw = YawAlong(new Vector2(-outward.y, outward.x)) + (Next(random) * 2f - 1f) * 10f;
							slots.Add(new ClusterSlot(center + outward * cluster.Radius, yaw, cluster.FaceAlong));
						}
					}
					break;
				case RorClusterPattern.Line:
				{
					bool onRamp = cluster.RampIndex >= 0;
					Vector2[] path = onRamp ? recipe.Ramps[cluster.RampIndex].Path : cluster.Points;
					float offset = (onRamp ? recipe.Ramps[cluster.RampIndex].Width : 0f) + cluster.SideOffset;
					float total = PathLength(path);
					for (float travelled = cluster.Spacing * 0.5f; travelled < total && slots.Count < cluster.Count; travelled += cluster.Spacing)
					{
						Vector2 point = AlongPath(path, travelled, out Vector2 direction);
						Vector2 side = new(-direction.y, direction.x);
						float yaw = cluster.FaceAlong ? YawAlong(direction) : Next(random) * 360f;
						slots.Add(new ClusterSlot(point + side * offset, yaw, true));
						if (cluster.BothSides && slots.Count < cluster.Count)
							slots.Add(new ClusterSlot(point - side * offset, yaw, true));
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException(nameof(cluster.Pattern), cluster.Pattern, null);
			}
			return slots;
		}

		// 정한 자리마다 하나. 막히면 둘레를 조금씩 흔들어 다시 보고, 끝내 막히면 건너뜀
		private static void PlaceCluster(IRorStageField field, RorPropRecipe props, RorPropCluster cluster, int index, List<RorPropPlacement> placements)
		{
			Random random = new(props.Seed * CLUSTER_SALT + index * GROUP_PRIME + 41);
			List<ClusterSlot> slots = ClusterSlots(field.Recipe, cluster, random);
			int placedCount = 0;
			foreach (ClusterSlot slot in slots)
			{
				for (int attempt = 0; attempt < ATTEMPTS_PER_SLOT; attempt++)
				{
					Vector2 nudge = attempt == 0 ? Vector2.zero : InsideDisc(random) * (cluster.Pattern == RorClusterPattern.Clump ? cluster.Radius : SLOT_NUDGE);
					Vector2 point = slot.Point + nudge;
					float width = Between(cluster.WidthRange, random);
					float height = Between(cluster.HeightRange, random);
					float yawDegrees = slot.FixedYaw ? slot.Yaw : Next(random) * 360f;
					int variant = random.Next(props.Variants);
					Quaternion yaw = Quaternion.Euler(0f, yawDegrees, 0f);
					RorFootprint[] world = ToWorld(RorPropMeshes.Footprints(cluster.Shape, new Vector3(width, height, width * cluster.DepthRatio)), point, yaw);
					if (field.TrySurface(point, out float center, out float _) == false || field.Slope(point, SLOPE_STEP) > cluster.MaxSlope)
						continue;
					if (IsClear(field.Recipe, world) == false || OnPlayGround(field, world) == false || OffRamp(field, world) == false)
						continue;
					if (TryGround(field, world, out float lowest, out float highest, out float _) == false || highest - lowest > cluster.MaxRelief)
						continue;
					if (Overlaps(world, placements, cluster.Gap))
						continue;

					Quaternion tilt = GroundTilt(field, point, cluster.AlignToGround, out float tiltDegrees);
					float baseHeight = lowest - Mathf.Max(props.DecorMinSink, height * props.DecorSinkRatio) - TiltLift(world, point, tiltDegrees);
					placements.Add(new RorPropPlacement
					{
						Name = cluster.Name + " " + placedCount,
						Role = RorPropRole.Detail,
						Shape = cluster.Shape,
						Tint = cluster.Tint,
						SecondTint = cluster.SecondTint,
						MeshName = SharedMeshName(cluster.Shape, variant),
						MeshSeed = SharedMeshSeed(props, cluster.Shape, variant),
						MeshSize = Vector3.one,
						Position = new Vector3(point.x, baseHeight, point.y),
						Rotation = tilt * yaw,
						Scale = new Vector3(width, height + center - baseHeight, width * cluster.DepthRatio),
						GroundHeight = center,
						VisibleHeight = height,
						Collide = cluster.Collide,
						Footprints = world,
					});
					placedCount++;
					break;
				}
			}
		}

		// 바닥 격자는 놀이 구역 타원을 감싸는 사각, 뜬 섬은 섬 전체
		public static Rect PlayArea(IRorStageField field)
		{
			if (field is RorGridField grid)
			{
				RorGround ground = grid.Ground;
				return new Rect(ground.Center - ground.PlayRadii, ground.PlayRadii * 2f);
			}
			return field.WorldRect(0f);
		}

		// 무리 가운데. 땅이 있고 놀이 구역 안인 자리만
		private static List<Vector2> ClumpCenters(IRorStageField field, RorDecorScatter scatter, Rect area, Random random)
		{
			List<Vector2> centers = new();
			for (int attempt = 0; attempt < scatter.ClumpCount * ATTEMPTS_PER_PROP && centers.Count < scatter.ClumpCount; attempt++)
			{
				Vector2 point = new(area.xMin + Next(random) * area.width, area.yMin + Next(random) * area.height);
				if (field.TrySurface(point, out float _, out float _) && OnPlayGround(field, new[] { new RorFootprint(point, 0f) }))
					centers.Add(point);
			}
			return centers;
		}

		private static void PlaceDecor(IRorStageField field, RorPropRecipe props, RorDecorScatter scatter, int index, List<RorPropPlacement> placements)
		{
			Random random = new(props.Seed * DECOR_SALT + index * GROUP_PRIME + 29);
			Rect area = PlayArea(field);
			List<Vector2> centers = scatter.ClumpCount > 0 ? ClumpCenters(field, scatter, area, random) : new List<Vector2>();
			int placedCount = 0;
			for (int attempt = 0; attempt < scatter.Count * ATTEMPTS_PER_PROP && placedCount < scatter.Count; attempt++)
			{
				Vector2 point = centers.Count > 0
					? centers[random.Next(centers.Count)] + InsideDisc(random) * scatter.ClumpRadius
					: new Vector2(area.xMin + Next(random) * area.width, area.yMin + Next(random) * area.height);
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
				if (TryGround(field, world, out float lowest, out float _, out float _) == false)
					continue;

				Quaternion tilt = GroundTilt(field, point, scatter.AlignToGround, out float tiltDegrees);
				float baseHeight = lowest - Mathf.Max(props.DecorMinSink, height * props.DecorSinkRatio) - TiltLift(world, point, tiltDegrees);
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
					Position = new Vector3(point.x, baseHeight, point.y),
					Rotation = tilt * yaw,
					Scale = new Vector3(width, height + center - baseHeight, width),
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

using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 설계도를 높이 함수로 바꾸는 순수 수학. 메시, 제어 질감, 충돌 검사가 모두 같은 함수를 읽어 어긋나지 않음
	public sealed class RorTerrainField : IRorStageField
	{
		private const float RIM_ROLL_BAND = 0.07f;
		private const float RIM_ROLL_DROP = 0.9f;
		private const float ROUTE_FLOOR_UNDULATION = 0.15f;

		private readonly RorStageRecipe recipe;
		private readonly float[] rampFromHeights;
		private readonly float[] rampToHeights;
		private readonly float[] rampLengths;
		private readonly float[] routeLengths;

		public RorStageRecipe Recipe => recipe;

		public RorTerrainField(RorStageRecipe recipe)
		{
			this.recipe = recipe;
			rampFromHeights = new float[recipe.Ramps.Length];
			rampToHeights = new float[recipe.Ramps.Length];
			rampLengths = new float[recipe.Ramps.Length];
			routeLengths = new float[recipe.Routes.Length];
			for (int i = 0; i < recipe.Routes.Length; i++)
			{
				RorRoutePoint[] points = recipe.Routes[i].Points;
				for (int j = 1; j < points.Length; j++)
					routeLengths[i] += Vector2.Distance(points[j - 1].Position, points[j].Position);
				routeLengths[i] = Mathf.Max(routeLengths[i], 0.01f);
			}
			for (int i = 0; i < recipe.Ramps.Length; i++)
			{
				Vector2[] path = recipe.Ramps[i].Path;
				rampFromHeights[i] = TierHeight(path[0]);
				rampToHeights[i] = TierHeight(path[path.Length - 1]);
				for (int j = 1; j < path.Length; j++)
					rampLengths[i] += Vector2.Distance(path[j - 1], path[j]);
			}
		}

		// 덩이 윤곽의 각도별 배율. 각도에 대해 이어지는 잡음이라 한 바퀴 돌면 맞물림
		public static float OutlineScale(RorLandmass land, float angle)
		{
			float cosine = Mathf.Cos(angle);
			float sine = Mathf.Sin(angle);
			float broad = Mathf.PerlinNoise(cosine * 1.6f + 20f + land.Seed * 3.1f, sine * 1.6f + 20f + land.Seed * 1.7f);
			float fine = Mathf.PerlinNoise(cosine * 4.2f + 50f + land.Seed * 2.3f, sine * 4.2f + 50f + land.Seed * 0.9f);
			return 1f + land.OutlineWarp * ((broad - 0.5f) * 2f + (fine - 0.5f) * 0.7f);
		}

		public static Vector2 OutlinePoint(RorLandmass land, float radiusFraction, float angle)
		{
			float scale = OutlineScale(land, angle);
			return land.Center + new Vector2(Mathf.Cos(angle) * land.Radii.x, Mathf.Sin(angle) * land.Radii.y)
				* (radiusFraction * scale);
		}

		// 1 은 가운데, 0 은 윤곽, 음수는 밖
		public static float Mask(RorLandmass land, Vector2 point)
		{
			Vector2 local = point - land.Center;
			Vector2 normalized = new(local.x / land.Radii.x, local.y / land.Radii.y);
			float radius = normalized.magnitude;
			if (radius < 0.00001f)
				return 1f;
			return 1f - radius / OutlineScale(land, Mathf.Atan2(normalized.y, normalized.x));
		}

		public float TierHeight(Vector2 point)
		{
			float best = float.PositiveInfinity;
			float second = float.PositiveInfinity;
			float bestHeight = 0f;
			float secondHeight = 0f;
			for (int i = 0; i < recipe.Tiers.Length; i++)
			{
				RorTier tier = recipe.Tiers[i];
				float warp = 1f + recipe.TierWarp * (Mathf.PerlinNoise(point.x * 0.021f + i * 17.3f, point.y * 0.021f + i * 9.1f) * 2f - 1f);
				float distance = (point - tier.Center).magnitude * warp - tier.Bias;
				if (distance < best)
				{
					second = best;
					secondHeight = bestHeight;
					best = distance;
					bestHeight = tier.Height;
				}
				else if (distance < second)
				{
					second = distance;
					secondHeight = tier.Height;
				}
			}
			if (float.IsPositiveInfinity(second))
				return bestHeight;
			float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-recipe.StepSoftness, recipe.StepSoftness, second - best));
			return Mathf.Lerp(secondHeight, bestHeight, blend);
		}

		// 가장 영향이 센 경사 하나. 경사 높이, 가중치 (1 은 길 한가운데), 길 위 위치 (0~1)
		public float RampWeight(Vector2 point, out float rampHeight, out float along)
		{
			if (recipe.Routes.Length > 0)
				return RouteSample(point, true, out rampHeight, out along);
			float bestWeight = 0f;
			rampHeight = 0f;
			along = 0f;
			for (int i = 0; i < recipe.Ramps.Length; i++)
			{
				RorRamp ramp = recipe.Ramps[i];
				float travelled = 0f;
				float nearest = float.PositiveInfinity;
				float nearestAlong = 0f;
				for (int j = 1; j < ramp.Path.Length; j++)
				{
					Vector2 from = ramp.Path[j - 1];
					Vector2 segment = ramp.Path[j] - from;
					float length = segment.magnitude;
					float fraction = Mathf.Clamp01(Vector2.Dot(point - from, segment) / (length * length));
					float distance = (point - (from + segment * fraction)).magnitude;
					if (distance < nearest)
					{
						nearest = distance;
						nearestAlong = travelled + length * fraction;
					}
					travelled += length;
				}
				float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ramp.Width * 0.45f, ramp.Width, nearest));
				if (weight > bestWeight)
				{
					bestWeight = weight;
					along = nearestAlong / rampLengths[i];
					float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.92f, along));
					rampHeight = Mathf.Lerp(rampFromHeights[i], rampToHeights[i], rise);
				}
			}
			return bestWeight;
		}

		// 길들이 한 점에 미치는 영향. 반환은 가장 센 길의 가중치 (1 은 길 안, 0 은 절벽 밖), floor 는 가중 평균 바닥 높이
		// 길 폭의 절반 밖으로 StepSoftness 두 배 폭에 걸쳐 꺼져 절벽이 서고, 길이 만나는 곳은 바닥이 섞여 이어짐
		private float RouteSample(Vector2 point, bool rampOnly, out float floor, out float along)
		{
			float strongest = 0f;
			float weightSum = 0f;
			float heightSum = 0f;
			floor = 0f;
			along = 0f;
			for (int i = 0; i < recipe.Routes.Length; i++)
			{
				RorRoute route = recipe.Routes[i];
				if (rampOnly && route.Ramp == false)
					continue;
				RorRoutePoint[] points = route.Points;
				float nearest = float.PositiveInfinity;
				float nearestHeight = 0f;
				float nearestAlong = 0f;
				if (points.Length == 1)
				{
					nearest = Vector2.Distance(point, points[0].Position);
					nearestHeight = points[0].Height;
				}
				float travelled = 0f;
				for (int j = 1; j < points.Length; j++)
				{
					Vector2 from = points[j - 1].Position;
					Vector2 segment = points[j].Position - from;
					float length = segment.magnitude;
					float fraction = length > 0.0001f ? Mathf.Clamp01(Vector2.Dot(point - from, segment) / (length * length)) : 0f;
					float distance = (point - (from + segment * fraction)).magnitude;
					if (distance < nearest)
					{
						nearest = distance;
						nearestHeight = Mathf.Lerp(points[j - 1].Height, points[j].Height, fraction);
						nearestAlong = travelled + length * fraction;
					}
					travelled += length;
				}
				float half = route.Width * 0.5f;
				float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half, half + recipe.StepSoftness * 2f, nearest));
				if (weight <= 0f)
					continue;
				weightSum += weight;
				heightSum += weight * nearestHeight;
				if (weight > strongest)
				{
					strongest = weight;
					along = nearestAlong / routeLengths[i];
				}
			}
			if (weightSum > 0f)
				floor = heightSum / weightSum;
			return strongest;
		}

		// 길 방식 윗면. 길 밖은 질량 높이에 굴곡, 길 안은 평평한 바닥에 약한 굴곡
		private float RouteTop(Vector2 point, RorLandmass land, float entryFade)
		{
			float weight = RouteSample(point, false, out float floor, out float _);
			float undulation = Undulate(land, point);
			float mass = recipe.MassHeight + undulation;
			float ground = floor + undulation * ROUTE_FLOOR_UNDULATION * entryFade;
			return Mathf.Lerp(mass, ground, weight);
		}

		private static float Undulate(RorLandmass land, Vector2 point)
		{
			float broad = Mathf.PerlinNoise(point.x * 0.045f + land.Seed * 5f, point.y * 0.045f + land.Seed * 3f) * 2f - 1f;
			float fine = Mathf.PerlinNoise(point.x * 0.13f + 71f, point.y * 0.13f + 33f) * 2f - 1f;
			return land.Undulation * (broad + fine * 0.45f);
		}

		// 지형 특징 하나의 높이 기여와 바위 비율. 윤곽 밖은 0
		private static float FeatureHeight(RorFeature feature, Vector2 point, out float rock)
		{
			float radians = feature.Angle * Mathf.Deg2Rad;
			float cosine = Mathf.Cos(radians);
			float sine = Mathf.Sin(radians);
			Vector2 offset = point - feature.Center;
			float along = (offset.x * cosine + offset.y * sine) / feature.Radii.x;
			float across = (-offset.x * sine + offset.y * cosine) / feature.Radii.y;
			float warp = 1f + feature.OutlineWarp * (Mathf.PerlinNoise(point.x * 0.06f + feature.Seed * 7.3f, point.y * 0.06f + feature.Seed * 3.7f) * 2f - 1f);
			float inside = 1f - Mathf.Sqrt(along * along + across * across) * warp;
			rock = 0f;
			if (inside <= 0f)
				return 0f;
			float profile = Mathf.SmoothStep(0f, 1f, inside / feature.Edge);
			float rough = (Mathf.PerlinNoise(point.x * 0.17f + feature.Seed * 1.9f, point.y * 0.17f + feature.Seed * 5.3f) * 2f - 1f) * feature.TopNoise;
			rock = feature.Rock * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.5f, inside) * 0.4f + profile * 0.6f);
			return (feature.Height + rough) * profile;
		}

		// 모든 특징의 높이 합과 가장 센 바위 비율
		public float FeatureOffset(Vector2 point, out float rock)
		{
			float total = 0f;
			rock = 0f;
			for (int i = 0; i < recipe.Features.Length; i++)
			{
				total += FeatureHeight(recipe.Features[i], point, out float featureRock);
				rock = Mathf.Max(rock, featureRock);
			}
			return total;
		}

		// 평평 자리 안은 0, 반지름의 두 배 밖은 1 로 서서히 켜지는 비율
		private float PadFade(Vector2 point)
		{
			float fade = 1f;
			for (int i = 0; i < recipe.FlatPads.Length; i++)
			{
				Vector3 pad = recipe.FlatPads[i];
				float distance = Vector2.Distance(point, new Vector2(pad.x, pad.y));
				fade = Mathf.Min(fade, Mathf.SmoothStep(0f, 1f, (distance - pad.z) / Mathf.Max(0.01f, pad.z)));
			}
			if (recipe.InteractablePadRadius > 0f)
			{
				for (int i = 0; i < recipe.Interactables.Length; i++)
				{
					float distance = Vector2.Distance(point, recipe.Interactables[i].Position);
					fade = Mathf.Min(fade, Mathf.SmoothStep(0f, 1f, (distance - recipe.InteractablePadRadius) / recipe.InteractablePadRadius));
				}
			}
			return fade;
		}

		// 주 덩이 윗면. 윤곽 밖에서도 값을 돌려주며 호출한 쪽이 Mask 로 거름
		public float MainTop(Vector2 point)
		{
			RorLandmass land = recipe.Main;
			float entryFade = Mathf.SmoothStep(0f, 1f, point.magnitude / recipe.EntryFlatRadius) * PadFade(point);
			float height;
			if (recipe.Routes.Length > 0)
			{
				height = RouteTop(point, land, entryFade);
			}
			else
			{
				float rampWeight = RampWeight(point, out float rampHeight, out float _);
				height = TierHeight(point) + Undulate(land, point) * entryFade
					+ FeatureOffset(point, out float _) * entryFade * (1f - rampWeight);
				height = Mathf.Lerp(height, rampHeight + Undulate(land, point) * 0.2f * entryFade, rampWeight);
			}
			float mask = Mask(land, point);
			return height - RIM_ROLL_DROP * (1f - Mathf.SmoothStep(0f, 1f, mask / RIM_ROLL_BAND));
		}

		public float SatelliteTop(int index, Vector2 point)
		{
			RorLandmass land = recipe.Satellites[index];
			float mask = Mask(land, point);
			return recipe.SatelliteHeights[index] + Undulate(land, point) * 0.6f
				- RIM_ROLL_DROP * (1f - Mathf.SmoothStep(0f, 1f, mask / RIM_ROLL_BAND));
		}

		// 어느 덩이든 딛을 수 있는 면의 높이. 없으면 false
		public bool TrySurface(Vector2 point, out float height, out float rock)
		{
			float mask = Mask(recipe.Main, point);
			if (mask > 0f)
			{
				height = MainTop(point);
				FeatureOffset(point, out float featureRock);
				rock = Mathf.Max(1f - Mathf.SmoothStep(0f, 1f, mask / (RIM_ROLL_BAND * 1.4f)), featureRock);
				return true;
			}
			for (int i = 0; i < recipe.Satellites.Length; i++)
			{
				float satelliteMask = Mask(recipe.Satellites[i], point);
				if (satelliteMask <= 0f)
					continue;
				height = SatelliteTop(i, point);
				rock = 1f - Mathf.SmoothStep(0f, 1f, satelliteMask / (RIM_ROLL_BAND * 1.4f));
				return true;
			}
			height = 0f;
			rock = 1f;
			return false;
		}

		public Rect WorldRect(float margin)
		{
			float minX = float.PositiveInfinity;
			float minZ = float.PositiveInfinity;
			float maxX = float.NegativeInfinity;
			float maxZ = float.NegativeInfinity;
			void Include(RorLandmass land)
			{
				float reach = 1f + land.OutlineWarp * 1.8f;
				minX = Mathf.Min(minX, land.Center.x - land.Radii.x * reach);
				maxX = Mathf.Max(maxX, land.Center.x + land.Radii.x * reach);
				minZ = Mathf.Min(minZ, land.Center.y - land.Radii.y * reach);
				maxZ = Mathf.Max(maxZ, land.Center.y + land.Radii.y * reach);
			}
			Include(recipe.Main);
			foreach (RorLandmass satellite in recipe.Satellites)
				Include(satellite);
			return new Rect(minX - margin, minZ - margin, maxX - minX + margin * 2f, maxZ - minZ + margin * 2f);
		}

		// 일부러 쓰지 않는 값을 버리는 자리표시를 피하려고 분리한 기울기 계산
		public float Slope(Vector2 point, float step)
		{
			if (TrySurface(point, out float center, out float _) == false)
				return 0f;
			float dx = SurfaceOrCenter(point + new Vector2(step, 0f), center) - SurfaceOrCenter(point - new Vector2(step, 0f), center);
			float dz = SurfaceOrCenter(point + new Vector2(0f, step), center) - SurfaceOrCenter(point - new Vector2(0f, step), center);
			return Mathf.Sqrt(dx * dx + dz * dz) / (2f * step);
		}

		private float SurfaceOrCenter(Vector2 point, float fallback) =>
			TrySurface(point, out float height, out float _) ? height : fallback;
	}
}

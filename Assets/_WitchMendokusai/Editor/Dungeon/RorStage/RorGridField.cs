using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 바닥 격자 스테이지 (Plain, Canyon) 의 높이 함수. 메시, 제어 질감, 시험이 같은 함수를 읽음
	// 순서: 단 높이, 물길 깎기, 기복, 경사, 메사, 지층, 둘레 벽
	public sealed class RorGridField : IRorStageField
	{
		private const float NOISE_OFFSET = 137f;
		private const float RAMP_RISE_START = 0.08f;
		private const float RAMP_RISE_END = 0.92f;
		private const float RAMP_CORE_FRACTION = 0.45f;

		private readonly RorStageRecipe recipe;
		private readonly RorGround ground;
		private readonly float[] rampFromHeights;
		private readonly float[] rampToHeights;
		private readonly float[] rampLengths;

		public RorStageRecipe Recipe => recipe;
		public RorGround Ground => ground;

		public RorGridField(RorStageRecipe recipe)
		{
			this.recipe = recipe;
			ground = recipe.Ground;
			rampFromHeights = new float[recipe.Ramps.Length];
			rampToHeights = new float[recipe.Ramps.Length];
			rampLengths = new float[recipe.Ramps.Length];
			for (int i = 0; i < recipe.Ramps.Length; i++)
			{
				Vector2[] path = recipe.Ramps[i].Path;
				rampFromHeights[i] = BaseHeight(path[0]);
				rampToHeights[i] = BaseHeight(path[path.Length - 1]);
				for (int j = 1; j < path.Length; j++)
					rampLengths[i] += Vector2.Distance(path[j - 1], path[j]);
			}
		}

		public Rect GroundRect
		{
			get
			{
				float half = ground.Size * 0.5f;
				return new Rect(ground.Center.x - half, ground.Center.y - half, ground.Size, ground.Size);
			}
		}

		private static float Signed(float x, float y) => Mathf.PerlinNoise(x, y) * 2f - 1f;

		// 평평한 턱과 가파른 턱이 번갈아 서는 지층 단. 높이에 대해 단조 증가라 오르막 순서가 안 뒤집힘
		public static float Terrace(float height, float spacing, float sharpness)
		{
			float steps = height / spacing;
			float lower = Mathf.Floor(steps);
			float shaped = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sharpness, 1f, steps - lower));
			return (lower + shaped) * spacing;
		}

		public float TierHeight(Vector2 point) => TierHeight(point, out float _);

		// 가장 가까운 단 둘 사이를 부드럽게 잇는 높이. transition 은 절벽 한가운데서 1
		public float TierHeight(Vector2 point, out float transition)
		{
			float best = float.PositiveInfinity;
			float second = float.PositiveInfinity;
			float bestHeight = 0f;
			float secondHeight = 0f;
			for (int i = 0; i < recipe.Tiers.Length; i++)
			{
				RorTier tier = recipe.Tiers[i];
				float noise = Signed(point.x / ground.TierWarpWavelength + i * 17.3f + ground.Seed, point.y / ground.TierWarpWavelength + i * 9.1f);
				float distance = (point - tier.Center).magnitude * (1f + recipe.TierWarp * noise) - tier.Bias;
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
			transition = 0f;
			if (float.IsPositiveInfinity(second))
				return bestHeight;
			float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-recipe.StepSoftness, recipe.StepSoftness, second - best));
			transition = 4f * blend * (1f - blend);
			return Mathf.Lerp(secondHeight, bestHeight, blend);
		}

		private static float NearestOnPath(Vector2[] path, Vector2 point, out float along)
		{
			float travelled = 0f;
			float nearest = float.PositiveInfinity;
			along = 0f;
			for (int j = 1; j < path.Length; j++)
			{
				Vector2 from = path[j - 1];
				Vector2 segment = path[j] - from;
				float length = segment.magnitude;
				float fraction = Mathf.Clamp01(Vector2.Dot(point - from, segment) / (length * length));
				float distance = (point - (from + segment * fraction)).magnitude;
				if (distance < nearest)
				{
					nearest = distance;
					along = travelled + length * fraction;
				}
				travelled += length;
			}
			return nearest;
		}

		// 물길 바닥 높이까지 깎기. 이미 낮은 땅은 그대로
		private float Carve(Vector2 point, float height, out float transition)
		{
			transition = 0f;
			foreach (RorChannel channel in ground.Channels)
			{
				float distance = NearestOnPath(channel.Path, point, out float _);
				float wobble = Mathf.PerlinNoise(point.x / channel.EdgeWobbleWavelength + NOISE_OFFSET, point.y / channel.EdgeWobbleWavelength + ground.Seed) * channel.EdgeWobble;
				float carve = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(channel.FloorHalfWidth, channel.FloorHalfWidth + channel.WallWidth, distance - wobble));
				if (carve <= 0f || height <= channel.Height)
					continue;
				float drop = Mathf.Clamp01((height - channel.Height) * 0.5f);
				transition = Mathf.Max(transition, 4f * carve * (1f - carve) * drop);
				height = Mathf.Lerp(height, channel.Height, carve);
			}
			return height;
		}

		// 경사 끝 높이를 정하는 기복 없는 땅
		private float BaseHeight(Vector2 point) => Carve(point, TierHeight(point), out float _);

		private float Roll(Vector2 point)
		{
			float warpX = Signed(point.x / ground.WarpWavelength + 31f + ground.Seed, point.y / ground.WarpWavelength + 7f);
			float warpY = Signed(point.x / ground.WarpWavelength + 11f, point.y / ground.WarpWavelength + 53f + ground.Seed);
			Vector2 warped = point + new Vector2(warpX, warpY) * ground.WarpAmplitude;
			float broad = Signed(warped.x / ground.RollWavelength + 71f + ground.Seed, warped.y / ground.RollWavelength + 19f);
			float fine = Signed(warped.x / ground.DetailWavelength + 5f, warped.y / ground.DetailWavelength + 97f + ground.Seed);
			return ground.RollAmplitude * broad + ground.DetailAmplitude * fine;
		}

		private float EntryFade(Vector2 point) =>
			Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ground.EntryFlatRadius, ground.EntryFlatRadius + ground.EntryFadeWidth, point.magnitude));

		public float RampWeight(Vector2 point, out float rampHeight, out float along)
		{
			float bestWeight = 0f;
			rampHeight = 0f;
			along = 0f;
			for (int i = 0; i < recipe.Ramps.Length; i++)
			{
				RorRamp ramp = recipe.Ramps[i];
				float nearest = NearestOnPath(ramp.Path, point, out float travelled);
				float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ramp.Width * RAMP_CORE_FRACTION, ramp.Width, nearest));
				if (weight <= bestWeight)
					continue;
				bestWeight = weight;
				along = travelled / rampLengths[i];
				float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RAMP_RISE_START, RAMP_RISE_END, along));
				rampHeight = Mathf.Lerp(rampFromHeights[i], rampToHeights[i], rise);
			}
			return bestWeight;
		}

		// 1 은 가운데, 0 은 윤곽, 음수는 밖. 각도에 대해 이어지는 잡음이라 한 바퀴 돌면 맞물림
		private static float OutlineScale(float warp, int seed, float angle)
		{
			float cosine = Mathf.Cos(angle);
			float sine = Mathf.Sin(angle);
			float broad = Mathf.PerlinNoise(cosine * 1.6f + 20f + seed * 3.1f, sine * 1.6f + 20f + seed * 1.7f);
			float fine = Mathf.PerlinNoise(cosine * 4.2f + 50f + seed * 2.3f, sine * 4.2f + 50f + seed * 0.9f);
			return 1f + warp * ((broad - 0.5f) * 2f + (fine - 0.5f) * 0.7f);
		}

		// 윤곽 밖으로 나간 거리 (m). 안쪽은 음수
		private static float Beyond(Vector2 center, Vector2 radii, float warp, int seed, Vector2 point)
		{
			Vector2 local = point - center;
			Vector2 normalized = new(local.x / radii.x, local.y / radii.y);
			float radius = normalized.magnitude;
			float scale = OutlineScale(warp, seed, Mathf.Atan2(normalized.y, normalized.x));
			return (radius / scale - 1f) * (radii.x + radii.y) * 0.5f;
		}

		private float Mesas(Vector2 point, float height, out float transition)
		{
			transition = 0f;
			foreach (RorMesa mesa in ground.Mesas)
			{
				float beyond = Beyond(mesa.Center, mesa.Radii, mesa.OutlineWarp, mesa.Seed, point);
				float rise = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, mesa.SideWidth, beyond));
				if (rise <= 0f)
					continue;
				float top = mesa.Height + Signed(point.x * 0.08f + mesa.Seed * 5f, point.y * 0.08f + NOISE_OFFSET) * mesa.TopUndulation;
				if (top <= height)
					continue;
				transition = Mathf.Max(transition, 4f * rise * (1f - rise));
				height = Mathf.Lerp(height, top, rise);
			}
			return height;
		}

		// 둘레 벽 가중치. 놀이 구역 윤곽 밖과 격자 끝 띠 중 큰 쪽, 격자 끝에서 1
		public float RimFactor(Vector2 point)
		{
			float beyond = Beyond(ground.Center, ground.PlayRadii, ground.OutlineWarp, ground.Seed, point);
			float outline = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, ground.RimWidth, beyond));
			Vector2 local = point - ground.Center;
			float edgeDistance = ground.Size * 0.5f - Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y));
			float border = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, ground.BorderBand, edgeDistance));
			return Mathf.Max(outline, border);
		}

		// 각도에만 따라 바뀌는 벽 꼭대기. 반지름 방향으로 단조 증가라 격자 끝이 늘 가장 높음
		private float RimTop(Vector2 point)
		{
			Vector2 local = point - ground.Center;
			float angle = Mathf.Atan2(local.y, local.x);
			float noise = Signed(Mathf.Cos(angle) * 2.3f + 40f + ground.Seed, Mathf.Sin(angle) * 2.3f + 40f);
			return ground.RimHeight + ground.RimNoise * noise;
		}

		public float Height(Vector2 point) => Height(point, out float _);

		public float Height(Vector2 point, out float rimFactor)
		{
			float height = TierHeight(point, out float tierTransition);
			height = Carve(point, height, out float wallTransition);
			float roll = Roll(point) * EntryFade(point);
			height += roll;
			float rampWeight = RampWeight(point, out float rampHeight, out float _);
			height = Mathf.Lerp(height, rampHeight + roll * ground.RampNoiseScale, rampWeight);
			height = Mesas(point, height, out float mesaTransition);

			rimFactor = RimFactor(point);
			float rimTop = RimTop(point);
			height = Mathf.Lerp(height, Mathf.Max(height, rimTop), rimFactor);

			float cliff = Mathf.Max(Mathf.Max(tierTransition, wallTransition), Mathf.Max(mesaTransition, 4f * rimFactor * (1f - rimFactor)));
			float strata = ground.StrataStrength * cliff * (1f - rampWeight);
			if (strata > 0f)
				height = Mathf.Lerp(height, Terrace(height, ground.StrataSpacing, ground.StrataSharpness), strata);
			return height;
		}

		// 고리 메시 안쪽 반지름. 격자 변 가운데에 닿아 격자와 고리 사이 빈틈이 없음
		public float FarRingMeshInner => ground.Size * 0.5f;

		// 고리 메시 동심원 간격 (m). 고리 기울기를 메시가 그릴 수 있는 크기로 잼
		private float FarRingSpacing => (ground.FarRingOuter - FarRingMeshInner) / ground.FarRingRings;

		// 먼 산 봉우리 높이. 산 기슭 안쪽은 FarRingBase
		public float FarRingHeight(Vector2 point)
		{
			Vector2 local = point - ground.Center;
			float across = Mathf.InverseLerp(ground.FarRingInner, ground.FarRingOuter, local.magnitude);
			float profile = across < ground.FarRingCrest
				? Mathf.SmoothStep(0f, 1f, across / ground.FarRingCrest)
				: 1f - Mathf.SmoothStep(0f, 1f, (across - ground.FarRingCrest) / (1f - ground.FarRingCrest));
			float angle = Mathf.Atan2(local.y, local.x);
			float broad = Signed(Mathf.Cos(angle) * 1.8f + 60f + ground.Seed, Mathf.Sin(angle) * 1.8f + 60f);
			float fine = Signed(point.x / ground.FarRingDetailWavelength + 83f, point.y / ground.FarRingDetailWavelength + 29f + ground.Seed);
			float peak = ground.FarRingPeak * (1f + ground.FarRingVariation * (broad + fine * ground.FarRingDetailAmount));
			float height = ground.FarRingBase + (peak - ground.FarRingBase) * profile;
			if (ground.FarRingTerrace > 0f)
				height = Terrace(height, ground.FarRingTerrace, ground.FarRingTerraceSharpness);
			return height;
		}

		public float FarRingSurface(Vector2 point) => FarRingSurface(point, out bool _);

		// 고리 메시 높이. 격자 밖은 격자 가장자리 높이 둔덕과 봉우리 중 높은 쪽, 격자 안 겹침은 격자 아래로 숨음
		// 둔덕은 능선 바깥에서 고리 바깥 끝 높이로 내려감
		public float FarRingSurface(Vector2 point, out bool onApron)
		{
			Vector2 local = point - ground.Center;
			float half = ground.Size * 0.5f;
			float inside = half - Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y));
			if (inside > 0f)
			{
				// 격자 모서리 쪽 겹침은 봉우리가 솟아도 격자 위로 안 나옴
				onApron = true;
				return Height(point) - Mathf.Min(inside, ground.FarRingTuck);
			}
			Vector2 edgePoint = ground.Center + new Vector2(Mathf.Clamp(local.x, -half, half), Mathf.Clamp(local.y, -half, half));
			float across = Mathf.InverseLerp(ground.FarRingInner, ground.FarRingOuter, local.magnitude);
			float descent = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ground.FarRingCrest, 1f, across));
			float apron = Mathf.Lerp(Height(edgePoint), ground.FarRingBase, descent);
			float peak = FarRingHeight(point);
			onApron = apron >= peak;
			return Mathf.Max(apron, peak);
		}

		public bool InsideGrid(Vector2 point)
		{
			Vector2 local = point - ground.Center;
			float half = ground.Size * 0.5f;
			return Mathf.Abs(local.x) <= half && Mathf.Abs(local.y) <= half;
		}

		public bool TrySurface(Vector2 point, out float height, out float rock)
		{
			if (InsideGrid(point))
			{
				height = Height(point, out float rimFactor);
				rock = rimFactor * ground.RimRock;
				return true;
			}
			// 격자 밖은 늘 고리 메시 안쪽 반지름 바깥
			float radius = (point - ground.Center).magnitude;
			if (radius <= ground.FarRingOuter)
			{
				height = FarRingSurface(point, out bool onApron);
				rock = onApron ? ground.RimRock : 0f;
				return true;
			}
			height = 0f;
			rock = 1f;
			return false;
		}

		// 먼 산 고리까지 덮는 정사각. 제어 질감이 고리에도 입혀짐
		public Rect WorldRect(float margin)
		{
			float half = Mathf.Max(ground.Size * 0.5f, ground.FarRingOuter) + margin;
			return new Rect(ground.Center.x - half, ground.Center.y - half, half * 2f, half * 2f);
		}

		// 격자 밖은 고리 동심원 간격 이상으로 재서 메시에 없는 지층 턱이 제어 질감에 줄무늬로 남지 않게
		public float Slope(Vector2 point, float step)
		{
			if (TrySurface(point, out float center, out float _) == false)
				return 0f;
			if (InsideGrid(point) == false)
				step = Mathf.Max(step, FarRingSpacing);
			float dx = SurfaceOrCenter(point + new Vector2(step, 0f), center) - SurfaceOrCenter(point - new Vector2(step, 0f), center);
			float dz = SurfaceOrCenter(point + new Vector2(0f, step), center) - SurfaceOrCenter(point - new Vector2(0f, step), center);
			return Mathf.Sqrt(dx * dx + dz * dz) / (2f * step);
		}

		private float SurfaceOrCenter(Vector2 point, float fallback) =>
			TrySurface(point, out float height, out float _) ? height : fallback;
	}
}

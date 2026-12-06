using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace WitchMendokusai.EditorTools
{
	// 소품 발자국 원 하나. 지역 좌표이거나 (메시 쪽) 월드 xz (배치 쪽)
	public readonly struct RorFootprint
	{
		public readonly Vector2 Center;
		public readonly float Radius;

		public RorFootprint(Vector2 center, float radius)
		{
			Center = center;
			Radius = radius;
		}
	}

	// 꼴마다 노이즈로 일그러뜨린 저폴리 메시. 밑 가운데가 원점, 크기는 size 에 정확히 맞춤
	public static class RorPropMeshes
	{
		private const float TRUNK_FOOTPRINT = 0.2f;
		private const float ARCH_LEG_FOOTPRINT = 0.8f;
		private const float CACTUS_FOOTPRINT = 0.5f;
		private const float POLE_FOOTPRINT = 0.15f;
		private const float MIN_POST_FOOTPRINT = 0.2f;
		private const float BRIDGE_LAND_SHARE = 0.05f;
		private const float ROOT_LAND_SHARE = 0.12f;

		public static Mesh Build(RorPropShape shape, int seed, Vector3 size, float damage, string name)
		{
			RorMeshBuilder builder = new();
			Random random = new(seed);
			bool keepOrigin = false;
			switch (shape)
			{
				case RorPropShape.Boulder:
					Boulder(builder, random, seed);
					break;
				case RorPropShape.Outcrop:
					Outcrop(builder, random, seed);
					break;
				case RorPropShape.Pillar:
					Pillar(builder, random, seed, damage);
					break;
				case RorPropShape.WallChunk:
					WallChunk(builder, random, seed);
					break;
				case RorPropShape.Spire:
					Spire(builder, random, seed);
					break;
				case RorPropShape.Arch:
					Arch(builder, size / size.y, damage, seed);
					break;
				case RorPropShape.FloatingRock:
					FloatingRock(builder, random, seed);
					break;
				case RorPropShape.Ring:
					Ring(builder, size / size.y, damage, seed);
					break;
				case RorPropShape.DeadTree:
					DeadTree(builder, random, seed);
					keepOrigin = true;
					break;
				case RorPropShape.Tree:
					Tree(builder, random, seed);
					keepOrigin = true;
					break;
				case RorPropShape.Cairn:
					Cairn(builder, random, seed);
					break;
				case RorPropShape.Cactus:
					Cactus(builder, random, seed);
					keepOrigin = true;
					break;
				case RorPropShape.Jar:
					Jar(builder, seed, damage);
					break;
				case RorPropShape.Ribcage:
					Ribcage(builder, random, size / size.y, seed);
					break;
				case RorPropShape.GrassTuft:
					GrassTuft(builder, random);
					break;
				case RorPropShape.Bush:
					Bush(builder, random, seed);
					break;
				case RorPropShape.Fence:
					Fence(builder, random);
					break;
				case RorPropShape.FlowerPatch:
					FlowerPatch(builder, random, seed);
					break;
				case RorPropShape.Banner:
					Banner(builder, random, seed);
					keepOrigin = true;
					break;
				case RorPropShape.BrokenBridge:
					BrokenBridge(builder, random, seed);
					break;
				case RorPropShape.RootClump:
					RootClump(builder, random, seed);
					break;
				case RorPropShape.DryBush:
					DryBush(builder, random, seed);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(shape), shape, null);
			}
			builder.Fit(size, keepOrigin);
			return builder.ToMesh(name);
		}

		// 배치가 비우고 겹침을 따지는 지역 발자국. 아치와 뼈대는 발만, 나무는 줄기만
		public static RorFootprint[] Footprints(RorPropShape shape, Vector3 size)
		{
			float spread = Mathf.Max(size.x, size.z) * 0.5f;
			switch (shape)
			{
				case RorPropShape.Arch:
				{
					float leg = size.x * 0.5f - size.z * 0.5f;
					float radius = size.z * ARCH_LEG_FOOTPRINT;
					return new[] { new RorFootprint(new Vector2(-leg, 0f), radius), new RorFootprint(new Vector2(leg, 0f), radius) };
				}
				case RorPropShape.Ribcage:
				{
					float third = size.x / 3f;
					float radius = size.z * 0.5f;
					return new[]
					{
						new RorFootprint(new Vector2(-third, 0f), radius),
						new RorFootprint(Vector2.zero, radius),
						new RorFootprint(new Vector2(third, 0f), radius),
					};
				}
				case RorPropShape.Ring:
					return new[] { new RorFootprint(Vector2.zero, size.z) };
				case RorPropShape.Tree:
				case RorPropShape.DeadTree:
					return new[] { new RorFootprint(Vector2.zero, spread * TRUNK_FOOTPRINT) };
				case RorPropShape.Cactus:
					return new[] { new RorFootprint(Vector2.zero, spread * CACTUS_FOOTPRINT) };
				case RorPropShape.Banner:
					return new[] { new RorFootprint(Vector2.zero, spread * POLE_FOOTPRINT) };
				case RorPropShape.Fence:
				{
					float post = size.x * 0.5f - size.z * 0.5f;
					float radius = Mathf.Max(size.z * 0.5f, MIN_POST_FOOTPRINT);
					return new[] { new RorFootprint(new Vector2(-post, 0f), radius), new RorFootprint(new Vector2(post, 0f), radius) };
				}
				case RorPropShape.BrokenBridge:
				{
					float land = -size.x * 0.5f + size.x * BRIDGE_LAND_SHARE;
					float side = size.z * 0.4f;
					float radius = Mathf.Max(size.z * 0.15f, MIN_POST_FOOTPRINT);
					return new[] { new RorFootprint(new Vector2(land, -side), radius), new RorFootprint(new Vector2(land, side), radius) };
				}
				case RorPropShape.RootClump:
					return new[] { new RorFootprint(new Vector2(-size.x * 0.5f + size.x * ROOT_LAND_SHARE, 0f), size.x * ROOT_LAND_SHARE) };
				default:
					return new[] { new RorFootprint(Vector2.zero, spread) };
			}
		}

		// 가장자리 꼴의 허공 쪽 끝. 지역 xz
		public static Vector2 OverhangTip(Vector3 size) => new(size.x * 0.5f, 0f);

		// 줄기 둘레로 퍼진 수관 반지름. 수관 밑에 땅이 있는지 배치가 확인. 나무가 아니면 0
		public static float CanopyRadius(RorPropShape shape, Vector3 size) => shape switch
		{
			RorPropShape.Tree => Mathf.Max(size.x, size.z) * 0.45f,
			RorPropShape.DeadTree => Mathf.Max(size.x, size.z) * 0.35f,
			_ => 0f,
		};

		private static float Range(Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

		private static float Piecewise(float[] keys, float[] values, float along)
		{
			for (int i = 1; i < keys.Length; i++)
			{
				if (along <= keys[i])
					return Mathf.Lerp(values[i - 1], values[i], Mathf.InverseLerp(keys[i - 1], keys[i], along));
			}
			return values[values.Length - 1];
		}

		// 밑이 잘린 공. y 를 바닥 잘림부터 꼭대기까지 고르게 나눔
		private static float TruncatedSphere(float along, float bottom)
		{
			float height = Mathf.Lerp(bottom, 1f, along);
			return Mathf.Sqrt(Mathf.Max(0f, 1f - height * height));
		}

		// 땅에서 솟은 각진 돌출 바위, 밑이 넓고 윗면이 비뚤며 공 모양 Boulder 보다 면이 거침
		private static void Outcrop(RorMeshBuilder builder, Random random, int seed)
		{
			float[] keys = { 0f, 0.45f, 0.8f, 1f };
			float[] widths = { 1f, 0.92f, 0.62f, 0.34f };
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => Piecewise(keys, widths, along),
				RadiusX = Range(random, 0.85f, 1.1f),
				RadiusZ = Range(random, 0.6f, 0.95f),
				Rings = 4,
				Segments = 6,
				Noise = 0.5f,
				NoiseFrequency = 1.1f,
				TopJitter = 0.35f,
				AngleOffset = Range(random, 0f, Mathf.PI),
				Seed = seed,
			});
		}

		private static void Boulder(RorMeshBuilder builder, Random random, int seed)
		{
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => TruncatedSphere(along, -0.9f),
				RadiusX = Range(random, 0.8f, 1.1f),
				RadiusZ = Range(random, 0.7f, 1f),
				Rings = 6,
				Segments = 8,
				Noise = 0.32f,
				NoiseFrequency = 1.4f,
				AngleOffset = Range(random, 0f, Mathf.PI),
				Seed = seed,
			});
		}

		// 마디 줄이 쌓은 토막처럼 읽히지 않게 고리 수를 적게 둔 한 덩이 돌기둥
		private static void Pillar(RorMeshBuilder builder, Random random, int seed, float damage)
		{
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => along > 0.94f ? 0.86f : 1f - 0.16f * along,
				Height = 4f,
				Rings = 4,
				Segments = 6,
				Noise = 0.12f,
				NoiseFrequency = 1.2f,
				TopJitter = 0.04f + damage * 0.25f,
				AngleOffset = Range(random, 0f, Mathf.PI),
				Seed = seed,
			});
		}

		private static void WallChunk(RorMeshBuilder builder, Random random, int seed)
		{
			builder.Lathe(new RorLatheSpec
			{
				RadiusX = 1f,
				RadiusZ = 0.4f,
				Rings = 3,
				Segments = 4,
				Noise = 0.1f,
				NoiseFrequency = 2f,
				TopJitter = Range(random, 0.25f, 0.45f),
				AngleOffset = Mathf.PI * 0.25f,
				Seed = seed,
			});
		}

		// 띠마다 턱이 나오고 들어가는 사암 첨탑
		private static void Spire(RorMeshBuilder builder, Random random, int seed)
		{
			int bands = random.Next(4, 7);
			float taper = Range(random, 0.45f, 0.65f);
			builder.Lathe(new RorLatheSpec
			{
				Profile = along =>
				{
					float band = along * bands - Mathf.Floor(along * bands);
					float lip = band < 0.2f ? 1.1f : band > 0.85f ? 0.92f : 1f;
					return (1f - taper * along) * lip;
				},
				Height = 4f,
				Rings = bands * 4,
				Segments = 9,
				Noise = 0.14f,
				NoiseFrequency = 1.1f,
				TopJitter = 0.03f,
				AngleOffset = Range(random, 0f, Mathf.PI),
				Seed = seed,
			});
		}

		private static void FloatingRock(RorMeshBuilder builder, Random random, int seed)
		{
			float[] keys = { 0f, 0.15f, 0.5f, 0.8f, 0.92f, 1f };
			float[] radii = { 0f, 0.3f, 0.7f, 0.95f, 1f, 0.8f };
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => Piecewise(keys, radii, along),
				Height = 1.2f,
				Rings = 8,
				Segments = 10,
				Noise = 0.3f,
				NoiseFrequency = 1.6f,
				AngleOffset = Range(random, 0f, Mathf.PI),
				Seed = seed,
			});
		}

		// 기둥 둘 위로 타원 반원. damage 만큼 정수리 옆이 끊김
		private static void Arch(RorMeshBuilder builder, Vector3 proportion, float damage, int seed)
		{
			const int LEG_POINTS = 3;
			const int ARC_POINTS = 14;
			float thickness = proportion.z;
			float half = proportion.x * 0.5f - thickness * 0.5f;
			float legHeight = proportion.y * 0.4f;
			float crown = proportion.y - thickness * 0.5f - legHeight;
			List<Vector3> path = new();
			for (int i = 0; i < LEG_POINTS; i++)
				path.Add(new Vector3(-half, legHeight * i / LEG_POINTS, 0f));
			for (int i = 0; i <= ARC_POINTS; i++)
			{
				float angle = Mathf.PI * (1f - (float)i / ARC_POINTS);
				path.Add(new Vector3(Mathf.Cos(angle) * half, legHeight + Mathf.Sin(angle) * crown, 0f));
			}
			for (int i = LEG_POINTS - 1; i >= 0; i--)
				path.Add(new Vector3(half, legHeight * i / LEG_POINTS, 0f));

			float Radius(float along) => thickness * 0.5f * (1f + 0.4f * Mathf.Max(0f, 1f - Mathf.Min(along, 1f - along) * 5f));
			if (damage <= 0f)
			{
				builder.Tube(path, Radius, 6, 0.16f, 1.2f, seed);
				return;
			}
			int cut = Mathf.RoundToInt(path.Count * 0.56f);
			int gap = Mathf.Max(1, Mathf.RoundToInt(path.Count * 0.3f * damage));
			List<Vector3> left = path.GetRange(0, cut);
			List<Vector3> right = path.GetRange(cut + gap, path.Count - cut - gap);
			float leftShare = (float)(cut - 1) / (path.Count - 1);
			float rightStart = (float)(cut + gap) / (path.Count - 1);
			builder.Tube(left, along => Radius(along * leftShare), 6, 0.16f, 1.2f, seed);
			builder.Tube(right, along => Radius(Mathf.Lerp(rightStart, 1f, along)), 6, 0.16f, 1.2f, seed + 1);
		}

		// 세로로 선 바위 고리. 한쪽이 깨져 틈이 있음
		private static void Ring(RorMeshBuilder builder, Vector3 proportion, float damage, int seed)
		{
			const int POINTS = 36;
			float thickness = proportion.z;
			float radius = proportion.x * 0.5f - thickness * 0.5f;
			float gap = Mathf.Deg2Rad * (25f + damage * 60f);
			float start = Mathf.Deg2Rad * 60f + gap * 0.5f;
			List<Vector3> path = new();
			for (int i = 0; i <= POINTS; i++)
			{
				float angle = start + (Mathf.PI * 2f - gap) * i / POINTS;
				path.Add(new Vector3(Mathf.Cos(angle) * radius, proportion.y * 0.5f + Mathf.Sin(angle) * radius, 0f));
			}
			builder.Tube(path, along => thickness * 0.5f, 7, 0.3f, 2f, seed);
		}

		private static List<Vector3> WanderUp(Random random, int points, float height, float drift)
		{
			List<Vector3> path = new() { Vector3.zero };
			Vector3 point = Vector3.zero;
			for (int i = 1; i < points; i++)
			{
				point += new Vector3(Range(random, -drift, drift), height / (points - 1), Range(random, -drift, drift));
				path.Add(point);
			}
			return path;
		}

		private static List<Vector3> Branch(Random random, Vector3 origin, float reach, float rise)
		{
			float angle = Range(random, 0f, Mathf.PI * 2f);
			Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			List<Vector3> path = new() { origin };
			for (int step = 1; step <= 3; step++)
			{
				Vector3 wobble = new(Range(random, -0.02f, 0.02f), 0f, Range(random, -0.02f, 0.02f));
				path.Add(origin + outward * (reach * step / 3f) + Vector3.up * (rise * step / 3f + 0.02f * step * step) + wobble);
			}
			return path;
		}

		private static void DeadTree(RorMeshBuilder builder, Random random, int seed)
		{
			List<Vector3> trunk = WanderUp(random, 6, 0.65f, 0.04f);
			builder.Tube(trunk, along => Mathf.Lerp(0.07f, 0.02f, along), 5, 0.12f, 6f, seed);
			int branches = random.Next(3, 6);
			for (int i = 0; i < branches; i++)
			{
				List<Vector3> branch = Branch(random, trunk[random.Next(2, trunk.Count)], Range(random, 0.25f, 0.4f), Range(random, 0.15f, 0.3f));
				builder.Tube(branch, along => Mathf.Lerp(0.03f, 0.006f, along), 5, 0.1f, 6f, seed + i + 1);
			}
		}

		// 줄기는 첫 부분, 수관 덩이는 두 번째 부분 (두 번째 재질)
		private static void Tree(RorMeshBuilder builder, Random random, int seed)
		{
			List<Vector3> trunk = WanderUp(random, 5, 0.6f, 0.03f);
			builder.Tube(trunk, along => Mathf.Lerp(0.1f, 0.05f, along), 6, 0.1f, 5f, seed);
			for (int i = 0; i < 3; i++)
			{
				List<Vector3> branch = Branch(random, trunk[random.Next(2, trunk.Count)], Range(random, 0.15f, 0.22f), Range(random, 0.1f, 0.16f));
				builder.Tube(branch, along => Mathf.Lerp(0.04f, 0.015f, along), 5, 0.08f, 5f, seed + i + 1);
			}
			builder.BeginSubmesh();
			Vector3 top = trunk[trunk.Count - 1];
			CanopyBlob(builder, top + Vector3.up * 0.08f, 0.3f, seed + 10);
			int blobs = random.Next(4, 6);
			for (int i = 0; i < blobs; i++)
			{
				float angle = Mathf.PI * 2f * i / blobs + Range(random, -0.4f, 0.4f);
				Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range(random, 0.2f, 0.28f) + Vector3.up * Range(random, -0.08f, 0.02f);
				CanopyBlob(builder, top + offset, Range(random, 0.18f, 0.25f), seed + 11 + i);
			}
		}

		private static void CanopyBlob(RorMeshBuilder builder, Vector3 center, float radius, int seed)
		{
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => TruncatedSphere(along, -1f),
				Offset = center - Vector3.up * radius,
				Height = radius * 2f,
				RadiusX = radius,
				RadiusZ = radius,
				Rings = 5,
				Segments = 8,
				Noise = 0.22f,
				NoiseFrequency = 4f,
				AngleOffset = seed * 0.37f,
				Seed = seed,
			});
		}

		// 납작한 돌 너덧 개를 틈 없이 겹쳐 쌓은 돌탑
		private static void Cairn(RorMeshBuilder builder, Random random, int seed)
		{
			const float STACK_STEP = 0.6f;
			int stones = random.Next(4, 6);
			float bottom = 0f;
			for (int i = 0; i < stones; i++)
			{
				float height = Range(random, 0.2f, 0.28f);
				float radius = 0.5f * (1f - 0.14f * i);
				builder.Lathe(new RorLatheSpec
				{
					Profile = along => TruncatedSphere(along, -1f),
					Offset = new Vector3(Range(random, -0.03f, 0.03f), bottom, Range(random, -0.03f, 0.03f)),
					Height = height,
					RadiusX = radius,
					RadiusZ = radius * Range(random, 0.8f, 1f),
					Rings = 4,
					Segments = 7,
					Noise = 0.2f,
					NoiseFrequency = 3f,
					AngleOffset = Range(random, 0f, Mathf.PI),
					Seed = seed + i,
				});
				bottom += height * STACK_STEP;
			}
		}

		private static void Cactus(RorMeshBuilder builder, Random random, int seed)
		{
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => along < 0.9f ? 1f : Mathf.Max(0.3f, Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((along - 0.9f) / 0.1f, 2f)))),
				RadiusX = 0.12f,
				RadiusZ = 0.12f,
				Rings = 8,
				Segments = 20,
				Flutes = 10,
				FluteDepth = 0.15f,
				Noise = 0.03f,
				Seed = seed,
			});
			int arms = random.Next(1, 3);
			float firstAngle = Range(random, 0f, Mathf.PI * 2f);
			for (int i = 0; i < arms; i++)
			{
				float angle = firstAngle + Mathf.PI * i + Range(random, -0.3f, 0.3f);
				Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				float elbow = Range(random, 0.35f, 0.55f);
				Vector3[] path =
				{
					outward * 0.08f + Vector3.up * elbow,
					outward * 0.24f + Vector3.up * (elbow + 0.02f),
					outward * 0.3f + Vector3.up * (elbow + 0.1f),
					outward * 0.3f + Vector3.up * (elbow + Range(random, 0.25f, 0.35f)),
				};
				builder.Tube(path, along => Mathf.Lerp(0.075f, 0.062f, along), 8, 0.03f, 4f, seed + i + 1);
			}
		}

		// 배 불룩한 도기 항아리. damage 만큼 입이 깨짐
		private static void Jar(RorMeshBuilder builder, int seed, float damage)
		{
			float[] keys = { 0f, 0.06f, 0.25f, 0.45f, 0.65f, 0.8f, 0.88f, 0.94f, 1f };
			float[] radii = { 0.5f, 0.58f, 0.88f, 1f, 0.85f, 0.48f, 0.42f, 0.55f, 0.5f };
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => Piecewise(keys, radii, along),
				Height = 1.3f,
				Rings = 16,
				Segments = 14,
				Noise = 0.02f,
				TopJitter = damage * 0.2f,
				Seed = seed,
			});
		}

		// 모래에 반쯤 묻힌 거대한 갈비뼈. 등뼈는 x 축, 갈비는 z 축으로 걸침
		private static void Ribcage(RorMeshBuilder builder, Random random, Vector3 proportion, int seed)
		{
			const int SPINE_POINTS = 10;
			const int RIB_POINTS = 9;
			float length = proportion.x;
			float span = proportion.z * 0.5f;
			List<Vector3> spine = new();
			for (int i = 0; i < SPINE_POINTS; i++)
			{
				float along = (float)i / (SPINE_POINTS - 1);
				spine.Add(new Vector3((along - 0.5f) * length, 0.06f + 0.06f * Mathf.Sin(along * Mathf.PI), 0f));
			}
			builder.Tube(spine, along => 0.06f, 6, 0.1f, 3f, seed);

			int ribs = random.Next(5, 7);
			for (int ribIndex = 0; ribIndex < ribs; ribIndex++)
			{
				float across = (ribIndex + 0.5f) / ribs - 0.5f;
				float ribX = across * length * 0.85f;
				float rise = 1f - 0.5f * Mathf.Pow(across * 2f, 2f);
				float lean = Range(random, -0.05f, 0.05f);
				float end = Range(random, 0.12f, 0.3f);
				List<Vector3> rib = new();
				for (int i = 0; i < RIB_POINTS; i++)
				{
					float angle = Mathf.PI * Mathf.Lerp(1f, end, (float)i / (RIB_POINTS - 1));
					float height = Mathf.Sin(angle) * rise;
					rib.Add(new Vector3(ribX + lean * height, height, Mathf.Cos(angle) * span));
				}
				builder.Tube(rib, along => Mathf.Lerp(0.07f, 0.03f, along), 5, 0.1f, 3f, seed + ribIndex + 1);
			}
		}

		// 바깥으로 기운 잎 아홉 장. 양면
		private static void GrassTuft(RorMeshBuilder builder, Random random)
		{
			const int BLADES = 9;
			const float BLADE_WIDTH = 0.06f;
			for (int i = 0; i < BLADES; i++)
			{
				float angle = Range(random, 0f, Mathf.PI * 2f);
				Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				Vector3 side = new(-outward.z, 0f, outward.x);
				Vector3 root = outward * Range(random, 0f, 0.15f);
				float height = Range(random, 0.6f, 1f);
				Vector3 tip = root + outward * (0.25f * height) + Vector3.up * height;
				builder.Triangle(root - side * BLADE_WIDTH, tip, root + side * BLADE_WIDTH, true);
			}
		}

		private static Vector2 InsideDisc(Random random, float radius)
		{
			float angle = Range(random, 0f, Mathf.PI * 2f);
			float distance = Mathf.Sqrt((float)random.NextDouble()) * radius;
			return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
		}

		// 수관 덩이 여럿을 낮게 뭉친 덤불. 공 하나가 아니라 울퉁불퉁한 윤곽
		private static void Bush(RorMeshBuilder builder, Random random, int seed)
		{
			CanopyBlob(builder, new Vector3(0f, 0.36f, 0f), 0.38f, seed);
			int blobs = random.Next(4, 7);
			float firstAngle = Range(random, 0f, Mathf.PI * 2f);
			for (int i = 0; i < blobs; i++)
			{
				float angle = firstAngle + Mathf.PI * 2f * i / blobs + Range(random, -0.35f, 0.35f);
				float radius = Range(random, 0.2f, 0.3f);
				Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range(random, 0.3f, 0.42f);
				CanopyBlob(builder, offset + Vector3.up * (radius * Range(random, 0.7f, 1.1f)), radius, seed + 1 + i);
			}
		}

		// 말뚝 둘과 가로대 둘인 울타리 한 칸. 가끔 아래 가로대가 처짐
		private static void Fence(RorMeshBuilder builder, Random random)
		{
			const float POST_HALF = 0.05f;
			const float RAIL_HALF_LENGTH = 0.52f;
			const float RAIL_HALF_HEIGHT = 0.035f;
			const float RAIL_HALF_DEPTH = 0.025f;
			const float SAG_CHANCE = 0.3f;
			const float SAG_DEGREES = 14f;
			for (int i = -1; i <= 1; i += 2)
			{
				float height = Range(random, 0.92f, 1f);
				Quaternion lean = Quaternion.Euler(Range(random, -4f, 4f), 0f, Range(random, -4f, 4f));
				builder.Box(new Vector3(i * 0.5f, height * 0.5f, 0f), new Vector3(POST_HALF, height * 0.5f, POST_HALF), lean);
			}
			bool sagging = random.NextDouble() < SAG_CHANCE;
			float[] rails = { 0.42f, 0.78f };
			for (int i = 0; i < rails.Length; i++)
			{
				float droop = sagging && i == 0 ? SAG_DEGREES : Range(random, -2f, 2f);
				builder.Box(new Vector3(0f, rails[i], POST_HALF + RAIL_HALF_DEPTH), new Vector3(RAIL_HALF_LENGTH, RAIL_HALF_HEIGHT, RAIL_HALF_DEPTH), Quaternion.Euler(0f, 0f, droop));
			}
		}

		// 잎 몇 장 위로 작은 꽃송이 여럿. 꽃송이는 두 번째 부분 (두 번째 재질)
		private static void FlowerPatch(RorMeshBuilder builder, Random random, int seed)
		{
			const int LEAVES = 7;
			const float LEAF_WIDTH = 0.07f;
			const float STEM_WIDTH = 0.015f;
			const float SPREAD = 0.45f;
			int heads = random.Next(6, 10);
			List<Vector3> roots = new();
			List<Vector3> tips = new();
			for (int i = 0; i < heads; i++)
			{
				Vector2 spot = InsideDisc(random, SPREAD);
				Vector3 root = new(spot.x, 0f, spot.y);
				roots.Add(root);
				tips.Add(root + new Vector3(Range(random, -0.04f, 0.04f), Range(random, 0.45f, 0.8f), Range(random, -0.04f, 0.04f)));
			}
			for (int i = 0; i < LEAVES; i++)
			{
				float angle = Range(random, 0f, Mathf.PI * 2f);
				Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				Vector3 side = new(-outward.z, 0f, outward.x);
				Vector2 spot = InsideDisc(random, SPREAD);
				Vector3 root = new(spot.x, 0f, spot.y);
				Vector3 tip = root + outward * 0.12f + Vector3.up * Range(random, 0.25f, 0.45f);
				builder.Triangle(root - side * LEAF_WIDTH, tip, root + side * LEAF_WIDTH, true);
			}
			for (int i = 0; i < heads; i++)
				builder.Triangle(roots[i] - Vector3.right * STEM_WIDTH, tips[i], roots[i] + Vector3.right * STEM_WIDTH, true);
			builder.BeginSubmesh();
			for (int i = 0; i < heads; i++)
				CanopyBlob(builder, tips[i], Range(random, 0.07f, 0.11f), seed + 20 + i);
		}

		// 장대와 가로대에 걸린 해진 천. 천은 두 번째 부분 (두 번째 재질), 양면
		private static void Banner(RorMeshBuilder builder, Random random, int seed)
		{
			const int COLUMNS = 4;
			const int ROWS = 4;
			const float CLOTH_WIDTH = 0.3f;
			const float CLOTH_TOP = 0.92f;
			const float CLOTH_LENGTH = 0.5f;
			const float WAVE = 0.025f;
			builder.Tube(new[] { Vector3.zero, new Vector3(0.01f, 0.5f, 0f), Vector3.up }, along => Mathf.Lerp(0.022f, 0.016f, along), 6, 0.08f, 6f, seed);
			builder.Tube(new[] { new Vector3(0f, CLOTH_TOP, 0f), new Vector3(CLOTH_WIDTH + 0.03f, CLOTH_TOP - 0.01f, 0f) }, along => 0.012f, 5, 0.05f, 6f, seed + 1);
			builder.BeginSubmesh();
			float[] lengths = new float[COLUMNS + 1];
			for (int column = 0; column <= COLUMNS; column++)
				lengths[column] = CLOTH_LENGTH * Range(random, 0.65f, 1f);
			float phase = Range(random, 0f, Mathf.PI * 2f);
			Vector3 Point(int column, int row) => new(
				0.02f + CLOTH_WIDTH * column / COLUMNS,
				CLOTH_TOP - 0.02f - lengths[column] * row / ROWS,
				Mathf.Sin(column * 1.3f + row * 0.9f + phase) * WAVE * row / ROWS);
			for (int column = 0; column < COLUMNS; column++)
			{
				for (int row = 0; row < ROWS; row++)
				{
					builder.Triangle(Point(column, row), Point(column + 1, row), Point(column + 1, row + 1), true);
					builder.Triangle(Point(column, row), Point(column + 1, row + 1), Point(column, row + 1), true);
				}
			}
		}

		// 섬 끝 말뚝 둘에서 허공으로 뻗다 끊긴 판자 다리. 지역 -x 끝이 땅, 판자는 끝으로 갈수록 처지고 빠짐
		private static void BrokenBridge(RorMeshBuilder builder, Random random, int seed)
		{
			const int PLANKS = 11;
			const int MISSING_PLANK = 8;
			const int BROKEN_FROM = 7;
			const float PLANK_STEP = 0.088f;
			const float DECK_HEIGHT = 0.25f;
			const float DECK_HALF_WIDTH = 0.34f;
			const float POST_X = 0.05f;
			const float POST_Z = 0.4f;
			const float SAG = 0.12f;
			const float ROPE_RADIUS = 0.01f;
			float Deck(float x) => DECK_HEIGHT - SAG * x * x;
			float SlopeDegrees(float x) => Mathf.Atan(-2f * SAG * x) * Mathf.Rad2Deg;

			for (int i = -1; i <= 1; i += 2)
				builder.Box(new Vector3(POST_X, 0.5f, i * POST_Z), new Vector3(0.035f, 0.5f, 0.035f), Quaternion.Euler(Range(random, -3f, 3f), 0f, Range(random, -3f, 3f)));
			builder.Box(new Vector3(0.36f, Deck(0.36f) - 0.04f, -0.28f), new Vector3(0.34f, 0.018f, 0.02f), Quaternion.Euler(0f, 0f, SlopeDegrees(0.36f)));
			builder.Box(new Vector3(0.27f, Deck(0.27f) - 0.04f, 0.28f), new Vector3(0.25f, 0.018f, 0.02f), Quaternion.Euler(0f, 0f, SlopeDegrees(0.27f)));

			for (int i = 0; i < PLANKS; i++)
			{
				if (i == MISSING_PLANK)
					continue;
				float x = 0.06f + i * PLANK_STEP;
				bool broken = i >= BROKEN_FROM;
				float halfWidth = broken ? Range(random, 0.12f, 0.28f) : DECK_HALF_WIDTH;
				float shift = broken ? Range(random, -1f, 1f) * (DECK_HALF_WIDTH - halfWidth) : 0f;
				float roll = broken ? Range(random, -12f, 12f) : Range(random, -2f, 2f);
				Quaternion rotation = Quaternion.Euler(roll, Range(random, -4f, 4f), SlopeDegrees(x));
				builder.Box(new Vector3(x, Deck(x), shift), new Vector3(0.036f, 0.016f, halfWidth), rotation);
			}

			for (int i = -1; i <= 1; i += 2)
			{
				float end = i < 0 ? 0.6f : 0.82f;
				Vector3[] rope =
				{
					new(POST_X, 0.98f, i * POST_Z),
					new(Mathf.Lerp(POST_X, end, 0.35f), 0.74f, i * 0.38f),
					new(Mathf.Lerp(POST_X, end, 0.7f), 0.6f, i * 0.37f),
					new(end, 0.56f, i * 0.36f),
					new(end + 0.02f, 0.56f - Range(random, 0.25f, 0.4f), i * 0.35f),
				};
				builder.Tube(rope, along => ROPE_RADIUS, 5, 0.1f, 6f, seed + 2 + i);
			}
		}

		// 섬 끝에서 늘어진 뿌리 다발. 꼭대기 덩이가 섬 끝에 걸리고 뿌리는 허공 쪽 아래로
		private static void RootClump(RorMeshBuilder builder, Random random, int seed)
		{
			const int ROOT_POINTS = 6;
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => TruncatedSphere(along, -0.6f),
				Offset = new Vector3(0.12f, 0.86f, 0f),
				Height = 0.14f,
				RadiusX = 0.14f,
				RadiusZ = 0.2f,
				Rings = 4,
				Segments = 8,
				Noise = 0.25f,
				NoiseFrequency = 4f,
				Seed = seed,
			});
			int roots = random.Next(6, 9);
			for (int i = 0; i < roots; i++)
			{
				Vector3 start = new(Range(random, 0.08f, 0.2f), 0.9f, Range(random, -0.2f, 0.2f));
				float reach = Range(random, 0.25f, 0.85f);
				float drop = i == 0 ? 0.9f : Range(random, 0.4f, 0.85f);
				float sway = Range(random, -0.12f, 0.12f);
				List<Vector3> path = new() { start };
				for (int step = 1; step < ROOT_POINTS; step++)
				{
					float along = (float)step / (ROOT_POINTS - 1);
					float outward = 1f - (1f - along) * (1f - along);
					path.Add(start + new Vector3(reach * outward, -drop * Mathf.Pow(along, 1.4f), sway * along + Range(random, -0.02f, 0.02f)));
				}
				builder.Tube(path, along => Mathf.Lerp(0.035f, 0.006f, along), 5, 0.15f, 5f, seed + 1 + i);
			}
		}

		// 밑동에서 사방으로 뻗은 마른 잔가지 덤불
		private static void DryBush(RorMeshBuilder builder, Random random, int seed)
		{
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => TruncatedSphere(along, -0.3f),
				Height = 0.12f,
				RadiusX = 0.12f,
				RadiusZ = 0.12f,
				Rings = 3,
				Segments = 6,
				Noise = 0.2f,
				NoiseFrequency = 4f,
				Seed = seed,
			});
			int twigs = random.Next(9, 14);
			for (int i = 0; i < twigs; i++)
			{
				float angle = Mathf.PI * 2f * i / twigs + Range(random, -0.3f, 0.3f);
				Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				float length = Range(random, 0.6f, 1f);
				float lift = Range(random, 0.35f, 1f);
				Vector3 origin = Vector3.up * 0.06f;
				Vector3 middle = origin + outward * (0.22f * length) + Vector3.up * (0.3f * lift * length);
				Vector3 tip = origin + outward * (0.5f * length) + Vector3.up * (0.55f * lift * length);
				builder.Tube(new[] { origin, middle, tip }, along => Mathf.Lerp(0.025f, 0.004f, along), 4, 0.1f, 6f, seed + 1 + i);
				if (random.NextDouble() < 0.5)
				{
					Vector3 fork = middle + Quaternion.Euler(0f, Range(random, -50f, 50f), 0f) * outward * (0.18f * length) + Vector3.up * (0.2f * length);
					builder.Tube(new[] { middle, fork }, along => Mathf.Lerp(0.012f, 0.003f, along), 4, 0.1f, 6f, seed + 40 + i);
				}
			}
		}
	}
}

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
				default:
					return new[] { new RorFootprint(Vector2.zero, spread) };
			}
		}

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

		private static void Pillar(RorMeshBuilder builder, Random random, int seed, float damage)
		{
			builder.Lathe(new RorLatheSpec
			{
				Profile = along => along > 0.94f ? 0.86f : 1f - 0.16f * along,
				Height = 4f,
				Rings = 7,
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

		// 납작한 돌 너덧 개를 쌓은 돌탑
		private static void Cairn(RorMeshBuilder builder, Random random, int seed)
		{
			int stones = random.Next(4, 6);
			float bottom = 0f;
			for (int i = 0; i < stones; i++)
			{
				float height = Range(random, 0.2f, 0.28f);
				float radius = 0.5f * (1f - 0.14f * i);
				builder.Lathe(new RorLatheSpec
				{
					Profile = along => TruncatedSphere(along, -1f),
					Offset = new Vector3(Range(random, -0.05f, 0.05f), bottom, Range(random, -0.05f, 0.05f)),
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
				bottom += height * 0.72f;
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
	}
}

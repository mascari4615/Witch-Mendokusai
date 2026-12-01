using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private const float SOUTH = -45f;
		private const float NORTH = 65f;
		private const float RIDGE_START = -33f;
		private const float RIDGE_END = 57f;

		private readonly struct RidgeSection
		{
			internal readonly float Z, Center, Radius, Height;

			internal RidgeSection(float z, float center, float radius, float height)
			{
				Z = z;
				Center = center;
				Radius = radius;
				Height = height;
			}
		}

		private static readonly RidgeSection[] RidgeSections =
		{
			new(-33, -25, 5.6f, 0), new(-28, -24, 6.7f, 1.15f),
			new(-20, -23, 7.6f, 3.25f), new(-12, -22, 7.7f, 5.15f),
			new(-4, -17, 8.5f, 7.00f), new(5, -8.5f, 10.0f, 8.25f),
			new(14, -3, 12.4f, 8.95f), new(24, -1, 12.6f, 9.40f),
			new(32, -1, 11.2f, 9.10f), new(39, 7, 8.6f, 7.75f),
			new(46, 12, 6.3f, 5.10f), new(53, 14, 5.1f, 2.75f),
			new(57, 13, 4.3f, 0)
		};

		private static readonly Vector2[] Watercourse =
		{
			new(-8.8f, 22), new(-7.5f, 15), new(-7.2f, 8), new(-6.2f, 3),
			new(-3.4f, 0), new(2.4f, -0.7f), new(9.4f, 1), new(15.1f, 4), new(21.7f, 7)
		};

		private static float Ease(float t)
		{
			t = Mathf.Clamp01(t);
			return t * t * (3f - 2f * t);
		}

		private static float WestLip(float z) =>
			19f + 4.9f * Mathf.Sin(z * 0.061f + 0.48f) + 1.5f * Mathf.Sin(z * 0.157f - 0.6f);

		private static float EastLip(float z) =>
			WestLip(z) + 10.1f + 2.5f * Mathf.Sin(z * 0.081f + 1.5f) + 1.35f * Mathf.Cos(z * 0.17f);

		private static float OuterWest(float z) => -47f + 5f * Mathf.Sin(z * 0.067f + 1.36f) + 2f * Mathf.Cos(z * 0.181f);
		private static float OuterEast(float z) => 57f + 5.3f * Mathf.Cos(z * 0.092f - 0.67f);

		private static float LandHeight(float x, float z)
		{
			float valley = Mathf.Sin(z * 0.074f) * 0.72f + Mathf.Sin(x * 0.102f) * 0.40f
				+ Mathf.Sin((x + z) * 0.074f) * 0.48f;
			float westHill = 3.1f * Ease((-x - 13f) / 24f)
				* (0.63f + Mathf.Sin(z * 0.104f + 0.8f) * 0.31f);
			float eastHill = 3.3f * Ease((x - 22f) / 21f)
				* (0.69f + Mathf.Cos(z * 0.088f - 0.3f) * 0.28f);
			float shelves = 1.3f * Ease((z - 20f) / 15f) - 0.48f * Ease((-z - 7f) / 9f);
			float rough = Mathf.PerlinNoise(x * 0.12f + 10f, z * 0.12f + 39f)
				- Mathf.PerlinNoise(10f, 39f);
			float wet = 1f - Ease((DistanceTo(Watercourse, new Vector2(x, z)) - 0.37f) / 2.4f);
			float waterGrade = -0.15f - 0.022f * (x + 7) + 0.018f * (z - 5);
			float bank = valley + westHill + eastHill + shelves + rough * 0.69f;
			return Mathf.Lerp(bank, waterGrade, wet * 0.43f) + 0.018f;
		}

		private static Vector3 Ground(float x, float z) => new(x, LandHeight(x, z), z);

		private static Vector3 BankPoint(bool east, float across, float along)
		{
			float endWeight = 1f - Ease(Mathf.Min(along, 1f - along) * 7f);
			float z = Mathf.Lerp(SOUTH, NORTH, along) + endWeight *
				(Mathf.Sin(across * 7.6f + along * 2.7f) * 4.8f + Mathf.Sin(across * 16.8f + along * 8f) * 1.5f);
			float x = east
				? Mathf.Lerp(EastLip(z), OuterEast(z), across)
				: Mathf.Lerp(OuterWest(z), WestLip(z), across);
			return Ground(x, z);
		}

		private static Vector3 RidgePoint(float z, float across)
		{
			int i = 1;
			while (i < RidgeSections.Length - 1 && z > RidgeSections[i].Z)
				i++;
			RidgeSection a = RidgeSections[i - 1];
			RidgeSection b = RidgeSections[i];
			float t = Mathf.InverseLerp(a.Z, b.Z, z);
			float center = Mathf.Lerp(a.Center, b.Center, Ease(t)) + 0.45f * Mathf.Sin(z * 0.22f);
			float width = Mathf.Lerp(a.Radius, b.Radius, Ease(t)) + 0.62f * Mathf.Sin(z * 0.41f - 0.7f);
			float side = across * 2 - 1;
			float x = center + side * width + side * side * 0.65f * Mathf.Sin(z * 0.31f + side);
			float height = Mathf.Lerp(a.Height, b.Height, t);
			float end = Ease((z - RIDGE_START) / 7f) * Ease((RIDGE_END - z) / 7f);
			float crest = 0.56f * Mathf.Sin(side * 2.15f + z * 0.098f)
				+ 0.46f * Mathf.Sin(z * 0.27f + side * 1.2f) - side * side * 0.73f;
			float y = Mathf.Lerp(LandHeight(x, z) - 0.08f, height + crest, end);
			return new Vector3(x, y, z);
		}

		private static Vector3 RidgeCeiling(float z, float across)
		{
			Vector3 cap = RidgePoint(z, across);
			float open = Ease((z + 1f) / 10f) * Ease((39f - z) / 10f);
			float grooves = Mathf.Sin(z * 0.64f + across * 10.8f) * 0.28f + Mathf.Sin(across * 5) * 0.5f;
			float ceiling = Mathf.Min(cap.y - 0.39f, 5.7f + grooves - 0.75f * Mathf.Abs(across * 2f - 1f));
			float y = Mathf.Lerp(LandHeight(cap.x, z) - 0.68f, ceiling, open);
			return new Vector3(cap.x + (0.5f - across) * 1.5f * open, y, z);
		}

		private static void BuildLand(Transform geometry, Transform art, Material terrain)
		{
			var banks = new SurfaceMesh();
			var cliffs = new SurfaceMesh();
			foreach (bool east in new[] { false, true })
			{
				AddGrid(banks, (u, v) => BankPoint(east, u, v), east ? 30 : 60, 92, Vector3.up);
				AddEscarpment(cliffs, t => BankPoint(east, 0, t), 92, Vector3.left, east);
				AddEscarpment(cliffs, t => BankPoint(east, 1, t), 92, Vector3.right, !east);
				AddEscarpment(cliffs, t => BankPoint(east, t, 0), east ? 30 : 60, Vector3.back, false);
				AddEscarpment(cliffs, t => BankPoint(east, t, 1), east ? 30 : 60, Vector3.forward, false);
			}
			BakeMesh(geometry, "Two weathered banks", "Banks", banks, terrain, solid: true, cameraLift: true);
			BakeMesh(geometry, "Fractured ravine walls", "Cliffs", cliffs, terrain, solid: true);

			var ridge = new SurfaceMesh();
			var vault = new SurfaceMesh();
			float Z(float t) => Mathf.Lerp(RIDGE_START, RIDGE_END, t);
			AddGrid(ridge, (u, v) => RidgePoint(Z(v), u), 20, 70, Vector3.up);
			AddGrid(vault, (u, v) => RidgeCeiling(Z(v), u), 20, 70, Vector3.down);
			for (int side = 0; side < 2; side++)
			{
				float across = side;
				Vector3 outwards = side == 0 ? Vector3.left : Vector3.right;
				Vector3 RockSide(float z, float t)
				{
					Vector3 p = Vector3.Lerp(RidgePoint(z, across), RidgeCeiling(z, across), t);
					float fault = Mathf.Sin(z * 0.66f + side + t * 6.4f) + Mathf.Sin(z * 1.3f + side);
					return p + outwards * Mathf.Sin(t * Mathf.PI) * (0.63f + fault * 0.47f);
				}
				AddGrid(vault, (u, v) => RockSide(Z(v), u), 5, 70, outwards);
			}
			BakeMesh(geometry, "Traversable rock crown", "RidgeTop", ridge, terrain, solid: true);
			BakeMesh(geometry, "Natural vault and ridge faces", "GateMasonry", vault, terrain, solid: true);

			var country = new SurfaceMesh();
			AddGrid(country, (u, v) =>
			{
				float x = Mathf.Lerp(-150, 160, u);
				float z = Mathf.Lerp(-142, 159, v);
				float canyon = (WestLip(z) + EastLip(z)) * 0.5f;
				float wall = Ease((Mathf.Abs(x - canyon) - 16) / 58);
				float northShelf = Ease((z - 68) / 25);
				float southShelf = Ease((-z - 46) / 24);
				float countryNoise = Mathf.PerlinNoise(x * 0.022f + 7, z * 0.024f + 18);
				float folds = Mathf.PerlinNoise(x * 0.060f + 16, z * 0.068f + 31);
				float height = -55f + wall * (24f + countryNoise * 24f) + (northShelf + southShelf) * (7f + folds * 13f);
				return new Vector3(x, height, z);
			}, 55, 53, Vector3.up);
			BakeMesh(art, "Mountain folds beyond the playable rim", "Ridges", country, terrain);
		}

		private static void AddGrid(SurfaceMesh mesh, Func<float, float, Vector3> sample,
			int columns, int rows, Vector3 normal)
		{
			for (int j = 0; j < rows; j++)
			{
				float v0 = j / (float)rows;
				float v1 = (j + 1) / (float)rows;
				for (int i = 0; i < columns; i++)
				{
					float u0 = i / (float)columns;
					float u1 = (i + 1) / (float)columns;
					mesh.Quad(sample(u0, v0), sample(u0, v1), sample(u1, v1), sample(u1, v0), normal);
				}
			}
		}

		private static void AddEscarpment(SurfaceMesh mesh, Func<float, Vector3> rim, int span,
			Vector3 outside, bool innerWall)
		{
			Vector3 alongEdge = Mathf.Abs(outside.x) > 0.5f ? Vector3.forward : Vector3.right;
			Vector3 Profile(float t, float along)
			{
				Vector3 p = rim(along);
				float bentCorner = 1f - Ease(Mathf.Min(along, 1f - along) * 8f);
				Vector3 face = (outside + alongEdge * Mathf.Sign(along - 0.5f) * bentCorner).normalized;
				float seam = Mathf.Sin(p.x * 0.48f + p.z * 0.35f + 10 * t) * 0.52f
					+ Mathf.Sin(p.x * 0.20f - p.z * 0.18f + 16 * t) * 0.92f;
				float fault = Mathf.Sin(Mathf.PI * t) * (seam + Mathf.Sin(t * 17f + (p.x + p.z) * 0.1f) * 0.63f);
				float depthNoise = Mathf.PerlinNoise(p.x * 0.08f + 13, p.z * 0.09f + 28);
				float skirt = innerWall ? -1.7f : 12.4f * Ease(t) * (0.75f + depthNoise * 0.6f);
				float drop = (innerWall ? 29f : 43f) + (depthNoise - 0.5f) * 5f;
				return p + Vector3.down * (t * drop) + face * (fault + skirt);
			}

			AddGrid(mesh, (u, v) => Profile(v, u), span, 10, outside);
		}
	}
}

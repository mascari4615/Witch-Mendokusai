#if UNITY_EDITOR
using System;
using UnityEngine;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private static float RiverCenter(float x) => 80f + 14f * Mathf.Sin(x * .037f + .3f) + .11f * x;

		private static float TrailCenter(float z) => LabForestWalk.TrailX(z) + (Noise(6f, z * .14f) - .5f) * .68f;

		private static float TrailHalfWidth(float z, float side)
		{
			float group = Noise(3.9f + side * 3f, z * .15f);
			float edge = Noise(8.2f + side * 4f, z * 1.35f);
			return 1.16f + .49f * group + .22f * edge;
		}

		private static float Height(float x, float z)
		{
			float shelf = 14.1f + .45f * Mathf.Sin(z * .19f) + .7f * (Noise(x * .09f, z * .08f) - .5f);
			float road = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.8f, 13f, Mathf.Abs(x - LabForestWalk.TrailX(z))));
			shelf += road * (Noise(x * .064f, z * .089f) * 4.5f - 1.9f);
			float waterway = z - RiverCenter(x);
			float leftHill = 13f * Mathf.Exp(-Mathf.Pow((x + 32f) / 22f, 2f) - Mathf.Pow((z - 47f) / 27f, 2f));
			float rightHill = 11f * Mathf.Exp(-Mathf.Pow((x - 41f) / 27f, 2f) - Mathf.Pow((z - 57f) / 24f, 2f));
			float descent = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(36f, RiverCenter(x) - 6f, z));
			float valley = Mathf.Lerp(shelf + leftHill + rightHill, -3.4f, descent);
			float bank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 19f, Mathf.Abs(waterway)));
			float farBank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 37f, waterway));
			float farSlope = farBank * (19f + 10f * Noise(x * .031f, z * .052f) + 6f * Mathf.Sin(x * .053f));
			farSlope *= 1f - Mathf.SmoothStep(0f, .48f, Mathf.InverseLerp(110f, 152f, z));
			return valley + farSlope + bank * (Noise(x * .25f, z * .21f) - .5f) * road * 1.25f;
		}

		private const int LandColumns = 241;
		private const int LandRows = 224;
		private const float LandMinX = -126f;
		private const float LandMaxX = 126f;
		private const float LandMinZ = -26f;
		private const float LandMaxZ = 157f;

		private static Geometry Land() => Grid(LandColumns, LandRows, LandMinX, LandMaxX, LandMinZ, LandMaxZ,
			(x, z) =>
			{
				float h = Height(x, z);
				float river = Mathf.Abs(z - RiverCenter(x));
				float speckle = Noise(x * .24f, z * .23f);
				float patch = Noise(x * .052f, z * .066f);
				float slope = Mathf.Abs(Height(x, z + .65f) - h) + Mathf.Abs(Height(x + .65f, z) - h);
				Color32 color = Color32.Lerp(RGB(52, 95, 66), RGB(134, 166, 91), Mathf.Clamp01(patch * .83f + speckle * .39f - .14f));
				float trailBand = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11f, 19f, Mathf.Abs(x - LabForestWalk.TrailX(z)))))
					* (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(43f, 51f, z)));
				Color32 turf = Color32.Lerp(RGB(56, 97, 46), RGB(105, 142, 76), Mathf.Clamp01(patch * .72f + speckle * .29f));
				color = Color32.Lerp(color, turf, trailBand * .92f);
				color = Color32.Lerp(color, RGB(112, 125, 104), Mathf.SmoothStep(0f, .76f, slope));
				color = Color32.Lerp(RGB(146, 137, 113), color, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 10f, river)));
				// Alpha masks the local grass bed in the terrain material.
				color.a = (byte)Mathf.RoundToInt(255f * (1f - trailBand));
				return (h, color);
			}, 2.8f);

		private static float LandHeight(Geometry land, float x, float z)
		{
			float u = Mathf.InverseLerp(LandMinX, LandMaxX, x) * (LandColumns - 1);
			float v = Mathf.InverseLerp(LandMinZ, LandMaxZ, z) * (LandRows - 1);
			int col = Mathf.Min((int)u, LandColumns - 2);
			int row = Mathf.Min((int)v, LandRows - 2);
			int a = row * LandColumns + col;
			float tx = u - col;
			float tz = v - row;
			float right = land.VertexHeight(a + 1);
			float forward = land.VertexHeight(a + LandColumns);
			// ConnectGrid shares the right-to-forward diagonal between the two triangles.
			if (tx + tz <= 1f)
			{
				float origin = land.VertexHeight(a);
				return origin + (right - origin) * tx + (forward - origin) * tz;
			}
			float opposite = land.VertexHeight(a + LandColumns + 1);
			return opposite + (forward - opposite) * (1f - tx) + (right - opposite) * (1f - tz);
		}

		private static Geometry Trail()
		{
			const int rows = 181;
			const int columns = 13;
			Geometry geometry = new Geometry();
			for (int row = 0; row < rows; ++row)
			{
				float z = Mathf.Lerp(-12f, 42.1f, row / (float)(rows - 1));
				float center = TrailCenter(z);
				for (int col = 0; col < columns; ++col)
				{
					float side = 2f * col / (columns - 1) - 1f;
					float x = center + side * TrailHalfWidth(z, Mathf.Sign(side));
					float h = Height(x, z) + .032f;
					float grain = Noise(x * .91f, z * .64f);
					float damp = Noise(x * 1.63f, z * .52f);
					Color32 dirt = Color32.Lerp(RGB(153, 113, 77), RGB(201, 159, 113), grain * .65f + damp * .35f);
					Color32 fringe = Color32.Lerp(RGB(61, 98, 54), RGB(100, 127, 69), Noise(x * .31f, z * .44f));
					float brokenEdge = Mathf.Abs(side) + (Noise(x * 1.6f, z * 1.8f) - .5f) * .46f;
					float verge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, .99f, brokenEdge));
					Color32 color = Color32.Lerp(dirt, fringe, verge);
					geometry.Add(new Vector3(x, h, z), color, new Vector2(x, z) / 2.25f);
				}
			}
			ConnectGrid(geometry, columns, rows);
			return geometry;
		}

		private const float FirstRidgeStart = 141f;

		private static Geometry Ridge(int layer)
		{
			float start = FirstRidgeStart + layer * 56f;
			float width = 205f + layer * 25f;
			return Grid(153, 35, -width, width, start, start + 80f,
				(x, z) =>
				{
					float phases = layer * 1.97f;
					float envelope = Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.InverseLerp(start, start + 80f, z)));
					float profile = 19f + 12f * Mathf.Sin(x * .019f + phases) + 6f * Mathf.Cos(x * .052f + phases);
					float summit = Mathf.Abs(x + 40f - layer * 31f);
				profile += Mathf.Max(0f, 1f - summit / (54f + layer * 8f)) * (16f + layer * 5f);
					float folded = Noise(x * .036f + layer * 7f, z * .053f) * 15f + Noise(x * .12f, z * .19f) * 7f;
				float crest = (9f + layer * 11f + profile + folded * .59f) * .60f;
				float foothill = Mathf.Lerp(-8f, crest, Mathf.Pow(envelope, .69f));
					Color32 front = layer switch {0 => RGB(48, 102, 90), 1 => RGB(60, 111, 130), 2 => RGB(74, 119, 155), _ => RGB(108, 143, 173)};
					Color32 accent = layer switch {0 => RGB(94, 123, 98), 1 => RGB(93, 128, 144), 2 => RGB(112, 145, 172), _ => RGB(145, 168, 185)};
					return (foothill, Color32.Lerp(front, accent, Noise(x * .072f, z * .063f)));
				}, 9f);
		}

		private static Geometry River()
		{
			const int columns = 9;
			const int rows = 151;
			Geometry geometry = new Geometry();
			for (int row = 0; row < rows; ++row)
			{
				float x = Mathf.Lerp(125f, -125f, row / (float)(rows - 1));
				for (int col = 0; col < columns; ++col)
				{
					float side = (col - 4) / 4f;
					float z = RiverCenter(x) + side * (9.6f + 1.1f * Mathf.Cos(x * .17f));
					Color32 tint = Color32.Lerp(RGB(47, 111, 119), RGB(117, 174, 156), Mathf.Abs(side));
					geometry.Add(new Vector3(x, -.95f, z), tint, new Vector2(x, z) / 3f);
				}
			}
			ConnectGrid(geometry, columns, rows);
			return geometry;
		}

		private static Geometry Grid(int columns, int rows, float minX, float maxX, float minZ, float maxZ,
			Func<float, float, (float height, Color32 color)> sample, float textureScale)
		{
			Geometry geometry = new Geometry();
			for (int row = 0; row < rows; ++row)
			for (int col = 0; col < columns; ++col)
			{
				float x = Mathf.Lerp(minX, maxX, col / (float)(columns - 1));
				float z = Mathf.Lerp(minZ, maxZ, row / (float)(rows - 1));
				(float height, Color32 color) = sample(x, z);
				geometry.Add(new Vector3(x, height, z), color, new Vector2(x, z) / textureScale);
			}
			ConnectGrid(geometry, columns, rows);
			return geometry;
		}

		private static void ConnectGrid(Geometry geometry, int columns, int rows)
		{
			for (int row = 0; row < rows - 1; ++row)
			for (int col = 0; col < columns - 1; ++col)
			{
				int a = row * columns + col;
				geometry.Quad(a, a + columns, a + 1, a + columns + 1);
			}
		}
	}
}
#endif

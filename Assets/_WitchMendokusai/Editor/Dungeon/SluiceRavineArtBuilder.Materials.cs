using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private static readonly Vector2[] CourtLane =
		{
			new(-22, -21), new(-11, -13), new(2, -8), new(5, 1), new(-3.5f, 10),
			new(-3.8f, 19), new(-2.9f, 27), new(-0.9f, 32), new(7, 36), new(17, 37)
		};

		private static readonly Vector2[] EastLane =
		{
			new(30, -12.4f), new(36, -7), new(34.4f, 4), new(33.8f, 15),
			new(38, 25), new(37, 30), new(32, 32.4f)
		};

		private static readonly Vector2[] RidgeLane =
		{
			new(-25, -34), new(-22.6f, -22), new(-21.7f, -14), new(-16, -5),
			new(-8.4f, 5), new(-3.2f, 16), new(-2, 27), new(1, 34), new(9, 41), new(13.4f, 53)
		};

		private static Material MakeTerrainMaterial()
		{
			Material mat = new(Load<Material>(FOREST + "/Forest_Terrain.mat")) { name = "Sluice Banks" };
			Texture2D map = Texture("BankMoistureAndPaths", 320, true, (u, v) =>
			{
				Vector2 p = new(-75 + u * 157, -81 + v * 174);
				float mottling = Mathf.PerlinNoise(p.x * 0.27f + 14, p.y * 0.23f + 71);
				float warp = Mathf.PerlinNoise(p.x * 0.11f + 41, p.y * 0.13f + 22);
				float distance = Mathf.Min(DistanceTo(CourtLane, p), DistanceTo(EastLane, p), DistanceTo(RidgeLane, p));
				float soil = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 3.35f, distance + (warp - 0.5f) * 2.7f));
				float bank = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 2.8f, Mathf.Min(Mathf.Abs(p.x - WestLip(p.y)), Mathf.Abs(p.x - EastLip(p.y)))));
				float wetBank = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 3.3f, DistanceTo(Watercourse, p)));
				float shelf = Mathf.Max(bank * (0.40f + mottling * 0.60f), wetBank * (0.38f + warp * 0.32f)) * (1 - soil * 0.62f);
				return new Color(Mathf.Lerp(0.66f, 0.33f, mottling) * (1 - soil), 0.24f + mottling * 0.22f,
					soil * 0.64f + (1 - soil) * mottling * 0.12f, shelf * 0.83f);
			});
			map.wrapMode = TextureWrapMode.Clamp;
			mat.SetTexture("_Control", Save(map, "BankMoistureAndPaths.asset"));
			mat.SetVector("_WorldSize", new Vector4(-75, -81, 157, 174));
			return Save(mat, "SluiceBanks.mat");
		}

		private static float DistanceTo(Vector2[] path, Vector2 p)
		{
			float best = float.PositiveInfinity;
			for (int i = 1; i < path.Length; i++)
			{
				Vector2 from = path[i - 1];
				Vector2 segment = path[i] - from;
				float t = Mathf.Clamp01(Vector2.Dot(p - from, segment) / segment.sqrMagnitude);
				best = Mathf.Min(best, (p - from - segment * t).sqrMagnitude);
			}
			return Mathf.Sqrt(best);
		}

		private static Material MakeSurface(string name, Func<float, float, Color> pixel)
		{
			Material material = new(Load<Material>(FOREST + "/Forest_Rock.mat")) { name = name };
			Texture2D map = Save(Texture(name, 256, false, pixel), name + ".asset");
			material.SetTexture("_BaseMap", map);
			material.SetTexture("_MainTex", map);
			material.SetColor("_BaseColor", Color.white);
			material.SetColor("_Color", Color.white);
			material.SetFloat("_Smoothness", 0.08f);
			if (name == "SpillwayPavers")
				material.SetTextureScale("_BaseMap", new Vector2(0.54f, 0.54f));
			return Save(material, name + ".mat");
		}

		private static Texture2D Texture(string name, int size, bool linear, Func<float, float, Color> pixel)
		{
			Texture2D texture = new(size, size, TextureFormat.RGBA32, true, linear)
			{
				name = name,
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Trilinear,
				anisoLevel = 6,
			};
			Color32[] pixels = new Color32[size * size];
			for (int y = 0; y < size; y++)
			for (int x = 0; x < size; x++)
				pixels[y * size + x] = pixel(x / (float)size, y / (float)size);
			texture.SetPixels32(pixels);
			texture.Apply(true);
			return texture;
		}

		private static Color Stone(float u, float v)
		{
			float broad = Grain(u, v, 5, 5, 1.8f);
			float mineral = Grain(u, v, 28, 23, 7.4f);
			float layer = Mathf.Abs(Mathf.Sin((v * 11f + broad * 0.44f) * Mathf.PI));
			float limestone = 0.45f + broad * 0.27f + mineral * 0.18f - (1 - layer) * 0.075f;
			float lichen = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.86f, Grain(u, v, 8, 9, 31)));
			Color sand = new(limestone * 1.07f, limestone * 0.95f, limestone * 0.78f);
			return Color.Lerp(sand, new(0.43f, 0.45f, 0.30f), lichen * 0.47f);
		}

		private static Color Oak(float u, float v)
		{
			float warp = Grain(u, v, 4, 3, 9.3f);
			float main = Grain(u, v, 32, 3, 2.7f);
			float fibres = Grain(u, v, 99, 17, 19);
			float stain = 0.30f + main * 0.17f + fibres * 0.14f + warp * 0.12f;
			return new Color(stain, stain * 0.70f, stain * 0.46f);
		}

		private static Color Copper(float u, float v)
		{
			float age = Grain(u, v, 9, 9, 6.4f);
			float trace = Grain(u, v, 42, 46, 8.2f);
			Color oxide = new(0.19f + trace * 0.19f, 0.34f + trace * 0.25f, 0.32f + trace * 0.22f);
			Color brass = new(0.51f + trace * 0.24f, 0.34f + trace * 0.15f, 0.24f + trace * 0.11f);
			return Color.Lerp(brass, oxide, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.72f, age)));
		}

		private static Color Paving(float u, float v)
		{
			float row = Mathf.Floor(v * 6f);
			float coarse = Grain(u, v, 19, 23, 3.6f);
			float flag = Grain(u, v, 5, 6, 26.4f);
			float offset = Mathf.Repeat(row * 0.43f + 0.07f, 1f);
			float x = Mathf.Repeat(u * 4f + offset + Mathf.Sin(v * Mathf.PI * 4f) * 0.035f, 1f);
			float y = Mathf.Repeat(v * 6f + Mathf.Sin(u * Mathf.PI * 6f) * 0.025f, 1f);
			float border = Mathf.Min(Mathf.Min(x, 1 - x), Mathf.Min(y, 1 - y));
			float mortar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.007f, 0.036f, border + (coarse - 0.48f) * 0.034f));
			Color baseStone = Stone(u, v);
			float bloom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.81f, flag));
			Color stone = Color.Lerp(baseStone * (0.81f + 0.21f * coarse), new(0.50f, 0.50f, 0.38f), bloom * 0.48f);
			return Color.Lerp(new(0.50f, 0.46f, 0.36f), stone, mortar);
		}

		private static float Grain(float u, float v, float x, float y, float seed)
		{
			float blendX = u * u * (3f - 2f * u);
			float blendY = v * v * (3f - 2f * v);
			float a = Mathf.Lerp(Mathf.PerlinNoise(u * x + seed, v * y + seed),
				Mathf.PerlinNoise((u - 1) * x + seed, v * y + seed), blendX);
			float b = Mathf.Lerp(Mathf.PerlinNoise(u * x + seed, (v - 1) * y + seed),
				Mathf.PerlinNoise((u - 1) * x + seed, (v - 1) * y + seed), blendX);
			return Mathf.Lerp(a, b, blendY);
		}
	}
}


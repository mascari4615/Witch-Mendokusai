using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// ForestTerrain 셰이더의 제어 질감. 네 층 가중치: R 풀, G 흙 섞인 풀, B 흙길, A 바위
	// 높이 함수에서 기울기와 길 가중치를 읽어 만듦. 절벽 면의 벽 질감은 셰이더가 법선으로 따로 입힘
	public static class RorControlMap
	{
		private const float SLOPE_SAMPLE_STEP = 0.9f;
		private const float ROCK_SLOPE_START = 0.38f;
		private const float ROCK_SLOPE_FULL = 0.85f;

		public static Texture2D Build(RorTerrainField field, Rect world, int size)
		{
			Texture2D texture = new(size, size, TextureFormat.RGBA32, true, true)
			{
				name = field.Recipe.StageName + " control",
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear,
				anisoLevel = 4,
			};
			Color32[] pixels = new Color32[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					Vector2 point = new(world.x + (x + 0.5f) / size * world.width, world.y + (y + 0.5f) / size * world.height);
					pixels[y * size + x] = Pixel(field, point);
				}
			}
			texture.SetPixels32(pixels);
			texture.Apply(true);
			return texture;
		}

		private static Color32 Pixel(RorTerrainField field, Vector2 point)
		{
			if (field.TrySurface(point, out float _, out float rim) == false)
				return new Color(1f, 0f, 0f, 0f);

			float slope = field.Slope(point, SLOPE_SAMPLE_STEP);
			float rock = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ROCK_SLOPE_START, ROCK_SLOPE_FULL, slope)), rim * 0.65f);
			float rampWeight = field.RampWeight(point, out float _, out float _);
			float mottling = Mathf.PerlinNoise(point.x * 0.07f + 14f, point.y * 0.07f + 71f);
			float warp = Mathf.PerlinNoise(point.x * 0.19f + 5f, point.y * 0.19f + 29f);
			float path = rampWeight * (0.62f + 0.38f * warp) * (1f - rock);
			float soil = Mathf.SmoothStep(0.52f, 0.82f, mottling) * 0.75f * (1f - rock) * (1f - path);
			float grass = Mathf.Max(0f, 1f - rock - path - soil);
			return new Color(grass, soil, path, rock);
		}
	}
}

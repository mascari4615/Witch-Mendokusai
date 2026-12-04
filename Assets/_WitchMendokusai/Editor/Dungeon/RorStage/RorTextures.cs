using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 전용 타일 질감을 코드로 생성. 알파는 높이 (셰이더 높이 섞기용)
	public static class RorTextures
	{
		private const int SIZE = 256;

		// 절벽 벽: 가로 지층 띠와 균열
		public static Texture2D Wall(string name, Color light, Color dark, int seed)
		{
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					float warp = Fbm(u, v, 4, seed) * 0.06f;
					float strata = Mathf.Sin((v + warp) * Mathf.PI * 2f * 5f) * 0.5f + 0.5f;
					float band = Mathf.Floor((v + warp) * 14f);
					float bandShade = Hash(band, seed) * 0.35f;
					float grain = Fbm(u * 3f, v * 3f, 8, seed + 3);
					float crack = Mathf.Pow(1f - Mathf.Abs(Fbm(u, v * 0.4f, 6, seed + 9) * 2f - 1f), 14f);
					float tone = Mathf.Clamp01(strata * 0.35f + bandShade + grain * 0.4f - crack * 0.5f);
					Color color = Color.Lerp(dark, light, tone);
					float height = Mathf.Clamp01(tone * 0.7f + grain * 0.3f - crack * 0.4f);
					pixels[y * SIZE + x] = new Color(color.r, color.g, color.b, height);
				}
			}
			return Make(name, pixels);
		}

		// 풀: 얼룩과 결
		public static Texture2D Grass(string name, Color light, Color dark, int seed)
		{
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					float blotch = Fbm(u, v, 3, seed);
					float blade = Fbm(u * 6f, v * 20f, 12, seed + 5);
					float tone = Mathf.Clamp01(blotch * 0.55f + blade * 0.45f);
					Color color = Color.Lerp(dark, light, tone);
					pixels[y * SIZE + x] = new Color(color.r, color.g, color.b, tone);
				}
			}
			return Make(name, pixels);
		}

		private static Texture2D Make(string name, Color32[] pixels)
		{
			Texture2D texture = new(SIZE, SIZE, TextureFormat.RGBA32, true, false)
			{
				name = name,
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Trilinear,
				anisoLevel = 8,
			};
			texture.SetPixels32(pixels);
			texture.Apply(true);
			return texture;
		}

		private static float Hash(float value, int seed)
		{
			float s = Mathf.Sin(value * 127.1f + seed * 311.7f) * 43758.5453f;
			return s - Mathf.Floor(s);
		}

		// 주기 값 잡음. 격자 칸 수가 정수라 가장자리가 이어짐
		private static float Fbm(float u, float v, int cells, int seed)
		{
			float sum = 0f;
			float amplitude = 0.5f;
			float total = 0f;
			int frequency = cells;
			for (int octave = 0; octave < 4; octave++)
			{
				sum += ValueNoise(u * frequency, v * frequency, frequency, seed + octave * 17) * amplitude;
				total += amplitude;
				amplitude *= 0.5f;
				frequency *= 2;
			}
			return sum / total;
		}

		private static float ValueNoise(float x, float y, int period, int seed)
		{
			int x0 = Mathf.FloorToInt(x);
			int y0 = Mathf.FloorToInt(y);
			float fx = x - x0;
			float fy = y - y0;
			fx = fx * fx * (3f - 2f * fx);
			fy = fy * fy * (3f - 2f * fy);
			float a = Corner(x0, y0, period, seed);
			float b = Corner(x0 + 1, y0, period, seed);
			float c = Corner(x0, y0 + 1, period, seed);
			float d = Corner(x0 + 1, y0 + 1, period, seed);
			return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
		}

		private static float Corner(int x, int y, int period, int seed)
		{
			int wrappedX = ((x % period) + period) % period;
			int wrappedY = ((y % period) + period) % period;
			return Hash(wrappedX * 57f + wrappedY * 131f, seed);
		}
	}
}

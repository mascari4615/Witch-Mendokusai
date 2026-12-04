using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 전용 타일 질감을 코드로 생성. 알파는 높이 (셰이더 높이 섞기용)
	public static class RorTextures
	{
		private const int SIZE = 256;

		// 절벽 벽: 모서리 진 바위 덩어리와 틈. 타일이 돌려 섞여도 어색하지 않게 방향성 없음
		public static Texture2D Wall(string name, Color light, Color dark, int seed)
		{
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					Cell(u, v, 5, seed, out float nearest, out float edge, out float cellTone);
					Cell(u, v, 11, seed + 4, out float _, out float fineEdge, out float fineTone);
					float grain = Fbm(u * 2f, v * 2f, 8, seed + 3);
					float crack = 1f - Mathf.SmoothStep(0f, 0.09f, edge) * 0.85f;
					float fineCrack = 1f - Mathf.SmoothStep(0f, 0.06f, fineEdge) * 0.5f;
					float tone = Mathf.Clamp01(cellTone * 0.45f + fineTone * 0.2f + grain * 0.35f - crack * 0.4f - fineCrack * 0.15f + 0.1f);
					Color color = Color.Lerp(dark, light, tone);
					float height = Mathf.Clamp01(0.75f - crack * 0.6f - fineCrack * 0.15f + grain * 0.25f);
					pixels[y * SIZE + x] = new Color(color.r, color.g, color.b, height);
				}
			}
			return Make(name, pixels);
		}

		// 주기 세포 잡음: 가장 가까운 점까지 거리, 둘째와의 차이 (경계), 세포 값
		private static void Cell(float u, float v, int cells, int seed, out float nearest, out float edge, out float cellTone)
		{
			float px = u * cells;
			float py = v * cells;
			int ix = Mathf.FloorToInt(px);
			int iy = Mathf.FloorToInt(py);
			float best = 9f;
			float second = 9f;
			cellTone = 0f;
			for (int dy = -1; dy <= 1; dy++)
			{
				for (int dx = -1; dx <= 1; dx++)
				{
					int cx = ix + dx;
					int cy = iy + dy;
					int wx = ((cx % cells) + cells) % cells;
					int wy = ((cy % cells) + cells) % cells;
					float jitterX = Hash(wx * 57f + wy * 131f, seed);
					float jitterY = Hash(wx * 91f + wy * 17f + 3f, seed + 1);
					float distance = Vector2.Distance(new Vector2(px, py), new Vector2(cx + jitterX, cy + jitterY));
					if (distance < best)
					{
						second = best;
						best = distance;
						cellTone = Hash(wx * 13f + wy * 71f, seed + 2);
					}
					else if (distance < second)
					{
						second = distance;
					}
				}
			}
			nearest = best;
			edge = second - best;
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

using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 스테이지 전용 타일 질감을 코드로 생성. 알파는 높이 (셰이더 높이 섞기용)
	// 벽 질감의 v 는 월드 높이 (셰이더 WM/RorTerrain 옆 투영). 수평 무늬는 v 방향으로 쌓음
	public static class RorTextures
	{
		private const int SIZE = 256;
		private const int SLAB_BANDS = 7;
		private const int SLAB_JOINTS = 3;
		private const int BANDED_BANDS = 13;
		private const int SHALE_CELLS_ACROSS = 5;
		private const int SHALE_CELLS_UP = 11;

		// 스테이지 벽. 무늬는 recipe.Surface.WallStyle
		public static Texture2D Wall(string name, RorStageRecipe recipe, int seed)
		{
			RorSurfaceRecipe surface = recipe.Surface;
			return surface.WallStyle switch
			{
				RorWallStyle.Slab => Slab(name, recipe.WallLight, recipe.WallDark, surface.WallAccent, seed),
				RorWallStyle.Banded => Banded(name, recipe.WallLight, recipe.WallDark, surface.WallAccent, seed),
				RorWallStyle.Shale => Shale(name, recipe.WallLight, recipe.WallDark, surface.WallAccent, seed),
				_ => Blocks(name, recipe.WallLight, recipe.WallDark, seed),
			};
		}

		// 바위 층 (L3). 위에서 내려다보는 투영이라 육각 회전 표집을 받으므로 방향성 없는 덩어리
		public static Texture2D Rock(string name, RorStageRecipe recipe, int seed) => Blocks(name, recipe.WallLight, recipe.WallDark, seed);

		// 모서리 진 바위 덩어리와 틈. 방향성 없음
		private static Texture2D Blocks(string name, Color light, Color dark, int seed)
		{
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					Cell(u, v, 5, 5, seed, out float edge, out float cellTone, out float _);
					Cell(u, v, 11, 11, seed + 4, out float fineEdge, out float fineTone, out float _);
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

		// 수평 지층 판석: 두께가 다른 판이 쌓이고, 판마다 엇갈린 세로 이음매. 판 윗가장자리는 밝고 아랫가장자리는 그늘
		private static Texture2D Slab(string name, Color light, Color dark, Color accent, int seed)
		{
			float[] starts = BandLayout(SLAB_BANDS, 0.6f, seed);
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					int band = BandAt(starts, v, out float within, out float thickness);
					float jointDistance = 1f;
					for (int k = 0; k < SLAB_JOINTS; k++)
					{
						float jointU = Hash(band * 31f + k * 7f, seed + 5);
						float slant = (within - 0.5f) * 0.02f * (Hash(band * 13f + k, seed + 6) - 0.5f);
						jointDistance = Mathf.Min(jointDistance, WrapDistance(u + slant, jointU));
					}
					float joint = 1f - Mathf.SmoothStep(0.002f, 0.009f, jointDistance);
					float seam = 1f - Mathf.SmoothStep(0.003f, 0.013f, Mathf.Min(within, 1f - within) * thickness);
					float grain = Fbm(u * 2f, v * 6f, 6, seed + 3);
					float fine = Fbm(u * 4f, v * 4f, 16, seed + 8);
					float bandTone = Hash(band * 17f, seed + 2);
					float ledge = Mathf.SmoothStep(0.8f, 1f, within) * 0.18f - Mathf.SmoothStep(0.25f, 0f, within) * 0.14f;
					float tone = Mathf.Clamp01(0.3f + bandTone * 0.25f + (grain - 0.5f) * 0.5f + (fine - 0.5f) * 0.2f + ledge);
					Color color = Color.Lerp(dark, light, tone);
					color = Color.Lerp(color, accent, Mathf.Max(seam, joint * 0.85f) * 0.85f);
					float height = Mathf.Clamp01(0.7f + (grain - 0.5f) * 0.3f + ledge - seam * 0.6f - joint * 0.45f);
					pixels[y * SIZE + x] = new Color(color.r, color.g, color.b, height);
				}
			}
			return Make(name, pixels);
		}

		// 사암 지층 띠: 두께와 색이 다른 띠, 띠 안 가는 수평 결, 띠마다 굳기가 달라 튀어나옴. 가끔 옅은 띠 (accent)
		private static Texture2D Banded(string name, Color light, Color dark, Color accent, int seed)
		{
			float[] starts = BandLayout(BANDED_BANDS, 0.8f, seed);
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					// 띠 선이 완전한 직선이 안 되게 u 에만 따라 살짝 물결
					float wave = (Fbm(u, 0.37f, 3, seed + 11) - 0.5f) * 0.035f;
					float shifted = v + wave - Mathf.Floor(v + wave);
					int band = BandAt(starts, shifted, out float within, out float thickness);
					float bandTone = Hash(band * 17f, seed + 2);
					float hardness = Hash(band * 23f, seed + 4);
					bool pale = Hash(band * 29f, seed + 1) > 0.72f;
					float streak = Fbm(u * 2f, shifted * 24f, 4, seed + 3);
					float grain = Fbm(u * 4f, v * 4f, 16, seed + 8);
					Cell(u, shifted, 9, 9, seed + 7, out float pitEdge, out float _, out float _);
					float pit = (1f - Mathf.SmoothStep(0f, 0.07f, pitEdge)) * (1f - hardness);
					float seam = 1f - Mathf.SmoothStep(0.002f, 0.01f, Mathf.Min(within, 1f - within) * thickness);
					float tone = Mathf.Clamp01(0.22f + bandTone * 0.5f + (streak - 0.5f) * 0.4f + (grain - 0.5f) * 0.2f - pit * 0.2f);
					Color color = Color.Lerp(dark, light, tone);
					if (pale)
						color = Color.Lerp(color, accent, 0.65f);
					color *= 1f - seam * 0.25f;
					float height = Mathf.Clamp01(0.5f + hardness * 0.3f + (streak - 0.5f) * 0.2f - seam * 0.3f - pit * 0.25f);
					pixels[y * SIZE + x] = new Color(color.r, color.g, color.b, height);
				}
			}
			return Make(name, pixels);
		}

		// 이끼 낀 이판암: 옆으로 납작한 덩어리, 덩어리 윗면에 이끼 (accent), 틈에 흙
		private static Texture2D Shale(string name, Color light, Color dark, Color accent, int seed)
		{
			Color soil = new(dark.r * 0.8f, dark.g * 0.65f, dark.b * 0.5f);
			Color32[] pixels = new Color32[SIZE * SIZE];
			for (int y = 0; y < SIZE; y++)
			{
				for (int x = 0; x < SIZE; x++)
				{
					float u = x / (float)SIZE;
					float v = y / (float)SIZE;
					Cell(u, v, SHALE_CELLS_ACROSS, SHALE_CELLS_UP, seed, out float edge, out float cellTone, out float above);
					float crack = 1f - Mathf.SmoothStep(0f, 0.12f, edge);
					float grain = Fbm(u * 2f, v * 4f, 6, seed + 3);
					float flake = Fbm(u, v * 8f, 8, seed + 6);
					float tone = Mathf.Clamp01(cellTone * 0.45f + grain * 0.35f + (flake - 0.5f) * 0.3f + 0.12f - crack * 0.35f);
					Color color = Color.Lerp(dark, light, tone);
					float mossNoise = Fbm(u, v, 5, seed + 9);
					float moss = Mathf.SmoothStep(0.05f, 0.45f, above) * Mathf.SmoothStep(0.35f, 0.65f, mossNoise) * (1f - crack);
					color = Color.Lerp(color, accent * (0.8f + 0.4f * grain), moss * 0.85f);
					color = Color.Lerp(color, soil, crack * 0.8f);
					float height = Mathf.Clamp01(0.72f - crack * 0.6f + (grain - 0.5f) * 0.3f + moss * 0.1f);
					pixels[y * SIZE + x] = new Color(color.r, color.g, color.b, height);
				}
			}
			return Make(name, pixels);
		}

		// 두께가 다른 띠 count 개의 시작 v. 마지막 원소는 1
		private static float[] BandLayout(int count, float variation, int seed)
		{
			float[] starts = new float[count + 1];
			float total = 0f;
			for (int i = 0; i < count; i++)
			{
				starts[i] = total;
				total += 1f + variation * (Hash(i * 41f, seed + 13) - 0.5f) * 2f;
			}
			for (int i = 0; i < count; i++)
				starts[i] /= total;
			starts[count] = 1f;
			return starts;
		}

		// v 가 든 띠 번호와 띠 안 위치 (0 아래, 1 위), 띠 두께
		private static int BandAt(float[] starts, float v, out float within, out float thickness)
		{
			int last = starts.Length - 2;
			for (int i = 0; i <= last; i++)
			{
				if (v < starts[i + 1] || i == last)
				{
					thickness = starts[i + 1] - starts[i];
					within = Mathf.Clamp01((v - starts[i]) / thickness);
					return i;
				}
			}
			throw new System.InvalidOperationException("Empty band layout");
		}

		private static float WrapDistance(float a, float b)
		{
			float distance = Mathf.Abs(a - b);
			distance -= Mathf.Floor(distance);
			return Mathf.Min(distance, 1f - distance);
		}

		// 주기 세포 잡음: 둘째와 가장 가까운 점의 거리 차이 (경계), 세포 값, 세포 가운데 위로 떨어진 정도 (칸 단위)
		private static void Cell(float u, float v, int cellsAcross, int cellsUp, int seed, out float edge, out float cellTone, out float above)
		{
			float px = u * cellsAcross;
			float py = v * cellsUp;
			int ix = Mathf.FloorToInt(px);
			int iy = Mathf.FloorToInt(py);
			float best = 9f;
			float second = 9f;
			cellTone = 0f;
			above = 0f;
			for (int dy = -1; dy <= 1; dy++)
			{
				for (int dx = -1; dx <= 1; dx++)
				{
					int cx = ix + dx;
					int cy = iy + dy;
					int wx = ((cx % cellsAcross) + cellsAcross) % cellsAcross;
					int wy = ((cy % cellsUp) + cellsUp) % cellsUp;
					float jitterX = Hash(wx * 57f + wy * 131f, seed);
					float jitterY = Hash(wx * 91f + wy * 17f + 3f, seed + 1);
					float distance = Vector2.Distance(new Vector2(px, py), new Vector2(cx + jitterX, cy + jitterY));
					if (distance < best)
					{
						second = best;
						best = distance;
						cellTone = Hash(wx * 13f + wy * 71f, seed + 2);
						above = py - (cy + jitterY);
					}
					else if (distance < second)
					{
						second = distance;
					}
				}
			}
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

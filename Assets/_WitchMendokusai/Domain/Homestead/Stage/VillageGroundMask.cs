using System;
using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 놓인 칸과 물건에서 바닥 셰이더가 읽는 그림 한 장을 구움. 바닥용과 언덕 윗면용을 따로 둠
	// R 길 모양까지의 거리, G 언덕 밑 그늘, B 물건 밑동 그늘, A 디딤돌까지의 거리
	public sealed class VillageGroundMask : IDisposable
	{
		private static readonly int MASK = Shader.PropertyToID("_WMGroundMask");
		private static readonly int MASK_RECT = Shader.PropertyToID("_WMGroundMaskRect");

		// 칸 가운데에서 본 디딤돌 셋의 자리와 반지름 (m)
		private static readonly (Vector2 Offset, Vector2 Radius)[] STONES =
		{
			(new Vector2(-0.22f, -0.23f), new Vector2(0.19f, 0.16f)),
			(new Vector2(0.25f, -0.07f), new Vector2(0.14f, 0.19f)),
			(new Vector2(-0.11f, 0.27f), new Vector2(0.18f, 0.13f)),
		};
		private const float STONE_JITTER = 0.02f;
		// 낮은 길이 이 거리 안이면 언덕 칸까지 길로 이어, 벽 밑에 풀 틈이 안 생기게
		private const float CLIFF_JOIN = 0.3f;

		private readonly Rect area;
		private readonly int density;
		private readonly int width;
		private readonly int height;
		private readonly Color32[] pixels;
		// 칸 둘레 모양이 같으면 화소도 같음. 모양 (둘레 16 칸의 참 거짓) 마다 한 번만 계산
		private readonly Dictionary<long, byte[]> pathTiles = new();
		private readonly Dictionary<long, byte[]> shadeTiles = new();

		public Texture2D Texture { get; }

		// area 는 정수 m 로 맞춰 화소가 칸과 어긋나지 않게 함
		public VillageGroundMask(Rect area, int density)
		{
			this.area = Rect.MinMaxRect(Mathf.Floor(area.xMin), Mathf.Floor(area.yMin), Mathf.Ceil(area.xMax), Mathf.Ceil(area.yMax));
			this.density = density;
			width = Mathf.RoundToInt(this.area.width) * density;
			height = Mathf.RoundToInt(this.area.height) * density;
			pixels = new Color32[width * height];
			Texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
			{
				name = "VillageGroundMask",
				hideFlags = HideFlags.DontSave,
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear,
			};
		}

		public void Clear() => Array.Clear(pixels, 0, pixels.Length);

		// 값 0.5 가 가장자리, 1m 에 1. cliffs 는 길이 벽 밑까지 닿아야 하는 언덕 칸
		public void PaintPaths(ICollection<(int X, int Z)> paths, ICollection<(int X, int Z)> cliffs, float cornerRadius, float filletRadius)
		{
			HashSet<(int X, int Z)> joined = new(paths);
			joined.UnionWith(cliffs);
			foreach ((int X, int Z) cell in Around(paths))
			{
				long key = Pattern(paths, cell) | (long)Pattern(joined, cell) << 16;
				if (pathTiles.TryGetValue(key, out byte[] tile) == false)
				{
					tile = Tile(cell, (x, z) =>
					{
						float distance = TileDistance.Signed(paths, x, z, cornerRadius, filletRadius);
						if (distance < CLIFF_JOIN)
							distance = Mathf.Min(distance, TileDistance.Signed(joined, x, z, cornerRadius, filletRadius));
						return 0.5f - distance;
					});
					pathTiles.Add(key, tile);
				}
				Stamp(cell, tile, (int index, byte value) => pixels[index].r = value);
			}
		}

		// 언덕 바깥에만. 윗면은 밝게 남김
		public void PaintStepShade(ICollection<(int X, int Z)> cells, float cornerRadius, float filletRadius, float reach)
		{
			foreach ((int X, int Z) cell in Around(cells))
			{
				long key = Pattern(cells, cell);
				if (shadeTiles.TryGetValue(key, out byte[] tile) == false)
				{
					tile = Tile(cell, (x, z) =>
					{
						float distance = TileDistance.Signed(cells, x, z, cornerRadius, filletRadius);
						return distance > 0f ? Falloff(distance, reach) : 0f;
					});
					shadeTiles.Add(key, tile);
				}
				Stamp(cell, tile, (int index, byte value) => pixels[index].g = value);
			}
		}

		// 물건이 바닥을 누르는 네모. 안은 1, 밖은 reach 까지 옅어짐
		public void PaintContact(Rect foot, float reach)
		{
			ForTexels(new Rect(foot.xMin - reach, foot.yMin - reach, foot.width + reach * 2f, foot.height + reach * 2f), (int index, float x, float z) =>
			{
				float outsideX = Mathf.Max(0f, Mathf.Max(foot.xMin - x, x - foot.xMax));
				float outsideZ = Mathf.Max(0f, Mathf.Max(foot.yMin - z, z - foot.yMax));
				byte value = ToByte(Falloff(Mathf.Sqrt(outsideX * outsideX + outsideZ * outsideZ), reach));
				if (value > pixels[index].b)
					pixels[index].b = value;
			});
		}

		// 돌길 칸마다 납작한 돌 셋. 값 0.5 가 돌 가장자리, 1m 에 2
		public void PaintStones(ICollection<(int X, int Z)> cells)
		{
			foreach ((int X, int Z) cell in cells)
			{
				// 칸마다 배치를 0 에서 3 번 직각으로 돌려 같은 무늬가 줄지어 보이지 않게
				int turns = (int)Mathf.Repeat(cell.X * 3 + cell.Z * 5 + cell.X * cell.Z, 4f);
				for (int stone = 0; stone < STONES.Length; stone++)
				{
					Vector2 jitter = new(Jitter(cell.X, cell.Z, stone), Jitter(cell.Z, cell.X, stone + STONES.Length));
					Vector2 offset = STONES[stone].Offset;
					Vector2 radius = STONES[stone].Radius;
					for (int turn = 0; turn < turns; turn++)
					{
						offset = new Vector2(-offset.y, offset.x);
						radius = new Vector2(radius.y, radius.x);
					}
					Vector2 center = new Vector2(cell.X + 0.5f, cell.Z + 0.5f) + offset + jitter;
					ForTexels(new Rect(center - radius * 2f, radius * 4f), (int index, float x, float z) =>
					{
						// 둥근 네모에 가까운 타원 (네 제곱 합)
						float scaledX = (x - center.x) / radius.x;
						float scaledZ = (z - center.y) / radius.y;
						float shape = Mathf.Sqrt(Mathf.Sqrt(scaledX * scaledX * scaledX * scaledX + scaledZ * scaledZ * scaledZ * scaledZ));
						byte value = ToByte(0.5f - (shape - 1f) * Mathf.Min(radius.x, radius.y) * 2f);
						if (value > pixels[index].a)
							pixels[index].a = value;
					});
				}
			}
		}

		public void Upload()
		{
			Texture.SetPixels32(pixels);
			Texture.Apply(false);
		}

		// 마스크를 따로 받지 않은 모든 바닥이 이 장을 읽음
		public void Publish()
		{
			Shader.SetGlobalTexture(MASK, Texture);
			Shader.SetGlobalVector(MASK_RECT, new Vector4(area.xMin, area.yMin, area.width, area.height));
		}

		public void Dispose() => UnityEngine.Object.Destroy(Texture);

		private static HashSet<(int X, int Z)> Around(ICollection<(int X, int Z)> cells)
		{
			HashSet<(int X, int Z)> around = new();
			foreach ((int X, int Z) cell in cells)
			{
				for (int offsetX = -1; offsetX <= 1; offsetX++)
				{
					for (int offsetZ = -1; offsetZ <= 1; offsetZ++)
						around.Add((cell.X + offsetX, cell.Z + offsetZ));
				}
			}
			return around;
		}

		// 칸 둘레 -1 에서 +2 까지. TileDistance 가 한 칸 안의 점에서 보는 범위
		private static ushort Pattern(ICollection<(int X, int Z)> cells, (int X, int Z) cell)
		{
			int bits = 0;
			for (int offsetX = -1; offsetX <= 2; offsetX++)
			{
				for (int offsetZ = -1; offsetZ <= 2; offsetZ++)
					bits = bits << 1 | (cells.Contains((cell.X + offsetX, cell.Z + offsetZ)) ? 1 : 0);
			}
			return (ushort)bits;
		}

		private byte[] Tile((int X, int Z) cell, Func<float, float, float> valueAt)
		{
			byte[] tile = new byte[density * density];
			for (int row = 0; row < density; row++)
			{
				for (int column = 0; column < density; column++)
					tile[row * density + column] = ToByte(valueAt(cell.X + (column + 0.5f) / density, cell.Z + (row + 0.5f) / density));
			}
			return tile;
		}

		private void Stamp((int X, int Z) cell, byte[] tile, Action<int, byte> write)
		{
			int left = Mathf.RoundToInt(cell.X - area.xMin) * density;
			int bottom = Mathf.RoundToInt(cell.Z - area.yMin) * density;
			if (left < 0 || bottom < 0 || left + density > width || bottom + density > height)
				return;
			for (int row = 0; row < density; row++)
			{
				for (int column = 0; column < density; column++)
					write((bottom + row) * width + left + column, tile[row * density + column]);
			}
		}

		private delegate void Texel(int index, float x, float z);

		private void ForTexels(Rect region, Texel paint)
		{
			int fromColumn = Mathf.Max(0, Mathf.FloorToInt((region.xMin - area.xMin) * density));
			int toColumn = Mathf.Min(width, Mathf.CeilToInt((region.xMax - area.xMin) * density));
			int fromRow = Mathf.Max(0, Mathf.FloorToInt((region.yMin - area.yMin) * density));
			int toRow = Mathf.Min(height, Mathf.CeilToInt((region.yMax - area.yMin) * density));
			for (int row = fromRow; row < toRow; row++)
			{
				float z = area.yMin + (row + 0.5f) / density;
				for (int column = fromColumn; column < toColumn; column++)
					paint(row * width + column, area.xMin + (column + 0.5f) / density, z);
			}
		}

		private static float Falloff(float distance, float reach)
		{
			float near = 1f - Mathf.Clamp01(distance / Mathf.Max(reach, 0.001f));
			return near * near;
		}

		private static float Jitter(int first, int second, int salt)
		{
			float wave = Mathf.Sin(first * 12.9898f + second * 78.233f + salt * 37.719f) * 43758.5453f;
			return (wave - Mathf.Floor(wave) - 0.5f) * 2f * STONE_JITTER;
		}

		private static byte ToByte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
	}
}

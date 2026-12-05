using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	// 먼 큰 덩어리 한 띠의 메시. 둘레 변이 적은 기둥을 세로 지층 칸으로 쌓고 윗면을 평평하게 막음
	// 기둥마다 같은 둘레 흔들림을 모든 칸에 써서 세로로 곧은 면을 유지. 정점 색은 아래 어둡고 위 밝음 + 지층 띠
	public static class RorBackdropMassMesh
	{
		public static Mesh Build(RorBackdropRecipe backdrop, RorBackdropMass mass, string name)
		{
			System.Random random = new(mass.Seed);
			List<Vector3> positions = new();
			List<Color32> colors = new();
			List<int> indices = new();
			int sides = Mathf.Max(3, mass.Sides);
			int rows = Mathf.Max(1, mass.Rows);
			float arcStart = mass.Arc.x - mass.Arc.y * 0.5f;
			for (int index = 0; index < mass.Count; index++)
			{
				float degrees = arcStart + mass.Arc.y * (float)random.NextDouble();
				float radians = degrees * Mathf.Deg2Rad;
				float distance = mass.Distance.x + mass.Distance.y * ((float)random.NextDouble() * 2f - 1f);
				float height = Mathf.Lerp(mass.Height.x, mass.Height.y, (float)random.NextDouble());
				float radius = Mathf.Lerp(mass.Width.x, mass.Width.y, (float)random.NextDouble()) * 0.5f;
				float aspect = Mathf.Lerp(mass.Aspect.x, mass.Aspect.y, (float)random.NextDouble());
				float turn = (float)random.NextDouble() * Mathf.PI * 2f;
				float[] sideScale = new float[sides];
				for (int side = 0; side < sides; side++)
					sideScale[side] = 1f + mass.Roughness * ((float)random.NextDouble() * 2f - 1f);
				float[] topDrop = new float[sides];
				for (int side = 0; side < sides; side++)
					topDrop[side] = mass.TopBreak * (float)random.NextDouble();
				float[] rowTone = new float[rows + 1];
				for (int row = 0; row <= rows; row++)
					rowTone[row] = 1f + mass.StrataContrast * ((float)random.NextDouble() * 2f - 1f);
				Vector3 center = new(backdrop.Center.x + Mathf.Cos(radians) * distance, mass.BaseHeight, backdrop.Center.y + Mathf.Sin(radians) * distance);

				int ringStart = positions.Count;
				for (int row = 0; row <= rows; row++)
				{
					float v = row / (float)rows;
					float profile = (1f - mass.Taper * v * v) * (1f + mass.Bulge * Mathf.Sin(v * Mathf.PI)) * (1f + 0.18f * (1f - v) * (1f - v));
					profile *= 1f + (row % 2 == 0 ? mass.Ledge : -mass.Ledge);
					Color rock = Color.Lerp(mass.RockDark, mass.RockLight, Mathf.Pow(v, 0.7f)) * rowTone[row];
					for (int side = 0; side < sides; side++)
					{
						float around = turn + side * Mathf.PI * 2f / sides;
						float ringRadius = radius * profile * sideScale[side] * (1f + mass.RowJitter * ((float)random.NextDouble() * 2f - 1f));
						float rise = height * (v - (row == rows ? topDrop[side] : 0f));
						positions.Add(new Vector3(center.x + Mathf.Cos(around) * ringRadius * aspect, center.y + rise, center.z + Mathf.Sin(around) * ringRadius));
						colors.Add(new Color(Mathf.Clamp01(rock.r), Mathf.Clamp01(rock.g), Mathf.Clamp01(rock.b)));
					}
				}
				for (int row = 0; row < rows; row++)
				{
					for (int side = 0; side < sides; side++)
					{
						int a = ringStart + row * sides + side;
						int b = ringStart + row * sides + (side + 1) % sides;
						int c = a + sides;
						int d = b + sides;
						indices.AddRange(new[] { a, c, b, b, c, d });
					}
				}

				// 윗면은 정점을 따로 둬 평평하고 밝게
				int capStart = positions.Count;
				int topRing = ringStart + rows * sides;
				Color capColor = mass.RockLight;
				for (int side = 0; side < sides; side++)
				{
					positions.Add(positions[topRing + side]);
					colors.Add(capColor);
				}
				float topMean = 0f;
				for (int side = 0; side < sides; side++)
					topMean += topDrop[side] / sides;
				positions.Add(new Vector3(center.x, center.y + height * (1f - topMean), center.z));
				colors.Add(capColor);
				for (int side = 0; side < sides; side++)
					indices.AddRange(new[] { capStart + sides, capStart + (side + 1) % sides, capStart + side });
			}
			Mesh mesh = new() { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.SetVertices(positions);
			mesh.SetColors(colors);
			mesh.SetTriangles(indices, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}

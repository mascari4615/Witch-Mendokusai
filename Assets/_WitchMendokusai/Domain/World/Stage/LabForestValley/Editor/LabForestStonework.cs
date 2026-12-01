#if UNITY_EDITOR
using UnityEngine;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private void BuildStonework(Transform parent, Geometry shadows, Material legacy, Material slate)
		{
			Geometry retainingWall = new Geometry();
			for (int i = 0; i < 25; ++i)
			{
				float z = 3f + i * 1.18f;
				float side = -1f;
				if (z > 20f)
					side = 1f;
				if (z > 17f && z < 22f)
					continue;
				float x = LabForestWalk.TrailX(z) + side * (2.7f + .17f * Mathf.Sin(z * .81f));
				float ground = Height(x, z);
				float stack = z < 20f ? 1f : .65f;
				Vector3 position = new Vector3(x, ground - .19f, z);
				Slate(retainingWall, position, new Vector3(Range(.48f, .73f), .73f * stack, Range(.61f, .76f)), .21f);
				Slate(retainingWall, position + new Vector3(side * .13f, .49f * stack, .33f),
					new Vector3(Range(.43f, .59f), Range(.43f, .54f) * stack, Range(.51f, .67f)), .58f);
				if (i % 4 == 0)
					Slate(retainingWall, position + new Vector3(side * .15f, .83f * stack, .20f),
						new Vector3(.47f, .30f * stack, .62f), .74f);
				Contact(shadows, x, z, 1.17f, 1.03f, .36f);
			}
			SceneMesh(parent, "Stacked slate along the trail", retainingWall, legacy, slate);

			Geometry boulders = new Geometry();
			for (int i = 0; i < 100; ++i)
			{
				float z = i < 40 ? Range(-4f, 39f) : Range(35f, 103f);
				float x = i < 40 ? LabForestWalk.TrailX(z) + (i % 2 == 0 ? -1f : 1f) * Range(1.6f, 8.5f) : Range(-75f, 75f);
				if (z > 36f && z < 51f && Mathf.Abs(x - LabForestWalk.TrailX(z)) < 8f)
					continue;
				float size = i < 40 ? Range(.08f, .61f) : Range(.31f, 2.55f);
				Slate(boulders, new Vector3(x, Height(x, z) - size * .48f, z),
					new Vector3(size * Range(.8f, 1.3f), size * Range(.68f, 1.05f), size), Range(.10f, .68f));
				if (i < 40)
					Contact(shadows, x, z, size * 1.58f, size * 1.37f, .32f);
			}
			for (int shelf = 0; shelf < 37; shelf++)
			{
				float x = Range(-61f, 32f);
				float z = RiverCenter(x) + Range(8f, 15f);
				float width = Range(.65f, 2.2f);
				Slate(boulders, new Vector3(x, Height(x, z) - .6f, z),
					new Vector3(width, Range(.42f, 1.22f), width * .71f), Range(.27f, .93f));
			}
			SceneMesh(parent, "Broken slate and river outcrops", boulders, legacy, slate);

			for (int i = 0; i < 160; ++i)
			{
				float z = Range(0f, 36f);
				float x = LabForestWalk.TrailX(z) + (i % 2 == 0 ? -1f : 1f) * Range(1.97f, 4.6f);
				Contact(shadows, x, z, Range(.15f, .44f), Range(.16f, .48f), .17f);
			}
		}

		private static readonly Vector2[] CliffProfile =
		{
			new(0f, 0f), new(.13f, .14f), new(.21f, .42f), new(.38f, .48f),
			new(.46f, .68f), new(.60f, .72f), new(.72f, .94f), new(.84f, 1f), new(1f, 1f), new(1.43f, .94f)
		};

		private static Vector3 CliffPoint(float x, int course)
		{
			float river = RiverCenter(x);
			float ends = Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.InverseLerp(-112f, -97f, x), Mathf.InverseLerp(68f, 53f, x)));
			float gully = Mathf.Max(Mathf.Exp(-Mathf.Pow((x + 14f) / 6.8f, 2f)), .78f * Mathf.Exp(-Mathf.Pow((x - 31f) / 8f, 2f)));
			float ledge = Noise(x * .083f, 13.7f);
			float joint = Noise(x * .38f, 24.3f) - .5f;
			float bend = Mathf.Sin(x * .086f) * 1.5f + (ledge - .5f) * 4f + gully * 8f;
			float toe = river + 8.7f + bend * .67f;
			float ridge = Height(x, river + 35f + bend * .5f) + .7f + (ledge - .5f) * 6f - gully * 8f;
			Vector2 section = CliffProfile[course];
			float z = toe + section.x * (19.5f + bend) + joint * (course % 2 == 0 ? 1.8f : 2.7f);
			float y = Mathf.Lerp(-2.1f, ridge, section.y) + (joint + ledge - .5f) * section.y * 1.7f;
			float native = Height(x, z);
			if (course > 0 && course < 5)
				y = Mathf.Max(y, native - .08f + gully * .47f);
			float surface = Mathf.Lerp(native - 1.4f, y, ends);
			if (course == CliffProfile.Length - 1)
				surface = native - .60f;
			return new Vector3(x, surface, z);
		}

		private void BuildFarBankCliffs(Transform parent, Material slate, Material leaves)
		{
			const int columns = 121;
			Geometry rock = new Geometry();
			Geometry scrub = new Geometry();
			float[] bank = new float[columns];
			for (int i = 0; i < columns; i++)
			{
				float x = Mathf.Lerp(-112f, 68f, i / (columns - 1f));
				bank[i] = x + (Noise(i * .51f, 50f) - .5f) * 1.23f;
			}

			for (int i = 0; i < bank.Length - 1; i++)
			{
				float x = bank[i];
				float next = bank[i + 1];
				float seam = Noise(x * .33f, 8f);
				float column = Noise(x * .11f, 21f);
				Color32 baseRock = Color32.Lerp(RGB(67, 83, 98), RGB(124, 137, 143), .47f * seam + .53f * column);
				for (int course = 0; course < CliffProfile.Length - 1; course++)
				{
					Color32 strata = Color32.Lerp(baseRock, RGB(52, 67, 78), course % 2 == 0 ? .34f : .06f);
					float moss = (course == 3 || course >= 7) ? Mathf.SmoothStep(0f, .83f, column) : .08f * column;
					float bedding = Noise(x * .15f + course * 3.3f, 12f);
					Color32 upper = Color32.Lerp(strata, RGB(125, 132, 127), bedding * .32f);
					Color32 rim = Color32.Lerp(upper, RGB(103, 132, 74), moss);
					int a = AddStoneVertex(rock, CliffPoint(x, course), strata);
					AddStoneVertex(rock, CliffPoint(x, course + 1), rim);
					AddStoneVertex(rock, CliffPoint(next, course), strata);
					AddStoneVertex(rock, CliffPoint(next, course + 1), rim);
					rock.Quad(a, a + 1, a + 2, a + 3);
				}

				if (i % 2 == 0 && column > .45f && x > -101f && x < 57f)
				{
					int course = seam > .55f ? 4 : 8;
					Vector3 ledge = Vector3.Lerp(CliffPoint(x, course), CliffPoint(next, course), .5f);
					if (ledge.y > Height(ledge.x, ledge.z) - .2f)
						CrownLobe(scrub, ledge + Vector3.up * .18f, new Vector3(1.07f, .70f, .78f),
							RGB(36, 74, 56), RGB(103, 142, 72), x * .73f);
				}
			}

			MeshRenderer cliff = SceneMesh(parent, "Continuous river escarpment", rock, slate, slate);
			MeshRenderer shrubs = SceneMesh(parent, "Escarpment ledge shrubs", scrub, leaves, leaves);
			cliff.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			shrubs.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			finishingDetails.Add(cliff.gameObject);
			finishingDetails.Add(shrubs.gameObject);
		}

		private void Slate(Geometry geometry, Vector3 origin, Vector3 scale, float moss)
		{
			const int sides = 10;
			float rotate = Range(0f, 6.28f);
			float[] outline = new float[sides];
			for (int i = 0; i < sides; ++i)
				outline[i] = Range(.79f, 1.17f);
			Vector3[,] rings = new Vector3[3, sides];
			for (int ring = 0; ring < 3; ++ring)
			for (int i = 0; i < sides; ++i)
			{
				float angle = i * (Mathf.PI * 2f / sides) + rotate;
				float radius = outline[i] * (ring == 0 ? .83f : ring == 1 ? 1f : .67f);
				float height = ring == 0 ? 0f : ring == 1 ? .68f + Range(-.15f, .13f) : 1f + Range(-.11f, .10f);
				Vector3 shift = new Vector3(ring * .035f, 0f, ring * -.057f);
				rings[ring, i] = origin + Vector3.Scale(scale, new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius) + shift);
			}
			for (int i = 0; i < sides; ++i)
			{
				int next = (i + 1) % sides;
				float variation = Range(0f, 1f);
				Color32 cut = Color32.Lerp(RGB(77, 97, 114), RGB(145, 153, 158), variation);
				Color32 upper = Color32.Lerp(cut, RGB(137, 160, 93), moss * Range(.35f, 1f));
				for (int ring = 0; ring < 2; ++ring)
				{
					int face = AddStoneVertex(geometry, rings[ring, i], cut);
					AddStoneVertex(geometry, rings[ring + 1, i], ring == 1 ? upper : cut);
					AddStoneVertex(geometry, rings[ring, next], cut);
					AddStoneVertex(geometry, rings[ring + 1, next], ring == 1 ? upper : cut);
					geometry.Quad(face, face + 1, face + 2, face + 3);
				}
				int top = AddStoneVertex(geometry, origin + new Vector3(.08f * scale.x, scale.y * 1.075f, -.10f * scale.z), upper);
				AddStoneVertex(geometry, rings[2, next], upper);
				AddStoneVertex(geometry, rings[2, i], upper);
				geometry.Face(top, top + 1, top + 2);
			}
		}

		private static int AddStoneVertex(Geometry geometry, Vector3 p, Color32 color) =>
			geometry.Add(p, color, new Vector2(p.x * .62f + p.z * .49f, p.y * 1.12f + p.z * .30f));

		private static void Contact(Geometry geometry, float x, float z, float radiusX, float radiusZ, float opacity)
		{
			const int sides = 11;
			Color32 inner = RGB(21, 37, 38, (byte)(opacity * 255f));
			Color32 clear = RGB(21, 37, 38, 0);
			float baseHeight = Height(x, z) + .075f;
			int center = geometry.Add(new Vector3(x, baseHeight, z), inner, Vector2.zero);
			for (int i = 0; i < sides; ++i)
			{
				float angle = i * (Mathf.PI * 2f / sides);
				float edgeX = x + Mathf.Cos(angle) * radiusX;
				float edgeZ = z + Mathf.Sin(angle) * radiusZ;
				geometry.Add(new Vector3(edgeX, Height(edgeX, edgeZ) + .058f, edgeZ), clear, Vector2.zero);
			}
			for (int i = 0; i < sides; ++i)
				geometry.Face(center, center + 1 + (i + 1) % sides, center + 1 + i);
		}
	}
}
#endif

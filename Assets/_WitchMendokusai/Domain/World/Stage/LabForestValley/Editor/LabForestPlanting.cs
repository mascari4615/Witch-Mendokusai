#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private void ScatterTrees(Transform parent, Material leaves, Material bark)
		{
			string[] species = {"Tree_D95_101", "Tree_D95_104", "Tree_E46_102", "Tree_D120_2001", "Tree_P_2003"};
			for (int i = 0; i < 235; ++i)
			{
				float z = i < 45 ? Range(-12f, 34f) : Range(43f, 148f);
				float side = i % 2 == 0 ? -1f : 1f;
				float x;
				if (i < 45)
				{
					float spread = Mathf.Lerp(3.6f, 12f, Mathf.InverseLerp(19f, 34f, z));
					x = LabForestWalk.TrailX(z) + side * Range(spread, i < 13 ? spread + 2f : 28f);
				}
				else
				{
					x = Range(-112f, 112f);
					if (i >= 145)
					{
						int grove = i % 4;
						float centerX = grove * 21f - 32f;
						x = centerX + Range(-13f, 13f);
						z = RiverCenter(x) + 18f + Range(0f, 24f);
					}
					if (z < 105f && Mathf.Abs(x) < 14f)
						continue;
					if (Mathf.Abs(z - RiverCenter(x)) < 11f)
						continue;
				}

				if (i < 13)
				{
					BuildBroadleaf(parent, $"Trail broadleaf {i + 1}", new Vector3(x, Height(x, z) - .18f, z), Range(6.4f, 9.1f), leaves, bark);
					continue;
				}

				string type = species[random.Next(species.Length)];
				float yaw = Range(0f, 360f);
				float size = i < 145 ? Range(.61f, 1.23f) : Range(.49f, .83f);
				Vector3 scale = new Vector3(size * Range(.82f, 1.05f), size * Range(1f, 1.35f), size);
				Vector3 foot = new(x, Height(x, z) - .22f, z);
				if (i < 45 && Mathf.Abs(x - LabForestWalk.TrailX(z)) < 15f)
				{
					BuildBroadleaf(parent, $"Trail canopy {i + 1}", foot, 6.8f * scale.y, leaves, bark, new System.Random(2817 + i));
					continue;
				}

				GameObject treePrefab = Load<GameObject>(Forest + type + ".prefab");
				GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, parent);
				tree.transform.SetLocalPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
				tree.transform.localScale = scale;
				foreach (MeshRenderer renderer in tree.GetComponentsInChildren<MeshRenderer>(true))
				{
					Material[] original = renderer.sharedMaterials;
					Material[] improved = original.Select(material => TreeMaterial(material, i % 3)).ToArray();
					surfaces.Add(new LabForestLook.Surface(renderer, original, improved));
				}
			}
		}

		private Material TreeMaterial(Material original, int variation)
		{
			if (original == null || original.HasProperty("_BaseColor") == false)
				return original;
			if (treeMaterials.TryGetValue((original, variation), out Material saved))
				return saved;

			bool wood = original.name.Contains("Limb", StringComparison.OrdinalIgnoreCase);
			bool interior = original.name.Contains("Inner", StringComparison.OrdinalIgnoreCase) || original.name.Contains("Blob", StringComparison.OrdinalIgnoreCase);
			Color pigment = wood ? RGB(236, 205, 184) : interior ? RGB(173, 224, 198) : RGB(231, 245, 170);
			Color varied = Color.Lerp(pigment, wood ? RGB(206, 224, 218) : RGB(182, 215, 214), variation * .22f);
			Material material = new Material(original);
			material.SetColor("_BaseColor", original.GetColor("_BaseColor") * Color.Lerp(Color.white, varied, .69f));
			saved = Save(material, $"{original.name} valley {variation + 1}");
			treeMaterials.Add((original, variation), saved);
			return saved;
		}

		private void ScatterGrass(Transform parent, Geometry land, Material legacy, Material meadow, Material turf)
		{
			for (int patch = 0; patch < 8; ++patch)
			{
				Geometry grass = new Geometry();
				Geometry flowers = new Geometry();
				float begin = -7f + patch * 7f;
				for (int i = 0; i < 2300; ++i)
				{
					float z = begin + Range(0f, 7.4f);
					float lateral = Range(1.84f, i < 1730 ? 7.1f : 16f);
					float x = LabForestWalk.TrailX(z) + (i % 2 == 0 ? lateral : -lateral);
					float patchNoise = Noise(x * .22f, z * .24f);
					if (patchNoise < (lateral < 5f ? .20f : .32f))
						continue;
					float h = Height(x, z);
					float sunlit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17f, 32f, z));
					Color32 baseColor = Color32.Lerp(RGB(47, 86, 66), RGB(77, 105, 54), sunlit);
					Color32 tip = Color32.Lerp(RGB(117, 157, 95), RGB(153, 183, 102), sunlit);
					tip = Color32.Lerp(tip, RGB(92, 130, 76), Range(0f, .45f));
					float height = Range(.10f, .42f) * (0.75f + patchNoise * .55f);
					Vector3 root = new Vector3(x, h - .02f, z);
					for (int blade = 0; blade < 4; ++blade)
					{
						float angle = Range(0f, Mathf.PI * 2f);
						float length = height * Range(.58f, 1.16f);
						float width = Range(.0055f, .014f);
						if (lateral >= 5.2f)
							Blade(grass, root, angle, length, width, baseColor, tip);
					}
					if (i % 51 == 0 && lateral < 6f)
						Bloom(flowers, root, height * 1.18f, i % 3 == 0 ? RGB(214, 191, 234) : RGB(246, 230, 169));
				}
				SceneMesh(parent, $"Grass clumps {patch + 1}", grass, legacy, turf).shadowCastingMode = ShadowCastingMode.Off;
				if (flowers.Indices.Count > 0)
				{
					MeshRenderer blooms = SceneMesh(parent, $"Trail flowers {patch + 1}", flowers, meadow, meadow);
					blooms.shadowCastingMode = ShadowCastingMode.Off;
					finishingDetails.Add(blooms.gameObject);
				}
			}

			BuildFineTurf(parent, land, legacy, turf);

			Geometry ferns = new Geometry();
			for (int i = 0; i < 64; ++i)
			{
				float z = Range(-2f, 39f);
				float x = LabForestWalk.TrailX(z) + Range(2.4f, 7.5f) * (i % 2 == 0 ? -1f : 1f);
				Vector3 root = new(x, Height(x, z), z);
				for (int frond = 0; frond < 5; ++frond)
					Fern(ferns, root, (frond + Range(-.27f, .27f)) * 1.26f, Range(.32f, .66f));
			}
			SceneMesh(parent, "Woodland ferns", ferns, legacy, meadow).shadowCastingMode = ShadowCastingMode.Off;
		}

		private void BuildFineTurf(Transform parent, Geometry land, Material legacy, Material turf)
		{
			System.Random seed = new System.Random(93707);
			float Sample() => (float)seed.NextDouble();
			System.Random groundCoverSeed = new System.Random(38129);
			float SampleCover() => (float)groundCoverSeed.NextDouble();
			for (int patch = 0; patch < 8; patch++)
			{
				Geometry blades = new Geometry();
				float start = -8f + patch * 7f;
				for (int side = -1; side <= 1; side += 2)
				for (int row = 0; row < 24; row++)
				for (int column = 0; column < 55; column++)
				{
					float z = start + (row + Sample()) * (7f / 24f);
					float distance = .97f + (column + Sample()) * .29f;
					float x = TrailCenter(z) + side * distance;
					float verge = TrailHalfWidth(z, side);
					float fill = Mathf.SmoothStep(.10f, 1f, Mathf.InverseLerp(verge - .22f, verge + .33f, distance));
					float sweep = Noise(x * .30f + z * .07f, z * .18f - x * .09f);
					float fine = Noise(x * .90f, z * .73f);
					float edge = Mathf.SmoothStep(1f, .16f, Mathf.InverseLerp(10f, 17f, distance));
					float colony = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.33f, .70f, sweep * .58f + fine * .42f));
					float undergrowth = Noise(x * 2.9f - z * 1.2f, z * 2.55f);
					float meadowFlow = Noise(x * 1.68f + z * .64f, z * 1.18f - x * .31f);
					if (distance < 9f && SampleCover() < fill * Mathf.Lerp(.60f, 1f, undergrowth))
					{
						float patchDensity = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.33f, .65f, meadowFlow));
						int groups = Mathf.RoundToInt(Mathf.Lerp(1f, 4f, patchDensity * fill));
						float groupDirection = SampleCover() * 2f * Mathf.PI;
						for (int group = 0; group < groups; group++)
						{
							float turn = groupDirection + group * 2.399963f;
							float drift = Mathf.Lerp(.05f, .17f, SampleCover()) * fill;
							float centerX = x + Mathf.Cos(turn) * drift;
							float centerZ = z + Mathf.Sin(turn) * drift;
							float coverHeight = Mathf.Lerp(.105f, .195f, undergrowth) * Mathf.Lerp(.71f, 1.11f, SampleCover()) * Mathf.Lerp(.57f, 1f, fill);
							Color32 coverRoot = Color32.Lerp(RGB(61, 106, 57), RGB(86, 129, 73), fine);
							Color32 coverTip = Color32.Lerp(RGB(120, 159, 95), RGB(154, 186, 113), sweep * .6f + SampleCover() * .4f);
							int coverCount = Mathf.RoundToInt(Mathf.Lerp(4f, 8f, undergrowth));
							for (int i = 0; i < coverCount; i++)
							{
								float direction = turn + i * 2.399963f;
								float offset = Mathf.Lerp(.007f, .052f, SampleCover());
								float cx = centerX + Mathf.Cos(direction) * offset;
								float cz = centerZ + Mathf.Sin(direction) * offset;
								Vector3 basePoint = new Vector3(cx, LandHeight(land, cx, cz) - .007f, cz);
								float length = coverHeight * Mathf.Lerp(.73f, 1.31f, SampleCover());
								TurfBlade(blades, basePoint, direction, length, Mathf.Lerp(.011f, .021f, SampleCover()),
									Mathf.Lerp(.47f, .82f, SampleCover()), coverRoot, coverTip);
							}
						}
					}
					if (Sample() > fill * edge * Mathf.Lerp(.64f, .98f, colony))
						continue;

					float heading = Sample() * (2f * Mathf.PI);
					float height = Mathf.Lerp(.085f, .192f, colony);
					height *= Mathf.Lerp(.51f, 1f, fill);
					Color32 rootColor = Color32.Lerp(RGB(50, 97, 53), RGB(87, 126, 72), fine);
					Color32 tips = Color32.Lerp(RGB(111, 154, 86), RGB(158, 187, 120), sweep);
					Vector3 root = new(x, 0f, z);
					int leafCount = distance < 9f ? Mathf.RoundToInt(Mathf.Lerp(6f, 13f, colony)) : 6;
					for (int i = 0; i < leafCount; i++)
					{
						float leaf = Sample();
						float direction = heading + i * 2.399963f + (Sample() - .5f) * .48f;
						float scatter = Mathf.Lerp(.021f, .082f, Sample()) * Mathf.Lerp(1.27f, .76f, colony);
						Vector3 point = new Vector3(Mathf.Cos(direction) * scatter, 0f, Mathf.Sin(direction) * scatter);
						Vector3 bladeRoot = root + point;
						bladeRoot.y = LandHeight(land, bladeRoot.x, bladeRoot.z) - .012f;
						float width = Sample();
						float tint = Sample();
						// Short leaves cover the ground underneath the taller tuft silhouette.
						bool shortLeaf = i % 3 != 0;
						float length = height * (shortLeaf ? Mathf.Lerp(.63f, 1.04f, leaf) : Mathf.Lerp(1.03f, 1.47f, leaf));
						float halfWidth = Mathf.Lerp(.008f, .018f, width) * (shortLeaf ? 1f : .80f);
						float lean = Mathf.Lerp(.20f, .60f, leaf) * (shortLeaf ? 1f : .72f);
						TurfBlade(blades, bladeRoot, direction, length, halfWidth, lean,
							rootColor, Color32.Lerp(tips, rootColor, tint * .28f));
					}
				}
				MeshRenderer renderer = SceneMesh(parent, $"Fine turf {patch + 1}", blades, legacy, turf);
				renderer.shadowCastingMode = ShadowCastingMode.Off;
				finishingDetails.Add(renderer.gameObject);
			}
		}

		private static void TurfBlade(Geometry grass, Vector3 root, float angle, float height, float width,
			float lean, Color32 baseColor, Color32 tip)
		{
			Vector3 forward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			Vector3 side = new Vector3(-forward.z, 0f, forward.x) * width;
			// Deterministic variation avoids repeating the same curl across a tuft.
			float shape = Noise(root.x * 15.7f + angle, root.z * 17.3f - angle);
			float pitch = Mathf.Lerp(1.58f, 2.02f, shape);
			float tipHeight = Mathf.Lerp(.76f, .99f, shape);
			float bend = Mathf.Lerp(.27f, 1.32f, shape);
			float twist = Mathf.Sin(angle * 2.3f + root.x * 4.1f) * Mathf.Lerp(.15f, .88f, shape);
			Vector3 fold = (Vector3.up - forward * .38f) * (width * Mathf.Lerp(.25f, .51f, shape));
			int row = 0;
			for (int segment = 0; segment < 3; segment++)
			{
				float t = segment * .32f;
				float taper = segment == 0 ? .58f : 1.09f - t * Mathf.Lerp(.88f, 1.21f, shape);
				Vector3 point = root + forward * (height * lean * t * (.22f + .78f * t))
					+ Vector3.up * (height * t * (pitch - (pitch - tipHeight) * t));
				point += forward * (height * lean * (bend - 1f) * t * t * t);
				Vector3 turn = side * (twist * t * t);
				Color32 color = Color32.Lerp(baseColor, tip, t);
				row = grass.Add(point + turn - side * taper, Color32.Lerp(color, baseColor, .25f), new Vector2(0f, t));
				grass.Add(point + turn + fold * (taper * t), color, new Vector2(.5f, t));
				grass.Add(point + turn + side * (taper * .87f), Color32.Lerp(color, baseColor, .11f), new Vector2(1f, t));
				if (segment == 0)
					continue;
				grass.Quad(row - 2, row - 3, row + 1, row);
				grass.Quad(row - 1, row - 2, row + 2, row + 1);
			}
			int pointIndex = grass.Add(root + forward * (height * lean * bend) + Vector3.up * (height * tipHeight) + side * twist,
				tip, new Vector2(.5f, 1f));
			grass.Face(row + 1, row, pointIndex);
			grass.Face(row + 2, row + 1, pointIndex);
		}

		private static void Blade(Geometry grass, Vector3 root, float angle, float height, float width, Color32 baseColor, Color32 tip)
		{
			Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			Vector3 side = new Vector3(-direction.z, 0f, direction.x) * width;
			int start = grass.Add(root - side * .58f, baseColor, Vector2.zero);
			grass.Add(root + side * .58f, baseColor, Vector2.right);
			for (int segment = 1; segment <= 3; segment++)
			{
				float t = segment * .24f;
				float taper = 1f - t * .83f;
				Vector3 point = root + direction * (height * t * t * .68f) + Vector3.up * (height * Mathf.Sin(t * 1.4f));
				Color32 tint = Color32.Lerp(baseColor, tip, t);
				grass.Add(point - side * taper, tint, new Vector2(0f, t));
				grass.Add(point + side * taper, tint, new Vector2(1f, t));
				int previous = start + (segment - 1) * 2;
				grass.Quad(previous + 1, previous, previous + 3, previous + 2);
			}
			grass.Add(root + direction * height * .68f + Vector3.up * height, tip, new Vector2(.5f, 1f));
			grass.Face(start + 7, start + 6, start + 8);
		}

		private static void Fern(Geometry geometry, Vector3 root, float angle, float length)
		{
			Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			Vector3 side = new Vector3(-direction.z, 0f, direction.x);
			for (int step = 1; step < 9; ++step)
			{
				float t = step / 10f;
				Vector3 point = root + direction * length * t + Vector3.up * (Mathf.Sin(t * 2f) * length * .72f);
				float size = Mathf.Sin(t * Mathf.PI) * length * .29f;
				for (int sign = -1; sign <= 1; sign += 2)
				{
					int leaf = geometry.Add(point - direction * size * .32f, RGB(61, 104, 57), Vector2.zero);
					geometry.Add(point + direction * size * .44f, RGB(83, 132, 68), Vector2.right);
					geometry.Add(point + side * sign * size + direction * size * .30f + Vector3.up * size * .18f,
						RGB(130, 164, 83), Vector2.up);
					geometry.Face(leaf, leaf + 1, leaf + 2);
				}
			}
		}

		private static void Bloom(Geometry geometry, Vector3 root, float height, Color32 tint)
		{
			Blade(geometry, root, 0f, height, .01f, RGB(57, 91, 48), RGB(116, 156, 72));
			Vector3 head = root + new Vector3(height * .68f, height, 0f);
			for (int petal = 0; petal < 5; ++petal)
			{
				float a = petal * 1.257f;
				Vector3 axis = new Vector3(Mathf.Cos(a), .23f, Mathf.Sin(a));
				Vector3 side = Vector3.Cross(Vector3.up, axis) * .029f;
				int index = geometry.Add(head, RGB(226, 168, 67), Vector2.zero);
				geometry.Add(head + axis * .065f + side, tint, Vector2.right);
				geometry.Add(head + axis * .083f, tint, Vector2.one);
				geometry.Add(head + axis * .065f - side, tint, Vector2.up);
				geometry.Quad(index, index + 1, index + 3, index + 2);
			}
		}
	}
}
#endif

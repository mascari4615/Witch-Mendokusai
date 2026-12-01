using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private static void BuildSluice(Transform geometry, Transform art, Material stone, Material wood,
			Material copper, Material paving, Material water)
		{
			SurfaceMesh masonry = new();
			SurfaceMesh carpentry = new();
			SurfaceMesh hardware = new();
			SurfaceMesh bed = new();
			SurfaceMesh stream = new();

			AddEmbeddedArch(masonry, -4.9f, 7.4f, 5.1f, 1.27f, 2.80f, 0.86f);
			AddEmbeddedArch(masonry, -4.2f, 25.8f, 4.55f, 1.43f, 2.84f, 0.72f);

			// Timber leaves tucked above the channel on the upstream side.
			const float sluiceZ = 9.15f;
			for (int i = 0; i < 14; i++)
			{
				float x = Mathf.Lerp(-9.55f, -1.55f, i / 13f);
				float end = 2.92f + 0.22f * Mathf.PerlinNoise(i * 1.17f, 22);
				carpentry.Beam(new(x, end, sluiceZ), new(x, 4.23f, sluiceZ), 0.49f, 0.32f);
				hardware.Beam(new(x, 3.31f, sluiceZ - 0.22f), new(x, 3.56f, sluiceZ - 0.22f), 0.13f, 0.08f);
			}
			carpentry.Beam(new(-10.05f, 3.67f, sluiceZ), new(0f, 3.67f, sluiceZ), 0.24f, 0.44f);
			carpentry.Beam(new(-10.05f, 4.22f, sluiceZ), new(0f, 4.22f, sluiceZ), 0.24f, 0.44f);

			// Rock footing on the outside of the mouth. Weathered masonry tapers into it.
			foreach (Vector2 p in new Vector2[] { new(-12.6f, 6.7f), new(1.25f, 7.0f), new(-11.4f, 26.3f) })
			{
				float y = LandHeight(p.x, p.y);
				for (int i = 0; i < 5; i++)
				{
					float width = Mathf.Lerp(2.75f, 1.22f, i / 4f);
					float skew = Mathf.Sin(i * 2.2f + p.x) * 0.18f;
					masonry.Box(new Vector3(p.x + skew, y + 0.36f + i * 0.65f, p.y + i * 0.12f),
						Vector3.right * width * 0.5f, Vector3.up * 0.32f, Vector3.forward * (0.87f - i * 0.08f));
				}
			}

			// Only the side remnants of the cut-stone channel are exposed.
			for (int i = 0; i < 18; i++)
			{
				float z = 8.15f + i * 0.94f;
				float x = -9.65f + Mathf.Sin(z * 0.27f) * 0.50f;
				Vector3 foot = Ground(x, z) - Vector3.up * 0.03f;
				bed.Box(foot, Vector3.right * (0.23f + 0.10f * Mathf.PerlinNoise(z, x)),
					Vector3.up * 0.11f, Vector3.forward * 0.38f);
			}

			const float spillZ = 7f;
			Vector3 head = Ground(WestLip(spillZ), spillZ) - Vector3.up * 0.18f;
			AddGrid(stream, (u, v) =>
			{
				float spread = 0.34f + v * 0.62f;
				return head + new Vector3(0.40f + v * v * 2.45f, -v * 24f, (u * 2f - 1f) * spread);
			}, 5, 14, Vector3.right);

			BakeMesh(geometry, "Sluice masonry and abutments", "GateArches", masonry, stone, solid: true);
			BakeMesh(geometry, "Raised timber water gate", "GateTimber", carpentry, wood, solid: true);
			BakeMesh(art, "Sluice fasteners", "GateCopper", hardware, copper);
			BakeMesh(art, "Old channel edging", "GatePaving", bed, paving);
			BakeMesh(art, "Runoff below the cliff lip", "SluiceFlow", stream, water);
		}

		private static void AddEmbeddedArch(SurfaceMesh mesh, float x, float z, float radius, float spring, float rise, float depth)
		{
			const int count = 17;
			Vector3 Curve(float a, float band)
			{
				float jitter = Mathf.Sin(a * 8.2f + z) * 0.06f;
				return new Vector3(x + Mathf.Cos(a) * (radius + band + jitter),
					spring + Mathf.Sin(a) * (rise + band + jitter), z + Mathf.Sin(a * 4.5f) * 0.16f);
			}

			for (int i = 0; i < count; i++)
			{
				float a = i * Mathf.PI / count + 0.004f;
				float b = (i + 1) * Mathf.PI / count - 0.004f;
				float band = 0.52f + 0.16f * Mathf.PerlinNoise(i * 1.21f, z);
				mesh.Extrude(Curve(a, 0), Curve(a, band), Curve(b, band), Curve(b, 0), Vector3.forward * depth);
			}

			foreach (float side in new[] { -1f, 1f })
			{
				float jamb = x + side * (radius + 0.27f);
				float ground = LandHeight(jamb, z) - 0.21f;
				for (int i = 0; i < 4; i++)
				{
					float low = Mathf.Lerp(ground, spring, i / 4f);
					float high = Mathf.Lerp(ground, spring, (i + 1) / 4f) + 0.025f;
					float extent = i == 0 ? 0.47f : 0.36f + i * 0.015f;
					mesh.Box(new Vector3(jamb, (low + high) * 0.5f, z + 0.1f * Mathf.Sin(i * 2.4f)),
						Vector3.right * extent, Vector3.up * (high - low) * 0.5f, Vector3.forward * depth);
				}
			}
		}

		private static void BuildCrossing(Transform geometry, Transform art, Material stone, Material wood,
			float nearZ, float diagonal, bool ancient)
		{
			SurfaceMesh deck = new();
			SurfaceMesh supports = new();
			float farZ = nearZ + diagonal;
			Vector3 start = Ground(WestLip(nearZ) - 1.55f, nearZ);
			Vector3 end = Ground(EastLip(farZ) + 1.55f, farZ);
			Vector3 side = Vector3.Cross(Vector3.up, end - start).normalized;
			float width = ancient ? 5.7f : 4.55f;
			Vector3 Path(float t)
			{
				float arc = Mathf.Sin(t * Mathf.PI);
				return Vector3.Lerp(start, end, t) + Vector3.up * (0.125f + arc * (ancient ? 0.62f : 0.22f))
					+ side * (arc * 0.50f);
			}

			const int segments = 13;
			for (int i = 0; i < segments; i++)
			{
				float a = i / (float)segments;
				float b = (i + 1) / (float)segments;
				Vector3 p = Path(a);
				Vector3 q = Path(b);
				Vector3 edge = side * (width * 0.5f);
				float slab = ancient ? 0.43f : 0.16f;
				deck.Quad(p - edge, q - edge, q + edge, p + edge, Vector3.up);
				foreach (float sign in new[] { -1f, 1f })
				{
					Vector3 face = edge * sign;
					deck.Quad(p + face, q + face, q + face - Vector3.up * slab, p + face - Vector3.up * slab, side * sign);
					Vector3 rp = p + face * 0.94f + Vector3.up * (ancient ? 0.32f : 0.72f);
					Vector3 rq = q + face * 0.94f + Vector3.up * (ancient ? 0.32f : 0.72f);
					if (i != 0 && i != segments - 1)
					{
						deck.Beam(rp, rq, ancient ? 0.64f : 0.15f, ancient ? 0.46f : 0.21f);
						if (ancient == false && (i == 1 || i % 3 == 0 || i == segments - 2))
							deck.Beam(rp + Vector3.up * 0.12f, rp - Vector3.up * 0.88f, 0.24f, 0.24f);
					}
				}
			}

			foreach (float t in new[] { 0.13f, 0.87f })
			{
				Vector3 footing = Path(t) - Vector3.up * 0.45f;
				for (int i = 0; i < 6; i++)
				{
					Vector3 middle = footing - Vector3.up * (i * 0.65f);
					float spread = width * 0.53f + i * 0.42f;
					supports.Beam(middle - side * spread, middle + side * spread, 0.68f, 2.15f + i * 0.26f);
				}
			}
			if (ancient)
			{
				for (int i = 0; i < 15; i++)
				{
					float a = i / 15f;
					float b = (i + 1) / 15f;
					Vector3 p = Path(a) - Vector3.up * (3.85f - 3.15f * Mathf.Sin(a * Mathf.PI));
					Vector3 q = Path(b) - Vector3.up * (3.85f - 3.15f * Mathf.Sin(b * Mathf.PI));
					supports.Beam(p, q, 0.96f, width * 1.01f);
				}
			}
			else
			{
				foreach (float sign in new[] { -1f, 1f })
				{
					Vector3 edge = side * (width * 0.37f * sign);
					supports.Beam(start + edge - Vector3.up * 3.7f, Path(0.43f) + edge - Vector3.up * 0.26f, 0.39f, 0.41f);
					supports.Beam(end + edge - Vector3.up * 3.7f, Path(0.57f) + edge - Vector3.up * 0.26f, 0.39f, 0.41f);
				}
			}

			string key = ancient ? "South" : "North";
			string name = ancient ? "Old stone crossing" : "Upper timber crossing";
			BakeMesh(geometry, name, key + "CrossingDeck", deck, ancient ? stone : wood, solid: true);
			BakeMesh(art, name + " supports", key + "CrossingPiers", supports, stone);
		}

		private static void BuildWoodland(Transform geometry, Transform art, Material terrain)
		{
			SurfaceMesh boulders = new();
			SurfaceMesh grasses = new();
			SurfaceMesh loose = new();
			(Vector2 Point, Vector3 Size)[] rockyKnolls =
			{
				(new(-12, -11), new(6.8f, 3.0f, 5.8f)), (new(8.5f, 17), new(4.4f, 3.1f, 5.4f)),
				(new(-29, 20), new(13f, 6f, 9f)), (new(-32, -6), new(11f, 4.8f, 7.2f)),
				(new(-20, 33), new(6.3f, 3.8f, 8.1f)), (new(-9, 45), new(11f, 4.2f, 6.9f)),
				(new(38, 13), new(8.2f, 4.2f, 12f)), (new(46, -4), new(9.9f, 6.3f, 8.1f)),
				(new(43, 44), new(7.9f, 3.6f, 9.8f)), (new(4.9f, 48), new(4.4f, 3.3f, 6.8f)),
				(new(-7.5f, 18.5f), new(4.7f, 3.4f, 3.9f))
			};
			for (int i = 0; i < rockyKnolls.Length; i++)
			{
				(Vector2 Point, Vector3 Size) item = rockyKnolls[i];
				Vector3 p = Ground(item.Point.x, item.Point.y);
				AddNaturalRock(boulders, p, item.Size, i * 3.76f + 3);
				for (int j = 0; j < 6; j++)
				{
					float angle = (j * 0.93f + i) * 1.27f;
					Vector2 off = new(Mathf.Cos(angle) * item.Size.x * 0.58f, Mathf.Sin(angle) * item.Size.z * 0.58f);
					Vector3 tuft = Ground(p.x + off.x, p.z + off.y);
					grasses.Plant(tuft, 0.62f + Mathf.PerlinNoise(i * 1.55f, j * 2.13f) * 1.39f, angle);
					if (j % 3 == 0)
						AddNaturalRock(loose, tuft, new(0.34f + j * 0.09f, 0.23f + j * 0.026f, 0.55f), angle);
				}
			}

			foreach (float z in new[] { -20f, -3f, 14f, 28f, 43f, 51f })
			{
				for (int i = 0; i < 7; i++)
				{
					float along = z + Mathf.Sin(i * 1.57f) * (1.8f + i * 0.34f);
					float lip = WestLip(along);
					Vector3 p = Ground(lip - (1.1f + (i % 3) * 0.55f), along);
					AddNaturalRock(loose, p, new(0.39f + i * 0.06f, 0.11f + i * 0.025f, 0.48f), z + i);
					if (i % 2 == 0)
						grasses.Plant(p, 0.64f + i * 0.07f, z + i * 1.41f);
				}
			}

			BakeMesh(geometry, "Broken bankside rock outcrops", "Outcrops", boulders, terrain, solid: true);
			BakeMesh(art, "Pebble seams at old bank edges", "QuarryLip", loose, terrain);
			BakeMesh(art, "Ferns among scree and tree roots", "RiverbankFerns", grasses, Load<Material>(FOREST + "/Forest_Fern.mat"));

			GameObject[] prefabs =
			{
				Load<GameObject>(FOREST + "/Tree_D95_101.prefab"),
				Load<GameObject>(FOREST + "/Tree_E46_102.prefab"),
				Load<GameObject>(FOREST + "/Tree_P_2003.prefab")
			};
			Vector2[] stands =
			{
				new(-28, -27), new(-38, -17), new(-34, 7), new(-31, 27), new(-30, 46),
				new(-14, 50), new(3, 59), new(43, -20), new(49, -8), new(49, 22), new(46, 49), new(38, 55)
			};
			Transform forest = Child(art, "Alder and pine groves");
			for (int i = 0; i < stands.Length; i++)
			{
				for (int j = 0; j < 3; j++)
				{
					float angle = i * 1.11f + j * 2.399f;
					Vector2 p = stands[i] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (j == 0 ? 0f : 3.5f + j);
					PlantTree(forest, prefabs[(i + 2 * j) % prefabs.Length], Ground(p.x, p.y), i * 3 + j);
				}
			}
			PlantTree(forest, prefabs[0], RidgePoint(12.8f, 0.15f), 41);
			PlantTree(forest, prefabs[1], RidgePoint(20.5f, 0.82f), 47);
			PlantTree(forest, prefabs[2], RidgePoint(29, 0.12f), 51);
		}

		private static void PlantTree(Transform forest, GameObject prefab, Vector3 position, int seed)
		{
			GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, forest);
			tree.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, seed * 84f, 0f));
			tree.transform.localScale = Vector3.one * (0.69f + 0.67f * Mathf.PerlinNoise(seed * 0.49f, 61f));
			foreach (Collider collider in tree.GetComponentsInChildren<Collider>(true))
				collider.enabled = false;
		}

		private static void AddNaturalRock(SurfaceMesh mesh, Vector3 root, Vector3 size, float seed)
		{
			const int sides = 9;
			const int layers = 4;
			Vector3[,] contour = new Vector3[layers, sides];
			for (int layer = 0; layer < layers; layer++)
			{
				float t = layer / (float)(layers - 1);
				float drop = layer == 0 ? -0.22f : t;
				for (int i = 0; i < sides; i++)
				{
					float a = i * Mathf.PI * 2f / sides + layer * 0.12f;
					float n = Mathf.PerlinNoise(i * 0.62f + seed, layer * 0.91f + 43);
					float weight = (1.08f - 0.71f * t * t) * (0.73f + n * 0.43f);
					contour[layer, i] = root + new Vector3(
						(Mathf.Cos(a) * weight + Mathf.Sin(seed) * t * 0.27f) * size.x * 0.5f,
						(drop + (n - 0.48f) * (0.11f + t * 0.15f)) * size.y,
						(Mathf.Sin(a) * weight + Mathf.Cos(seed) * t * 0.29f) * size.z * 0.5f);
				}
			}

			Vector3 cap = root + new Vector3(Mathf.Sin(seed) * size.x * 0.11f, size.y * 1.025f,
				Mathf.Cos(seed) * size.z * 0.15f);
			for (int i = 0; i < sides; i++)
			{
				int next = (i + 1) % sides;
				Vector3 outwards = (contour[0, i] + contour[0, next]) * 0.5f - root;
				outwards.y = 0;
				for (int layer = 1; layer < layers; layer++)
					mesh.Quad(contour[layer - 1, i], contour[layer - 1, next], contour[layer, next], contour[layer, i], outwards);
				mesh.Tri(contour[layers - 1, i], contour[layers - 1, next], cap, Vector3.up);
			}
		}
	}
}

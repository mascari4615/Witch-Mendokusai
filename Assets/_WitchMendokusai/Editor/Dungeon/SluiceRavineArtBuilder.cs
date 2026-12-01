using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WitchMendokusai.EditorTools
{
	public static partial class SluiceRavineArtBuilder
	{
		private const string STAGES = "Assets/_WitchMendokusai/Domain/World/Stage";
		private const string STAGE = STAGES + "/1098_SluiceRavine";
		private const string ART = STAGE + "/Art";
		private const string FOREST = STAGES + "/1003_Forest/Art";
		private const string PREFAB = STAGE + "/Stage_SluiceRavine.prefab";
		private const string ART_ROOT = "Sluice Ravine Environment";

		[MenuItem("WM/Dungeon/Bake Sluice Ravine Environment")]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
				throw new InvalidOperationException("Exit Play Mode before baking the Sluice Ravine environment.");
			if (!AssetDatabase.IsValidFolder(ART))
				AssetDatabase.CreateFolder(STAGE, "Art");

			Material terrain = MakeTerrainMaterial();
			Material stone = MakeSurface("WeatheredLimestone", Stone);
			Material wood = MakeSurface("WaterwornOak", Oak);
			Material copper = MakeSurface("PatinatedCopper", Copper);
			Material pavers = MakeSurface("SpillwayPavers", Paving);

			GameObject stage = PrefabUtility.LoadPrefabContents(PREFAB);
			try
			{
				Transform geometry = stage.transform.Find("Sluice ravine geometry");
				if (geometry == null)
					throw new InvalidOperationException("Missing Stage 1098 geometry.");
				Transform oldArt = stage.transform.Find(ART_ROOT);
				if (oldArt)
					Object.DestroyImmediate(oldArt.gameObject);
				Transform oldRails = geometry.Find("Bridge parapet collision");
				if (oldRails)
					Object.DestroyImmediate(oldRails.gameObject);
				Transform art = Child(stage.transform, ART_ROOT);
				Transform rails = Child(geometry, "Bridge parapet collision");

				BuildBanks(art, geometry, terrain);
				BuildGatehouse(art, geometry, stone, wood, copper, pavers);
				BuildCrossing(art, geometry, rails, "Southern ravine crossing", stone, wood, -9.5f);
				BuildCrossing(art, geometry, rails, "Northern ravine crossing", stone, wood, 39.5f);
				BuildBankDetails(art, stone);
				BuildWoodland(art);

				foreach (MeshRenderer standIn in geometry.GetComponentsInChildren<MeshRenderer>())
					standIn.enabled = false;
				PrefabUtility.SaveAsPrefabAsset(stage, PREFAB);
				AssetDatabase.SaveAssets();
				Debug.Log("Sluice Ravine environment baked with its original gameplay collision.");
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(stage);
			}
		}

		private static void BuildBanks(Transform art, Transform geometry, Material terrain)
		{
			var surfaces = new SurfaceMesh();
			var rock = new SurfaceMesh();
			foreach (string name in new[]
			{
				"Entry hillside court", "Lower sluice passage and west bank", "North terrace", "East shelf", "East overlook",
			})
				AddTop(surfaces, Shape(geometry, name));

			// The rim matches the solid tops. The rock layers flare inward below the actual drop.
			AddCliff(rock, new(-29, -24), new(20, -24), new(0, 1), 26);
			AddCliff(rock, new(-29, 8), new(-29, -24), new(1, 0), 21);
			AddCliff(rock, new(-34, 8), new(-29, 8), new(0, 1), 20);
			AddCliff(rock, new(-34, 28), new(-34, 8), new(1, 0), 23);
			AddCliff(rock, new(-27, 28), new(-34, 28), new(0, -1), 24);
			AddCliff(rock, new(-27, 43), new(-27, 28), new(1, 0), 31);
			AddCliff(rock, new(20, 43), new(-27, 43), new(0, -1), 28);
			AddCliff(rock, new(20, -24), new(20, 43), new(-1, 0), 32);
			AddCliff(rock, new(29, 43), new(29, -16), new(1, 0), 31);
			AddCliff(rock, new(29, -16), new(43, -16), new(0, 1), 23);
			AddCliff(rock, new(43, -16), new(43, 36), new(-1, 0), 22);
			AddCliff(rock, new(43, 36), new(46, 36), new(0, 1), 21);
			AddCliff(rock, new(46, 36), new(46, 43), new(-1, 0), 31);
			AddCliff(rock, new(46, 43), new(29, 43), new(0, -1), 27);
			BakeMesh(art, "Reachable banks", "Banks", surfaces, terrain, false);
			BakeMesh(art, "Eroded bedrock below rims", "Cliffs", rock, terrain);

			var outcrops = new SurfaceMesh();
			foreach (string name in new[]
			{
				"West bank boulder", "West bank split rock", "North screen", "East screen", "East cliff rock",
			})
			{
				BoxCollider hull = Shape(geometry, name);
				AddOutcrop(outcrops, hull.transform.localPosition, hull.transform.localScale, name.Length);
			}
			BakeMesh(art, "Eroded obstruction rocks", "Outcrops", outcrops, terrain);

			var slopes = new SurfaceMesh();
			AddValley(slopes);
			AddLandscape(slopes, new(-53, -16, 2), new(29, 25), 22, 1.3f);
			AddLandscape(slopes, new(-51, -17, 39), new(27, 33), 24, 2.7f);
			AddLandscape(slopes, new(-17, -15, 63), new(30, 22), 23, 3.5f);
			AddLandscape(slopes, new(29, -19, 65), new(25, 19), 22, 4.2f);
			AddLandscape(slopes, new(64, -15, 16), new(22, 42), 24, 0.6f);
			AddLandscape(slopes, new(7, -19, -52), new(53, 23), 12, 2.4f);
			BakeMesh(art, "Wooded backdrop ridges", "Ridges", slopes, terrain);
		}

		private static void BuildGatehouse(Transform art, Transform geometry, Material stone, Material wood, Material copper, Material pavers)
		{
			var structure = new SurfaceMesh();
			var courses = new SurfaceMesh();
			var timber = new SurfaceMesh();
			var metal = new SurfaceMesh();
			var deck = new SurfaceMesh();

			foreach (string name in new[]
			{
				"Walkable mill roof", "Broad uphill approach", "North spillway descent", "Mill west wall", "Mill east wall",
				"Sluice turning pier", "Roof turning pier", "Roof western parapet", "Roof eastern parapet",
			})
			{
				BoxCollider hull = Shape(geometry, name);
				AddHull(structure, hull);
				if (name == "Walkable mill roof" || name == "Broad uphill approach" || name == "North spillway descent")
					AddTop(deck, hull, 0.018f);
			}

			// The two open bays frame the same lower lane from either yard.
			foreach (float z in new[] { 8.24f, 25.76f })
			{
				AddArc(courses, new(-4f, 2.08f, z), new(5.98f, 3.45f), 0.58f, 0.64f);
				AddArc(courses, new(11f, 2.08f, z), new(6.98f, 3.45f), 0.58f, 0.64f);
				courses.Beam(new(-10.7f, 6.15f, z), new(18.7f, 6.15f, z), 0.66f, 0.83f);
				courses.Beam(new(-10.65f, 6.8f, z), new(18.65f, 6.8f, z), 0.2f, 0.89f);
			}

			// Timber flood gates are held up, leaving the player route unobstructed.
			for (int index = 0; index < 18; index++)
			{
				float x = -9.2f + index * 1.48f;
				timber.Beam(new(x, 4.95f, 8.35f), new(x, 6.18f, 8.35f), 0.16f, 0.22f);
				metal.Beam(new(x, 4.93f, 8.18f), new(x, 5.14f, 8.18f), 0.22f, 0.12f);
			}
			timber.Beam(new(-10.2f, 5.55f, 8.25f), new(18.1f, 5.55f, 8.25f), 0.28f, 0.27f);
			for (int index = 0; index < 6; index++)
			{
				float z = 11.5f + index * 2.15f;
				timber.Beam(new(-10.03f, 5.69f, z), new(18.03f, 5.69f, z), 0.31f, 0.31f);
			}

			// The headworks of the gate stand over the existing roof pier.
			Vector3 wheel = new(3f, 11.55f, 17.4f);
			timber.Beam(new(0.85f, 9.35f, 17.4f), new(0.85f, 14.2f, 17.4f), 0.6f, 0.72f);
			timber.Beam(new(5.15f, 9.35f, 17.4f), new(5.15f, 14.2f, 17.4f), 0.6f, 0.72f);
			timber.Beam(new(0.85f, 13.63f, 17.4f), new(5.15f, 13.63f, 17.4f), 0.46f, 0.77f);
			metal.Ring(wheel - Vector3.forward * 0.22f, 2.38f, 2.65f, 0.2f, 24);
			metal.Ring(wheel + Vector3.forward * 0.22f, 2.38f, 2.65f, 0.2f, 24);
			metal.Ring(wheel - Vector3.forward * 0.3f, 0.25f, 0.61f, 0.64f, 12);
			for (int i = 0; i < 12; i++)
			{
				float a = i * Mathf.PI / 6f;
				Vector3 offset = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
				Vector3 tangent = new(-offset.y, offset.x, 0);
				timber.Beam(wheel + offset * 0.45f, wheel + offset * 2.49f, 0.24f, 0.52f);
				metal.Beam(wheel + offset * 2.57f - tangent * 0.36f, wheel + offset * 2.57f + tangent * 0.36f, 0.22f, 0.7f);
			}
			for (int side = 0; side < 2; side++)
			{
				float x = side == 0 ? 1.36f : 4.64f;
				timber.Beam(new(x, 9.1f, 8.24f), new(x, 10.7f, 17.44f), 0.2f, 0.32f);
				timber.Beam(new(x, 7f, 8.24f), new(x, 9.21f, 8.24f), 0.32f, 0.54f);
				metal.Beam(new(x, 8.96f, 8.13f), new(x, 10.55f, 17.3f), 0.11f, 0.12f);
				for (int link = 0; link < 12; link++)
				{
					Vector3 p = new(x, 6.3f + link * 0.22f, 8.1f);
					metal.Ring(p, 0.055f, 0.12f, 0.10f, 8);
				}
			}

			foreach (string name in new[] { "North ravine marker", "Southern ravine marker" })
			{
				BoxCollider hull = Shape(geometry, name);
				AddHull(courses, hull);
				Vector3 p = hull.transform.localPosition + Vector3.up * 0.95f;
				metal.Beam(p - Vector3.right * 0.62f, p + Vector3.right * 0.62f, 0.16f, 1.14f);
			}

			BakeMesh(art, "Water gate masonry", "GateMasonry", structure, stone);
			BakeMesh(art, "Arch voussoirs and cornices", "GateArches", courses, stone);
			BakeMesh(art, "Winch, lifted grating and joists", "GateTimber", timber, wood);
			BakeMesh(art, "Copper headworks", "GateCopper", metal, copper);
			BakeMesh(art, "Spillway and rooftop paving", "GatePaving", deck, pavers);
		}

		private static void BuildCrossing(Transform art, Transform geometry, Transform rails, string name, Material stone, Material wood, float z)
		{
			var deck = new SurfaceMesh();
			var piers = new SurfaceMesh();
			AddHull(deck, Shape(geometry, name));
			for (int i = 0; i < 11; i++)
			{
				float x = 20.15f + i * 0.87f;
				deck.Beam(new(x, -0.04f, z - 3.41f), new(x, -0.04f, z + 3.41f), 0.81f, 0.1f);
			}
			foreach (float side in new[] { z - 3.39f, z + 3.39f })
			{
				deck.Beam(new(19.9f, -0.26f, side), new(29.1f, -0.26f, side), 0.45f, 0.32f);
				deck.Beam(new(20.03f, 0.75f, side), new(28.97f, 0.75f, side), 0.16f, 0.20f);
				for (int i = 0; i < 5; i++)
				{
					float x = 20.10f + i * 2.2f;
					deck.Beam(new(x, -0.05f, side), new(x, 0.89f, side), 0.22f, 0.22f);
				}
				Transform collision = Child(rails, name + (side < z ? " south rail" : " north rail"));
				collision.localPosition = new Vector3(24.5f, 0.38f, side);
				collision.gameObject.AddComponent<BoxCollider>().size = new Vector3(8.94f, 0.85f, 0.22f);
				piers.Beam(new(21.15f, -25, side), new(21.15f, -0.2f, side), 1.55f, 1.8f);
				piers.Beam(new(27.85f, -24, side), new(27.85f, -0.2f, side), 1.55f, 1.8f);
				piers.Beam(new(21.4f, -1.4f, side), new(27.6f, -1.4f, side), 0.48f, 1f);
				deck.Beam(new(21.2f, -4.7f, side), new(25.1f, -0.6f, side), 0.48f, 0.45f);
				deck.Beam(new(27.8f, -4.7f, side), new(23.9f, -0.6f, side), 0.48f, 0.45f);
			}
			string key = z < 0f ? "South" : "North";
			BakeMesh(art, name + " oak deck", key + "CrossingDeck", deck, wood);
			BakeMesh(art, name + " stone abutments", key + "CrossingPiers", piers, stone);
		}

		private static void BuildWoodland(Transform art)
		{
			Transform trees = Child(art, "Forest along the outer rim");
			GameObject tall = Load<GameObject>(FOREST + "/Tree_D95_101.prefab");
			GameObject spreading = Load<GameObject>(FOREST + "/Tree_E46_102.prefab");
			GameObject pine = Load<GameObject>(FOREST + "/Tree_P_2003.prefab");
			Vector3[] positions =
			{
				new(-27f, 0f, -18f), new(-24, 0, -21), new(-20, 0, -19), new(-28, 0, -10), new(-31, 0, 11),
				new(-30, 0, 22), new(-25, 0, 24), new(-23, 0, 38), new(-18, 0, 40), new(-13, 0, 39),
				new(-7, 0, 41), new(0, 0, 41), new(5, 0, 41), new(17, 0, 42), new(34, 0, 41),
				new(41, 0, 38), new(43, 0, 41), new(42, 0, 13), new(42, 0, 3), new(40, 0, -7),
			};
			for (int i = 0; i < positions.Length; i++)
			{
				GameObject source = (i % 3) switch { 0 => tall, 1 => spreading, _ => pine };
				var tree = (GameObject)PrefabUtility.InstantiatePrefab(source, trees);
				tree.transform.SetLocalPositionAndRotation(positions[i], Quaternion.Euler(0, 71 * i, 0));
				tree.transform.localScale = Vector3.one * (0.78f + 0.28f * Mathf.PerlinNoise(i * 0.49f, 67f));
				foreach (Collider collider in tree.GetComponentsInChildren<Collider>(true))
					collider.enabled = false;
			}
		}

		private static Transform Child(Transform parent, string name)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			return child;
		}

		private static T Load<T>(string path) where T : Object =>
			AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing art asset " + path);

		private static BoxCollider Shape(Transform geometry, string name) =>
			geometry.Find(name)?.GetComponent<BoxCollider>() ?? throw new InvalidOperationException("Missing stage hull " + name);

		private static void BakeMesh(Transform parent, string name, string assetName, SurfaceMesh builder, Material material, bool cast = true)
		{
			string path = ART + "/" + assetName + ".asset";
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if (mesh == null)
			{
				mesh = new Mesh { name = assetName };
				builder.WriteTo(mesh);
				AssetDatabase.CreateAsset(mesh, path);
			}
			else
			{
				builder.WriteTo(mesh);
				EditorUtility.SetDirty(mesh);
			}
			Transform child = Child(parent, name);
			child.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = child.gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
			renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
		}

		private static T Save<T>(T value, string file) where T : Object
		{
			string path = ART + "/" + file;
			T existing = AssetDatabase.LoadAssetAtPath<T>(path);
			if (existing == null)
			{
				AssetDatabase.CreateAsset(value, path);
				return value;
			}
			if (value is Texture2D pixels && existing is Texture2D texture)
			{
				if (texture.width != pixels.width || texture.height != pixels.height)
					texture.Reinitialize(pixels.width, pixels.height, pixels.format, true);
				texture.wrapMode = pixels.wrapMode;
				texture.filterMode = pixels.filterMode;
				texture.anisoLevel = pixels.anisoLevel;
				texture.SetPixels32(pixels.GetPixels32());
				texture.Apply(true);
			}
			else
				EditorUtility.CopySerialized(value, existing);
			EditorUtility.SetDirty(existing);
			Object.DestroyImmediate(value);
			return existing;
		}
	}
}


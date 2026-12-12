#if UNITY_EDITOR
using UnityEngine;

namespace WitchMendokusai
{
	internal sealed partial class LabForestSceneBuilder
	{
		private void BuildBroadleaf(Transform parent, string name, Vector3 ground, float height, Material leaves, Material bark, System.Random treeRandom = null)
		{
			float Sample(float min, float max) => treeRandom == null ? Range(min, max) : Mathf.Lerp(min, max, (float)treeRandom.NextDouble());

			Geometry crown = new Geometry();
			Geometry wood = new Geometry();
			float bend = Sample(-.14f, .14f);
			Vector3 baseBend = ground + new Vector3(height * bend * .52f, height * .29f, height * .045f);
			Vector3 fork = ground + new Vector3(height * bend, height * Sample(.46f, .65f), height * .075f);
			Vector3 leader = ground + new Vector3(height * (bend - .12f), height * .96f, height * .12f);
			WoodSegment(wood, ground, baseBend, height * .059f, height * .039f);
			WoodSegment(wood, baseBend, fork, height * .039f, height * .031f);
			WoodSegment(wood, fork, leader, height * .032f, height * .007f);

			float phase = Sample(0f, Mathf.PI * 2f);
			for (int branch = 0; branch < 10; branch++)
			{
				float angle = phase + branch * 2.39996f;
				float level = Mathf.Clamp01(branch / 9f + Sample(-.095f, .095f));
				Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				Vector3 joint = Vector3.Lerp(fork, leader, level * .86f);
				float span = height * Mathf.Lerp(.51f, .18f, level) * Sample(.78f, 1.22f);
				Vector3 elbow = joint + direction * span * .53f + Vector3.up * span * .24f;
				Vector3 tip = joint + direction * span + Vector3.up * span * .39f;
				WoodSegment(wood, joint, elbow, height * .014f, height * .009f);
				WoodSegment(wood, elbow, tip, height * .01f, height * .002f);

				for (int spray = 0; spray < 5; spray++)
				{
					Vector3 offset = Quaternion.Euler(0f, Sample(-67f, 67f), 0f) * direction;
					Vector3 center = Vector3.Lerp(elbow, tip, spray / 4f) + offset * height * Sample(.01f, .12f)
						+ Vector3.up * height * Sample(-.12f, .13f);
					float spread = height * Sample(.085f, .145f);
					if (spray % 2 == 0)
					{
						float seed = (angle + spray) * 1.27f;
						Vector3 cushion = center - Vector3.up * spread * .13f;
						CanopyEdges(crown, cushion, spread, seed, 126);
					}
					for (int leaf = 0; leaf < 45; leaf++)
					{
						float azimuth = Sample(0f, Mathf.PI * 2f);
						float radius = Mathf.Sqrt(Sample(0f, 1f)) * spread;
						Vector3 delta = new Vector3(Mathf.Cos(azimuth) * radius, Sample(-.53f, .55f) * spread, Mathf.Sin(azimuth) * radius);
						Color32 color = Color32.Lerp(RGB(36, 81, 53), RGB(140, 173, 76), Mathf.Clamp01(.17f + level * .36f + Sample(0f, .43f)));
						Leaf(crown, center + delta, azimuth, height * Sample(.021f, .049f), color);
					}
				}
			}

			SceneMesh(parent, name + " branches", wood, bark, bark);
			SceneMesh(parent, name + " leaf sprays", crown, leaves, leaves);
		}

		private void BuildUnderstory(Transform parent, Material leaves)
		{
			Geometry brush = new Geometry();
			for (int cluster = 0; cluster < 39; cluster++)
			{
				float z = Range(-2f, 37f);
				float side = cluster % 2 == 0 ? -1f : 1f;
				float x = LabForestWalk.TrailX(z) + side * Range(3.1f, 9f);
				float radius = Range(.44f, .94f);
				Vector3 root = new(x, Height(x, z), z);
				for (int leaf = 0; leaf < 104; leaf++)
				{
					float angle = Range(0f, Mathf.PI * 2f);
					float extent = Mathf.Sqrt(Range(0f, 1f));
					Vector3 origin = root + new Vector3(Mathf.Cos(angle) * extent, Range(.29f, .57f) + (1f - extent) * .36f,
						Mathf.Sin(angle) * extent) * radius;
					Color32 tint = Color32.Lerp(RGB(36, 79, 57), RGB(136, 174, 90), Range(.08f, .87f) * (1f - extent * .36f));
					Leaf(brush, origin, angle, Range(.15f, .32f), tint);
				}
			}
			SceneMesh(parent, "Low shrubs by the trail", brush, leaves, leaves).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		}
		private void BuildFarBankCanopy(Transform parent, Geometry land, Material leaves, Material bark)
		{
			Geometry crown = new Geometry();
			Geometry wood = new Geometry();
			for (int grove = 0; grove < 7; grove++)
			{
				float centerX = -84f + 22f * grove;
				float groveDepth = Range(29f, 42f);
				for (int tree = 0; tree < 19; tree++)
				{
					float x = centerX + Range(-12f, 12f) * (.71f + .44f * Noise(centerX * .07f, 12f));
					float z = RiverCenter(x) + Mathf.Max(29f, groveDepth + Range(-7f, 11f));
					float safeBank = x >= -108f && x <= 65f ? CliffPoint(x, CliffProfile.Length - 1).z + 3.2f : z;
					z = Mathf.Clamp(z, Mathf.Min(safeBank, FirstRidgeStart - 5f), FirstRidgeStart - 4f);
					float height = Range(4.4f, 10.2f) * (.9f + .22f * Noise(x * .14f, z * .17f));
					Vector3 root = new(x, LandHeight(land, x, z) - .22f, z);
					Vector3 lean = new(Range(-.8f, .8f), 0f, Range(-.7f, .7f));
					Vector3 fork = root + lean * .68f + Vector3.up * height * .53f;
					WoodSegment(wood, root, root + lean + Vector3.up * height * .84f, height * .066f, height * .014f);
					bool amber = grove == 4 && tree < 3;
					Color32 dark = amber ? RGB(132, 91, 39) : RGB(22, 63, 43);
					Color32 light = amber ? RGB(210, 146, 62) : RGB(93, 145, 63);
					float heading = Range(0f, Mathf.PI * 2f);
					Vector3 core = root + lean + Vector3.up * height * .74f;
					CrownLobe(crown, core, new Vector3(height * .30f, height * .32f, height * .29f), dark, light, heading);
					CrownLobe(crown, core + new Vector3(height * .14f, height * .15f, height * .05f),
						new Vector3(height * .21f, height * .22f, height * .19f), dark, light, heading + 2.4f);
					for (int spray = 0; spray < 17; spray++)
					{
						float angle = heading + spray * 2.39996f;
						float level = spray / 16f;
						Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
						Vector3 center = root + lean + Vector3.up * height * (.47f + level * .53f)
							+ radial * (height * Mathf.Lerp(.32f, .06f, level));
						float silhouette = height * Mathf.Lerp(.20f, .105f, level) * (.75f + Noise(x * .71f + spray, z) * .48f);
						if (spray % 2 == 0)
						{
							CrownLobe(crown, center, new Vector3(silhouette * 1.12f, silhouette * .86f, silhouette * 1.05f),
								dark, light, angle);
							CanopyEdges(crown, center, silhouette, angle, 7);
							if (spray <= 8)
								WoodSegment(wood, fork, center, height * .022f, height * .006f);
						}
						// Preserve the random stream used by the downstream rock and ledge meshes.
						for (int sample = 0; sample < 75; sample++)
							random.NextDouble();
					}
				}
			}
			MeshRenderer groveCrown = SceneMesh(parent, "Far-bank broadleaf canopy", crown, leaves, leaves);
			MeshRenderer groveTrunks = SceneMesh(parent, "Far-bank broadleaf trunks", wood, bark, bark);
			groveCrown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			groveTrunks.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			finishingDetails.Add(groveCrown.gameObject);
			finishingDetails.Add(groveTrunks.gameObject);
		}

		private static void CanopyEdges(Geometry mesh, Vector3 center, float spread, float seed, int count)
		{
			for (int leaf = 0; leaf < count; leaf++)
			{
				float angle = seed + leaf * 2.39996f;
				float fraction = (leaf + .5f) / count;
				float altitude = fraction * 2f - 1f;
				float pattern = Noise(leaf * .73f, seed * 1.21f);
				float span = spread * Mathf.Sqrt(1f - altitude * altitude) * (.72f + pattern * .38f);
				Vector3 offset = new(Mathf.Cos(angle) * span, spread * (altitude * .67f + (pattern - .5f) * .19f),
					Mathf.Sin(angle) * span * .91f);
				Color32 tint = Color32.Lerp(RGB(31, 72, 47), RGB(141, 173, 82), fraction * .53f + pattern * .39f);
				Leaf(mesh, center + offset, angle + pattern * 3.4f, spread * (.30f + pattern * .30f), tint);
			}
		}

		private static void CrownLobe(Geometry mesh, Vector3 center, Vector3 radius, Color32 shade, Color32 tips, float seed)
		{
			const int sides = 9;
			const int tiers = 4;
			int first = 0;
			for (int tier = 0; tier < tiers; tier++)
			{
				float altitude = tier switch { 0 => -.57f, 1 => -.23f, 2 => .27f, _ => .66f };
				float width = tier switch { 0 => .53f, 1 => .96f, 2 => 1f, _ => .56f };
				for (int side = 0; side < sides; side++)
				{
					float angle = seed + side * Mathf.PI * 2f / sides + tier * .14f;
					float shape = Noise(side * .71f + seed, tier * .59f) - .5f;
					Vector3 shell = new(Mathf.Cos(angle) * width * (1f + shape * .62f), altitude + shape * .22f,
						Mathf.Sin(angle) * width * (1f + shape * .62f));
					Color32 pigment = Color32.Lerp(shade, tips, Mathf.Clamp01(.16f + tier * .22f + shape * .43f));
					int vertex = mesh.Add(center + Vector3.Scale(shell, radius), pigment, new Vector2(side / (sides - 1f), tier / (tiers - 1f)));
					if (tier == 0 && side == 0)
						first = vertex;
				}
			}

			int baseTip = mesh.Add(center - Vector3.up * radius.y * .79f, shade, new Vector2(.5f, 0f));
			int topTip = mesh.Add(center + Vector3.up * radius.y * .86f, tips, new Vector2(.5f, 1f));
			int top = first + sides * (tiers - 1);
			for (int side = 0; side < sides; side++)
			{
				int next = (side + 1) % sides;
				for (int tier = 0; tier < tiers - 1; tier++)
				{
					int row = first + tier * sides;
					mesh.Quad(row + side, row + sides + side, row + next, row + sides + next);
				}
				mesh.Face(baseTip, first + side, first + next);
				mesh.Face(topTip, top + next, top + side);
			}
		}

		private static void Leaf(Geometry mesh, Vector3 root, float angle, float length, Color32 color)
		{
			Vector3 forward = new Vector3(Mathf.Cos(angle), .18f + .51f * Mathf.Sin(angle * 2.7f), Mathf.Sin(angle));
			Vector3 side = new Vector3(-forward.z, -.19f, forward.x) * length * .24f;
			Vector3 middle = root + forward * length * .47f;
			Color32 rib = Color32.Lerp(color, RGB(177, 200, 102), .2f);
			int index = mesh.Add(root, color, Vector2.zero);
			mesh.Add(middle - side, color, new Vector2(0f, .5f));
			mesh.Add(middle + Vector3.up * length * .065f, rib, new Vector2(.5f, .5f));
			mesh.Add(middle + side, color, new Vector2(1f, .5f));
			mesh.Add(root + forward * length - Vector3.up * length * .13f, rib, Vector2.up);
			mesh.Face(index, index + 2, index + 1);
			mesh.Face(index, index + 3, index + 2);
			mesh.Face(index + 2, index + 4, index + 1);
			mesh.Face(index + 3, index + 4, index + 2);
		}

		private static void WoodSegment(Geometry mesh, Vector3 bottom, Vector3 top, float baseWidth, float tipWidth)
		{
			const int sides = 9;
			Vector3 axis = (top - bottom).normalized;
			Vector3 right = Vector3.Cross(axis, Vector3.forward).normalized;
			Vector3 forward = Vector3.Cross(axis, right);
			float heightUv = Vector3.Distance(top, bottom) * .7f;
			for (int side = 0; side < sides; side++)
			{
				float a = side * 2f * Mathf.PI / sides;
				float b = (side + 1) * 2f * Mathf.PI / sides;
				Vector3 first = right * Mathf.Cos(a) + forward * Mathf.Sin(a);
				Vector3 second = right * Mathf.Cos(b) + forward * Mathf.Sin(b);
				Color32 tint = Color32.Lerp(RGB(73, 61, 54), RGB(136, 103, 74), .5f + .5f * Mathf.Sin(a * 3f));
				int face = mesh.Add(bottom + first * baseWidth, tint, Vector2.zero);
				mesh.Add(top + first * tipWidth, tint, new Vector2(0f, heightUv));
				mesh.Add(bottom + second * baseWidth, tint, new Vector2(.33f, 0f));
				mesh.Add(top + second * tipWidth, tint, new Vector2(.33f, heightUv));
				mesh.Quad(face, face + 2, face + 1, face + 3);
			}
		}
	}
}
#endif

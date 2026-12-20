using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: stand in the village stage (WS_6_Village), noon fixed. __ARG__ = plaza | yard | spawn | tree. __VARIANT__ = none | ground.
// Returns WAIT while the stage loads (wm-ui-shot retries), SHOWN when the player stands at the spot.
// Variant ground changes material instances and mesh colors at runtime only (no asset is saved). Applied once per stage load.
if (EditorApplication.isPlaying == false) return "not playing";
string spot = "__ARG__";
string variant = "__VARIANT__";
DevContent.OverrideForTest(true, new[] { DevFeature.DevStages });
SkyTimeOverride.Set(11f);
if (StageManager.Instance.CurStage == null || StageManager.Instance.CurStage.name != "WS_6_Village")
{
	Stage stage = AssetDatabase.LoadAssetAtPath<Stage>("Assets/_WitchMendokusai/Domain/World/Stage/0006_Village/WS_6_Village.asset");
	if (stage == null) return "NO STAGE asset";
	StageManager.Instance.LoadStage(stage);
	return "WAIT loading village";
}
PlayerObject player = UnityEngine.Object.FindAnyObjectByType<PlayerObject>();
if (player == null || StageManager.Instance.CurStageObject == null) return "WAIT no player";
Transform root = StageManager.Instance.CurStageObject.transform;
Vector3 position;
if (spot == "plaza") position = new Vector3(0f, 0f, 13f);
else if (spot == "yard") position = new Vector3(-2f, 0f, 22f);
else if (spot == "spawn") position = StageManager.Instance.EntryPosition;
else if (spot == "tree")
{
	Transform tree = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(candidate => candidate.name.StartsWith("Tree"));
	if (tree == null) return "NO TREE in village";
	position = tree.position + new Vector3(0f, 0f, -3f);
}
else return "NO SPOT " + spot + " (plaza yard spawn tree)";

string applied = "";
if (variant == "ground")
{
	Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
	bool already = renderers.Any(candidate => candidate.sharedMaterials.Any(material => material != null && material.name.EndsWith("_gx")));
	if (already == false)
	{
		Func<Texture, Func<Color, Color>, Texture2D> process = (source, filter) =>
		{
			RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			Graphics.Blit(source, target);
			RenderTexture previous = RenderTexture.active;
			RenderTexture.active = target;
			Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true, false);
			copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(target);
			Color[] pixels = copy.GetPixels();
			for (int i = 0; i < pixels.Length; i++) pixels[i] = filter(pixels[i]);
			copy.SetPixels(pixels);
			copy.Apply(true);
			copy.wrapMode = source.wrapMode;
			copy.filterMode = source.filterMode;
			copy.anisoLevel = source.anisoLevel;
			copy.name = source.name + "_gx";
			return copy;
		};
		Func<float, float, float, float, Func<Color, Color>> hsv = (saturationScale, hueTarget, hueLerp, valueScale) => color =>
		{
			float hue, saturation, value;
			Color.RGBToHSV(color, out hue, out saturation, out value);
			if (hueLerp > 0f) hue = Mathf.Lerp(hue, hueTarget, hueLerp);
			Color result = Color.HSVToRGB(hue, Mathf.Clamp01(saturation * saturationScale), Mathf.Clamp01(value * valueScale));
			result.a = color.a;
			return result;
		};
		Func<Func<Renderer, Material, bool>, Action<Material, Material>, int> retarget = (filter, setup) =>
		{
			Dictionary<Material, Material> map = new Dictionary<Material, Material>();
			int count = 0;
			foreach (Renderer renderer in renderers)
			{
				Material[] materials = renderer.sharedMaterials;
				bool changed = false;
				for (int i = 0; i < materials.Length; i++)
				{
					Material material = materials[i];
					if (material == null || filter(renderer, material) == false) continue;
					if (map.TryGetValue(material, out Material instance) == false)
					{
						instance = new Material(material);
						instance.name = material.name + "_gx";
						setup(material, instance);
						map[material] = instance;
					}
					materials[i] = instance;
					changed = true;
				}
				if (changed) { renderer.sharedMaterials = materials; count++; }
			}
			return count;
		};
		int terrain = retarget((renderer, material) => material.name == "VillageTerrain", (material, instance) =>
		{
			instance.SetFloat("_GrassDesat", 0.30f);
			Color grass = material.GetColor("_GrassTint");
			instance.SetColor("_GrassTint", new Color(grass.r * 0.97f, grass.g * 0.97f, grass.b * 0.97f, 1));
			instance.SetColor("_PathTint", new Color(0.93f, 0.90f, 0.84f, 1));
			instance.SetTexture("_L2", process(material.GetTexture("_L2"), hsv(0.80f, 0.105f, 0.6f, 1f)));
		});
		int soil = retarget((renderer, material) => material.name == "VillageTileSoil", (material, instance) =>
		{
			instance.SetTexture("_BaseMap", process(material.GetTexture("_BaseMap"), hsv(0.78f, 0.105f, 0.6f, 1f)));
			instance.SetColor("_BaseColor", new Color(0.90f, 0.87f, 0.82f, 1));
		});
		int cobble = retarget((renderer, material) => material.name == "VillageStone" && renderer.name.StartsWith("StonePath"), (material, instance) =>
		{
			instance.SetTexture("_BaseMap", process(material.GetTexture("_BaseMap"), hsv(0.75f, 0.105f, 0.5f, 1f)));
			instance.SetColor("_BaseColor", new Color(0.90f, 0.88f, 0.84f, 1));
		});
		int turf = 0;
		Func<Color, Color> turfFilter = hsv(1.15f, 0f, 0f, 1f);
		foreach (Renderer renderer in renderers)
		{
			if (renderer.sharedMaterial == null || renderer.sharedMaterial.name != "Village_Turf") continue;
			MeshFilter meshFilter = renderer.GetComponent<MeshFilter>();
			if (meshFilter == null || meshFilter.sharedMesh == null) continue;
			Mesh mesh = meshFilter.sharedMesh;
			Color[] colors = mesh.colors;
			for (int i = 0; i < colors.Length; i++) colors[i] = turfFilter(colors[i]);
			mesh.colors = colors;
			turf++;
		}
		applied = " ground applied terrain=" + terrain + " soil=" + soil + " cobble=" + cobble + " turf=" + turf;
	}
	else applied = " ground already";
}
player.UnitMovement.Teleport(position);
return "SHOWN village " + spot + " at " + position + applied + " settle=4000";

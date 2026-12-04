using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WitchMendokusai.EditorTools
{
	// 랜드마크와 엄폐물 소품을 scenery 아래에 심음. 굽기가 지형 뒤에 호출
	// scenery 는 NavMesh 와 카메라 들어올림 대상이 아니라 GroundSurface, CameraLiftGround 를 붙이지 않음
	public static class RorProps
	{
		private const string PROPS_FOLDER = "Props";
		private const string TEMPLATE_MATERIAL = "Assets/_WitchMendokusai/Domain/World/Stage/1003_Forest/Art/Forest_Rock.mat";
		private const string BASE_COLOR = "_BaseColor";
		private const string LEGACY_COLOR = "_Color";
		private const string BASE_MAP = "_BaseMap";
		private const string LEGACY_MAP = "_MainTex";

		public static void Populate(Transform scenery, IRorStageField field, RorStageRecipe recipe, string artFolder)
		{
			List<RorPropPlacement> placements = RorPropLayout.Layout(field);
			if (placements.Count == 0)
				return;

			string folder = EnsureFolder(artFolder, PROPS_FOLDER);
			Dictionary<string, Mesh> meshes = new();
			Dictionary<RorPropTint, Material> materials = new();
			Transform root = AddChild(scenery, recipe.StageName + " props");
			Dictionary<RorPropRole, Transform> groups = new();
			foreach (RorPropRole role in Enum.GetValues(typeof(RorPropRole)))
				groups.Add(role, AddChild(root, role.ToString()));

			foreach (RorPropPlacement placement in placements)
			{
				if (meshes.TryGetValue(placement.MeshName, out Mesh mesh) == false)
				{
					Mesh built = RorPropMeshes.Build(placement.Shape, placement.MeshSeed, placement.MeshSize, placement.Damage, placement.MeshName);
					mesh = SaveMesh(built, folder + "/" + placement.MeshName + ".asset");
					meshes.Add(placement.MeshName, mesh);
				}
				Material first = TintMaterial(materials, recipe.Props, placement.Tint, folder);
				Material[] shared = mesh.subMeshCount > 1
					? new[] { first, TintMaterial(materials, recipe.Props, placement.SecondTint, folder) }
					: new[] { first };
				AddProp(groups[placement.Role], placement, mesh, shared);
			}
			RemoveStaleMeshes(folder, meshes);
		}

		private static void AddProp(Transform parent, RorPropPlacement placement, Mesh mesh, Material[] shared)
		{
			Transform part = AddChild(parent, placement.Name);
			part.localPosition = placement.Position;
			part.localRotation = placement.Rotation;
			part.localScale = placement.Scale;
			part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterials = shared;
			renderer.shadowCastingMode = placement.Role == RorPropRole.Decor ? ShadowCastingMode.Off : ShadowCastingMode.On;
			renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
			if (placement.Collide)
				part.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
		}

		// 숲 바위 재질을 복제해 색만 바꿈. 돌이 아닌 칸은 바위 무늬를 빼고 단색. GPU 인스턴싱 켬
		private static Material TintMaterial(Dictionary<RorPropTint, Material> cache, RorPropRecipe props, RorPropTint tint, string folder)
		{
			if (cache.TryGetValue(tint, out Material cached))
				return cached;
			string path = folder + "/Prop_" + tint + ".mat";
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material == null)
			{
				Material template = AssetDatabase.LoadAssetAtPath<Material>(TEMPLATE_MATERIAL)
					?? throw new InvalidOperationException("Missing template material " + TEMPLATE_MATERIAL);
				material = new Material(template) { name = "Prop_" + tint };
				AssetDatabase.CreateAsset(material, path);
			}
			Color color = props.TintColor(tint);
			color.a = 1f;
			material.SetColor(BASE_COLOR, color);
			material.SetColor(LEGACY_COLOR, color);
			if (tint != RorPropTint.Stone)
			{
				material.SetTexture(BASE_MAP, null);
				material.SetTexture(LEGACY_MAP, null);
			}
			material.enableInstancing = true;
			EditorUtility.SetDirty(material);
			cache.Add(tint, material);
			return material;
		}

		// 이번 굽기가 쓰지 않은 지난 소품 메시를 지움. 같은 굽기는 같은 자산
		private static void RemoveStaleMeshes(string folder, Dictionary<string, Mesh> used)
		{
			foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { folder }))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				if (used.ContainsKey(Path.GetFileNameWithoutExtension(path)) == false)
					AssetDatabase.DeleteAsset(path);
			}
		}

		private static Transform AddChild(Transform parent, string name)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			return child;
		}

		private static string EnsureFolder(string parent, string name)
		{
			string path = parent + "/" + name;
			if (AssetDatabase.IsValidFolder(path) == false)
				AssetDatabase.CreateFolder(parent, name);
			return path;
		}

		private static Mesh SaveMesh(Mesh mesh, string path)
		{
			Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if (existing == null)
			{
				AssetDatabase.CreateAsset(mesh, path);
				return mesh;
			}
			existing.Clear();
			EditorUtility.CopySerialized(mesh, existing);
			Object.DestroyImmediate(mesh);
			EditorUtility.SetDirty(existing);
			return existing;
		}
	}
}

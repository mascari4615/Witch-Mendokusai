using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 갈무리 TMP 참조를 Pretendard 로 바꾸는 도구. 여러 번 돌려도 같은 결과.
	/// 데미지 숫자 글꼴 (GalMuri11 Bold FloatingText) 과 제목 글꼴은 대응표에 없어 그대로 남음.
	/// 원격 실행: WitchMendokusai.EditorTools.PretendardFontMigration.Run(true)
	/// </summary>
	public static class PretendardFontMigration
	{
		private const string GALMURI_FOLDER = "Assets/_WitchMendokusai/Fonts/갈무리";
		private const string PRETENDARD_FOLDER = "Assets/_WitchMendokusai/Fonts/Pretendard";
		private const string DAMAGE_FONT_NAME = "GalMuri11 Bold FloatingText";
		private const string REPORT_PATH = "Temp/PretendardFontMigration.txt";

		private const int SAMPLING_POINT_SIZE = 90;
		private const int ATLAS_PADDING = 9;
		private const int ATLAS_SIZE = 1024;
		private const float FIT_TOLERANCE = 0.5f;

		private sealed class Context
		{
			public bool Apply;
			public readonly Dictionary<Object, Object> Replacements = new();
			public readonly HashSet<string> SourcePaths = new();
			public readonly List<string> Changed = new();
			public readonly List<string> Overflow = new();
			public readonly List<string> Unverified = new();
			public readonly List<string> Failed = new();
			public int ReferenceCount;
		}

		[MenuItem("WM/Fonts/Scan Galmuri References")]
		private static void ScanMenu() => Run(false);

		[MenuItem("WM/Fonts/Migrate To Pretendard")]
		private static void MigrateMenu() => Run(true);

		public static string Run(bool apply)
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
				throw new InvalidOperationException("Play 모드에서는 실행 불가");

			// 저장 확인 창 (모달) 이 원격 실행을 멈추지 않게 미리 거절
			for (int i = 0; i < SceneManager.sceneCount; i++)
			{
				if (SceneManager.GetSceneAt(i).isDirty)
					throw new InvalidOperationException("저장 안 한 씬이 있음: " + SceneManager.GetSceneAt(i).path);
			}

			Context context = new() { Apply = apply };
			BuildReplacements(context);

			// 기반 프리팹이 먼저 바뀌어야 변형과 중첩에 불필요한 override 가 안 생김 (의존 수 오름차순)
			foreach (string path in FindDependents(context, "t:Prefab", ".prefab").OrderBy(path => AssetDatabase.GetDependencies(path, true).Length))
				Guard(context, path, () => MigratePrefab(context, path));

			foreach (string path in FindDependents(context, "t:ScriptableObject", ".asset"))
				Guard(context, path, () => MigrateAsset(context, path));

			MigrateScenes(context);

			if (apply)
				ClearPretendardAtlases();

			return WriteReport(context);
		}

		private static void Guard(Context context, string path, Action action)
		{
			try
			{
				action();
			}
			catch (Exception exception)
			{
				context.Failed.Add($"{path}: {exception.Message}");
				Debug.LogException(exception);
			}
		}

		private static void BuildReplacements(Context context)
		{
			List<TMP_FontAsset> sources = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { GALMURI_FOLDER })
				.Select(AssetDatabase.GUIDToAssetPath)
				.Select(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>)
				.Where(font => font.name != DAMAGE_FONT_NAME)
				.ToList();

			List<Material> materials = AssetDatabase.FindAssets("t:Material", new[] { "Assets" })
				.Select(AssetDatabase.GUIDToAssetPath)
				.Distinct()
				.SelectMany(AssetDatabase.LoadAllAssetsAtPath)
				.OfType<Material>()
				.Where(material => material.HasProperty(ShaderUtilities.ID_MainTex))
				.ToList();

			foreach (TMP_FontAsset source in sources)
			{
				context.SourcePaths.Add(AssetDatabase.GetAssetPath(source));
				string weight = source.name.Contains("Bold") ? "Bold" : "Regular";
				TMP_FontAsset target = context.Apply ? LoadOrCreateFont(weight) : null;
				context.Replacements[source] = target;

				Texture sourceAtlas = source.material.GetTexture(ShaderUtilities.ID_MainTex);
				foreach (Material material in materials.Where(material => material.GetTexture(ShaderUtilities.ID_MainTex) == sourceAtlas))
				{
					context.SourcePaths.Add(AssetDatabase.GetAssetPath(material));
					context.Replacements[material] = context.Apply ? LoadOrCreateMaterial(source, material, target, weight) : null;
				}
			}
		}

		private static TMP_FontAsset LoadOrCreateFont(string weight)
		{
			string path = $"{PRETENDARD_FOLDER}/Pretendard-{weight} SDF.asset";
			TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
			if (existing != null)
				return existing;

			Font font = AssetDatabase.LoadAssetAtPath<Font>($"{PRETENDARD_FOLDER}/Pretendard-{weight}.ttf");
			TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, SAMPLING_POINT_SIZE, ATLAS_PADDING, GlyphRenderMode.SDFAA,
				ATLAS_SIZE, ATLAS_SIZE, AtlasPopulationMode.Dynamic, true);
			fontAsset.name = $"Pretendard-{weight} SDF";
			AssetDatabase.CreateAsset(fontAsset, path);

			Texture2D atlas = fontAsset.atlasTextures[0];
			atlas.name = fontAsset.name + " Atlas";
			AssetDatabase.AddObjectToAsset(atlas, fontAsset);
			fontAsset.material.name = fontAsset.name + " Material";
			AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
			AssetDatabase.SaveAssetIfDirty(fontAsset);
			return fontAsset;
		}

		// 외곽선도 밑그림도 없는 기본 재질은 새 기본 재질로, 나머지는 같은 이름의 프리셋으로
		private static Material LoadOrCreateMaterial(TMP_FontAsset source, Material sourceMaterial, TMP_FontAsset target, string weight)
		{
			if (sourceMaterial == source.material && HasEffect(sourceMaterial) == false)
				return target.material;

			string path = $"{PRETENDARD_FOLDER}/Pretendard-{weight} SDF - {sourceMaterial.name}.mat";
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (existing != null)
				return existing;

			// SDF 가 아닌 재질은 옮길 값이 없음
			if (sourceMaterial.HasProperty(ShaderUtilities.ID_GradientScale) == false)
				return target.material;

			Material material = new(sourceMaterial) { name = Path.GetFileNameWithoutExtension(path) };
			Material targetMaterial = target.material;
			material.SetTexture(ShaderUtilities.ID_MainTex, targetMaterial.GetTexture(ShaderUtilities.ID_MainTex));
			CopyFloat(targetMaterial, material, "_TextureWidth");
			CopyFloat(targetMaterial, material, "_TextureHeight");
			CopyFloat(targetMaterial, material, "_GradientScale");
			CopyFloat(targetMaterial, material, "_WeightNormal");
			CopyFloat(targetMaterial, material, "_WeightBold");

			// 두께 값은 (gradient scale / point size) 에 비례하는 글자 크기 대비 비율. 같은 겉보기가 되게 환산
			float factor = sourceMaterial.GetFloat(ShaderUtilities.ID_GradientScale) / source.faceInfo.pointSize
				/ (targetMaterial.GetFloat(ShaderUtilities.ID_GradientScale) / target.faceInfo.pointSize);
			foreach (string property in new[] { "_OutlineWidth", "_OutlineSoftness", "_FaceDilate", "_UnderlayOffsetX", "_UnderlayOffsetY", "_UnderlayDilate", "_UnderlaySoftness" })
			{
				if (material.HasProperty(property))
					material.SetFloat(property, Mathf.Clamp(material.GetFloat(property) * factor, -1f, 1f));
			}

			ShaderUtilities.UpdateShaderRatios(material);
			AssetDatabase.CreateAsset(material, path);
			return material;
		}

		private static bool HasEffect(Material material) =>
			material.IsKeywordEnabled("OUTLINE_ON") || material.IsKeywordEnabled("UNDERLAY_ON")
			|| (material.HasProperty("_OutlineWidth") && material.GetFloat("_OutlineWidth") > 0f);

		private static void CopyFloat(Material from, Material to, string property)
		{
			if (from.HasProperty(property) && to.HasProperty(property))
				to.SetFloat(property, from.GetFloat(property));
		}

		private static IEnumerable<string> FindDependents(Context context, string filter, string extension) =>
			AssetDatabase.FindAssets(filter, new[] { "Assets" })
				.Select(AssetDatabase.GUIDToAssetPath)
				.Distinct()
				.Where(path => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
				.Where(path => path.StartsWith(GALMURI_FOLDER) == false && path.StartsWith(PRETENDARD_FOLDER) == false)
				.Where(path => AssetDatabase.GetDependencies(path, true).Any(context.SourcePaths.Contains))
				.ToList();

		private static void MigratePrefab(Context context, string path)
		{
			GameObject root = PrefabUtility.LoadPrefabContents(path);
			try
			{
				int count = MigrateHierarchy(context, path, root);
				if (count == 0)
					return;

				context.Changed.Add($"{path} ({count})");
				if (context.Apply)
				{
					PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
					if (success == false)
						throw new InvalidOperationException("프리팹 저장 실패");
				}
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(root);
			}
		}

		private static void MigrateAsset(Context context, string path)
		{
			int count = 0;
			foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
			{
				if (asset == null)
					continue;

				int replaced = ReplaceReferences(context, asset);
				count += replaced;
				if (replaced > 0 && context.Apply)
				{
					EditorUtility.SetDirty(asset);
					AssetDatabase.SaveAssetIfDirty(asset);
				}
			}

			if (count > 0)
				context.Changed.Add($"{path} ({count})");
		}

		private static void MigrateScenes(Context context)
		{
			List<string> paths = FindDependents(context, "t:Scene", ".unity").ToList();
			if (paths.Count == 0)
				return;

			SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
			try
			{
				foreach (string path in paths)
				{
					Guard(context, path, () =>
					{
						Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
						int count = scene.GetRootGameObjects().Sum(root => MigrateHierarchy(context, path, root));
						if (count == 0)
							return;

						context.Changed.Add($"{path} ({count})");
						if (context.Apply)
						{
							EditorSceneManager.MarkSceneDirty(scene);
							if (EditorSceneManager.SaveScene(scene) == false)
								throw new InvalidOperationException("씬 저장 실패");
						}
					});
				}
			}
			finally
			{
				// 제목 없는 빈 씬에서 시작하면 되돌릴 구성이 없음
				if (setup.Any(sceneSetup => sceneSetup.isLoaded && string.IsNullOrEmpty(sceneSetup.path) == false))
					EditorSceneManager.RestoreSceneManagerSetup(setup);
				else
					EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
			}
		}

		private static int MigrateHierarchy(Context context, string path, GameObject root)
		{
			int count = 0;
			foreach (Component component in root.GetComponentsInChildren<Component>(true))
			{
				// 스크립트가 사라진 component
				if (component == null)
					continue;

				if (context.Apply && component is TMP_Text text)
					count += MigrateText(context, path, text);

				int replaced = ReplaceReferences(context, component);
				count += replaced;
			}
			return count;
		}

		private static int MigrateText(Context context, string path, TMP_Text text)
		{
			if (text.font == null || context.Replacements.TryGetValue(text.font, out Object font) == false)
				return 0;

			Material material = text.fontSharedMaterial;
			Object newMaterial = material != null && context.Replacements.TryGetValue(material, out Object mapped)
				? mapped
				: ((TMP_FontAsset)font).material;

			string label = $"{path} : {HierarchyPath(text.transform)}";
			bool fitBefore = Fits(text, text.font, out bool measurable);

			SerializedObject serialized = new(text);
			serialized.FindProperty("m_fontAsset").objectReferenceValue = font;
			serialized.FindProperty("m_sharedMaterial").objectReferenceValue = newMaterial;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			context.ReferenceCount += 2;

			if (text.enableAutoSizing == false)
			{
				if (measurable == false)
					context.Unverified.Add(label);
				else if (fitBefore && Fits(text, (TMP_FontAsset)font, out _) == false)
					context.Overflow.Add($"{label} \"{text.text.Replace('\n', ' ')}\"");
			}
			return 2;
		}

		// 비활성 객체는 TMP 가 깨어 있지 않아 같은 설정의 임시 객체로 잼
		private static bool Fits(TMP_Text text, TMP_FontAsset font, out bool measurable)
		{
			Rect rect = text.rectTransform.rect;
			Vector4 margin = text.margin;
			float width = rect.width - margin.x - margin.z;
			float height = rect.height - margin.y - margin.w;
			measurable = string.IsNullOrWhiteSpace(text.text) == false && width > 1f && height > 1f;
			if (measurable == false)
				return true;

			GameObject probeObject = new("FontProbe", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
			try
			{
				TMP_Text probe = (TMP_Text)probeObject.AddComponent(text.GetType());
				probe.font = font;
				probe.fontSize = text.fontSize;
				probe.fontStyle = text.fontStyle;
				probe.characterSpacing = text.characterSpacing;
				probe.wordSpacing = text.wordSpacing;
				probe.lineSpacing = text.lineSpacing;
				probe.paragraphSpacing = text.paragraphSpacing;
				probe.richText = text.richText;
				probe.textWrappingMode = text.textWrappingMode;

				bool wraps = text.textWrappingMode == TextWrappingModes.Normal || text.textWrappingMode == TextWrappingModes.PreserveWhitespace;
				Vector2 preferred = wraps ? probe.GetPreferredValues(text.text, width, 0f) : probe.GetPreferredValues(text.text);
				return preferred.x <= width + FIT_TOLERANCE && preferred.y <= height + FIT_TOLERANCE;
			}
			finally
			{
				Object.DestroyImmediate(probeObject);
			}
		}

		private static int ReplaceReferences(Context context, Object owner)
		{
			SerializedObject serialized = new(owner);
			SerializedProperty property = serialized.GetIterator();
			bool enterChildren = true;
			int count = 0;
			while (property.Next(enterChildren))
			{
				enterChildren = property.propertyType != SerializedPropertyType.String;
				if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null)
					continue;
				if (context.Replacements.TryGetValue(property.objectReferenceValue, out Object replacement) == false)
					continue;

				count++;
				if (context.Apply)
					property.objectReferenceValue = replacement;
			}

			if (context.Apply && count > 0)
				serialized.ApplyModifiedPropertiesWithoutUndo();
			context.ReferenceCount += count;
			return count;
		}

		// 측정하며 쌓인 글리프를 비워 저장소에 빈 동적 atlas 만 남김
		private static void ClearPretendardAtlases()
		{
			foreach (string weight in new[] { "Regular", "Bold" })
			{
				TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{PRETENDARD_FOLDER}/Pretendard-{weight} SDF.asset");
				if (font == null)
					continue;

				font.ClearFontAssetData(true);
				EditorUtility.SetDirty(font);
				AssetDatabase.SaveAssetIfDirty(font);
			}
		}

		private static string HierarchyPath(Transform transform) =>
			transform.parent == null ? transform.name : HierarchyPath(transform.parent) + "/" + transform.name;

		private static string WriteReport(Context context)
		{
			StringBuilder report = new();
			report.AppendLine(context.Apply ? "[적용]" : "[조사만, 변경 없음]");
			report.AppendLine($"파일 {context.Changed.Count}, 참조 {context.ReferenceCount}, 넘침 의심 {context.Overflow.Count}, 측정 불가 {context.Unverified.Count}, 실패 {context.Failed.Count}");
			AppendSection(report, "바꾼 파일", context.Changed);
			AppendSection(report, "넘침 의심 (자동 크기 꺼짐)", context.Overflow);
			AppendSection(report, "측정 불가 (빈 글자나 레이아웃이 크기를 정함)", context.Unverified);
			AppendSection(report, "실패", context.Failed);

			File.WriteAllText(REPORT_PATH, report.ToString());
			Debug.Log(report.ToString());
			return report.ToString();
		}

		private static void AppendSection(StringBuilder report, string title, List<string> lines)
		{
			report.AppendLine().AppendLine($"## {title} ({lines.Count})");
			foreach (string line in lines)
				report.AppendLine(line);
		}
	}
}

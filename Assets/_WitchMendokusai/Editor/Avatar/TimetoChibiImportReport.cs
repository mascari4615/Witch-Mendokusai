using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 가져온 티메토 치비 프리팹을 숫자로 잼 (실험 1). 판정은 하지 않고 줄글로 돌려줌
	/// 잰 것: 부품마다 켜짐과 정점 수와 블렌드셰이프 이름과 정점 색 평균, 정면 방향, 몸 키, 동작 길이와 구워진 블렌드셰이프 곡선
	/// </summary>
	public static class TimetoChibiImportReport
	{
		public static string Build()
		{
			StringBuilder text = new();
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TimetoChibiSetup.PREFAB_PATH);
			if (prefab == null)
				return "prefab missing: " + TimetoChibiSetup.PREFAB_PATH;
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
			try
			{
				SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				text.AppendLine("skinned renderers " + skins.Length + ", root scale " + instance.transform.localScale + ", root rotation " + instance.transform.eulerAngles);
				foreach (SkinnedMeshRenderer skin in skins)
					AppendRenderer(text, skin);
				AppendOrientation(text, skins);
				AppendClips(text);
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
			return text.ToString();
		}

		private static void AppendRenderer(StringBuilder text, SkinnedMeshRenderer skin)
		{
			Mesh mesh = skin.sharedMesh;
			List<Color> colors = new();
			mesh.GetColors(colors);
			string shapes = string.Join(",", Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName));
			string average = "none";
			if (colors.Count > 0)
			{
				Color sum = Color.clear;
				foreach (Color color in colors)
					sum += color;
				average = (sum / colors.Count).ToString("F3");
			}
			string materialName = skin.sharedMaterial != null ? skin.sharedMaterial.name : "null";
			text.AppendLine("  " + skin.name + " enabled=" + skin.enabled + " active=" + skin.gameObject.activeSelf + " verts=" + mesh.vertexCount
				+ " shapes=[" + shapes + "] colors=" + colors.Count + " avg=" + average + " material=" + materialName + " rootBone=" + (skin.rootBone != null ? skin.rootBone.name : "null"));
		}

		// 몸 경계 중심에서 눈 부품 경계 중심으로 가는 수평 방향. 정면이 +Z 면 (0, ~, +) 이어야 함
		private static void AppendOrientation(StringBuilder text, SkinnedMeshRenderer[] skins)
		{
			SkinnedMeshRenderer body = skins.FirstOrDefault(skin => skin.name == "Body");
			SkinnedMeshRenderer eye = skins.FirstOrDefault(skin => skin.name == "Eye_R_mesh");
			if (body == null || eye == null)
			{
				text.AppendLine("orientation: Body or Eye_R_mesh missing");
				return;
			}
			Bounds bodyBounds = body.bounds;
			Bounds eyeBounds = eye.bounds;
			Vector3 toEye = eyeBounds.center - bodyBounds.center;
			text.AppendLine("body bounds center " + bodyBounds.center.ToString("F3") + " size " + bodyBounds.size.ToString("F3"));
			text.AppendLine("eye bounds center " + eyeBounds.center.ToString("F3") + " size " + eyeBounds.size.ToString("F3"));
			text.AppendLine("body center to eye center " + toEye.ToString("F3") + " (front is +Z when z is positive)");
		}

		private static void AppendClips(StringBuilder text)
		{
			AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(TimetoChibiSetup.FBX_PATH).OfType<AnimationClip>().Where(clip => clip.name.StartsWith("__preview__") == false).ToArray();
			text.AppendLine("clips " + clips.Length);
			foreach (AnimationClip clip in clips)
			{
				EditorCurveBinding[] shapeBindings = AnimationUtility.GetCurveBindings(clip).Where(binding => binding.propertyName.StartsWith("blendShape.")).ToArray();
				float minimum = float.MaxValue;
				float maximum = float.MinValue;
				foreach (EditorCurveBinding binding in shapeBindings)
				{
					foreach (Keyframe key in AnimationUtility.GetEditorCurve(clip, binding).keys)
					{
						minimum = Mathf.Min(minimum, key.value);
						maximum = Mathf.Max(maximum, key.value);
					}
				}
				string range = shapeBindings.Length == 0 ? "-" : minimum.ToString("F2") + ".." + maximum.ToString("F2");
				text.AppendLine("  " + clip.name + " length=" + clip.length.ToString("F3") + "s loop=" + clip.isLooping + " blendShapeCurves=" + shapeBindings.Length + " range=" + range);
			}
		}
	}
}

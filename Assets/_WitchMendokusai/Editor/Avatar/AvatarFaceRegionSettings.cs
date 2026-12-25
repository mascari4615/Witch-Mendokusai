using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 얼굴 살 노멀을 넣을 범위 (AvatarFaceNormals). Project Settings 의 WM/Avatar Face Region 에서 바꾸고 Apply 를 누르면 얼굴 모델이 다시 임포트됨
	/// 에셋이 아니라 ProjectSettings 에 두는 까닭은 모델 임포트 중에 읽어서. 에셋이면 임포트 순서에 따라 아직 없을 수 있음
	/// </summary>
	[FilePath("ProjectSettings/AvatarFaceRegion.asset", FilePathAttribute.Location.ProjectFolder)]
	public sealed class AvatarFaceRegionSettings : ScriptableSingleton<AvatarFaceRegionSettings>
	{
		[field: SerializeField, Tooltip("머리뼈에서 범위 가운데까지 높이 (키 1 기준)")] public float CenterUp { get; private set; } = 0.13f;
		[field: SerializeField, Min(0.001f), Tooltip("범위의 반 높이 (키 1 기준)")] public float HalfHeight { get; private set; } = 0.2f;
		[field: SerializeField, Min(0.001f), Tooltip("범위의 반 너비 (키 1 기준)")] public float HalfWidth { get; private set; } = 0.18f;

		[SettingsProvider]
		private static SettingsProvider CreateProvider() => new("Project/WM/Avatar Face Region", SettingsScope.Project)
		{
			activateHandler = (_, root) =>
			{
				instance.hideFlags &= ~HideFlags.NotEditable;
				root.Add(new InspectorElement(instance));
				root.Add(new Button(Apply) { text = "Apply" });
			}
		};

		private static void Apply()
		{
			instance.Save(true);
			AvatarOutlineNormalImporter.RegisterFaceVersion();
			AssetDatabase.Refresh();
		}
	}
}

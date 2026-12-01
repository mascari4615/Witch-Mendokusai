#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WitchMendokusai
{
	[InitializeOnLoad]
	internal static class LabForestPreviewPlay
	{
		private const string ScenePath = "Assets/_WitchMendokusai/Domain/World/Stage/LabForestValley/LabForestValley.unity";
		private const string OriginalScenesKey = "WM.LabForestPreview.OriginalBuildScenes";

		[Serializable]
		private sealed class BuildSceneList
		{
			public string[] paths;
			public bool[] enabled;
		}

		static LabForestPreviewPlay()
		{
			EditorApplication.playModeStateChanged += RestoreOnExit;
			EditorApplication.quitting += Restore;
		}

		[MenuItem("WM/Previews/Play Lab Forest Valley")]
		internal static void PlaySavedScene()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
				return;
			if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
				return;

			Restore();
			EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
			EditorBuildSettingsScene[] original = EditorBuildSettings.scenes;
			BuildSceneList snapshot = new BuildSceneList
			{
				paths = original.Select(scene => scene.path).ToArray(),
				enabled = original.Select(scene => scene.enabled).ToArray()
			};
			SessionState.SetString(OriginalScenesKey, JsonUtility.ToJson(snapshot));

			// The WM editor starts Play at the first build scene. Make the saved preview first for this run.
			EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath, true)}
				.Concat(original.Where(scene => scene.path != ScenePath)).ToArray();
			EditorApplication.EnterPlaymode();
		}

		private static void RestoreOnExit(PlayModeStateChange state)
		{
			if (state == PlayModeStateChange.EnteredEditMode)
				Restore();
		}

		private static void Restore()
		{
			string snapshot = SessionState.GetString(OriginalScenesKey, string.Empty);
			if (string.IsNullOrEmpty(snapshot))
				return;

			BuildSceneList scenes = JsonUtility.FromJson<BuildSceneList>(snapshot);
			EditorBuildSettings.scenes = scenes.paths.Select((path, index) => new EditorBuildSettingsScene(path, scenes.enabled[index])).ToArray();
			SessionState.EraseString(OriginalScenesKey);
		}
	}
}
#endif

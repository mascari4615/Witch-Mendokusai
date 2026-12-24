using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	/// <summary>방 놀이의 자산 연결. 규칙에 있는 것이 모형과 그림에도 다 있는지</summary>
	public sealed class RoomGameAssetTests
	{
		private const string SETTINGS_PATH = "Assets/_WitchMendokusai/Domain/RoomGames/RoomGameSettings.asset";
		private const string CAMERA_PATH = "Assets/_WitchMendokusai/Core/Camera/Camera.prefab";

		private static RoomGameSettings Settings() => AssetDatabase.LoadAssetAtPath<RoomGameSettings>(SETTINGS_PATH);

		[Test]
		public void Settings_reference_every_asset()
		{
			SerializedProperty property = new SerializedObject(Settings()).GetIterator();
			while (property.NextVisible(true))
			{
				if (property.propertyType == SerializedPropertyType.ObjectReference)
					Assert.IsTrue(property.objectReferenceValue != null, property.propertyPath);
			}
		}

		[Test]
		public void Every_rent_day_thing_has_a_model_and_an_icon()
		{
			RoomGameSettings settings = Settings();
			RentDayContent content = RoomGameJson.Read<RentDayContent>(settings.RentDayContent.text);
			using RoomModelLibrary models = new(settings.Models, settings.Solid, settings.Glass);
			List<string> icons = RoomGameJson.Read<RoomIconIndex>(settings.IconIndex.text).Names;

			List<string> names = content.Items.Select(item => $"item/{item.Art}").Concat(content.Foes.Select(foe => $"foe/{foe.Art}")).ToList();
			CollectionAssert.IsSubsetOf(names, icons);
			CollectionAssert.IsEmpty(names.Where(name => models.Has(name) == false));
		}

		[Test]
		public void Room_camera_is_registered_once()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CAMERA_PATH);
			int count = prefab.GetComponentsInChildren<MCamera>(true).Count(camera => camera.ContentCameraMode == ContentCameraMode.RoomGame);
			Assert.AreEqual(1, count);
		}

		[Test]
		public void Hub_entries_open_both_games()
		{
			List<GameMode> modes = AssetDatabase.FindAssets($"t:{nameof(MinigameEntrySO)}")
				.Select(guid => AssetDatabase.LoadAssetAtPath<MinigameEntrySO>(AssetDatabase.GUIDToAssetPath(guid)).TargetGameMode).ToList();
			CollectionAssert.Contains(modes, GameMode.RentDay);
			CollectionAssert.Contains(modes, GameMode.NoWork);
		}

		[Test]
		public void Save_slice_round_trips()
		{
			RoomGameSaveSlice source = new();
			source.Store("rent", "하던 판");
			RoomGameSaveSlice loaded = new();

			loaded.Restore(source.Capture());

			Assert.AreEqual("하던 판", loaded.Load("rent"));
			Assert.AreEqual(string.Empty, loaded.Load("none"));
		}
	}
}

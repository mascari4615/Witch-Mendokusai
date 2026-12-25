using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 캐릭터 표현 설정: 기본값, 저장 왕복, 모델 해석 규칙. 사용자의 실제 저장값은 시험 뒤 되돌림
	public class PlayerAvatarSettingsTest
	{
		private const string USE_3D_KEY = "WM.PlayerAvatar.Use3D";
		private const string MODEL_ID_KEY = "WM.PlayerAvatar.ModelOverrideId";

		private bool hadUse3D;
		private int savedUse3D;
		private bool hadModelId;
		private string savedModelId;

		[SetUp]
		public void SetUp()
		{
			hadUse3D = PlayerPrefs.HasKey(USE_3D_KEY);
			savedUse3D = PlayerPrefs.GetInt(USE_3D_KEY, 0);
			hadModelId = PlayerPrefs.HasKey(MODEL_ID_KEY);
			savedModelId = PlayerPrefs.GetString(MODEL_ID_KEY, string.Empty);
			PlayerPrefs.DeleteKey(USE_3D_KEY);
			PlayerPrefs.DeleteKey(MODEL_ID_KEY);
			PlayerAvatarSettings.ResetStaticState();
		}

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(USE_3D_KEY);
			PlayerPrefs.DeleteKey(MODEL_ID_KEY);
			if (hadUse3D)
				PlayerPrefs.SetInt(USE_3D_KEY, savedUse3D);
			if (hadModelId)
				PlayerPrefs.SetString(MODEL_ID_KEY, savedModelId);
			PlayerAvatarSettings.ResetStaticState();
		}

		[Test]
		public void Defaults_to_3D_model_and_no_chosen_model()
		{
			Assert.IsTrue(PlayerAvatarSettings.Use3D);
			Assert.AreEqual(string.Empty, PlayerAvatarSettings.ModelId);
		}

		[Test]
		public void Choices_survive_a_round_trip()
		{
			PlayerAvatarSettings.Use3D = false;
			PlayerAvatarSettings.ModelId = "mannequin";

			Assert.IsFalse(PlayerAvatarSettings.Use3D);
			Assert.AreEqual("mannequin", PlayerAvatarSettings.ModelId);

			PlayerAvatarSettings.Use3D = true;
			Assert.IsTrue(PlayerAvatarSettings.Use3D);
		}

		// 바꾸면 바로 적용: 값이 달라질 때만 Changed 가 한 번 울려 플레이어가 그 자리에서 모습을 다시 입음
		[Test]
		public void Changing_a_choice_raises_Changed_once_and_saving_the_same_value_does_not()
		{
			int raised = 0;
			System.Action onChanged = () => raised++;
			PlayerAvatarSettings.Changed += onChanged;
			try
			{
				PlayerAvatarSettings.Use3D = true;
				Assert.AreEqual(0, raised, "기본값과 같은 값은 안 울림");
				PlayerAvatarSettings.Use3D = false;
				Assert.AreEqual(1, raised);
				PlayerAvatarSettings.Use3D = false;
				Assert.AreEqual(1, raised);
				PlayerAvatarSettings.ModelId = "timeto_chibi";
				Assert.AreEqual(2, raised);
				PlayerAvatarSettings.ModelId = "timeto_chibi";
				Assert.AreEqual(2, raised);
			}
			finally
			{
				PlayerAvatarSettings.Changed -= onChanged;
			}
		}

		[Test]
		public void Model_choice_only_counts_in_dev_mode()
		{
			PlayerAvatarModels models = CreateModels("yawn", "alisa_tripo", "mannequin");
			try
			{
				Assert.AreEqual("mannequin", models.Resolve(true, "mannequin", "alisa_tripo").Id);
				Assert.AreEqual("alisa_tripo", models.Resolve(false, "mannequin", "alisa_tripo").Id);
			}
			finally
			{
				Object.DestroyImmediate(models);
			}
		}

		[Test]
		public void Without_a_valid_choice_the_doll_model_is_used()
		{
			PlayerAvatarModels models = CreateModels("yawn", "alisa_tripo");
			try
			{
				Assert.AreEqual("alisa_tripo", models.Resolve(true, string.Empty, "alisa_tripo").Id);
				Assert.AreEqual("yawn", models.Resolve(true, "removed_model", string.Empty).Id);
				Assert.Throws<System.InvalidOperationException>(() => models.Resolve(false, string.Empty, "removed_model"));
			}
			finally
			{
				Object.DestroyImmediate(models);
			}
		}

		// 인형 자산에 적은 모델이 실제 목록에 있고, 프리팹도 있는지
		[Test]
		public void Every_doll_model_exists()
		{
			PlayerAvatarModels models = PlayerAvatarModels.Load();
			foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(Doll)))
			{
				Doll doll = AssetDatabase.LoadAssetAtPath<Doll>(AssetDatabase.GUIDToAssetPath(guid));
				if (string.IsNullOrEmpty(doll.AvatarModelId))
					continue;
				Assert.IsNotNull(models.Resolve(false, string.Empty, doll.AvatarModelId).Prefab, doll.name);
			}
		}

		private static PlayerAvatarModels CreateModels(params string[] ids)
		{
			PlayerAvatarModels models = ScriptableObject.CreateInstance<PlayerAvatarModels>();
			SerializedObject fields = new SerializedObject(models);
			SerializedProperty entries = fields.FindProperty("entries");
			entries.arraySize = ids.Length;
			for (int index = 0; index < ids.Length; index++)
				entries.GetArrayElementAtIndex(index).FindPropertyRelative("<Id>k__BackingField").stringValue = ids[index];
			fields.ApplyModifiedPropertiesWithoutUndo();
			return models;
		}
	}
}

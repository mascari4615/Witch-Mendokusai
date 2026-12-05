using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// PlayerAvatar.IsShowing: 설정이 바뀌어도 이미 그 모습이면 모델을 부수고 다시 만들지 않게 하는 판정
	public class PlayerAvatarShowingTest
	{
		private GameObject host;
		private PlayerAvatarModels models;

		[SetUp]
		public void SetUp()
		{
			host = new GameObject("AvatarShowingHost");
			GameObject builtIn = new GameObject("BuiltInModel");
			builtIn.transform.SetParent(host.transform, false);
			builtIn.AddComponent<Animator>();
			models = ScriptableObject.CreateInstance<PlayerAvatarModels>();
			SerializedObject fields = new SerializedObject(models);
			SerializedProperty entries = fields.FindProperty("entries");
			entries.arraySize = 2;
			string[] ids = { "first", "second" };
			for (int index = 0; index < ids.Length; index++)
			{
				SerializedProperty entry = entries.GetArrayElementAtIndex(index);
				entry.FindPropertyRelative("<Id>k__BackingField").stringValue = ids[index];
				entry.FindPropertyRelative("<IsBuiltIn>k__BackingField").boolValue = true;
			}
			fields.ApplyModifiedPropertiesWithoutUndo();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(models);
			Object.DestroyImmediate(host);
		}

		[Test]
		public void Nothing_is_showing_before_the_first_Apply()
		{
			PlayerAvatar avatar = new PlayerAvatar(host.transform.GetChild(0));
			Assert.IsFalse(avatar.IsShowing(true, models.Entries[0]));
			Assert.IsFalse(avatar.IsShowing(false, models.Entries[0]));
		}

		[Test]
		public void A_3D_model_counts_only_for_the_same_model_and_2D_ignores_the_model()
		{
			PlayerAvatar avatar = new PlayerAvatar(host.transform.GetChild(0));
			avatar.Apply(true, models.Entries[0]);
			Assert.IsTrue(avatar.IsShowing(true, models.Entries[0]));
			Assert.IsFalse(avatar.IsShowing(true, models.Entries[1]), "다른 모델을 고르면 다시 입어야 함");
			Assert.IsFalse(avatar.IsShowing(false, models.Entries[0]), "3D 가 보이는 중에 2D 를 고르면 다시 입어야 함");

			avatar.Apply(false, models.Entries[0]);
			Assert.IsTrue(avatar.IsShowing(false, models.Entries[1]), "2D 는 어느 모델을 골라도 같은 모습");
			Assert.IsFalse(avatar.IsShowing(true, models.Entries[0]));
		}
	}
}

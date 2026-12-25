using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.Tests
{
	// 체력 바가 지형, 소품, 다른 몸에 안 묻히고 바끼리도 섞이지 않는 연결
	public class HpBarOverlayTest
	{
		private const string SHADER_NAME = "WM/Hp Bar Overlay";

		private static readonly string[] BAR_PREFABS =
		{
			"Assets/_WitchMendokusai/Domain/Doll/_Common/HPBar.prefab",
			"Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/MonsterBase.prefab",
			"Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/WildBeast_Test.prefab",
			"Assets/_WitchMendokusai/Domain/Gathering/Mining/MineralBase.prefab",
		};

		[TestCaseSource(nameof(BAR_PREFABS))]
		public void Bar_draws_over_scene_as_one_group(string prefabPath)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			Assert.IsNotNull(prefab, prefabPath);
			HpBarView view = prefab.GetComponentInChildren<HpBarView>(true);
			Assert.IsNotNull(view, prefabPath);
			SortingGroup group = view.GetComponent<SortingGroup>();
			Assert.IsNotNull(group, prefabPath);
			Assert.Greater(group.sortingOrder, 0, "몸보다 위");

			SerializedObject serialized = new(view);
			SpriteRenderer fill = (SpriteRenderer)serialized.FindProperty("fillRenderer").objectReferenceValue;
			SpriteRenderer background = (SpriteRenderer)serialized.FindProperty("backgroundRenderer").objectReferenceValue;
			Assert.IsNotNull(fill, prefabPath);
			Assert.IsNotNull(background, prefabPath);
			Assert.AreEqual(SHADER_NAME, fill.sharedMaterial.shader.name);
			Assert.AreSame(fill.sharedMaterial, background.sharedMaterial);
			Assert.Greater(fill.sortingOrder, background.sortingOrder);
		}

		[Test]
		public void Cover_samples_stay_inside_body()
		{
			Bounds bounds = new(new Vector3(3f, 1f, -2f), new Vector3(1f, 2f, 1f));
			for (int i = 0; i < HpBarCover.SAMPLE_COUNT; i++)
				Assert.IsTrue(bounds.Contains(HpBarCover.SamplePoint(bounds, Vector3.right, 0.8f, i)), i.ToString());
		}

		[Test]
		public void Standing_bar_faces_camera_with_right_side_on_screen_right()
		{
			Quaternion view = Quaternion.Euler(20f, 70f, 0f);
			Quaternion bar = HpBarLayout.StandingRotation(view * Vector3.forward, view * Vector3.up);
			Assert.Greater(Vector3.Dot(bar * Vector3.right, view * Vector3.right), 0.999f);
			Assert.Greater(Vector3.Dot(bar * Vector3.up, view * Vector3.back), 0.999f);
			Assert.IsTrue(HpBarLayout.IsStanding(view * Vector3.forward, 45f));
			Assert.IsFalse(HpBarLayout.IsStanding(Quaternion.Euler(60f, 0f, 0f) * Vector3.forward, 45f));
		}

		[Test]
		public void Orthographic_eye_is_parallel_to_view()
		{
			Vector3 point = new(4f, 0f, 9f);
			Vector3 eye = HpBarCover.Eye(new Vector3(0f, 2f, -5f), Vector3.forward, point, true);
			Assert.AreEqual(0f, Vector3.Distance(new Vector3(4f, 0f, -5f), eye), 0.0001f);
			Assert.AreEqual(Vector3.one, HpBarCover.Eye(Vector3.one, Vector3.forward, point, false));
		}
	}
}

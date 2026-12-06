using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 크기 비교 진열 에셋 연결 검사. 소품이 전부 연결되고 몸체 높이가 잡혀야 함
	public sealed class ScaleLineupAssetTest
	{
		private const string SHOWCASE_ASSET_PATH = "Assets/_WitchMendokusai/Domain/Dev/Showcase/DS_0_DevShowcase.asset";

		private static float HeightOf(GameObject prefab, float scale)
		{
			GameObject scratch = new GameObject("ScaleLineupAssetTest");
			scratch.SetActive(false);
			try
			{
				GameObject instance = Object.Instantiate(prefab, scratch.transform);
				instance.transform.position = Vector3.zero;
				instance.transform.localScale *= scale;
				return ScaleMeasure.BodyHeight(instance);
			}
			finally
			{
				Object.DestroyImmediate(scratch);
			}
		}

		[Test]
		public void Scale_props_are_all_connected_and_measurable()
		{
			DevShowcaseSO data = AssetDatabase.LoadAssetAtPath<DevShowcaseSO>(SHOWCASE_ASSET_PATH);
			Assert.That(data, Is.Not.Null);
			Assert.That(data.ScaleProps.Count, Is.GreaterThan(0));
			foreach (GameObject prop in data.ScaleProps)
			{
				Assert.That(prop, Is.Not.Null, "ScaleProps 에 빈 칸");
				Assert.That(HeightOf(prop, 1f), Is.GreaterThan(0f), prop.name + " 몸체 높이 0");
			}
		}

		[Test]
		public void Reference_height_matches_canon()
			=> Assert.That(AssetDatabase.LoadAssetAtPath<DevShowcaseSO>(SHOWCASE_ASSET_PATH).ReferenceHeight, Is.EqualTo(2.2f).Within(0.001f));
	}
}

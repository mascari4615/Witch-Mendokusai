using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	/* 플레이어 3D 모델이 장면 빛과 인형 색에 어두워지지 않게 하는 재질과 목록 값 */
	public class AvatarToneTest
	{
		private const string BODY_SHADER = "WM/Toon Surface";
		private const string FACE_SHADER = "WM/Avatar Face Part";
		private static readonly string[] SHARED_FLOATS = { "_LightBound", "_ToneFloor", "_ToneCeiling", "_ToneReference", "_StageTint", "_ShadeRichness", "_LightStrength", "_AmbientStrength" };

		[TestCase("yon_chibi")]
		[TestCase("ring_chibi")]
		[TestCase("ringtall_chibi")]
		[TestCase("timeto_face_chibi")]
		[TestCase("rabbit_chibi")]
		[TestCase("island_chibi")]
		[TestCase("fourth_chibi")]
		[TestCase("jeogori_chibi")]
		public void Body_is_bound_and_face_parts_use_the_same_tone(string entryId)
		{
			PlayerAvatarModels.Entry entry = PlayerAvatarModels.Load().Entries.Single(candidate => candidate.Id == entryId);
			Assert.That(entry.TakesDollTint, Is.False, "자기 색 텍스처가 있는 모델은 인형 색을 안 받음");
			Material[] materials = entry.Prefab.GetComponentsInChildren<Renderer>(true).SelectMany(renderer => renderer.sharedMaterials).Distinct().ToArray();
			Material body = materials.First(material => material.shader.name == BODY_SHADER);
			Assert.That(body.GetFloat("_LightBound"), Is.EqualTo(1f));
			foreach (Material part in materials.Where(material => material.shader.name == FACE_SHADER))
			{
				Assert.That(part.GetFloat("_ToonLit"), Is.EqualTo(1f), part.name + " 이 몸과 같은 빛을 안 받음");
				foreach (string property in SHARED_FLOATS)
					Assert.That(part.GetFloat(property), Is.EqualTo(body.GetFloat(property)), part.name + " " + property);
				Assert.That(part.GetColor("_ShadowColor"), Is.EqualTo(body.GetColor("_ShadowColor")), part.name);
			}
		}

		// 몸은 임포터 표시, 얼굴 부품은 재질에서 머리 크기를 읽음. 둘이 다르면 눈꺼풀 명암이 살과 어긋남
		[TestCase("ring_chibi", 1f)]
		[TestCase("ringtall_chibi", 0.65f)]
		public void Body_and_face_parts_agree_on_the_head_size(string entryId, float expected)
		{
			PlayerAvatarModels.Entry entry = PlayerAvatarModels.Load().Entries.Single(candidate => candidate.Id == entryId);
			Mesh bodyMesh = entry.Prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(renderer => renderer.sharedMaterials.Any(material => material.shader.name == BODY_SHADER)).sharedMesh;
			string userData = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(bodyMesh)).userData;
			Assert.That(AvatarOutlineNormalImporter.TryReadFaceMarker(userData, out float headScale), Is.True, userData);
			Assert.That(headScale, Is.EqualTo(expected));
			Assert.That(AvatarOutlineNormalImporter.FaceMarker(headScale), Is.EqualTo(userData));
			foreach (Material part in entry.Prefab.GetComponentsInChildren<Renderer>(true).SelectMany(renderer => renderer.sharedMaterials).Distinct().Where(material => material.shader.name == FACE_SHADER))
				Assert.That(part.GetFloat("_HeadScale"), Is.EqualTo(headScale), part.name);
		}
	}
}

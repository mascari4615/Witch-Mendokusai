using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 치비 셋 (욘, 링, 검댕이) 의 프리팹이 플레이어 아바타로 쓸 수 있게 이어졌는지 구조로 확인.
	// 화면에 어떻게 보이는지는 시험이 아니라 Play 에서 정면, 뒤, 옆 그림으로 확인
	public class BakedChibiPrefabTests
	{
		private const string MODEL_ROOT = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/";
		private const string HEAD_NAME = "Head";
		private static readonly string[] PARAMETERS = { "MOVE", "RUN", "CHANNELING", "DEAD", "HIT", "WIN", "SLASH" };
		private static readonly string[] STATES = { "Idle", "Walk", "Run", "Cast", "Slash", "Hit", "Victory", "Defeat" };

		private static readonly object[] CASES =
		{
			new object[] { "yon_chibi", "Yon/YonChibiRig.prefab" },
			new object[] { "ring_chibi", "Ring/RingChibiRig.prefab" },
			new object[] { "ringtall_chibi", "RingTall/RingtallChibiRig.prefab" },
			new object[] { "timeto_face_chibi", "Timeto/TimetoChibiRig.prefab" },
			new object[] { "rabbit_chibi", "Rabbit/RabbitChibiRig.prefab" },
			new object[] { "island_chibi", "Island/IslandChibiRig.prefab" },
			new object[] { "fourth_chibi", "Fourth/FourthChibiRig.prefab" },
			new object[] { "jeogori_chibi", "Jeogori/JeogoriChibiRig.prefab" },
			new object[] { "geomdaengi_chibi", "Geomdaengi/GeomdaengiChibiRig.prefab" },
		};

		private static GameObject LoadPrefab(string relativePath) => AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_ROOT + relativePath);

		[TestCaseSource(nameof(CASES))]
		public void The_model_list_points_at_the_prefab_with_the_head_bone(string entryId, string relativePath)
		{
			PlayerAvatarModels.Entry found = PlayerAvatarModels.Load().Entries.FirstOrDefault(entry => entry.Id == entryId);
			Assert.That(found, Is.Not.Null, entryId);
			Assert.That(found.Prefab, Is.SameAs(LoadPrefab(relativePath)));
			Assert.That(found.HeadBoneName, Is.EqualTo(HEAD_NAME));
			Assert.That(found.Prefab.GetComponentsInChildren<Transform>(true).Any(node => node.name == HEAD_NAME), Is.True, "머리뼈");
		}

		[TestCaseSource(nameof(CASES))]
		public void The_controller_has_the_shared_parameters_and_all_eight_motions(string entryId, string relativePath)
		{
			Animator animator = LoadPrefab(relativePath).GetComponent<Animator>();
			Assert.That(animator, Is.Not.Null, entryId);
			AnimatorController controller = (AnimatorController)animator.runtimeAnimatorController;
			Assert.That(controller, Is.Not.Null, entryId);
			foreach (string parameter in PARAMETERS)
				Assert.That(controller.parameters.Any(item => item.name == parameter), Is.True, entryId + " " + parameter);
			foreach (string stateName in STATES)
			{
				ChildAnimatorState state = controller.layers[0].stateMachine.states.FirstOrDefault(item => item.state.name == stateName);
				Assert.That(state.state, Is.Not.Null, entryId + " " + stateName);
				Assert.That(state.state.motion, Is.Not.Null, entryId + " " + stateName + " 동작");
			}
			Assert.That(animator.avatar, Is.Not.Null, entryId);
			Assert.That(animator.applyRootMotion, Is.False);
		}

		[TestCaseSource(nameof(CASES))]
		public void The_reaction_driver_is_wired_to_the_animator_and_the_face(string entryId, string relativePath)
		{
			GameObject prefab = LoadPrefab(relativePath);
			AvatarReactionDriver reaction = prefab.GetComponent<AvatarReactionDriver>();
			Assert.That(reaction, Is.Not.Null, entryId);
			SerializedObject serialized = new(reaction);
			Assert.That(serialized.FindProperty("animator").objectReferenceValue, Is.SameAs(prefab.GetComponent<Animator>()));
			Assert.That(serialized.FindProperty("face").objectReferenceValue, Is.SameAs(prefab.GetComponent<AvatarFace>()));
		}

		[TestCaseSource(nameof(CASES))]
		public void Every_renderer_uses_the_body_material_of_its_character_with_the_base_color_texture(string entryId, string relativePath)
		{
			GameObject prefab = LoadPrefab(relativePath);
			Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
			Assert.That(renderers, Is.Not.Empty, entryId);
			// 눈물 패치 (링) 는 몸이 아니라 자기 셰이더를 씀. RingTearPrefabTests 가 따로 확인
			AvatarTearDriver tearDriver = prefab.GetComponent<AvatarTearDriver>();
			Object tearRenderer = tearDriver == null ? null : new SerializedObject(tearDriver).FindProperty("tearRenderer").objectReferenceValue;
			// 벡터 얼굴 부품 (링) 은 텍스처 없이 정점 색. RingFacePrefabTests 가 따로 확인
			AvatarFaceShapeDriver shapeFace = prefab.GetComponent<AvatarFaceShapeDriver>();
			foreach (Renderer renderer in renderers)
			{
				if (renderer == tearRenderer || (shapeFace != null && shapeFace.Parts.Contains(renderer)))
					continue;
				foreach (Material material in renderer.sharedMaterials)
				{
					Assert.That(material, Is.Not.Null, entryId + " " + renderer.name);
					Assert.That(material.shader.name, Is.EqualTo("WM/Toon Surface").Or.EqualTo("WM/Vertex Color Unlit"), entryId);
					if (material.shader.name == "WM/Toon Surface")
						Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null, entryId + " 텍스처");
				}
			}
		}

		[Test]
		public void A_static_face_remembers_the_expression_without_changing_anything_on_screen()
		{
			GameObject host = new("StaticFaceHost");
			try
			{
				AvatarFaceStatic face = host.AddComponent<AvatarFaceStatic>();
				face.SetBaseExpression(AvatarExpression.Happy);
				Assert.That(face.Current, Is.EqualTo(AvatarExpression.Happy));
				face.Flash(AvatarExpression.Hurt, 0.5f);
				Assert.That(face.Current, Is.EqualTo(AvatarExpression.Hurt));
				face.CancelFlash();
				Assert.That(face.Current, Is.EqualTo(AvatarExpression.Happy));
			}
			finally
			{
				Object.DestroyImmediate(host);
			}
		}
	}
}

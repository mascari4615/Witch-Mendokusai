using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 검댕이 치비 프리팹: 눈 부품 10개와 기호 3개가 얼굴 구동자에 제대로 걸렸는지, 표정 일곱 칸이 다 풀리는지, 깜빡임 키가 눈마다 있는지 (그림은 Play 캡처로)
	public class GeomdaengiAvatarPrefabTests
	{
		private const string PREFAB_PATH = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/Geomdaengi/GeomdaengiChibiRig.prefab";
		private const string BODY_NAME = "Body";
		private const string HEAD_NAME = "Head";
		private const string ENTRY_ID = "geomdaengi_chibi";
		private const string FACE_SHADER_NAME = "WM/Vertex Color Unlit";
		private static readonly string[] OPEN_EYES = { "GR_normal", "GL_normal", "GR_narrow", "GL_narrow", "GR_sad", "GL_sad" };
		private static readonly string[] CLOSED_ONLY_SHAPES = { "GR_happy", "GL_happy", "GR_x", "GL_x" };
		private static readonly string[] SYMBOLS = { "Sym_sparkle", "Sym_sweat", "Sym_tear" };
		private static readonly string[] BLINK_KEYS = { "Blink_33", "Blink_66", "Blink_85" };

		// 표정 일곱 칸의 기대값. 검댕이는 눈썹도 입도 없고 enum 을 늘리지 않아 중립과 놀람이 같은 눈
		private static readonly Dictionary<AvatarExpression, string[]> EXPECTED_LOOKS = new()
		{
			{ AvatarExpression.Neutral, new[] { "GR_normal", "GL_normal" } },
			{ AvatarExpression.Happy, new[] { "GR_happy", "GL_happy" } },
			{ AvatarExpression.Joy, new[] { "GR_happy", "GL_happy", "Sym_sparkle" } },
			{ AvatarExpression.Determined, new[] { "GR_narrow", "GL_narrow" } },
			{ AvatarExpression.Hurt, new[] { "GR_x", "GL_x", "Sym_sweat" } },
			{ AvatarExpression.Surprised, new[] { "GR_normal", "GL_normal" } },
			{ AvatarExpression.Sad, new[] { "GR_sad", "GL_sad", "Sym_tear" } },
		};

		private GameObject instance;
		private AvatarFaceVectorDriver driver;
		private SerializedObject serialized;

		[SetUp]
		public void SetUp()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
			Assert.That(prefab, Is.Not.Null, PREFAB_PATH);
			instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
			driver = instance.GetComponent<AvatarFaceVectorDriver>();
			Assert.That(driver, Is.Not.Null, "얼굴 구동자");
			serialized = new SerializedObject(driver);
		}

		[TearDown]
		public void TearDown() => UnityEngine.Object.DestroyImmediate(instance);

		private SkinnedMeshRenderer Skin(string nodeName)
		{
			SkinnedMeshRenderer found = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(skin => skin.name == nodeName);
			Assert.That(found, Is.Not.Null, nodeName);
			return found;
		}

		private static List<Renderer> ReadRenderers(SerializedProperty list)
		{
			List<Renderer> renderers = new();
			for (int index = 0; index < list.arraySize; index++)
				renderers.Add((Renderer)list.GetArrayElementAtIndex(index).objectReferenceValue);
			return renderers;
		}

		[Test]
		public void The_face_driver_lists_every_renderer_but_the_body_as_a_part()
		{
			List<Renderer> parts = ReadRenderers(serialized.FindProperty("parts"));
			string[] expected = OPEN_EYES.Concat(CLOSED_ONLY_SHAPES).Concat(SYMBOLS).OrderBy(name => name).ToArray();
			Assert.That(parts.Select(part => part.name).OrderBy(name => name).ToArray(), Is.EqualTo(expected));
			Assert.That(serialized.FindProperty("bodyRenderer").objectReferenceValue, Is.SameAs(Skin(BODY_NAME)));
			Assert.That(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, Is.EqualTo(parts.Count + 1));
		}

		[Test]
		public void The_driver_eyes_are_the_six_open_eye_meshes_and_each_has_the_three_blink_keys()
		{
			List<Renderer> eyes = ReadRenderers(serialized.FindProperty("eyes"));
			Assert.That(eyes.Select(eye => eye.name).OrderBy(name => name).ToArray(), Is.EqualTo(OPEN_EYES.OrderBy(name => name).ToArray()));
			foreach (Renderer eye in eyes)
			{
				Mesh mesh = ((SkinnedMeshRenderer)eye).sharedMesh;
				foreach (string key in BLINK_KEYS)
					Assert.That(mesh.GetBlendShapeIndex(key), Is.GreaterThanOrEqualTo(0), eye.name + " " + key);
			}
		}

		[Test]
		public void The_happy_and_x_eyes_do_not_blink()
		{
			foreach (string nodeName in CLOSED_ONLY_SHAPES)
				Assert.That(Skin(nodeName).sharedMesh.blendShapeCount, Is.EqualTo(0), nodeName);
		}

		[Test]
		public void The_lid_keys_run_from_a_third_to_eighty_five_percent_in_order()
		{
			SerializedProperty keys = serialized.FindProperty("lidKeys");
			Assert.That(keys.arraySize, Is.EqualTo(BLINK_KEYS.Length));
			float previous = 0f;
			for (int index = 0; index < keys.arraySize; index++)
			{
				SerializedProperty key = keys.GetArrayElementAtIndex(index);
				Assert.That(Back(key, "ShapeName").stringValue, Is.EqualTo(BLINK_KEYS[index]));
				float closure = Back(key, "Closure").floatValue;
				Assert.That(closure, Is.GreaterThan(previous));
				previous = closure;
			}
			Assert.That(previous, Is.EqualTo(0.85f).Within(1e-4f));
		}

		[Test]
		public void The_blink_keys_push_the_eye_further_the_more_closed_they_are()
		{
			foreach (string nodeName in OPEN_EYES)
			{
				Mesh mesh = Skin(nodeName).sharedMesh;
				float[] reach = BLINK_KEYS.Select(key => MeanDeltaLength(mesh, key)).ToArray();
				Assert.That(reach[0], Is.GreaterThan(0f), nodeName + " " + BLINK_KEYS[0]);
				Assert.That(reach[1], Is.GreaterThan(reach[0]), nodeName + " 66 > 33");
				Assert.That(reach[2], Is.GreaterThan(reach[1]), nodeName + " 85 > 66");
			}
		}

		private static float MeanDeltaLength(Mesh mesh, string shapeName)
		{
			int shapeIndex = mesh.GetBlendShapeIndex(shapeName);
			Vector3[] deltaVertices = new Vector3[mesh.vertexCount];
			mesh.GetBlendShapeFrameVertices(shapeIndex, 0, deltaVertices, null, null);
			return deltaVertices.Average(delta => delta.magnitude);
		}

		[Test]
		public void All_seven_expressions_resolve_to_the_expected_parts()
		{
			SerializedProperty looks = serialized.FindProperty("looks");
			// 옛 부품 구동자 캐릭터는 처음 7표정만 모양이 있음. 새 5개 (Sparkle 이후) 는 새 얼굴 (AvatarFaceShapeDriver) 캐릭터의 것
			Assert.That(looks.arraySize, Is.EqualTo(EXPECTED_LOOKS.Count), "처음 7표정마다 한 칸");
			HashSet<AvatarExpression> seen = new();
			for (int index = 0; index < looks.arraySize; index++)
			{
				SerializedProperty look = looks.GetArrayElementAtIndex(index);
				AvatarExpression expression = (AvatarExpression)Back(look, "Expression").enumValueIndex;
				Assert.That(seen.Add(expression), Is.True, expression + " 가 두 번");
				string[] visible = ReadRenderers(Back(look, "VisibleParts")).Select(part => part.name).OrderBy(name => name).ToArray();
				Assert.That(visible, Is.EqualTo(EXPECTED_LOOKS[expression].OrderBy(name => name).ToArray()), expression.ToString());
				Assert.That(Back(look, "LidClosure").floatValue, Is.EqualTo(0f), expression + " 닫힘 (모양이 이미 담고 있음)");
			}
		}

		[Test]
		public void The_driver_accepts_the_wiring_and_hides_every_part_until_an_expression_shows_them()
		{
			MethodInfo awake = typeof(AvatarFaceVectorDriver).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.DoesNotThrow(() => awake.Invoke(driver, null), "Awake 가 설정을 받아들임 (눈 메시, 키, 표정표 검사)");
			foreach (Renderer part in ReadRenderers(serialized.FindProperty("parts")))
				Assert.That(part.enabled, Is.False, part.name);
		}

		[Test]
		public void There_is_no_face_mask_and_no_masked_part_because_the_hood_void_is_the_face()
		{
			Assert.That(serialized.FindProperty("faceMask").objectReferenceValue, Is.Null);
			Assert.That(serialized.FindProperty("maskedParts").arraySize, Is.EqualTo(0));
		}

		[Test]
		public void Every_part_is_a_vertex_colour_mesh_on_the_vertex_colour_material_and_the_body_has_the_repaired_texture()
		{
			foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				if (skin.name == BODY_NAME)
				{
					Assert.That(skin.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null, "몸 텍스처");
					Assert.That(skin.sharedMaterial.GetTexture("_BaseMap").name, Is.EqualTo("geomdaengi_basecolor_clean"));
					continue;
				}
				Assert.That(skin.sharedMaterial.shader.name, Is.EqualTo(FACE_SHADER_NAME), skin.name);
				Mesh mesh = skin.sharedMesh;
				Assert.That(mesh.colors.Length, Is.EqualTo(mesh.vertexCount), skin.name + " 정점 색");
				Assert.That(mesh.uv.Length == 0 || mesh.uv.All(uv => uv == Vector2.zero), Is.True, skin.name + " 에 쓰는 텍스처 좌표가 없음");
			}
		}

		[Test]
		public void Every_part_hangs_on_the_head_bone_alone()
		{
			Transform head = instance.GetComponentsInChildren<Transform>(true).First(node => node.name == HEAD_NAME);
			foreach (string nodeName in OPEN_EYES.Concat(CLOSED_ONLY_SHAPES).Concat(SYMBOLS))
			{
				SkinnedMeshRenderer skin = Skin(nodeName);
				Mesh mesh = skin.sharedMesh;
				Assert.That(skin.bones.Contains(head), Is.True, nodeName + " 머리뼈를 씀");
				foreach (BoneWeight weight in mesh.boneWeights)
				{
					Assert.That(skin.bones[weight.boneIndex0], Is.SameAs(head), nodeName);
					Assert.That(weight.weight0, Is.EqualTo(1f).Within(1e-4f), nodeName);
				}
			}
		}

		[Test]
		public void Reaction_driver_is_wired_to_the_animator_and_the_face_and_the_controller_has_its_parameters()
		{
			AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
			Assert.That(reaction, Is.Not.Null);
			SerializedObject reactionSerialized = new(reaction);
			Animator animator = instance.GetComponent<Animator>();
			Assert.That(reactionSerialized.FindProperty("animator").objectReferenceValue, Is.SameAs(animator));
			Assert.That(reactionSerialized.FindProperty("face").objectReferenceValue, Is.SameAs(driver));
			AnimatorController controller = (AnimatorController)animator.runtimeAnimatorController;
			foreach (string parameter in new[] { "HIT", "DEAD", "WIN", "MOVE", "RUN", "CHANNELING" })
				Assert.That(Array.Exists(controller.parameters, item => item.name == parameter), Is.True, parameter);
			Assert.That(instance.GetComponent<AvatarFaceStatic>(), Is.Null, "구운 얼굴 구동자는 더 쓰지 않음");
		}

		[Test]
		public void The_model_list_has_the_geomdaengi_entry_pointing_at_this_prefab()
		{
			PlayerAvatarModels models = PlayerAvatarModels.Load();
			PlayerAvatarModels.Entry found = models.Entries.FirstOrDefault(entry => entry.Id == ENTRY_ID);
			Assert.That(found, Is.Not.Null, ENTRY_ID);
			Assert.That(found.Prefab, Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH)));
			Assert.That(found.HeadBoneName, Is.EqualTo(HEAD_NAME));
		}

		private static SerializedProperty Back(SerializedProperty parent, string propertyName) => parent.FindPropertyRelative("<" + propertyName + ">k__BackingField");
	}
}

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 링 프리팹에 벡터 얼굴 부품 (AvatarShapeFaceSetup) 이 바르게 붙었는지 구조로 확인. 화면은 시험이 아니라 Game 뷰 그림으로 판정
	[TestFixture("ring")]
	[TestFixture("ringtall")]
	public class RingFacePrefabTests
	{
		private readonly AvatarFaceCharacter character;

		public RingFacePrefabTests(string id) => character = AvatarFaceCharacters.All.Single(candidate => candidate.Id == id);

		private static readonly string[] POSES = { "happy", "joy", "sparkle", "smug", "surprised", "determined", "angry", "hurt", "sad", "sweat", "sleepy" };
		private static readonly string[] SYMBOLS = { "sparkle", "angry", "sweat", "sleepy" };

		private GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(character.RigPrefabPath);

		private static List<SkinnedMeshRenderer> Parts(GameObject root) => root.GetComponent<AvatarFaceShapeDriver>().Parts.ToList();

		[Test]
		public void The_shape_driver_is_the_only_face_and_the_reaction_and_tear_drivers_use_it()
		{
			GameObject prefab = Prefab();
			AvatarFace[] faces = prefab.GetComponents<AvatarFace>();
			Assert.That(faces.Length, Is.EqualTo(1));
			Assert.That(faces[0], Is.InstanceOf<AvatarFaceShapeDriver>());
			Assert.That(new SerializedObject(prefab.GetComponent<AvatarReactionDriver>()).FindProperty("face").objectReferenceValue, Is.SameAs(faces[0]));
			Assert.That(new SerializedObject(prefab.GetComponent<AvatarTearDriver>()).FindProperty("face").objectReferenceValue, Is.SameAs(faces[0]));
		}

		[Test]
		public void Every_part_sits_under_the_head_bone_hidden_with_its_layer_material_before_the_tear()
		{
			List<SkinnedMeshRenderer> parts = Parts(Prefab());
			// 눈 둘 x (흰자, 홍채, 동공, 하이라이트, 윗눈꺼풀, 마스크, 선) + 입 + 눈썹 둘 + 주름 둘 + 기호 넷
			Assert.That(parts.Count, Is.EqualTo(23));
			foreach (SkinnedMeshRenderer part in parts)
			{
				Assert.That(part.transform.parent.parent.name, Is.EqualTo("Head"), part.name);
				Assert.That(part.enabled, Is.False, part.name + " 은 구동자가 켬");
				string layer = AvatarShapeFaceSetup.LayerOf(part.name);
				Assert.That(part.sharedMaterial, Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(AvatarShapeFaceSetup.MaterialPath(character.Folder, character.Id, layer))), part.name);
				Assert.That(part.sharedMaterial.shader.name, Is.EqualTo(layer == "mask" ? "WM/Face Stencil Mask" : "WM/Avatar Face Part"), part.name);
				Assert.That(part.sharedMaterial.renderQueue, Is.InRange(2501, 2511), part.name + " 은 불투명 뒤, 효과 앞");
				Assert.That(part.sharedMesh.colors32.Length, Is.EqualTo(part.sharedMesh.vertexCount), part.name + " 정점 색");
			}
			int Queue(string layer) => AssetDatabase.LoadAssetAtPath<Material>(AvatarShapeFaceSetup.MaterialPath(character.Folder, character.Id, layer)).renderQueue;
			Assert.That(Queue("mask"), Is.LessThan(Queue("sclera")), "눈구멍을 먼저 씀");
			Assert.That(Queue("iris"), Is.LessThan(Queue("line")), "선은 홍채가 쓴 값 위에만");
			Assert.That(Queue("highlight"), Is.LessThan(Queue("upper_lid")), "윗눈꺼풀이 눈알을 덮음");
		}

		[Test]
		public void The_driver_knows_which_parts_are_the_eyeball()
		{
			GameObject prefab = Prefab();
			SerializedProperty eyeballParts = new SerializedObject(prefab.GetComponent<AvatarFaceShapeDriver>()).FindProperty("eyeballParts");
			List<string> listed = Enumerable.Range(0, eyeballParts.arraySize)
				.Select(index => ((SkinnedMeshRenderer)eyeballParts.GetArrayElementAtIndex(index).objectReferenceValue).name).ToList();
			string[] layers = { "sclera", "iris", "pupil", "highlight", "line" };
			Assert.That(listed, Is.EquivalentTo(Parts(prefab).Select(part => part.name).Where(partName => layers.Contains(AvatarShapeFaceSetup.LayerOf(partName)))));
			Assert.That(listed.Count, Is.EqualTo(10));
		}

		[Test]
		public void The_shapes_the_driver_writes_are_on_the_parts_that_need_them_and_move_them()
		{
			string[] poses = POSES;
			foreach (SkinnedMeshRenderer part in Parts(Prefab()))
			{
				string layer = AvatarShapeFaceSetup.LayerOf(part.name);
				if (layer == "mouth" || layer == "brow" || layer == "mask" || layer == "upper_lid")
				{
					foreach (string pose in poses)
						Assert.That(LargestMove(part.sharedMesh, pose), Is.GreaterThan(0f), part.name + " " + pose);
				}
				if (layer == "mask" || layer == "upper_lid")
				{
					Assert.That(LargestMove(part.sharedMesh, "blink"), Is.GreaterThan(0f), part.name + " blink");
					foreach (string pose in poses)
						Assert.That(part.sharedMesh.GetBlendShapeIndex("blink@" + pose), Is.GreaterThanOrEqualTo(0), part.name + " blink@" + pose);
				}
			}
		}

		[Test]
		public void Ring_shows_all_twelve_expressions_each_with_its_own_shape()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				AvatarFaceShapeDriver driver = instance.GetComponent<AvatarFaceShapeDriver>();
				string[] poses = POSES;
				foreach (AvatarExpression expression in (AvatarExpression[])System.Enum.GetValues(typeof(AvatarExpression)))
				{
					string own = AvatarFaceShapeDriver.DefaultShapeName(expression);
					Assert.DoesNotThrow(() => driver.Show(expression, 0f), expression.ToString());
					foreach (SkinnedMeshRenderer part in driver.Parts)
					{
						foreach (string pose in poses)
						{
							int shape = part.sharedMesh.GetBlendShapeIndex(pose);
							if (shape >= 0)
								Assert.That(part.GetBlendShapeWeight(shape), Is.EqualTo(pose == own ? 100f : 0f).Within(1e-3f), part.name + " " + expression + " " + pose);
						}
					}
				}
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
		}

		// 프리팹을 다시 만들면 비기 쉬운 값. 비면 깜빡일 때 감은 선이 찢어짐
		[Test]
		public void The_expressions_with_shut_eyes_do_not_blink()
		{
			SerializedProperty closed = new SerializedObject(Prefab().GetComponent<AvatarFaceShapeDriver>()).FindProperty("closedEyeExpressions");
			List<AvatarExpression> listed = Enumerable.Range(0, closed.arraySize).Select(index => (AvatarExpression)closed.GetArrayElementAtIndex(index).intValue).ToList();
			Assert.That(listed, Is.EquivalentTo(new[] { AvatarExpression.Happy, AvatarExpression.Joy, AvatarExpression.Hurt, AvatarExpression.Sparkle }));
		}

		[Test]
		public void The_symbols_are_folded_to_a_point_until_their_expression_and_grow_with_it()
		{
			List<SkinnedMeshRenderer> parts = Parts(Prefab());
			foreach (string key in SYMBOLS)
			{
				SkinnedMeshRenderer part = parts.Single(candidate => candidate.name == "symbol_" + key);
				Assert.That(AvatarShapeFaceSetup.LayerOf(part.name), Is.EqualTo("symbol"), part.name);
				Assert.That(LargestMove(part.sharedMesh, key), Is.GreaterThan(0.005f), part.name + " 은 표정에서 커짐 (미터, 도형 크기)");
				for (int index = 0; index < part.sharedMesh.blendShapeCount; index++)
					Assert.That(part.sharedMesh.GetBlendShapeName(index), Is.EqualTo(key), part.name + " 키는 자기 표정 하나");
			}
		}

		// 셰이프 키가 가장 많이 옮기는 꼭짓점의 거리. 키가 없으면 -1
		private static float LargestMove(Mesh mesh, string shapeName)
		{
			int shape = mesh.GetBlendShapeIndex(shapeName);
			if (shape < 0)
				return -1f;
			Vector3[] moves = new Vector3[mesh.vertexCount];
			mesh.GetBlendShapeFrameVertices(shape, 0, moves, null, null);
			return moves.Max(move => move.magnitude);
		}

		[Test]
		public void The_parts_share_the_body_mesh_space_and_the_eye_holes_face_forward()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				Transform head = instance.GetComponentsInChildren<Transform>(true).Single(node => node.name == "Head");
				SkinnedMeshRenderer body = AvatarTearSetup.FindBody(instance, head);
				Vector3[] bodyVertices = body.sharedMesh.vertices;
				// 몸 메시 대각선의 3% 안: 부품은 피부 바로 위에 얹혔고 몸 꼭짓점 간격보다 넉넉함
				float tolerance = body.sharedMesh.bounds.size.magnitude * 0.03f;
				Matrix4x4 bindPose = body.sharedMesh.bindposes[System.Array.IndexOf(body.bones, head)];
				AvatarTearData tear = AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(character.Folder, character.Id));
				foreach (SkinnedMeshRenderer part in Parts(instance))
				{
					Matrix4x4 local = Matrix4x4.TRS(part.transform.parent.localPosition, part.transform.parent.localRotation, part.transform.parent.localScale);
					for (int i = 0; i < 16; i++)
						Assert.That(local[i], Is.EqualTo(bindPose[i]).Within(1e-3f * Mathf.Max(1f, Mathf.Abs(bindPose[i]))), part.name + " 행렬 " + i);
					// 기호는 머리 앞이나 옆에 떠 있는 설계. 몸에 얹힌 부품만 거리를 잼
					if (AvatarShapeFaceSetup.LayerOf(part.name) == "symbol")
						continue;
					Vector3 center = part.sharedMesh.bounds.center;
					Assert.That(bodyVertices.Min(vertex => Vector3.Distance(vertex, center)), Is.LessThan(tolerance), part.name);

					if (AvatarShapeFaceSetup.LayerOf(part.name) != "mask")
						continue;
					// 마스크는 앞면만 스텐실을 씀. 감기는 방향이 뒤집히면 눈알이 통째로 안 보임
					Vector3[] vertices = part.sharedMesh.vertices;
					int[] triangles = part.sharedMesh.triangles;
					float forward = 0f;
					float total = 0f;
					for (int i = 0; i < triangles.Length; i += 3)
					{
						Vector3 normal = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]);
						total += normal.magnitude;
						forward += Mathf.Max(0f, Vector3.Dot(normal, tear.FaceFront));
					}
					Assert.That(forward / total, Is.GreaterThan(0.5f), part.name);
				}
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
		}
	}
}

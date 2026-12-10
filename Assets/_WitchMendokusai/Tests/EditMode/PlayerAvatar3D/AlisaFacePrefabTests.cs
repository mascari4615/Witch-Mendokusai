using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 알리사 새 얼굴판 프리팹 (옛 텍스처판은 따로) 에 벡터 얼굴 부품 (AvatarShapeFaceSetup) 이 바르게 붙었는지 구조로 확인. 화면은 시험이 아니라 Game 뷰 그림으로 판정
	public class AlisaFacePrefabTests
	{
		private const string FOLDER = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/Alisa/";
		private const string PREFAB_PATH = FOLDER + "AlisaChibiRig.prefab";

		// 알리사가 가진 표정 키 (character.json expressions 와 같게). 열거형 12종 중 기본 얼굴 말고 11개
		private static readonly string[] Poses = { "happy", "joy", "determined", "hurt", "surprised", "sad", "sparkle", "smug", "angry", "sweat", "sleepy" };

		private static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);

		private static List<SkinnedMeshRenderer> Parts(GameObject root) => root.GetComponent<AvatarFaceShapeDriver>().Parts.ToList();

		[Test]
		public void The_shape_driver_is_the_only_face_and_the_reaction_and_tear_drivers_use_it()
		{
			GameObject prefab = Prefab();
			AvatarFace[] faces = prefab.GetComponents<AvatarFace>();
			Assert.That(faces.Length, Is.EqualTo(1));
			Assert.That(faces[0], Is.InstanceOf<AvatarFaceShapeDriver>());
			// 반응 구동자는 있으면 이 얼굴을 가리킴. 눈물 구동자는 눈물을 구운 뒤 (욘은 아직) 생김
			AvatarReactionDriver reaction = prefab.GetComponent<AvatarReactionDriver>();
			if (reaction != null)
				Assert.That(new SerializedObject(reaction).FindProperty("face").objectReferenceValue, Is.SameAs(faces[0]));
			AvatarTearDriver tearDriver = prefab.GetComponent<AvatarTearDriver>();
			if (tearDriver != null)
				Assert.That(new SerializedObject(tearDriver).FindProperty("face").objectReferenceValue, Is.SameAs(faces[0]));
		}

		[Test]
		public void Every_part_sits_under_the_head_bone_hidden_with_its_layer_material_before_the_tear()
		{
			List<SkinnedMeshRenderer> parts = Parts(Prefab());
			// 눈 둘 x (흰자, 홍채, 동공, 하이라이트, 윗눈꺼풀, 마스크, 선) + 입 + 눈썹 둘 + 주름 둘 + 기호 일곱 (반짝이, 기쁨 줄, 놀람 줄, 힘줄, 떨림 선, 땀방울, 방울)
			Assert.That(parts.Count, Is.EqualTo(26));
			foreach (SkinnedMeshRenderer part in parts)
			{
				Assert.That(part.transform.parent.parent.name, Is.EqualTo("Head"), part.name);
				Assert.That(part.enabled, Is.False, part.name + " 은 구동자가 켬");
				string layer = AvatarShapeFaceSetup.LayerOf(part.name);
				Assert.That(part.sharedMaterial, Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(AvatarShapeFaceSetup.MaterialPath(FOLDER, "alisa", layer))), part.name);
				Assert.That(part.sharedMaterial.shader.name, Is.EqualTo(layer == "mask" ? "WM/Face Stencil Mask" : "WM/Avatar Face Part"), part.name);
				Assert.That(part.sharedMaterial.renderQueue, Is.InRange(2501, 2511), part.name + " 은 불투명 뒤, 효과 앞");
				Assert.That(part.sharedMesh.colors32.Length, Is.EqualTo(part.sharedMesh.vertexCount), part.name + " 정점 색");
			}
			int Queue(string layer) => AssetDatabase.LoadAssetAtPath<Material>(AvatarShapeFaceSetup.MaterialPath(FOLDER, "alisa", layer)).renderQueue;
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
			string[] poses = Poses;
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
		public void Alisa_shows_all_twelve_expressions_the_ones_she_has_and_the_base_face_for_the_rest()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				AvatarFaceShapeDriver driver = instance.GetComponent<AvatarFaceShapeDriver>();
				string[] poses = Poses;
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

		[Test]
		public void The_symbols_are_folded_to_a_point_until_their_expression_and_grow_with_it()
		{
			string[] keys = { "sparkle", "joy", "surprised", "angry", "hurt", "sweat", "sleepy" };
			List<SkinnedMeshRenderer> parts = Parts(Prefab());
			foreach (string key in keys)
			{
				SkinnedMeshRenderer part = parts.Single(candidate => candidate.name == "symbol_" + key);
				Assert.That(AvatarShapeFaceSetup.LayerOf(part.name), Is.EqualTo("symbol"), part.name);
				Assert.That(LargestMove(part.sharedMesh, key), Is.GreaterThan(0.005f), part.name + " 은 표정에서 커짐 (미터, 도형 크기)");
				for (int index = 0; index < part.sharedMesh.blendShapeCount; index++)
					Assert.That(part.sharedMesh.GetBlendShapeName(index), Is.EqualTo(key), part.name + " 키는 자기 표정 하나");
			}
		}

		[Test]
		public void The_tear_is_baked_and_its_driver_uses_the_shape_face()
		{
			GameObject prefab = Prefab();
			AvatarTearDriver tearDriver = prefab.GetComponent<AvatarTearDriver>();
			Assert.That(tearDriver, Is.Not.Null, "눈물이 구워진 캐릭터는 눈물 구동자가 있음");
			Assert.That(new SerializedObject(tearDriver).FindProperty("face").objectReferenceValue, Is.SameAs(prefab.GetComponent<AvatarFaceShapeDriver>()));
		}

		private const string OLD_PREFAB_PATH = "Assets/_WitchMendokusai/Domain/Doll/Impl/Alisa/Model3D/ChibiRig/AlisaChibiRig.prefab";
		private const string OLD_ENTRY_ID = "alisa_chibi";

		[Test]
		public void The_character_table_points_alisa_at_the_new_folder_and_names_her_head_skin_mesh()
		{
			Assert.That(AvatarFaceCharacters.Alisa.Folder, Does.EndWith("Avatars3D/Alisa/"));
			Assert.That(AvatarFaceCharacters.Alisa.Folder, Is.EqualTo(FOLDER));
			Assert.That(AvatarFaceCharacters.Alisa.BodyMeshName, Is.Not.Null.And.Not.Empty);
			Assert.That(AvatarFaceCharacters.BodyMeshNameForPrefab(PREFAB_PATH), Is.EqualTo(AvatarFaceCharacters.Alisa.BodyMeshName));
			Assert.That(AvatarFaceCharacters.BodyMeshNameForPrefab(OLD_PREFAB_PATH), Is.Null, "옛 텍스처판 폴더는 표에 없음");
			Assert.That(AvatarFaceCharacters.Ring.BodyMeshName, Is.Null, "머리뼈 렌더러가 하나뿐인 캐릭터는 이름이 없음");
		}

		[Test]
		public void The_body_is_the_named_head_skin_mesh_although_many_renderers_use_the_head_bone()
		{
			GameObject instance = Object.Instantiate(Prefab());
			try
			{
				Transform head = instance.GetComponentsInChildren<Transform>(true).Single(node => node.name == "Head");
				int onHead = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(renderer => System.Array.IndexOf(renderer.bones, head) >= 0);
				Assert.That(onHead, Is.GreaterThan(1), "귀, 머리카락, 안경이 머리뼈에 걸림: 이름 없이는 몸을 못 고름");
				Assert.Throws<System.InvalidOperationException>(() => AvatarTearSetup.FindBody(instance, head));
				SkinnedMeshRenderer body = AvatarTearSetup.FindBody(instance, head, AvatarFaceCharacters.Alisa.BodyMeshName);
				Assert.That(body.name, Is.EqualTo(AvatarFaceCharacters.Alisa.BodyMeshName));
				Assert.That(new SerializedObject(instance.GetComponent<AvatarFaceShapeDriver>()).FindProperty("bodyRenderer").objectReferenceValue, Is.SameAs(body));
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
		}

		[Test]
		public void The_old_textured_alisa_chibi_keeps_working_beside_the_new_one()
		{
			GameObject old = AssetDatabase.LoadAssetAtPath<GameObject>(OLD_PREFAB_PATH);
			Assert.That(old, Is.Not.Null, "옛 알리사 치비 프리팹");
			Assert.That(old.GetComponent<AvatarFacePartDriver>(), Is.Not.Null, "옛 얼굴 부품 구동자가 그대로");
			Assert.That(old.GetComponent<AvatarFaceShapeDriver>(), Is.Null, "새 얼굴 구동자는 새 프리팹에만");
			Assert.That(old, Is.Not.SameAs(Prefab()));
			PlayerAvatarModels.Entry entry = PlayerAvatarModels.Load().Entries.FirstOrDefault(candidate => candidate.Id == OLD_ENTRY_ID);
			Assert.That(entry, Is.Not.Null, "플레이어 목록의 alisa_chibi 칸이 그대로");
			Assert.That(entry.Prefab, Is.SameAs(old));
		}

		// 사용자 판정 전의 임시 등록: 새 알리사는 옛 알리사 옆에 한 칸 더 있을 뿐, 교체도 기본 선택 변경도 아님
		[Test]
		public void The_player_list_has_both_the_old_and_the_new_alisa_and_the_default_is_unchanged()
		{
			PlayerAvatarModels models = PlayerAvatarModels.Load();
			PlayerAvatarModels.Entry old = models.Entries.Single(candidate => candidate.Id == OLD_ENTRY_ID);
			PlayerAvatarModels.Entry added = models.Entries.Single(candidate => candidate.Id == AlisaFaceChibiSetup.ENTRY_ID);
			Assert.That(AlisaFaceChibiSetup.ENTRY_ID, Is.EqualTo("alisa_face_chibi"), "티메토 timeto_face_chibi 와 같은 이름 규칙");
			Assert.That(old.Prefab, Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>(OLD_PREFAB_PATH)), "옛 칸은 옛 프리팹 그대로");
			Assert.That(added.Prefab, Is.SameAs(Prefab()), "새 칸은 새 프리팹");
			Assert.That(added.Prefab, Is.Not.SameAs(old.Prefab));
			Assert.That(added.HeadBoneName, Is.EqualTo("Head"));
			Assert.That(added.IsBuiltIn, Is.False);
			Assert.That(models.Entries.Select(entry => entry.Id), Is.Unique);
			Assert.That(models.Entries[0].Id, Is.EqualTo("yon_chibi"), "첫 칸 (기본 선택) 은 그대로");
			Assert.That(models.Entries.Count(entry => entry.Prefab == added.Prefab), Is.EqualTo(1), "새 프리팹은 한 칸에만");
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
				SkinnedMeshRenderer body = AvatarTearSetup.FindBody(instance, head, AvatarFaceCharacters.Alisa.BodyMeshName);
				Vector3[] bodyVertices = body.sharedMesh.vertices;
				// 몸 메시 대각선의 5% 안: 부품은 피부 바로 위에 얹혔음. 알리사 머리는 꼭짓점이 1359개로 성겨서 (욘은 3%) 부품 상자 중심이 가장 가까운 꼭짓점에서 3% 를 넘을 수 있음. 공간이 틀리면 10배 넘게 벗어나므로 검출력은 그대로
				float tolerance = body.sharedMesh.bounds.size.magnitude * 0.05f;
				Matrix4x4 bindPose = body.sharedMesh.bindposes[System.Array.IndexOf(body.bones, head)];
				AvatarTearData tear = AssetDatabase.LoadAssetAtPath<AvatarTearData>(AvatarTearSetup.DataPath(FOLDER, "alisa"));
				foreach (SkinnedMeshRenderer part in Parts(instance))
				{
					Matrix4x4 local = Matrix4x4.TRS(part.transform.parent.localPosition, part.transform.parent.localRotation, part.transform.parent.localScale);
					for (int i = 0; i < 16; i++)
						Assert.That(local[i], Is.EqualTo(bindPose[i]).Within(1e-3f * Mathf.Max(1f, Mathf.Abs(bindPose[i]))), part.name + " 행렬 " + i);
					// 기호 부품은 머리 앞이나 옆에 평평하게 떠 있는 것이 설계 (hurt 의 물결은 머리 밖). 몸에 얹힌 부품만 거리를 잼
					if (part.name.Contains("symbol_"))
						continue;
					Vector3 center = part.sharedMesh.bounds.center;
					Assert.That(bodyVertices.Min(vertex => Vector3.Distance(vertex, center)), Is.LessThan(tolerance), part.name);

					if (tear == null || AvatarShapeFaceSetup.LayerOf(part.name) != "mask")
						continue;                               // 앞을 보는 방향은 눈물 자료에 있음. 눈물을 구운 뒤 켜짐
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

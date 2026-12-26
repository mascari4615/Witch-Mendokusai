using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 표정 구동자가 키 값을 바르게 쓰는지 (표정, 깜빡임, 표정 중 깜빡임 보정), 몸을 따라 숨고 물드는지
	public class AvatarFaceShapeDriverTests
	{
		private static readonly string[] SHAPES = { "determined", "sad", "surprised", "blink", "blink@determined", "blink@sad", "blink@surprised" };
		private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");

		private GameObject host;
		private MeshRenderer body;
		private SkinnedMeshRenderer lid;
		private SkinnedMeshRenderer eyeball;
		private AvatarFaceShapeDriver driver;
		private readonly List<Mesh> meshes = new();

		[SetUp]
		public void SetUp()
		{
			host = new GameObject("FaceHost");
			body = new GameObject("Body").AddComponent<MeshRenderer>();
			body.transform.SetParent(host.transform);
			// 눈꺼풀에는 모든 키, 눈알에는 표정 키만 (굽기와 같음)
			lid = Part("Lid", SHAPES);
			eyeball = Part("Eyeball", new[] { "determined", "sad", "surprised" });
			driver = host.AddComponent<AvatarFaceShapeDriver>();
			SerializedObject serialized = new(driver);
			SerializedProperty parts = serialized.FindProperty("parts");
			parts.arraySize = 2;
			parts.GetArrayElementAtIndex(0).objectReferenceValue = lid;
			parts.GetArrayElementAtIndex(1).objectReferenceValue = eyeball;
			SerializedProperty eyeballParts = serialized.FindProperty("eyeballParts");
			eyeballParts.arraySize = 1;
			eyeballParts.GetArrayElementAtIndex(0).objectReferenceValue = eyeball;
			serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		// 초상은 평소 얼굴일 때만 찍음. 덮어쓴 표정이 남아 있으면 쉬는 얼굴이 아님 (결과창에서 돌아온 직후 시간이 멈춰 맞은 얼굴이 남던 일)
		[Test]
		public void Face_is_at_rest_only_after_the_overriding_expression_has_settled()
		{
			driver.Flash(AvatarExpression.Hurt, 0.6f);
			Assert.That(driver.IsAtRest, Is.False);
			// 덮개를 끊어도 화면의 얼굴이 따라올 시간 (restSettleSeconds) 전에는 아직 쉬는 얼굴이 아님
			driver.CancelFlash();
			Assert.That(driver.IsAtRest, Is.False);
			SerializedObject serialized = new(driver);
			serialized.FindProperty("restSettleSeconds").floatValue = 0f;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			Assert.That(driver.IsAtRest, Is.True);
		}

		// 부품은 꺼진 채 시작해 몸의 렌더러 목록에 없음. 카메라가 가까워 몸이 비면 얼굴만 떠 있던 일
		[Test]
		public void Face_parts_follow_the_camera_fade_of_the_body()
		{
			MaterialPropertyBlock block = new();
			AvatarCameraFade.Set(block, 0.75f);
			Material material = new(Shader.Find("WM/Avatar Face Part"));
			body.sharedMaterial = material;
			body.SetPropertyBlock(block, 0);
			driver.Show(AvatarExpression.Neutral, 0f);
			foreach (SkinnedMeshRenderer part in new[] { lid, eyeball })
			{
				part.GetPropertyBlock(block);
				Assert.That(block.GetFloat("_WM_AvatarFade"), Is.EqualTo(0.75f).Within(1e-4f), part.name);
			}
			Object.DestroyImmediate(material);
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(host);
			foreach (Mesh mesh in meshes)
				Object.DestroyImmediate(mesh);
			meshes.Clear();
		}

		private SkinnedMeshRenderer Part(string name, string[] shapeNames)
		{
			Mesh mesh = new() { vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
			foreach (string shapeName in shapeNames)
				mesh.AddBlendShapeFrame(shapeName, 100f, new Vector3[3], null, null);
			meshes.Add(mesh);
			SkinnedMeshRenderer renderer = new GameObject(name).AddComponent<SkinnedMeshRenderer>();
			renderer.transform.SetParent(host.transform);
			renderer.sharedMesh = mesh;
			renderer.enabled = false;
			return renderer;
		}

		private static float Weight(SkinnedMeshRenderer part, string shapeName) => part.GetBlendShapeWeight(part.sharedMesh.GetBlendShapeIndex(shapeName));

		[TestCase(AvatarExpression.Determined, "determined")]
		[TestCase(AvatarExpression.Sad, "sad")]
		[TestCase(AvatarExpression.Surprised, "surprised")]
		public void An_expression_uses_its_own_shape_and_the_correction_is_expression_times_blink(AvatarExpression expression, string shapeName)
		{
			driver.Show(expression, 0.5f);
			foreach (string other in SHAPES)
			{
				float expected = other == shapeName ? 100f : other == "blink" || other == "blink@" + shapeName ? 50f : 0f;
				Assert.That(Weight(lid, other), Is.EqualTo(expected).Within(1e-4f), other);
			}
			Assert.That(Weight(eyeball, shapeName), Is.EqualTo(100f).Within(1e-4f), "깜빡임 키가 없는 부품도 표정은 따라감");
		}

		[TestCase(AvatarExpression.Neutral)]
		[TestCase(AvatarExpression.Happy)]
		[TestCase(AvatarExpression.Joy)]
		[TestCase(AvatarExpression.Hurt)]
		[TestCase(AvatarExpression.Sparkle)]
		[TestCase(AvatarExpression.Smug)]
		[TestCase(AvatarExpression.Angry)]
		[TestCase(AvatarExpression.Sweat)]
		[TestCase(AvatarExpression.Sleepy)]
		public void An_expression_without_a_shape_leaves_the_base_face_and_still_blinks(AvatarExpression expression)
		{
			driver.Show(AvatarExpression.Sad, 0f);
			driver.Show(expression, 1f);
			foreach (string shapeName in SHAPES)
				Assert.That(Weight(lid, shapeName), Is.EqualTo(shapeName == "blink" ? 100f : 0f).Within(1e-4f), shapeName);
		}

		[Test]
		public void A_new_expression_is_approached_over_frames()
		{
			SerializedObject serialized = new(driver);
			serialized.FindProperty("expressionSpeed").floatValue = 4f;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			driver.Flash(AvatarExpression.Surprised, 10f);
			driver.Tick(Time.time, 0.1f);
			Assert.That(Weight(eyeball, "surprised"), Is.EqualTo(40f).Within(1e-3f));
			driver.Tick(Time.time, 1f);
			Assert.That(Weight(eyeball, "surprised"), Is.EqualTo(100f).Within(1e-3f));
		}

		[TestCase(AvatarExpression.Determined)]
		[TestCase(AvatarExpression.Sad)]
		public void The_face_blinks_by_itself_even_while_crying(AvatarExpression expression)
		{
			driver.SetBaseExpression(expression);
			// 첫 깜빡임 예정 시각 (길어야 5초 뒤) 을 넘긴 시각에서 시작해, 한 번 깜빡이는 시간의 절반 뒤
			float later = Time.time + 60f;
			driver.Tick(later, 1f);
			driver.Tick(later + 0.07f, 0.07f);
			Assert.That(Weight(lid, "blink"), Is.GreaterThan(50f));
			Assert.That(driver.Blink, Is.EqualTo(Weight(lid, "blink") / 100f).Within(1e-4f), "눈꺼풀에 붙는 것이 읽는 값은 메시에 쓴 값");
		}

		// 이미 감은 눈 (> <) 을 또 감기면 선이 찢어짐
		[Test]
		public void An_expression_with_closed_eyes_does_not_blink()
		{
			SerializedObject serialized = new(driver);
			SerializedProperty closed = serialized.FindProperty("closedEyeExpressions");
			closed.arraySize = 1;
			closed.GetArrayElementAtIndex(0).intValue = (int)AvatarExpression.Sad;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			driver.SetBaseExpression(AvatarExpression.Sad);
			float later = Time.time + 60f;
			driver.Tick(later, 1f);
			driver.Tick(later + 0.07f, 0.07f);
			Assert.That(Weight(lid, "sad"), Is.EqualTo(100f).Within(1e-4f));
			Assert.That(Weight(lid, "blink"), Is.EqualTo(0f));
			Assert.That(Weight(lid, "blink@sad"), Is.EqualTo(0f));
			Assert.That(driver.Blink, Is.EqualTo(0f));
		}

		private const float FRAME = 1f / 60f;

		// Sad 와 Surprised 를 감은 눈 표정으로 정함. 저절로 하는 깜빡임은 첫 예정 시각 (2.5초 뒤) 전이라 안 끼어듦
		private void CloseSadAndSurprised()
		{
			SerializedObject serialized = new(driver);
			SerializedProperty closed = serialized.FindProperty("closedEyeExpressions");
			closed.arraySize = 2;
			closed.GetArrayElementAtIndex(0).intValue = (int)AvatarExpression.Sad;
			closed.GetArrayElementAtIndex(1).intValue = (int)AvatarExpression.Surprised;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		// 뜬 눈과 감은 눈의 키가 섞인 칸이 하나라도 있으면 선이 갈라져 보임
		private void AssertNotMixed()
		{
			foreach (string shapeName in new[] { "sad", "surprised" })
			{
				float weight = Weight(lid, shapeName);
				Assert.That(weight == 0f || weight == 100f, Is.True, shapeName + " " + weight);
				if (weight == 100f)
				{
					Assert.That(Weight(lid, "blink"), Is.EqualTo(0f), "감은 눈을 또 감기지 않음");
					Assert.That(Weight(lid, "determined"), Is.EqualTo(0f));
				}
			}
		}

		[Test]
		public void The_lids_shut_before_a_closed_expression_replaces_an_open_one()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Determined, 0f);
			driver.SetBaseExpression(AvatarExpression.Sad);
			float lastBlink = 0f;
			int frames = 0;
			while (Weight(lid, "sad") == 0f)
			{
				driver.Tick(Time.time, FRAME);
				AssertNotMixed();
				if (Weight(lid, "sad") > 0f)
					break;
				Assert.That(Weight(lid, "determined"), Is.EqualTo(100f), "다 감길 때까지 이전 표정");
				Assert.That(driver.Blink, Is.GreaterThan(lastBlink));
				lastBlink = driver.Blink;
				Assert.That(++frames, Is.LessThan(10), "감는 데 너무 오래 걸림");
			}
			Assert.That(lastBlink, Is.EqualTo(1f), "다 감긴 칸을 보인 뒤에 바뀜");
		}

		[Test]
		public void The_lids_open_after_a_closed_expression_gives_way_to_an_open_one()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Sad, 0f);
			driver.SetBaseExpression(AvatarExpression.Determined);
			driver.Tick(Time.time, FRAME);
			Assert.That(Weight(lid, "sad"), Is.EqualTo(0f));
			Assert.That(Weight(lid, "determined"), Is.EqualTo(100f));
			Assert.That(driver.Blink, Is.EqualTo(1f), "감긴 채로 바뀜");
			for (int frame = 0; frame < 12; frame++)
			{
				float before = driver.Blink;
				driver.Tick(Time.time, FRAME);
				AssertNotMixed();
				Assert.That(driver.Blink, Is.LessThanOrEqualTo(before));
			}
			Assert.That(driver.Blink, Is.EqualTo(0f), "다 뜸");
		}

		[Test]
		public void A_closed_expression_replaces_another_closed_one_at_once()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Sad, 0f);
			driver.SetBaseExpression(AvatarExpression.Surprised);
			driver.Tick(Time.time, FRAME);
			AssertNotMixed();
			Assert.That(Weight(lid, "surprised"), Is.EqualTo(100f));
			Assert.That(driver.Blink, Is.EqualTo(0f));
		}

		[Test]
		public void The_lids_open_again_when_the_closed_expression_is_dropped_halfway()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Neutral, 0f);
			driver.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(Time.time, FRAME);
			Assert.That(driver.Blink, Is.GreaterThan(0f));
			driver.SetBaseExpression(AvatarExpression.Neutral);
			for (int frame = 0; frame < 12; frame++)
			{
				driver.Tick(Time.time, FRAME);
				Assert.That(Weight(lid, "sad"), Is.EqualTo(0f));
			}
			Assert.That(driver.Blink, Is.EqualTo(0f));
		}

		// 한 프레임이 길어도 (끊김) 감긴 칸을 거침
		[Test]
		public void A_long_frame_still_shows_the_shut_lids_before_the_swap()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Neutral, 0f);
			driver.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(Time.time, 1f);
			Assert.That(Weight(lid, "sad"), Is.EqualTo(0f));
			Assert.That(driver.Blink, Is.EqualTo(1f));
			driver.Tick(Time.time, 1f);
			Assert.That(Weight(lid, "sad"), Is.EqualTo(100f));
			AssertNotMixed();
		}

		[Test]
		public void A_blink_due_while_leaving_a_closed_expression_does_not_shut_the_lids_again()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Sad, 0f);
			// 깜빡임 예정 시각을 이미 넘김. 감은 표정이라 보이지는 않지만 일정은 돌고 있음
			float later = Time.time + 60f;
			driver.SetBaseExpression(AvatarExpression.Determined);
			SerializedObject serialized = new(driver);
			serialized.FindProperty("blinkIntervalMinSeconds").floatValue = 120f;
			serialized.FindProperty("blinkIntervalMaxSeconds").floatValue = 120f;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			float before = 1f;
			for (int frame = 0; frame < 20; frame++)
			{
				driver.Tick(later + frame * FRAME, FRAME);
				Assert.That(driver.Blink, Is.LessThanOrEqualTo(before), "프레임 " + frame);
				before = driver.Blink;
			}
			Assert.That(before, Is.EqualTo(0f));
		}

		[Test]
		public void A_target_changed_while_the_lids_close_is_the_one_shown()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Neutral, 0f);
			driver.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(Time.time, FRAME);
			driver.SetBaseExpression(AvatarExpression.Surprised);
			for (int frame = 0; frame < 10; frame++)
			{
				driver.Tick(Time.time, FRAME);
				AssertNotMixed();
				Assert.That(Weight(lid, "sad"), Is.EqualTo(0f));
			}
			Assert.That(Weight(lid, "surprised"), Is.EqualTo(100f));
			Assert.That(driver.Blink, Is.EqualTo(0f));
		}

		// 시간이 멈춘 화면에서 표정만 바뀌면 눈을 감은 채 굳지 않아야 함
		[Test]
		public void The_face_stays_as_it_is_while_time_is_stopped()
		{
			CloseSadAndSurprised();
			driver.Show(AvatarExpression.Sad, 0f);
			driver.SetBaseExpression(AvatarExpression.Neutral);
			driver.Tick(Time.time, 0f);
			Assert.That(Weight(lid, "sad"), Is.EqualTo(100f));
			Assert.That(driver.Blink, Is.EqualTo(0f));
		}

		[Test]
		public void The_eyeball_is_hidden_only_while_the_eyes_are_shut()
		{
			driver.Show(AvatarExpression.Neutral, 0.5f);
			Assert.That(lid.enabled && eyeball.enabled, Is.True, "반쯤 감음");
			driver.Show(AvatarExpression.Sad, 1f);
			Assert.That(lid.enabled, Is.True);
			Assert.That(eyeball.enabled, Is.False, "다 감음");
			driver.Show(AvatarExpression.Sad, 0f);
			Assert.That(eyeball.enabled, Is.True, "다시 뜸");
		}

		[Test]
		public void The_parts_hide_with_the_body_and_take_its_tint()
		{
			driver.Show(AvatarExpression.Neutral, 0f);
			Assert.That(lid.enabled && eyeball.enabled, Is.True);

			MaterialPropertyBlock block = new();
			block.SetColor(BASE_COLOR_ID, Color.red);
			body.SetPropertyBlock(block, 0);
			body.enabled = false;
			driver.Show(AvatarExpression.Neutral, 0f);

			Assert.That(lid.enabled || eyeball.enabled, Is.False, "1인칭 숨김");
			MaterialPropertyBlock seen = new();
			lid.GetPropertyBlock(seen);
			Assert.That(seen.GetColor(BASE_COLOR_ID), Is.EqualTo(Color.red));
		}

		[Test]
		public void A_shape_missing_from_every_part_is_an_error()
		{
			SerializedObject serialized = new(driver);
			serialized.FindProperty("blinkShapeName").stringValue = "wink";
			serialized.ApplyModifiedPropertiesWithoutUndo();
			Assert.Throws<System.InvalidOperationException>(() => driver.Show(AvatarExpression.Neutral, 0f));
		}
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;
using Object = UnityEngine.Object;

namespace WitchMendokusai.Tests
{
	// 표정 12종: 열거형 값, 표정표 규칙, 12 표정의 키 값, 키가 모자란 캐릭터의 기본 얼굴 대체 (던지지 않고 한 번만 경고)
	public class AvatarFaceExpressionSetTests
	{
		private static readonly AvatarExpression[] POSED =
		{
			AvatarExpression.Happy, AvatarExpression.Joy, AvatarExpression.Determined, AvatarExpression.Hurt, AvatarExpression.Surprised, AvatarExpression.Sad,
			AvatarExpression.Sparkle, AvatarExpression.Smug, AvatarExpression.Angry, AvatarExpression.Sweat, AvatarExpression.Sleepy,
		};

		private GameObject host;
		private SkinnedMeshRenderer lid;
		private AvatarFaceShapeDriver driver;
		private readonly List<Mesh> meshes = new();
		private readonly List<string> warnings = new();

		[SetUp]
		public void SetUp() => Application.logMessageReceived += OnLog;

		[TearDown]
		public void TearDown()
		{
			Application.logMessageReceived -= OnLog;
			if (host != null)
				Object.DestroyImmediate(host);
			foreach (Mesh mesh in meshes)
				Object.DestroyImmediate(mesh);
			meshes.Clear();
			warnings.Clear();
		}

		private void OnLog(string message, string stackTrace, LogType type)
		{
			if (type == LogType.Warning)
				warnings.Add(message);
		}

		// 눈꺼풀 부품 하나에 blink 와 주어진 키들을 가진 얼굴. 구동자의 표정표는 기본 (DefaultLooks)
		private void BuildFace(IEnumerable<string> shapeNames)
		{
			host = new GameObject("FaceHost");
			MeshRenderer body = new GameObject("Body").AddComponent<MeshRenderer>();
			body.transform.SetParent(host.transform);
			Mesh mesh = new() { vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
			foreach (string shapeName in new[] { "blink" }.Concat(shapeNames))
				mesh.AddBlendShapeFrame(shapeName, 100f, new Vector3[3], null, null);
			meshes.Add(mesh);
			lid = new GameObject("Lid").AddComponent<SkinnedMeshRenderer>();
			lid.transform.SetParent(host.transform);
			lid.sharedMesh = mesh;
			driver = host.AddComponent<AvatarFaceShapeDriver>();
			SerializedObject serialized = new(driver);
			SerializedProperty parts = serialized.FindProperty("parts");
			parts.arraySize = 1;
			parts.GetArrayElementAtIndex(0).objectReferenceValue = lid;
			serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static IEnumerable<string> PairOf(AvatarExpression expression)
		{
			string shapeName = AvatarFaceShapeDriver.DefaultShapeName(expression);
			return new[] { shapeName, "blink@" + shapeName };
		}

		private float Weight(string shapeName) => lid.GetBlendShapeWeight(lid.sharedMesh.GetBlendShapeIndex(shapeName));

		[Test]
		public void The_first_seven_values_keep_their_numbers_and_the_five_new_ones_come_after()
		{
			AvatarExpression[] expected =
			{
				AvatarExpression.Neutral, AvatarExpression.Happy, AvatarExpression.Joy, AvatarExpression.Determined, AvatarExpression.Hurt, AvatarExpression.Surprised, AvatarExpression.Sad,
				AvatarExpression.Sparkle, AvatarExpression.Smug, AvatarExpression.Angry, AvatarExpression.Sweat, AvatarExpression.Sleepy,
			};
			for (int index = 0; index < expected.Length; index++)
				Assert.That((int)expected[index], Is.EqualTo(index), expected[index].ToString());
			Assert.That(Enum.GetValues(typeof(AvatarExpression)).Length, Is.EqualTo(12), "표정 시트의 12칸");
		}

		[Test]
		public void The_default_table_has_every_expression_once_named_by_its_lowercase_name()
		{
			AvatarFaceShapeDriver.Look[] looks = AvatarFaceShapeDriver.DefaultLooks();
			Assert.That(looks.Select(look => look.Expression), Is.EquivalentTo((AvatarExpression[])Enum.GetValues(typeof(AvatarExpression))));
			foreach (AvatarFaceShapeDriver.Look look in looks)
				Assert.That(look.ShapeName, Is.EqualTo(look.Expression == AvatarExpression.Neutral ? string.Empty : look.Expression.ToString().ToLowerInvariant()));
			BuildFace(Enumerable.Empty<string>());
			Assert.That(new SerializedObject(driver).FindProperty("looks").arraySize, Is.EqualTo(12), "새 구동자는 12줄로 시작");
		}

		[Test]
		public void Every_expression_with_its_keys_uses_its_own_key_and_the_blink_correction()
		{
			BuildFace(POSED.SelectMany(PairOf));
			foreach (AvatarExpression expression in POSED)
			{
				driver.Show(expression, 0.5f);
				string own = AvatarFaceShapeDriver.DefaultShapeName(expression);
				foreach (AvatarExpression other in POSED)
				{
					string name = AvatarFaceShapeDriver.DefaultShapeName(other);
					Assert.That(Weight(name), Is.EqualTo(other == expression ? 100f : 0f).Within(1e-4f), expression + " 일 때 " + name);
					Assert.That(Weight("blink@" + name), Is.EqualTo(other == expression ? 50f : 0f).Within(1e-4f), expression + " 일 때 blink@" + name);
				}
				Assert.That(Weight("blink"), Is.EqualTo(50f).Within(1e-4f), own);
			}
			driver.Show(AvatarExpression.Neutral, 0f);
			foreach (AvatarExpression expression in POSED)
				Assert.That(Weight(AvatarFaceShapeDriver.DefaultShapeName(expression)), Is.EqualTo(0f), expression + " 은 기본 표정에서 0");
			Assert.That(warnings, Is.Empty, "키가 다 있으면 경고 없음");
		}

		[Test]
		public void An_expression_whose_keys_are_missing_shows_the_base_face_and_warns_once()
		{
			// 반짝은 포즈 키만 있고 보정 키가 없음, 의기양양은 키가 아예 없음, 놀람은 온전함
			BuildFace(PairOf(AvatarExpression.Surprised).Append("sparkle"));
			Assert.DoesNotThrow(() => driver.Show(AvatarExpression.Sparkle, 1f));
			Assert.That(Weight("sparkle"), Is.EqualTo(0f), "쌍이 아니면 쓰지 않음");
			Assert.That(Weight("blink"), Is.EqualTo(100f), "그래도 깜빡임은 됨");
			Assert.DoesNotThrow(() => driver.Show(AvatarExpression.Smug, 0f));
			driver.Show(AvatarExpression.Sparkle, 0f);
			driver.Show(AvatarExpression.Sparkle, 0f);
			driver.Tick(Time.time, 0.1f);
			Assert.That(warnings.Count(message => message.Contains("sparkle")), Is.EqualTo(1), "같은 키는 한 번만");
			Assert.That(warnings.Count(message => message.Contains("smug")), Is.EqualTo(1));
			driver.Show(AvatarExpression.Surprised, 0f);
			Assert.That(Weight("surprised"), Is.EqualTo(100f), "온전한 표정은 그대로");
		}

		[Test]
		public void An_expression_missing_from_the_table_shows_the_base_face_and_warns_once()
		{
			BuildFace(PairOf(AvatarExpression.Sad));
			SerializedObject serialized = new(driver);
			SerializedProperty looks = serialized.FindProperty("looks");
			looks.arraySize = 7;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			driver.Show(AvatarExpression.Sad, 0f);
			Assert.That(Weight("sad"), Is.EqualTo(100f), "표에 남은 7줄은 그대로");
			Assert.DoesNotThrow(() => driver.Show(AvatarExpression.Sleepy, 0f));
			driver.Show(AvatarExpression.Sleepy, 0f);
			Assert.That(Weight("sad"), Is.EqualTo(0f));
			Assert.That(warnings.Count(message => message.Contains("Sleepy")), Is.EqualTo(1));
		}

		[Test]
		public void A_table_with_the_same_expression_twice_is_still_an_authoring_error()
		{
			BuildFace(PairOf(AvatarExpression.Sad));
			SerializedObject serialized = new(driver);
			SerializedProperty looks = serialized.FindProperty("looks");
			looks.InsertArrayElementAtIndex(0);
			serialized.ApplyModifiedPropertiesWithoutUndo();
			Assert.Throws<InvalidOperationException>(() => driver.Show(AvatarExpression.Neutral, 0f));
		}

		[Test]
		public void The_looks_follow_the_keys_the_face_file_has()
		{
			// 링처럼 세 표정만 있는 FBX
			HashSet<string> ringKeys = new(new[] { AvatarExpression.Determined, AvatarExpression.Sad, AvatarExpression.Surprised }.SelectMany(PairOf).Append("blink"));
			List<(AvatarExpression expression, string shapeName)> looks = AvatarFaceLooks.Resolve(ringKeys, "blink", out List<AvatarExpression> missing);
			Assert.That(looks.Count, Is.EqualTo(12));
			Assert.That(looks.Where(look => look.shapeName.Length > 0).Select(look => look.shapeName), Is.EquivalentTo(new[] { "determined", "sad", "surprised" }));
			Assert.That(missing, Is.EquivalentTo(new[] { AvatarExpression.Happy, AvatarExpression.Joy, AvatarExpression.Hurt, AvatarExpression.Sparkle, AvatarExpression.Smug, AvatarExpression.Angry, AvatarExpression.Sweat, AvatarExpression.Sleepy }));
			Assert.That(missing, Has.No.Member(AvatarExpression.Neutral), "기본 표정은 키가 없는 게 정상");

			ringKeys.Remove("blink@sad");
			AvatarFaceLooks.Resolve(ringKeys, "blink", out missing);
			Assert.That(missing, Has.Member(AvatarExpression.Sad), "보정 키가 없으면 쌍이 아님");
		}
	}
}

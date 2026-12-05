using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 벡터 얼굴 구동자: 눈꺼풀 키 섞기 표, 시작 검증, 표정에 따른 부품 켜고 끄기와 눈꺼풀 값. 렌더링은 안 함 (그림은 Play 캡처로)
	public class AvatarFaceVectorDriverTests
	{
		private const BindingFlags INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;
		private static readonly string[] LID_SHAPES = { "Blink_33", "Blink_66", "Blink_85" };
		private static readonly float[] LID_CLOSURES = { 0.33f, 0.66f, 0.85f };

		private readonly List<UnityEngine.Object> created = new();

		[TearDown]
		public void TearDown()
		{
			foreach (UnityEngine.Object item in created)
				UnityEngine.Object.DestroyImmediate(item);
			created.Clear();
		}

		private GameObject NewObject(string objectName)
		{
			GameObject gameObject = new(objectName);
			created.Add(gameObject);
			return gameObject;
		}

		private SkinnedMeshRenderer NewEye(string eyeName, string[] shapeNames)
		{
			Mesh mesh = new();
			created.Add(mesh);
			mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
			mesh.triangles = new[] { 0, 1, 2 };
			foreach (string shapeName in shapeNames)
				mesh.AddBlendShapeFrame(shapeName, 100f, new Vector3[3], null, null);
			SkinnedMeshRenderer eye = NewObject(eyeName).AddComponent<SkinnedMeshRenderer>();
			eye.sharedMesh = mesh;
			return eye;
		}

		private MeshRenderer NewPart(string partName) => NewObject(partName).AddComponent<MeshRenderer>();

		private static void SetField(AvatarFaceVectorDriver driver, string fieldName, object value) => typeof(AvatarFaceVectorDriver).GetField(fieldName, INSTANCE).SetValue(driver, value);

		private static void Invoke(AvatarFaceVectorDriver driver, string methodName)
		{
			try
			{
				typeof(AvatarFaceVectorDriver).GetMethod(methodName, INSTANCE).Invoke(driver, null);
			}
			catch (TargetInvocationException exception)
			{
				ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
			}
		}

		private static AvatarFaceVectorDriver.LidKey[] LidKeys()
		{
			AvatarFaceVectorDriver.LidKey[] keys = new AvatarFaceVectorDriver.LidKey[LID_SHAPES.Length];
			for (int index = 0; index < keys.Length; index++)
				keys[index] = new AvatarFaceVectorDriver.LidKey(LID_SHAPES[index], LID_CLOSURES[index]);
			return keys;
		}

		private AvatarFaceVectorDriver NewDriver(Renderer[] parts, SkinnedMeshRenderer[] eyes, AvatarFaceVectorDriver.Look[] looks, Renderer body = null, Renderer faceMask = null, Renderer[] maskedParts = null)
		{
			AvatarFaceVectorDriver driver = NewObject("Driver").AddComponent<AvatarFaceVectorDriver>();
			SetField(driver, "parts", parts);
			SetField(driver, "eyes", eyes);
			SetField(driver, "lidKeys", LidKeys());
			SetField(driver, "looks", looks);
			SetField(driver, "bodyRenderer", body);
			SetField(driver, "faceMask", faceMask);
			SetField(driver, "maskedParts", maskedParts ?? Array.Empty<Renderer>());
			return driver;
		}

		[TestCase(0f, new[] { 0f, 0f, 0f })]
		[TestCase(0.165f, new[] { 0.5f, 0f, 0f })]
		[TestCase(0.33f, new[] { 1f, 0f, 0f })]
		[TestCase(0.495f, new[] { 0.5f, 0.5f, 0f })]
		[TestCase(0.66f, new[] { 0f, 1f, 0f })]
		[TestCase(0.755f, new[] { 0f, 0.5f, 0.5f })]
		[TestCase(0.85f, new[] { 0f, 0f, 1f })]
		[TestCase(1f, new[] { 0f, 0f, 1f })]
		public void Lid_weights_follow_the_key_table(float closure, float[] expected)
		{
			float[] weights = new float[LID_CLOSURES.Length];
			AvatarFaceVectorDriver.ResolveLidWeights(LID_CLOSURES, closure, weights);
			for (int index = 0; index < expected.Length; index++)
				Assert.AreEqual(expected[index], weights[index], 0.001f, $"closure {closure} key {index}");
		}

		[Test]
		public void Awake_rejects_a_look_table_without_neutral()
		{
			MeshRenderer mouth = NewPart("Mouth");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			AvatarFaceVectorDriver driver = NewDriver(new Renderer[] { mouth, eye }, new[] { eye }, new[] { new AvatarFaceVectorDriver.Look(AvatarExpression.Sad, new Renderer[] { mouth }, 0f) });
			Assert.Throws<InvalidOperationException>(() => Invoke(driver, "Awake"));
		}

		[Test]
		public void Awake_rejects_an_eye_mesh_missing_a_lid_shape()
		{
			SkinnedMeshRenderer eye = NewEye("Eye", new[] { "Blink_33", "Blink_66" });
			AvatarFaceVectorDriver driver = NewDriver(new Renderer[] { eye }, new[] { eye }, new[] { new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye }, 0f) });
			Assert.Throws<InvalidOperationException>(() => Invoke(driver, "Awake"));
		}

		[Test]
		public void Awake_rejects_a_look_part_that_is_not_in_the_part_list()
		{
			MeshRenderer stray = NewPart("Stray");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			AvatarFaceVectorDriver driver = NewDriver(new Renderer[] { eye }, new[] { eye }, new[] { new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye, stray }, 0f) });
			Assert.Throws<InvalidOperationException>(() => Invoke(driver, "Awake"));
		}

		[Test]
		public void Awake_turns_every_part_off_then_the_first_frame_shows_the_neutral_parts()
		{
			MeshRenderer mouthSmile = NewPart("MouthSmile");
			MeshRenderer mouthFrown = NewPart("MouthFrown");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			AvatarFaceVectorDriver driver = NewDriver(
				new Renderer[] { mouthSmile, mouthFrown, eye },
				new[] { eye },
				new[]
				{
					new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye, mouthSmile }, 0f),
					new AvatarFaceVectorDriver.Look(AvatarExpression.Sad, new Renderer[] { eye, mouthFrown }, 0.5f),
				});
			Invoke(driver, "Awake");
			Assert.IsFalse(mouthSmile.enabled);
			Assert.IsFalse(mouthFrown.enabled);
			Assert.IsFalse(eye.enabled);

			Invoke(driver, "LateUpdate");
			Assert.IsTrue(mouthSmile.enabled);
			Assert.IsFalse(mouthFrown.enabled);
			Assert.IsTrue(eye.enabled);

			driver.SetBaseExpression(AvatarExpression.Sad);
			Invoke(driver, "LateUpdate");
			Assert.IsFalse(mouthSmile.enabled);
			Assert.IsTrue(mouthFrown.enabled);
		}

		[Test]
		public void First_frame_snaps_the_lid_to_the_expression_and_blends_neighbour_keys_on_both_eyes()
		{
			SkinnedMeshRenderer eyeRight = NewEye("EyeR", LID_SHAPES);
			SkinnedMeshRenderer eyeLeft = NewEye("EyeL", LID_SHAPES);
			AvatarFaceVectorDriver driver = NewDriver(
				new Renderer[] { eyeRight, eyeLeft },
				new[] { eyeRight, eyeLeft },
				new[]
				{
					new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eyeRight, eyeLeft }, 0f),
					new AvatarFaceVectorDriver.Look(AvatarExpression.Sad, new Renderer[] { eyeRight, eyeLeft }, 0.5f),
				});
			Invoke(driver, "Awake");
			driver.SetBaseExpression(AvatarExpression.Sad);
			Invoke(driver, "LateUpdate");

			float blend = (0.5f - 0.33f) / (0.66f - 0.33f);
			foreach (SkinnedMeshRenderer eye in new[] { eyeRight, eyeLeft })
			{
				Assert.AreEqual((1f - blend) * 100f, eye.GetBlendShapeWeight(eye.sharedMesh.GetBlendShapeIndex("Blink_33")), 0.01f, eye.name);
				Assert.AreEqual(blend * 100f, eye.GetBlendShapeWeight(eye.sharedMesh.GetBlendShapeIndex("Blink_66")), 0.01f, eye.name);
				Assert.AreEqual(0f, eye.GetBlendShapeWeight(eye.sharedMesh.GetBlendShapeIndex("Blink_85")), 0.01f, eye.name);
			}
		}

		[Test]
		public void A_hidden_body_hides_every_part()
		{
			MeshRenderer body = NewPart("Body");
			MeshRenderer mouth = NewPart("Mouth");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			AvatarFaceVectorDriver driver = NewDriver(
				new Renderer[] { mouth, eye },
				new[] { eye },
				new[] { new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye, mouth }, 0f) },
				body);
			Invoke(driver, "Awake");
			Invoke(driver, "LateUpdate");
			Assert.IsTrue(mouth.enabled);

			body.enabled = false;
			Invoke(driver, "LateUpdate");
			Assert.IsFalse(mouth.enabled);
			Assert.IsFalse(eye.enabled);

			body.enabled = true;
			Invoke(driver, "LateUpdate");
			Assert.IsTrue(mouth.enabled);
			Assert.IsTrue(eye.enabled);
		}

		[Test]
		public void Awake_rejects_masked_parts_without_a_mask_and_a_mask_without_masked_parts()
		{
			MeshRenderer brow = NewPart("Brow");
			MeshRenderer plate = NewPart("Plate");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			AvatarFaceVectorDriver.Look[] looks = { new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye, brow }, 0f) };
			AvatarFaceVectorDriver noMask = NewDriver(new Renderer[] { eye, brow }, new[] { eye }, looks, null, null, new Renderer[] { brow });
			Assert.Throws<InvalidOperationException>(() => Invoke(noMask, "Awake"));
			AvatarFaceVectorDriver noMasked = NewDriver(new Renderer[] { eye, brow }, new[] { eye }, looks, null, plate, null);
			Assert.Throws<InvalidOperationException>(() => Invoke(noMasked, "Awake"));
		}

		[Test]
		public void Awake_rejects_a_mask_that_is_also_a_part_and_a_masked_part_outside_the_part_list()
		{
			MeshRenderer brow = NewPart("Brow");
			MeshRenderer plate = NewPart("Plate");
			MeshRenderer stray = NewPart("Stray");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			AvatarFaceVectorDriver.Look[] looks = { new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye, brow }, 0f) };
			AvatarFaceVectorDriver maskIsPart = NewDriver(new Renderer[] { eye, brow, plate }, new[] { eye }, looks, null, plate, new Renderer[] { brow });
			Assert.Throws<InvalidOperationException>(() => Invoke(maskIsPart, "Awake"));
			AvatarFaceVectorDriver strayMasked = NewDriver(new Renderer[] { eye, brow }, new[] { eye }, looks, null, plate, new Renderer[] { stray });
			Assert.Throws<InvalidOperationException>(() => Invoke(strayMasked, "Awake"));
		}

		[Test]
		public void The_mask_is_on_only_while_the_body_is_shown_and_a_masked_part_is_visible()
		{
			MeshRenderer body = NewPart("Body");
			MeshRenderer brow = NewPart("Brow");
			MeshRenderer plate = NewPart("Plate");
			SkinnedMeshRenderer eye = NewEye("Eye", LID_SHAPES);
			plate.enabled = true;
			AvatarFaceVectorDriver driver = NewDriver(
				new Renderer[] { brow, eye },
				new[] { eye },
				new[]
				{
					new AvatarFaceVectorDriver.Look(AvatarExpression.Neutral, new Renderer[] { eye }, 0f),
					new AvatarFaceVectorDriver.Look(AvatarExpression.Sad, new Renderer[] { eye, brow }, 0.5f),
				},
				body, plate, new Renderer[] { brow });
			Invoke(driver, "Awake");
			Assert.IsFalse(plate.enabled, "시작할 때는 부품처럼 꺼 둠");

			Invoke(driver, "LateUpdate");
			Assert.IsFalse(plate.enabled, "눈썹이 없는 표정에는 판도 필요 없음");

			driver.SetBaseExpression(AvatarExpression.Sad);
			Invoke(driver, "LateUpdate");
			Assert.IsTrue(brow.enabled);
			Assert.IsTrue(plate.enabled);

			body.enabled = false;
			Invoke(driver, "LateUpdate");
			Assert.IsFalse(brow.enabled);
			Assert.IsFalse(plate.enabled, "몸이 숨으면 판도 숨음");

			body.enabled = true;
			driver.SetBaseExpression(AvatarExpression.Neutral);
			Invoke(driver, "LateUpdate");
			Assert.IsFalse(brow.enabled);
			Assert.IsFalse(plate.enabled);
		}
	}
}

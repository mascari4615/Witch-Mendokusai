using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 눈물 구동자가 표정과 1인칭 숨김을 따라 켜고 끄는지, 운 순간부터 시간을 세는지
	public class AvatarTearDriverTests
	{
		private GameObject host;
		private AvatarFaceStatic face;
		private MeshRenderer body;
		private MeshRenderer tear;
		private AvatarTearDriver driver;
		private AvatarTearData data;

		private static readonly int BEAD_ID = Shader.PropertyToID("_Bead");

		[SetUp]
		public void SetUp()
		{
			host = new GameObject("TearHost");
			face = host.AddComponent<AvatarFaceStatic>();
			body = new GameObject("Body").AddComponent<MeshRenderer>();
			body.transform.SetParent(host.transform);
			tear = new GameObject("Tear").AddComponent<MeshRenderer>();
			tear.transform.SetParent(host.transform);
			data = ScriptableObject.CreateInstance<AvatarTearData>();
			data.EditorAssign(new Vector2(-0.3f, 0.3f), Enumerable.Repeat(0.2f, AvatarTearData.ARC_SAMPLES).ToArray(), Enumerable.Repeat(-0.1f, AvatarTearData.ARC_SAMPLES).ToArray(),
				new Vector3(-0.1f, 0f, 0.2f), new Vector2(0.03f, 0.19f), 1f, 11f, 7.4f, Enumerable.Repeat(0.8f, AvatarTearData.GRAVITY_SAMPLES).ToArray(),
				new Vector3(0.09f, 0f, 0f), new Vector3(0f, -0.09f, 0f), Vector3.right, Vector3.up, Vector3.back);
			driver = host.AddComponent<AvatarTearDriver>();
			SerializedObject serialized = new(driver);
			serialized.FindProperty("face").objectReferenceValue = face;
			serialized.FindProperty("tearRenderer").objectReferenceValue = tear;
			serialized.FindProperty("bodyRenderer").objectReferenceValue = body;
			serialized.FindProperty("data").objectReferenceValue = data;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			// EditMode 에서는 Awake 가 저절로 안 불림
			typeof(AvatarTearDriver).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(driver, null);
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(host);
			Object.DestroyImmediate(data);
		}

		private float BeadRadius()
		{
			MaterialPropertyBlock block = new();
			tear.GetPropertyBlock(block);
			return block.GetVector(BEAD_ID).y;
		}

		[Test]
		public void The_tear_starts_hidden_and_shows_only_while_the_face_is_sad()
		{
			Assert.That(tear.enabled, Is.False, "깨어날 때 끔");
			driver.Tick(1f);
			Assert.That(driver.IsShowing, Is.False, "중립");
			face.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(2f);
			Assert.That(driver.IsShowing, Is.True, "슬픔");
			face.Flash(AvatarExpression.Hurt, 0.5f);
			driver.Tick(2.1f);
			Assert.That(driver.IsShowing, Is.False, "다른 표정이 덮음");
			face.CancelFlash();
			driver.Tick(2.2f);
			Assert.That(driver.IsShowing, Is.True);
		}

		[Test]
		public void The_tear_comes_back_by_itself_when_a_flash_runs_out()
		{
			face.SetBaseExpression(AvatarExpression.Sad);
			float start = Time.time;
			face.Flash(AvatarExpression.Hurt, 0.5f);
			face.Tick(start + 0.2f);
			driver.Tick(start + 0.2f);
			Assert.That(driver.IsShowing, Is.False, "Flash 동안은 다른 표정");
			face.Tick(start + 0.6f);
			driver.Tick(start + 0.6f);
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Sad), "CancelFlash 없이 시간이 지나면 평소 표정");
			Assert.That(driver.IsShowing, Is.True);
		}

		[Test]
		public void The_tear_hides_with_the_body_in_first_person()
		{
			face.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(1f);
			body.enabled = false;
			driver.Tick(1.1f);
			Assert.That(driver.IsShowing, Is.False);
			body.enabled = true;
			driver.Tick(1.2f);
			Assert.That(driver.IsShowing, Is.True);
		}

		[Test]
		public void Crying_time_starts_when_the_face_turns_sad_so_the_pool_wells_up_first()
		{
			face.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(10f);
			Assert.That(BeadRadius(), Is.EqualTo(0f), "운 순간에는 방울이 아직 없음");
			driver.Tick(12.3f);
			Assert.That(BeadRadius(), Is.GreaterThan(0.3f), "맺힘 끝 무렵에는 방울이 맺힘");
			face.SetBaseExpression(AvatarExpression.Neutral);
			driver.Tick(13f);
			face.SetBaseExpression(AvatarExpression.Sad);
			driver.Tick(20f);
			Assert.That(BeadRadius(), Is.EqualTo(0f), "다시 울면 처음부터");
		}
	}
}

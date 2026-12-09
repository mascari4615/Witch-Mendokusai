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
			data.EditorAssign(new Vector2(-0.3f, 0.3f), Enumerable.Repeat(0.2f, AvatarTearData.ARC_SAMPLES).ToArray(), Enumerable.Range(0, AvatarTearData.ARC_SAMPLES).Select(i => -0.4f + i * 0.01f).ToArray(),
				Enumerable.Range(0, AvatarTearData.ARC_SAMPLES).Select(i => 0.1f + i * 0.02f).ToArray(), new Vector3(-0.1f, 0f, 0.2f), new Vector2(0.03f, 0.19f), 1f, 11f, 7.4f, Enumerable.Repeat(0.8f, AvatarTearData.GRAVITY_SAMPLES).ToArray(),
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

		[TestCase(0f)]
		[TestCase(0.5f)]
		[TestCase(1f)]
		public void The_upper_lid_the_water_is_cut_by_follows_the_blink(float blink)
		{
			face.SetBaseExpression(AvatarExpression.Sad);
			typeof(AvatarFace).GetProperty(nameof(AvatarFace.Blink)).GetSetMethod(true).Invoke(face, new object[] { blink });
			driver.Tick(1f);
			MaterialPropertyBlock block = new();
			tear.GetPropertyBlock(block);
			// 표본마다 값이 달라 순서나 패킹이 틀리면 걸림. 윗선 (0) 에서 감은 선 (1) 으로 깜빡임만큼 옮겨 감
			Vector4[] packed = block.GetVectorArray("_Lid");
			for (int i = 0; i < AvatarTearData.ARC_SAMPLES; i++)
				Assert.That(packed[i / 4][i % 4], Is.EqualTo(Mathf.Lerp(data.UpperLid[i], data.ShutLid[i], blink)).Within(1e-5f), "표본 " + i);
		}

		[Test]
		public void The_tear_reads_the_blink_after_every_face_has_written_it()
		{
			// 같은 프레임의 깜빡임을 읽으려면 얼굴 구동자들보다 늦게 돌아야 함. 아니면 눈물이 한 프레임 늦게 눈꺼풀을 따라감
			int tearOrder = ExecutionOrder(typeof(AvatarTearDriver));
			foreach (System.Type faceType in new[] { typeof(AvatarFaceShapeDriver), typeof(AvatarFaceVectorDriver), typeof(AvatarFacePartDriver), typeof(AvatarFaceDriver), typeof(AvatarFaceStatic) })
				Assert.That(tearOrder, Is.GreaterThan(ExecutionOrder(faceType)), faceType.Name);
		}

		// [DefaultExecutionOrder] 의 값. 없으면 기본 0
		private static int ExecutionOrder(System.Type type)
		{
			DefaultExecutionOrder attribute = (DefaultExecutionOrder)System.Attribute.GetCustomAttribute(type, typeof(DefaultExecutionOrder));
			return attribute == null ? 0 : attribute.order;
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

using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 몬스터 표현 설정: 기본값, 저장 왕복, 3D 몸 해석 규칙. 사용자의 실제 저장값은 시험 뒤 되돌림
	public class MonsterViewSettingsTest
	{
		private const string USE_3D_KEY = "WM.Monster.Use3D";

		private bool hadUse3D;
		private int savedUse3D;

		[SetUp]
		public void SetUp()
		{
			hadUse3D = PlayerPrefs.HasKey(USE_3D_KEY);
			savedUse3D = PlayerPrefs.GetInt(USE_3D_KEY, 0);
			PlayerPrefs.DeleteKey(USE_3D_KEY);
		}

		[TearDown]
		public void TearDown()
		{
			PlayerPrefs.DeleteKey(USE_3D_KEY);
			if (hadUse3D)
				PlayerPrefs.SetInt(USE_3D_KEY, savedUse3D);
		}

		[Test]
		public void Defaults_to_3D()
		{
			Assert.IsTrue(MonsterViewSettings.Use3D);
		}

		[Test]
		public void Choice_survives_a_round_trip()
		{
			MonsterViewSettings.Use3D = false;
			Assert.IsFalse(MonsterViewSettings.Use3D);
			MonsterViewSettings.Use3D = true;
			Assert.IsTrue(MonsterViewSettings.Use3D);
		}

		// 바꾸면 바로 적용: 값이 달라질 때만 Changed 가 한 번 울려 나와 있는 몬스터가 그 자리에서 몸을 바꿔 끼움
		[Test]
		public void Changing_the_choice_raises_Changed_once_and_saving_the_same_value_does_not()
		{
			int raised = 0;
			System.Action onChanged = () => raised++;
			MonsterViewSettings.Changed += onChanged;
			try
			{
				MonsterViewSettings.Use3D = true;
				Assert.AreEqual(0, raised, "기본값과 같은 값은 안 울림");
				MonsterViewSettings.Use3D = false;
				Assert.AreEqual(1, raised);
				MonsterViewSettings.Use3D = false;
				Assert.AreEqual(1, raised);
				MonsterViewSettings.Use3D = true;
				Assert.AreEqual(2, raised);
			}
			finally
			{
				MonsterViewSettings.Changed -= onChanged;
			}
		}

		[Test]
		public void Resolve_gives_the_body_only_in_3D_and_falls_back_to_2D_without_one()
		{
			GameObject body = new GameObject("Body");
			try
			{
				Assert.AreSame(body, MonsterViewSettings.ResolveBody(body, true));
				Assert.IsNull(MonsterViewSettings.ResolveBody(body, false));
				Assert.IsNull(MonsterViewSettings.ResolveBody(null, true));
				Assert.IsNull(MonsterViewSettings.ResolveBody(null, false));
			}
			finally
			{
				Object.DestroyImmediate(body);
			}
		}
	}
}

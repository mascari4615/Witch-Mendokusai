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

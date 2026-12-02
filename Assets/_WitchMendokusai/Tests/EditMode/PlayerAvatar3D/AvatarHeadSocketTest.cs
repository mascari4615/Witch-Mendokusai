using System;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 3D 모델 머리 자리 찾기 규칙 (모자가 붙는 뼈)
	public class AvatarHeadSocketTest
	{
		[Test]
		public void Exact_head_beats_prefixed_head()
		{
			Assert.AreEqual(1, AvatarHeadSocket.FindIndex(new[] { "mixamorig:Head", "head", "Hips" }));
			Assert.AreEqual(2, AvatarHeadSocket.FindIndex(new[] { "Hips", "Spine", "Head", "HeadTop_End" }));
		}

		[Test]
		public void Prefixed_head_is_found_and_end_bones_are_skipped()
		{
			Assert.AreEqual(1, AvatarHeadSocket.FindIndex(new[] { "Hips", "mixamorig:Head", "mixamorig:HeadTop_End" }));
			Assert.AreEqual(1, AvatarHeadSocket.FindIndex(new[] { "Bip01", "Bip01 Head", "Bip01 HeadNub" }));
			Assert.AreEqual(0, AvatarHeadSocket.FindIndex(new[] { "DEF-head", "DEF-neck" }));
		}

		[Test]
		public void Words_that_only_end_with_head_do_not_count()
		{
			Assert.AreEqual(-1, AvatarHeadSocket.FindIndex(new[] { "Forehead", "Ahead", "Spearhead2" }));
			Assert.AreEqual(-1, AvatarHeadSocket.FindIndex(Array.Empty<string>()));
			Assert.AreEqual(-1, AvatarHeadSocket.FindIndex(new[] { string.Empty, null }));
		}

		[Test]
		public void Ties_go_to_the_first_in_hierarchy_order()
		{
			Assert.AreEqual(0, AvatarHeadSocket.FindIndex(new[] { "L_Head", "R_Head" }));
		}

		[Test]
		public void Find_uses_explicit_name_then_falls_back_to_name_search()
		{
			GameObject root = new("AvatarHeadSocketTestRoot");
			try
			{
				GameObject neck = new("Neck");
				neck.transform.SetParent(root.transform, false);
				GameObject crown = new("CrownSocket");
				crown.transform.SetParent(neck.transform, false);
				GameObject head = new("Head");
				head.transform.SetParent(neck.transform, false);

				Assert.AreSame(crown.transform, AvatarHeadSocket.Find(root.transform, null, "crownsocket", out string reason));
				Assert.IsNull(reason);
				Assert.AreSame(head.transform, AvatarHeadSocket.Find(root.transform, null, string.Empty, out reason));
				Assert.IsNull(reason);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		[Test]
		public void Find_throws_for_a_missing_explicit_name_and_reports_when_nothing_matches()
		{
			GameObject root = new("AvatarHeadSocketTestRoot");
			try
			{
				GameObject body = new("Body");
				body.transform.SetParent(root.transform, false);

				Assert.Throws<InvalidOperationException>(() => AvatarHeadSocket.Find(root.transform, null, "NoSuchBone", out _));
				Assert.IsNull(AvatarHeadSocket.Find(root.transform, null, string.Empty, out string reason));
				Assert.IsNotEmpty(reason);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}
	}
}

using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;

namespace WitchMendokusai.Tests
{
	/// <summary>
	/// 상호작용 기본 키 F 및 입력 자산 기본 경로 일치 검증
	/// </summary>
	public class InteractKeyDefaultsTests
	{
		private const string INTERACT_PATH = "<Keyboard>/f";

		[Test]
		public void 상호작용과_확인의_기본_키는_F다()
		{
			Assert.AreEqual(INTERACT_PATH, KeybindRegistry.GetDefaultPath(InputEventType.Submit));
		}

		[Test]
		public void 건설_거두기는_F와_겹치지_않는다()
		{
			Assert.AreNotEqual(INTERACT_PATH, KeybindRegistry.GetDefaultPath(InputEventType.VillageRemove));
		}

		[Test]
		public void F를_기본으로_쓰는_동작은_하나뿐이다()
		{
			Assert.IsFalse(KeybindRegistry.FindConflicts().Any(conflict => conflict.Path == INTERACT_PATH));
		}

		[Test]
		public void 모든_기본_경로가_입력_자산_바인딩에_있다()
		{
			string assetPath = AssetDatabase.FindAssets("t:Object WMInput")
				.Select(AssetDatabase.GUIDToAssetPath)
				.Last(path => path.EndsWith(".inputactions", StringComparison.OrdinalIgnoreCase));
			JObject asset = JObject.Parse(File.ReadAllText(assetPath));

			foreach (InputEventType eventType in KeybindRegistry.AllEventTypes)
			{
				string expected = KeybindRegistry.GetDefaultPath(eventType);
				if (string.IsNullOrEmpty(expected))
					continue;

				bool found = asset["maps"].SelectMany(map => map["bindings"])
					.Any(binding => (string)binding["action"] == eventType.ToString() && (string)binding["path"] == expected);
				Assert.IsTrue(found, $"{eventType} 기본 경로 {expected} 바인딩 누락");
			}
		}
	}
}
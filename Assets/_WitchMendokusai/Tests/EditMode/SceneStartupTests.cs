using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WitchMendokusai.Tests
{
	public class SceneStartupTests
	{
		private readonly List<string> log = new();
		private readonly List<float> progress = new();
		private GameObject ownerObject;
		private MonoBehaviour owner;

		[SetUp]
		public void SetUp()
		{
			log.Clear();
			progress.Clear();
			ownerObject = new GameObject("SceneStartupTests");
			owner = ownerObject.AddComponent<UnityEngine.UI.Image>();
			SceneStartup.End();
		}

		[TearDown]
		public void TearDown()
		{
			SceneStartup.End();
			UnityEngine.Object.DestroyImmediate(ownerObject);
		}

		[Test]
		public void WithoutLoadingScreen_CallerRunsImmediately()
		{
			Assert.IsFalse(SceneStartup.TryDefer(owner, Steps("a", 2)));
			Assert.IsFalse(SceneStartup.IsRunning);
		}

		[Test]
		public void Drain_RunsOneStepPerFrameInOrder()
		{
			SceneStartup.Begin();
			Assert.IsTrue(SceneStartup.TryDefer(owner, Steps("a", 2)));
			Assert.IsTrue(SceneStartup.TryDefer(owner, Steps("b", 1)));

			IEnumerator drain = SceneStartup.Drain(progress.Add);
			while (drain.MoveNext())
			{
				log.Add("|");
				Assert.IsTrue(SceneStartup.IsRunning);
			}

			Assert.AreEqual("a0 | a1 | a-end | b0 | b-end |", string.Join(" ", log));
			CollectionAssert.AreEqual(new[] { 0f, 0.5f, 1f }, progress);
			Assert.IsTrue(SceneStartup.IsRunning, "화면을 걷기 전에는 아직 놀 수 없음");
			Assert.IsFalse(SceneStartup.TryDefer(owner, Steps("late", 1)), "줄이 끝난 뒤 온 준비는 부른 쪽이 바로");
			SceneStartup.End();
			Assert.IsFalse(SceneStartup.IsRunning);
		}

		[Test]
		public void Drain_LogsFailureAndContinues()
		{
			SceneStartup.Begin();
			SceneStartup.TryDefer(owner, Failing());
			SceneStartup.TryDefer(owner, Steps("b", 1));
			LogAssert.Expect(LogType.Exception, new Regex("boom"));

			RunToEnd(SceneStartup.Drain(progress.Add));

			CollectionAssert.Contains(log, "b-end");
		}

		[Test]
		public void Drain_SkipsDestroyedOwner()
		{
			SceneStartup.Begin();
			SceneStartup.TryDefer(owner, Steps("a", 1));
			UnityEngine.Object.DestroyImmediate(ownerObject);

			RunToEnd(SceneStartup.Drain(progress.Add));

			CollectionAssert.IsEmpty(log);
		}

		private static void RunToEnd(IEnumerator steps)
		{
			while (steps.MoveNext())
			{
			}
		}

		private IEnumerator Steps(string stepName, int count)
		{
			for (int i = 0; i < count; i++)
			{
				log.Add(stepName + i);
				yield return null;
			}
			log.Add(stepName + "-end");
		}

		private static IEnumerator Failing()
		{
			yield return null;
			throw new InvalidOperationException("boom");
		}
	}
}

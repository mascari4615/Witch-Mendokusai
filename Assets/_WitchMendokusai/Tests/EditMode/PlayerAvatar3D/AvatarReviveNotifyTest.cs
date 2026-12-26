using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 패배 뒤 마을로 돌아오거나 다시 도전하면 스탯만 다시 채워짐. 그 알림으로 패배 상태가 풀리는지와, 컨트롤러가 거꾸로 걷기를 지원하는지
	public sealed class AvatarReviveNotifyTest
	{
		private const string AVATARS = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/";
		private const string YON_PREFAB = AVATARS + "Yon/YonChibiRig.prefab";
		private const BindingFlags INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

		private sealed class ReviveTestUnit : UnitObject { }

		private GameObject host;

		// 꺼 둔 채로 만들어 Awake 와 OnEnable (주입된 관리자가 필요) 이 안 돌게
		[SetUp]
		public void SetUp()
		{
			host = new GameObject("host");
			host.SetActive(false);
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(host);

		private static void Call(object target, string methodName, params object[] arguments) =>
			target.GetType().GetMethod(methodName, INSTANCE).Invoke(target, arguments);

		[Test]
		public void Refilling_the_stats_and_notifying_releases_the_defeat_state()
		{
			ReviveTestUnit unit = host.AddComponent<ReviveTestUnit>();
			UnitHealth health = host.GetComponent<UnitHealth>();
			typeof(UnitHealth).GetProperty(nameof(UnitHealth.Unit)).SetValue(health, unit);
			GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(YON_PREFAB), host.transform);
			AvatarReactionDriver reaction = model.GetComponent<AvatarReactionDriver>();
			FieldInfo isDead = typeof(AvatarReactionDriver).GetField("isDead", INSTANCE);
			health.OnHealthChanged += (current, max) => Call(reaction, "HandleHealthChanged", current, max);

			Call(reaction, "HandleDied");
			health.NotifyStatReset();
			Assert.That(isDead.GetValue(reaction), Is.EqualTo(true), "체력이 0 이면 그대로");

			unit.UnitStat[UnitStatType.HP_MAX] = 10;
			unit.UnitStat[UnitStatType.HP_CUR] = 10;
			Assert.That(isDead.GetValue(reaction), Is.EqualTo(true), "스탯 쓰기만으로는 알 수 없음");
			health.NotifyStatReset();
			Assert.That(isDead.GetValue(reaction), Is.EqualTo(false));
		}

		[TestCase("Yon/yonChibiRig.controller")]
		[TestCase("Ring/ringChibiRig.controller")]
		[TestCase("RingTall/ringtallChibiRig.controller")]
		[TestCase("Timeto/timetoChibiRig.controller")]
		[TestCase("Alisa/AlisaChibiRig.controller")]
		[TestCase("Geomdaengi/geomdaengiChibiRig.controller")]
		public void Walk_and_run_take_the_leg_direction_and_default_to_forward(string relativePath)
		{
			AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AVATARS + relativePath);
			AnimatorControllerParameter direction = System.Array.Find(controller.parameters, item => item.name == "LEG_DIRECTION");
			Assert.That(direction, Is.Not.Null);
			Assert.That(direction.defaultFloat, Is.EqualTo(1f));
			foreach (string stateName in new[] { "Walk", "Run" })
			{
				AnimatorState state = System.Array.Find(controller.layers[0].stateMachine.states, item => item.state.name == stateName).state;
				Assert.That(state.speedParameterActive, Is.True, stateName);
				Assert.That(state.speedParameter, Is.EqualTo("LEG_DIRECTION"), stateName);
			}
		}
	}
}

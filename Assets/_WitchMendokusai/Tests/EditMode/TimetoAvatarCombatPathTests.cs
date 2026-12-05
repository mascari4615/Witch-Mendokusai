using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 티메토 아바타가 플레이어에 붙었을 때의 길: 얼굴 구동자가 깨어난 뒤 켜진 렌더러 (PlayerAvatar.Renderers 가 모으는 것) 와
	// 반응 구동자의 피격, 사망, 부활, 승리가 표정을 어떻게 바꾸는지. 플레이어 본체 (PlayerObject) 는 가볍게 못 만들어 구독 대신 처리기를 직접 부름
	public class TimetoAvatarCombatPathTests
	{
		private const string PREFAB_PATH = "Assets/_WitchMendokusai/Domain/Doll/Impl/TimetoDummy/Model3D/ChibiRig/TimetoChibiRig.prefab";
		private const string PLATE_NAME = "FaceStencilPlate";
		private const string BODY_NAME = "Body";
		private const BindingFlags INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

		private GameObject host;
		private GameObject instance;

		[SetUp]
		public void SetUp()
		{
			host = new GameObject("TimetoCombatPathHost");
			host.SetActive(false);
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
			instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, host.transform);
		}

		[TearDown]
		public void TearDown() => Object.DestroyImmediate(host);

		private static void Call(Component target, string methodName, params object[] arguments) =>
			target.GetType().GetMethod(methodName, INSTANCE).Invoke(target, arguments);

		[Test]
		public void After_the_face_driver_wakes_only_the_body_is_enabled_so_the_plate_never_enters_the_renderer_list()
		{
			Call(instance.GetComponent<AvatarFaceVectorDriver>(), "Awake");
			List<string> enabledNames = new();
			foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
			{
				if (renderer.enabled)
					enabledNames.Add(renderer.name);
			}
			Assert.That(enabledNames, Is.EqualTo(new[] { BODY_NAME }));
			Assert.That(instance.GetComponentsInChildren<Renderer>(true), Has.Some.Matches<Renderer>(renderer => renderer.name == PLATE_NAME));
		}

		[Test]
		public void The_plate_follows_the_brows_through_a_hit_flash_a_death_and_a_revival()
		{
			AvatarFaceVectorDriver face = instance.GetComponent<AvatarFaceVectorDriver>();
			AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
			Renderer plate = System.Array.Find(instance.GetComponentsInChildren<MeshRenderer>(true), renderer => renderer.name == PLATE_NAME);
			Assert.That(plate, Is.Not.Null);
			Call(face, "Awake");
			Call(reaction, "Awake");

			Call(face, "LateUpdate");
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Neutral));
			Assert.That(plate.enabled, Is.False, "평소 표정에는 눈썹이 없어 판도 꺼짐");

			Call(reaction, "HandleDamage", new DamageInfo { damage = 1, type = DamageType.Normal });
			Call(face, "LateUpdate");
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Hurt));
			Assert.That(plate.enabled, Is.True, "피격 표정에는 슬픈 눈썹이 있어 판이 켜짐");

			Call(reaction, "HandleDamage", new DamageInfo { damage = 1, type = DamageType.StatusTick });
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Hurt), "상태 틱은 표정을 바꾸지 않음");

			Call(reaction, "HandleDied");
			Assert.That(reaction.GetType().GetField("isDead", INSTANCE).GetValue(reaction), Is.EqualTo(true));
			Call(reaction, "HandleHealthChanged", 5, 10);
			Assert.That(reaction.GetType().GetField("isDead", INSTANCE).GetValue(reaction), Is.EqualTo(false));
			Call(face, "LateUpdate");
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Neutral), "부활하면 피격 표정을 끊고 평소 표정");
		}

		[Test]
		public void Death_shows_sad_even_right_after_a_win_and_a_win_after_death_changes_nothing()
		{
			AvatarFaceVectorDriver face = instance.GetComponent<AvatarFaceVectorDriver>();
			AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
			Call(face, "Awake");
			Call(reaction, "Awake");
			Call(reaction, "HandleReaction", AvatarReaction.Win);
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Joy));
			Call(reaction, "HandleDied");
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Sad), "승리 직후 죽어도 바로 Sad");
			Call(reaction, "HandleReaction", AvatarReaction.Win);
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Sad), "죽은 뒤 승리 반응은 무시");
		}

		[Test]
		public void A_win_shows_joy()
		{
			AvatarFaceVectorDriver face = instance.GetComponent<AvatarFaceVectorDriver>();
			AvatarReactionDriver reaction = instance.GetComponent<AvatarReactionDriver>();
			Call(face, "Awake");
			Call(reaction, "Awake");
			Call(reaction, "HandleReaction", AvatarReaction.Win);
			Assert.That(face.Current, Is.EqualTo(AvatarExpression.Joy));
		}
	}
}

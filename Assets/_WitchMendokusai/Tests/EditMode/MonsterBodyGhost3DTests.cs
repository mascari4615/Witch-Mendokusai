using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 죽은 3D 몸은 몬스터에서 떨어져 잔상이 되고, 끝나면 풀로. 떼어 준 몸은 옛 주인에게 돌아가지 않음
	public sealed class MonsterBodyGhost3DTests
	{
		private static readonly int OPACITY_CENTER_ID = Shader.PropertyToID("_OpacityCenter");
		private static readonly int FADE_ID = Shader.PropertyToID("_Fade");
		private const float BASE_OPACITY = 0.5f;

		private GameObject host;
		private SpriteRenderer dummy;
		private GameObject otherHost;
		private SpriteRenderer otherDummy;
		private GameObject bodyPrefab;
		private GameObject ghostHolder;
		private MonsterBodyGhost3D ghosts;
		private MonsterDeathStyle style;
		private Material material;

		[SetUp]
		public void SetUp()
		{
			dummy = CreateMonster("MonsterHost", out host);
			otherDummy = CreateMonster("OtherHost", out otherHost);

			material = new Material(Shader.Find("WM/Jelly Toon"));
			material.SetFloat(OPACITY_CENTER_ID, BASE_OPACITY);
			bodyPrefab = new GameObject("BodyPrefab");
			bodyPrefab.AddComponent<MonsterMeshBody>();
			GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
			model.transform.SetParent(bodyPrefab.transform, false);
			model.GetComponent<Renderer>().sharedMaterial = material;

			ghostHolder = new GameObject("GhostHolder");
			ghosts = ghostHolder.AddComponent<MonsterBodyGhost3D>();
			style = ScriptableObject.CreateInstance<MonsterDeathStyle>();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(host);
			Object.DestroyImmediate(otherHost);
			Object.DestroyImmediate(bodyPrefab);
			Object.DestroyImmediate(ghostHolder);
			Object.DestroyImmediate(style);
			Object.DestroyImmediate(material);
		}

		private static SpriteRenderer CreateMonster(string name, out GameObject root)
		{
			root = new GameObject(name);
			GameObject pivot = new GameObject("Pivot");
			pivot.transform.SetParent(root.transform, false);
			GameObject sprite = new GameObject("Sprite");
			sprite.transform.SetParent(pivot.transform, false);
			return sprite.AddComponent<SpriteRenderer>();
		}

		[Test]
		public void Dead_body_leaves_the_monster_and_stays_visible()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);

			Assert.That(ghosts.TryTake(body, style), Is.True);

			Assert.That(body.transform.parent, Is.EqualTo(ghostHolder.transform));
			Assert.That(body.gameObject.activeSelf, Is.True);
			Assert.That(body.Dummy, Is.Null);
			Assert.That(ghosts.Count, Is.EqualTo(1));
		}

		[Test]
		public void Ghost_fades_to_zero_then_returns_to_the_pool()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			Renderer bodyRenderer = body.GetComponentInChildren<Renderer>();
			ghosts.TryTake(body, style);
			float seconds = body.DeathSeconds(style);

			ghosts.Tick(seconds * 0.5f);
			MaterialPropertyBlock block = new MaterialPropertyBlock();
			bodyRenderer.GetPropertyBlock(block);
			Assert.That(block.GetFloat(OPACITY_CENTER_ID), Is.LessThan(BASE_OPACITY));
			Assert.That(block.GetFloat(OPACITY_CENTER_ID), Is.GreaterThan(0f));

			ghosts.Tick(seconds);
			Assert.That(ghosts.Count, Is.EqualTo(0));
			Assert.That(ghosts.FreeCount(bodyPrefab), Is.EqualTo(1));
			Assert.That(body.gameObject.activeSelf, Is.False);
			Assert.That(bodyRenderer.HasPropertyBlock(), Is.False);
		}

		[Test]
		public void Ghost_fades_the_property_the_body_names()
		{
			// 위습 셰이더는 _OpacityCenter 가 아니라 _Fade 를 읽음. 몸이 이름을 적은 프로퍼티만 내려가야 함
			Material flame = new Material(Shader.Find("WM/Wisp Flame"));
			GameObject wispPrefab = new GameObject("WispBodyPrefab");
			MonsterMeshBody wispBody = wispPrefab.AddComponent<MonsterMeshBody>();
			SerializedObject fields = new SerializedObject(wispBody);
			SerializedProperty list = fields.FindProperty("deathFadeProperties");
			list.arraySize = 1;
			list.GetArrayElementAtIndex(0).stringValue = "_Fade";
			fields.ApplyModifiedPropertiesWithoutUndo();
			GameObject model = GameObject.CreatePrimitive(PrimitiveType.Quad);
			model.transform.SetParent(wispPrefab.transform, false);
			model.GetComponent<Renderer>().sharedMaterial = flame;
			try
			{
				MonsterMeshBody body = MonsterMeshBody.Apply(null, wispPrefab, dummy);
				// 잔상이 되는 것은 프리팹 원본이 아니라 복제된 몸. 그 쪽 렌더러를 읽어야 함
				Renderer wispRenderer = body.GetComponentInChildren<Renderer>();
				ghosts.TryTake(body, style);
				ghosts.Tick(body.DeathSeconds(style) * 0.5f);

				MaterialPropertyBlock block = new MaterialPropertyBlock();
				wispRenderer.GetPropertyBlock(block);
				Assert.That(block.GetFloat(FADE_ID), Is.GreaterThan(0f).And.LessThan(1f));
				Assert.That(block.HasFloat(OPACITY_CENTER_ID), Is.False, "목록에 없는 슬라임 값은 건드리지 않음");
			}
			finally
			{
				Object.DestroyImmediate(wispPrefab);
				Object.DestroyImmediate(flame);
			}
		}

		[TestCase("FlameStarWisp")]
		[TestCase("FlameManaWisp")]
		[TestCase("FlameGroundWisp")]
		public void Wisp_body_prefab_fades_every_mesh_layer_through_fade(string key)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_WitchMendokusai/Domain/Dungeon/Monster/Impl/WispFlame/" + key + "_BodyPrefab.prefab");
			Assert.That(prefab, Is.Not.Null);
			MonsterMeshBody body = prefab.GetComponent<MonsterMeshBody>();
			Assert.That(body.DeathFadePropertyIds, Is.EqualTo(new[] { FADE_ID }));
			MeshRenderer[] layers = prefab.GetComponentsInChildren<MeshRenderer>(true);
			Assert.That(layers.Length, Is.EqualTo(7));
			foreach (MeshRenderer layer in layers)
				Assert.That(layer.sharedMaterial.HasProperty(FADE_ID), Is.True, layer.name + " 의 재질 " + layer.sharedMaterial.name + " 에 _Fade 가 없음");
		}

		[Test]
		public void Monster_never_takes_back_a_detached_body()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			ghosts.TryTake(body, style);

			// 같은 몬스터가 풀에서 다시 나옴. 옛 참조를 넘겨도 잔상 중인 몸을 다시 묶지 않음
			MonsterMeshBody respawned = MonsterMeshBody.Apply(body, bodyPrefab, dummy);
			Assert.That(respawned, Is.Not.SameAs(body));
			Assert.That(respawned.transform.parent, Is.EqualTo(dummy.transform.parent));
			Assert.That(body.transform.parent, Is.EqualTo(ghostHolder.transform));
			Assert.That(dummy.forceRenderingOff, Is.True);
		}

		[Test]
		public void Reused_body_belongs_to_one_monster_only()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			ghosts.TryTake(body, style);
			ghosts.Tick(body.DeathSeconds(style));

			MonsterMeshBody reused = ghosts.RentFree(bodyPrefab, otherDummy.transform.parent);
			Assert.That(reused, Is.SameAs(body));
			// Apply 가 풀에서 꺼낸 뒤 하는 일과 같음 (시험에는 Instance 가 없어 Apply 가 풀을 못 봄)
			reused.Bind(otherDummy);

			// 옛 주인이 2D 로 돌아가도 (자료가 빈 몬스터로 재사용) 남이 쓰는 몸을 끄지 않음
			MonsterMeshBody released = MonsterMeshBody.Apply(body, null, dummy);
			Assert.That(released, Is.Null);
			Assert.That(reused.gameObject.activeSelf, Is.True);
			Assert.That(reused.Dummy, Is.EqualTo(otherDummy));
			Assert.That(otherDummy.forceRenderingOff, Is.True);
		}

		[Test]
		public void Released_body_on_a_living_monster_is_still_reused()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);
			MonsterMeshBody released = MonsterMeshBody.Apply(body, null, dummy);
			MonsterMeshBody again = MonsterMeshBody.Apply(released, bodyPrefab, dummy);

			Assert.That(again, Is.SameAs(body));
			Assert.That(host.GetComponentsInChildren<MonsterMeshBody>(true).Length, Is.EqualTo(1));
		}

		[Test]
		public void Shared_cap_refuses_the_body_and_leaves_it_on_the_monster()
		{
			for (int i = 0; i < style.MaxGhosts; i++)
			{
				GameObject extraHost;
				SpriteRenderer extraDummy = CreateMonster("Extra", out extraHost);
				extraHost.transform.SetParent(ghostHolder.transform, false);
				ghosts.TryTake(MonsterMeshBody.Apply(null, bodyPrefab, extraDummy), style);
			}
			MonsterMeshBody body = MonsterMeshBody.Apply(null, bodyPrefab, dummy);

			Assert.That(ghosts.TryTake(body, style), Is.False);
			Assert.That(body.transform.parent, Is.EqualTo(dummy.transform.parent));
			Assert.That(MonsterBodyGhost3D.ActiveCount, Is.EqualTo(0), "Instance 를 거치지 않은 시험 구동기는 2D 상한에 섞이지 않음");
		}

		[Test]
		public void Monster_without_a_body_prefab_keeps_the_2d_path()
		{
			MonsterMeshBody body = MonsterMeshBody.Apply(null, null, dummy);

			Assert.That(body, Is.Null);
			Assert.That(dummy.forceRenderingOff, Is.False);
			Assert.That(ghosts.Count, Is.EqualTo(0));
		}
	}
}

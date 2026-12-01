using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace WitchMendokusai.Tests
{
	public class LayeredDungeonTerrainTest
	{
		private const string ASSET = "Assets/_WitchMendokusai/Domain/World/Stage/1098_SluiceRavine/WS_1098_SluiceRavine.asset";
		private static readonly Vector3 Origin = new(5000f, 31f, -5000f);
		private GameObject stageRoot;

		[SetUp]
		public void SetUp()
		{
			WorldStage stage = AssetDatabase.LoadAssetAtPath<WorldStage>(ASSET);
			Assert.That(stage, Is.Not.Null);
			stageRoot = Object.Instantiate(stage.Prefab.gameObject, Origin, Quaternion.identity);
		}

		[TearDown]
		public void TearDown()
		{
			if (stageRoot == null)
				return;
			Deactivate();
			Object.DestroyImmediate(stageRoot);
		}

		[Test]
		public void SameXZResolvesToTwoSolidFloorsAndRavineHasNoBottom()
		{
			Physics.SyncTransforms();
			Vector3 belowSurface = Surface(-3.5f, 17.5f, 2.6f);
			Vector3 aboveSurface = Surface(-3.5f, 17.5f);
			RaycastSpawnSiteSource source = new(new RaycastSpawnSiteSettings());
			SpawnSiteQuery query = new()
			{
				Candidate = Origin + belowSurface,
				ReferenceHeight = Origin.y + belowSurface.y,
				Band = SpawnSiteBand.NearReference,
				Layer = SpawnLayer.Ground,
			};
			Assert.That(source.TryProject(query, out SpawnSite below), Is.True);
			query.ReferenceHeight = Origin.y + aboveSurface.y;
			Assert.That(source.TryProject(query, out SpawnSite above), Is.True);
			Assert.That(above.Ground.y - below.Ground.y, Is.GreaterThan(6f));
			Assert.That(Physics.Raycast(Origin + new Vector3(30.2f, 10f, 16f), Vector3.down, 60f), Is.False);
			MeshCollider[] solidMeshes = stageRoot.GetComponentsInChildren<MeshCollider>();
			Assert.That(solidMeshes.Length, Is.GreaterThanOrEqualTo(7));
			foreach (MeshCollider collider in solidMeshes.Where(item => item.enabled))
				Assert.That(collider.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(collider.sharedMesh));
		}

		[Test]
		public void NavigationConnectsTheRidgeApproachesAndCrossings()
		{
			Activate();
			AssertPath(Surface(-25f, -34f), Surface(-12f, 1f));
			AssertPath(Surface(13f, 58f), Surface(5f, 34f));
			AssertPath(Surface(-3.9f, 14f, 2.6f), Surface(-3.9f, 24f, 2.6f));
			Vector3 channel = Surface(-3.5f, 17.5f, 2.6f);
			AssertPath(Vector3.zero, channel);
			AssertPath(channel, Surface(-3.5f, 17.5f));
			NavMeshPath detour = AssertPath(Surface(8.5f, 13f, 2.6f), Surface(8.5f, 21f, 2.6f));
			Assert.That(detour.corners, Has.Length.GreaterThan(2));
			AssertPath(Surface(13f, -15f), Surface(31.5f, -12.4f));
			AssertPath(Surface(16f, 37f), Surface(35f, 32.4f));
		}

		[Test]
		public void VaultAndBanksideRockBlockCombatUntilStageIsDisabled()
		{
			Activate();
			Assert.That(LayeredDungeonTerrain.BlocksBodies(Origin + Surface(-3.5f, 17.5f, 2.6f),
				Origin + Surface(-3.5f, 17.5f)), Is.True);
			Assert.That(LayeredDungeonTerrain.BlocksBodies(Origin + Surface(8.5f, 13f, 2.6f),
				Origin + Surface(8.5f, 21f, 2.6f)), Is.True);
			Assert.That(LayeredDungeonTerrain.BlocksBodies(Origin + Surface(-3.5f, 12f, 2.6f),
				Origin + Surface(-3.5f, 23f, 2.6f)), Is.False);
			Deactivate();
			Assert.That(LayeredDungeonTerrain.Active, Is.Null);
			Assert.That(NavMesh.SamplePosition(Origin, out _, 0.85f, NavMesh.AllAreas), Is.False);
		}

		[Test]
		public void TimetoKeepsTheFlatDungeonAndOmitsTheDeveloperStage()
		{
			const string path = "Assets/_WitchMendokusai/Domain/NPC/Human/Timeto/NPC_7_티메토.asset";
			NPC timeto = AssetDatabase.LoadAssetAtPath<NPC>(path);
			Dungeon[] dungeons = timeto.PanelInfos.Where(panel => panel.Type == NPCPanelType.DungeonEntrance)
				.SelectMany(panel => panel.DataSOs).OfType<Dungeon>().ToArray();
			const string layeredPath = "Assets/_WitchMendokusai/Domain/Dungeon/Dungeon/D_9018_SluiceRavine.asset";
			Dungeon layered = AssetDatabase.LoadAssetAtPath<Dungeon>(layeredPath);
			Assert.That(layered.ID, Is.EqualTo(9018));
			Assert.That(dungeons.Any(dungeon => dungeon.ID == layered.ID), Is.False);
			Dungeon flat = dungeons.Single(dungeon => dungeon.ID == 0);

			Assert.That(layered.DevBuildOnly, Is.True);
			Assert.That(layered.Stages.Single().ID, Is.EqualTo(1098));
			Assert.That(layered.Stages.Single().DevOnly, Is.True);
			Assert.That(flat.Stages[0].Prefab.GetComponent<LayeredDungeonTerrain>(), Is.Null);
			Dungeon oldSaveCopy = Object.Instantiate(flat);
			try
			{
				oldSaveCopy.Load(new DungeonSaveData { ClearedThreatCount = 2 });
				Assert.That(oldSaveCopy.IsCleared, Is.True);
				Assert.That(oldSaveCopy.ClearedThreatCount, Is.EqualTo(2));
			}
			finally
			{
				Object.DestroyImmediate(oldSaveCopy);
			}
		}

		private void Activate()
		{
			LayeredDungeonTerrain terrain = stageRoot.GetComponent<LayeredDungeonTerrain>();
			Assert.That(terrain, Is.Not.Null);
			InvokeLifecycle(terrain, "Activate", Origin);
		}

		private void Deactivate()
		{
			stageRoot.SetActive(false);
			LayeredDungeonTerrain terrain = stageRoot.GetComponent<LayeredDungeonTerrain>();
			if (terrain != null && LayeredDungeonTerrain.Active == terrain)
				InvokeLifecycle(terrain, "OnDisable");
		}

		private static void InvokeLifecycle(LayeredDungeonTerrain terrain, string method, params object[] arguments) =>
			typeof(LayeredDungeonTerrain).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
				.Invoke(terrain, arguments);

		private static Vector3 Surface(float x, float z, float startHeight = 22f)
		{
			Assert.That(Physics.Raycast(Origin + new Vector3(x, startHeight, z), Vector3.down, out RaycastHit hit, 30f),
				Is.True, $"Ground at ({x}, {z}) below {startHeight}m");
			return hit.point - Origin;
		}

		private static NavMeshPath AssertPath(Vector3 from, Vector3 to)
		{
			Assert.That(NavMesh.SamplePosition(Origin + from, out NavMeshHit start, 1.25f, NavMesh.AllAreas), Is.True, from.ToString());
			Assert.That(NavMesh.SamplePosition(Origin + to, out NavMeshHit finish, 1.25f, NavMesh.AllAreas), Is.True, to.ToString());
			NavMeshPath path = new();
			Assert.That(NavMesh.CalculatePath(start.position, finish.position, NavMesh.AllAreas, path), Is.True);
			Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
			return path;
		}
	}
}

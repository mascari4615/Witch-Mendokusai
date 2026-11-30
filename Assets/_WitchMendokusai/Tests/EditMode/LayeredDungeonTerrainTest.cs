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
			var source = new RaycastSpawnSiteSource(new RaycastSpawnSiteSettings());
			var query = new SpawnSiteQuery
			{
				Candidate = Origin + new Vector3(-3f, 0f, 17f),
				ReferenceHeight = Origin.y,
				Band = SpawnSiteBand.NearReference,
				Layer = SpawnLayer.Ground,
			};
			Assert.That(source.TryProject(query, out SpawnSite below), Is.True);
			query.ReferenceHeight += 7f;
			Assert.That(source.TryProject(query, out SpawnSite above), Is.True);
			Assert.That(above.Ground.y - below.Ground.y, Is.EqualTo(7f).Within(0.05f));
			Assert.That(Physics.Raycast(Origin + new Vector3(24f, 10f, 10f), Vector3.down, 60f), Is.False);
		}

		[Test]
		public void NavigationConnectsTwoRoofApproachesAndSteersAroundThePier()
		{
			Activate();
			AssertPath(new Vector3(-6f, 0f, -10f), new Vector3(-6f, 7f, 14f));
			AssertPath(new Vector3(13f, 0f, 42f), new Vector3(13f, 7f, 20f));
			NavMeshPath detour = AssertPath(new Vector3(3f, 0f, 11f), new Vector3(3f, 0f, 23f));
			Assert.That(detour.corners.Length, Is.GreaterThan(2));
			AssertPath(new Vector3(12f, 0f, -9f), new Vector3(36f, 0f, 20f));
		}

		[Test]
		public void RoofAndCentralPierBlockCombatUntilStageIsDisabled()
		{
			Activate();
			Assert.That(LayeredDungeonTerrain.BlocksBodies(Origin + new Vector3(-3f, 0f, 17f),
				Origin + new Vector3(-3f, 7f, 17f)), Is.True);
			Assert.That(LayeredDungeonTerrain.BlocksBodies(Origin + new Vector3(3f, 0f, 11f),
				Origin + new Vector3(3f, 0f, 23f)), Is.True);
			Assert.That(LayeredDungeonTerrain.BlocksBodies(Origin + new Vector3(-3f, 0f, 11f),
				Origin + new Vector3(-3f, 0f, 23f)), Is.False);
			Deactivate();
			Assert.That(LayeredDungeonTerrain.Active, Is.Null);
			Assert.That(NavMesh.SamplePosition(Origin, out _, 0.85f, NavMesh.AllAreas), Is.False);
		}

		[Test]
		public void TimetoKeepsTheFlatDungeonAndOffersTheDeveloperStage()
		{
			const string path = "Assets/_WitchMendokusai/Domain/NPC/Human/Timeto/NPC_7_티메토.asset";
			NPC timeto = AssetDatabase.LoadAssetAtPath<NPC>(path);
			Dungeon[] dungeons = timeto.PanelInfos.Where(panel => panel.Type == NPCPanelType.DungeonEntrance)
				.SelectMany(panel => panel.DataSOs).OfType<Dungeon>().ToArray();
			Dungeon layered = dungeons.Single(dungeon => dungeon.ID == 9018);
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
			var terrain = stageRoot.GetComponent<LayeredDungeonTerrain>();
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

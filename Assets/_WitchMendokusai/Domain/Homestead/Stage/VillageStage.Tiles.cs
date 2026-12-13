using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 길 바닥과 언덕. 놓인 칸이 바뀔 때마다 통째로 다시 지음 (마을 칸 수가 작음)
	public sealed partial class VillageStage
	{
		[Header("Tiles")]
		[Tooltip("언덕 한 단 높이 (m)")]
		[SerializeField] private float stepHeight = 0.6f;
		[Tooltip("길이 바닥에서 뜨는 높이. 바닥과 겹쳐 깜빡이지 않을 만큼")]
		[SerializeField] private float pathLift = 0.012f;
		[SerializeField] private float tileCornerRadius = 0.4f;
		[Tooltip("안쪽 모서리 채움. 0.5 보다 작으면 대각선으로 닿은 언덕 옆면에 틈이 생김")]
		[SerializeField] private float tileFilletRadius = 0.5f;
		[SerializeField] private int tileArcSteps = 6;
		[Tooltip("흙 질감 한 장이 덮는 길이 (m)")]
		[SerializeField] private float soilTile = 2f;
		[Tooltip("언덕 윗면 풀 색에 곱하는 값. 위에서 봐도 바닥과 갈리게 밝힘")]
		[SerializeField] private Color stepTopTint = new(1.14f, 1.12f, 1.0f);
		[Tooltip("언덕 윗면에서 옆면으로 흘러내리는 풀 자락 길이 (m)")]
		[SerializeField] private float fringeDepth = 0.11f;
		[Tooltip("풀 자락이 옆면 밖으로 나오는 길이 (m)")]
		[SerializeField] private float fringeOverhang = 0.05f;

		private readonly List<Mesh> tileMeshes = new();
		private GameObject tileRoot;
		private int liftedTileUid;

		private float LevelAt(int x, int z) => Sim.IsRaised(x, z) ? stepHeight : 0f;

		private void RefreshTiles(HashSet<(int X, int Z)> paths, HashSet<(int X, int Z)> steps)
		{
			ClearTiles();
			tileRoot = new GameObject("VillageTiles");
			tileRoot.transform.SetParent(outdoor, false);
			VillageTileMesh builder = new(tileCornerRadius, tileFilletRadius, tileArcSteps);

			HashSet<(int X, int Z)> low = new(paths);
			low.ExceptWith(steps);
			HashSet<(int X, int Z)> high = new(paths);
			high.IntersectWith(steps);
			if (low.Count > 0)
				AddTile("Path", builder.Build(low, pathLift, 0f, soilTile, "VillagePath"), Art.TileSoil);
			if (high.Count > 0)
				AddTile("PathOnStep", builder.Build(high, stepHeight + pathLift, 0f, soilTile, "VillagePathHigh"), Art.TileSoil);
			if (steps.Count == 0)
				return;

			// 윗면은 바닥과 같은 칠 (같은 재질과 칠 값), 옆면은 흙벽
			MeshRenderer floor = ground.FloorRenderer;
			MeshRenderer top = AddTile("StepTop", builder.Build(steps, stepHeight, 0f, soilTile, "VillageStepTop"), floor.sharedMaterial);
			MaterialPropertyBlock paint = new();
			floor.GetPropertyBlock(paint);
			paint.SetColor("_GrassTint", floor.sharedMaterial.GetColor("_GrassTint") * stepTopTint);
			top.SetPropertyBlock(paint);
			MeshRenderer fringe = AddTile("StepFringe", builder.BuildFringe(steps, stepHeight, fringeDepth, fringeOverhang, soilTile, "VillageStepFringe"), floor.sharedMaterial);
			fringe.SetPropertyBlock(paint);
			MeshRenderer sides = AddTile("StepSides", builder.Build(steps, stepHeight, stepHeight, soilTile, "VillageStepSides"), Art.TileCliff);
			sides.shadowCastingMode = ShadowCastingMode.On;
			foreach ((int X, int Z) cell in steps)
			{
				BoxCollider box = tileRoot.AddComponent<BoxCollider>();
				box.center = new Vector3(cell.X + 0.5f, stepHeight * 0.5f, cell.Z + 0.5f);
				box.size = new Vector3(1f, stepHeight, 1f);
			}
		}

		private MeshRenderer AddTile(string tileName, Mesh mesh, Material material)
		{
			tileMeshes.Add(mesh);
			GameObject body = new(tileName);
			body.transform.SetParent(tileRoot.transform, false);
			body.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer view = body.AddComponent<MeshRenderer>();
			view.sharedMaterial = material;
			view.shadowCastingMode = ShadowCastingMode.Off;
			return view;
		}

		private void ClearTiles()
		{
			if (tileRoot != null)
				Destroy(tileRoot);
			tileRoot = null;
			foreach (Mesh mesh in tileMeshes)
				Destroy(mesh);
			tileMeshes.Clear();
		}
	}
}

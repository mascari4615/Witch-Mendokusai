using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 언덕 메시와 바닥 마스크 (길, 디딤돌, 그늘). 놓인 것이 바뀔 때마다 통째로 다시 지음 (마을 칸 수가 작음)
	public sealed partial class VillageStage
	{
		[Header("Tiles")]
		[Tooltip("언덕 한 단 높이 (m)")]
		[SerializeField] private float stepHeight = 0.6f;
		[SerializeField] private float tileCornerRadius = 0.4f;
		[Tooltip("안쪽 모서리 채움. 0.5 보다 작으면 대각선으로 닿은 언덕 옆면에 틈이 생김")]
		[SerializeField] private float tileFilletRadius = 0.5f;
		[SerializeField] private int tileArcSteps = 6;
		[Tooltip("흙 질감 한 장이 덮는 길이 (m)")]
		[SerializeField] private float soilTile = 2f;
		[Tooltip("언덕 윗면 풀 색에 곱하는 값. 위에서 봐도 바닥과 갈리게 밝힘")]
		[SerializeField] private Color stepTopTint = new(1.07f, 1.06f, 1.0f);
		[Tooltip("언덕 가장자리에 늘어지는 잎 길이 (m)")]
		[SerializeField] private float fringeDepth = 0.1f;
		[Tooltip("잎이 옆면 밖으로 나오는 길이 (m)")]
		[SerializeField] private float fringeOverhang = 0.05f;
		[Tooltip("아래 겹 잎 색에 곱하는 값. 윗 겹 그늘처럼 보이게 어둡게")]
		[SerializeField] private Color fringeShadeTint = new(0.8f, 0.86f, 0.72f);

		[Header("Ground mask")]
		[Tooltip("마스크 1m 당 화소 수")]
		[SerializeField] private int maskDensity = 16;
		[Tooltip("마을 밖으로 마스크를 더 까는 폭 (m)")]
		[SerializeField] private float maskMargin = 4f;
		[Tooltip("언덕 밑 그늘이 퍼지는 거리 (m)")]
		[SerializeField] private float stepShadeReach = 0.55f;
		[Tooltip("건물과 소품 밑동 그늘이 퍼지는 거리 (m)")]
		[SerializeField] private float contactReach = 0.45f;
		[Tooltip("언덕 옆면 아래쪽 색에 곱하는 값. 1 이면 위아래 같음")]
		[SerializeField, Range(0f, 1f)] private float cliffFootShade = 0.86f;
		[Tooltip("언덕 밑에서 위로 자라는 풀 뭉치 높이 (m). 0 이면 없음")]
		[SerializeField] private float cliffGrassHeight = 0.1f;
		[Tooltip("밑동 풀을 비우는 정도. 0 이면 빈틈없이")]
		[SerializeField, Range(0f, 1f)] private float cliffGrassGap = 0.48f;

		private VillageGroundMask groundMask;
		// 언덕 윗면과 잎이 읽는 장. 아랫길이 벽을 타고 올라와 비치지 않게 언덕 위 것만 담음
		private VillageGroundMask stepMask;
		// 게임 시간이 흐를 때마다 자리 모습을 다시 맞추므로, 길이나 모델이 바뀐 때만 다시 구움
		private bool isGroundMaskDirty;
		private readonly HashSet<(int X, int Z)> pathCells = new();
		private readonly HashSet<(int X, int Z)> stoneCells = new();
		private readonly HashSet<(int X, int Z)> stepCells = new();

		private readonly List<Mesh> tileMeshes = new();
		private GameObject tileRoot;
		private int liftedTileUid;

		private float LevelAt(int x, int z) => Sim.IsRaised(x, z) ? stepHeight : 0f;

		private void RefreshTiles(HashSet<(int X, int Z)> paths, HashSet<(int X, int Z)> stones, HashSet<(int X, int Z)> steps)
		{
			pathCells.Clear();
			pathCells.UnionWith(paths);
			stoneCells.Clear();
			stoneCells.UnionWith(stones);
			stepCells.Clear();
			stepCells.UnionWith(steps);
			isGroundMaskDirty = true;
			EnsureGroundMasks();
			ClearTiles();
			tileRoot = new GameObject("VillageTiles");
			tileRoot.transform.SetParent(outdoor, false);
			if (steps.Count == 0)
				return;
			VillageTileMesh builder = new(tileCornerRadius, tileFilletRadius, tileArcSteps);

			// 윗면은 바닥과 같은 칠 (같은 재질과 칠 값), 옆면은 흙벽
			MeshRenderer floor = ground.FloorRenderer;
			MeshRenderer top = AddTile("StepTop", builder.Build(steps, stepHeight, 0f, soilTile, "VillageStepTop"), floor.sharedMaterial);
			MaterialPropertyBlock paint = new();
			floor.GetPropertyBlock(paint);
			paint.SetColor("_GrassTint", floor.sharedMaterial.GetColor("_GrassTint") * stepTopTint);
			// 언덕 밑 그늘은 윗면에 비치지 않게
			paint.SetFloat("_StepContact", 0f);
			paint.SetFloat("_PaintRoadOn", 0f);
			paint.SetTexture("_WMGroundMask", stepMask.Texture);
			top.SetPropertyBlock(paint);
			// 늘어진 잎에는 위에서 찍는 길, 디딤돌, 꽃 덧칠이 늘어나 보이므로 풀만
			paint.SetFloat("_MaskOn", 0f);
			paint.SetFloat("_AccentOn", 0f);
			MeshRenderer fringe = AddTile("StepFringe", builder.BuildFringe(steps, stepHeight, fringeDepth, fringeOverhang, 0.5f, soilTile, "VillageStepFringe"), floor.sharedMaterial);
			fringe.SetPropertyBlock(paint);
			// 아래 겹은 윗 겹 안쪽에서 더 낮고 어둡게, 반 칸 어긋나게
			MeshRenderer shade = AddTile("StepFringeShade", builder.BuildFringe(steps, stepHeight - 0.07f, fringeDepth * 1.25f, fringeOverhang * 0.2f, 0f, soilTile, "VillageStepFringeShade", stepHeight), floor.sharedMaterial);
			paint.SetColor("_GrassTint", floor.sharedMaterial.GetColor("_GrassTint") * fringeShadeTint);
			shade.SetPropertyBlock(paint);
			if (cliffGrassHeight > 0f)
			{
				MeshRenderer foot = AddTile("StepFootGrass", builder.BuildFringe(steps, 0f, -cliffGrassHeight, fringeOverhang, 0.25f, soilTile, "VillageStepFootGrass", gap: cliffGrassGap), floor.sharedMaterial);
				floor.GetPropertyBlock(paint);
				paint.SetFloat("_MaskOn", 0f);
				paint.SetFloat("_AccentOn", 0f);
				paint.SetFloat("_PaintRoadOn", 0f);
				foot.SetPropertyBlock(paint);
			}
			MeshRenderer sides = AddTile("StepSides", builder.Build(steps, stepHeight, stepHeight, soilTile, "VillageStepSides", cliffFootShade), Art.TileCliff);
			sides.shadowCastingMode = ShadowCastingMode.On;
			foreach ((int X, int Z) cell in steps)
			{
				BoxCollider box = tileRoot.AddComponent<BoxCollider>();
				box.center = new Vector3(cell.X + 0.5f, stepHeight * 0.5f, cell.Z + 0.5f);
				box.size = new Vector3(1f, stepHeight, 1f);
			}
		}

		private void EnsureGroundMasks()
		{
			if (groundMask != null)
				return;
			VillageAreaDef area = Catalog.VillageArea;
			Rect covered = new(area.X - maskMargin, area.Z - maskMargin, area.Width + maskMargin * 2f, area.Depth + maskMargin * 2f);
			groundMask = new VillageGroundMask(covered, maskDensity);
			stepMask = new VillageGroundMask(covered, maskDensity);
		}

		// 바닥 마스크를 다시 구움. 밑동 그늘은 세워진 모델의 막는 상자에서
		private void RefreshGroundMask()
		{
			isGroundMaskDirty = false;
			EnsureGroundMasks();
			PaintMask(groundMask, false);
			groundMask.PaintStepShade(stepCells, tileCornerRadius, tileFilletRadius, stepShadeReach);
			groundMask.Upload();
			groundMask.Publish();
			PaintMask(stepMask, true);
			stepMask.Upload();
		}

		// isOnStep 이면 언덕 위의 길, 돌, 물건만
		private void PaintMask(VillageGroundMask mask, bool isOnStep)
		{
			mask.Clear();
			HashSet<(int X, int Z)> paths = new(pathCells);
			HashSet<(int X, int Z)> stones = new(stoneCells);
			if (isOnStep)
			{
				paths.IntersectWith(stepCells);
				stones.IntersectWith(stepCells);
			}
			else
			{
				paths.ExceptWith(stepCells);
				stones.ExceptWith(stepCells);
			}
			mask.PaintPaths(paths, isOnStep ? System.Array.Empty<(int X, int Z)>() : stepCells, tileCornerRadius, tileFilletRadius);
			mask.PaintStones(stones);
			foreach ((string _, GameObject body) in decorBodies.Values)
				PaintContact(mask, body, isOnStep);
			foreach ((string _, GameObject body) in siteBodies.Values)
				PaintContact(mask, body, isOnStep);
		}

		private void PaintContact(VillageGroundMask mask, GameObject body, bool isOnStep)
		{
			if (body.activeSelf == false)
				return;
			foreach (BoxCollider box in body.GetComponents<BoxCollider>())
			{
				Vector3 center = outdoor.InverseTransformPoint(body.transform.TransformPoint(box.center));
				Vector3 size = body.transform.localRotation * Vector3.Scale(box.size, body.transform.localScale);
				float level = LevelAt(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.z));
				// 처마처럼 떠 있는 상자는 바닥을 누르지 않음
				if (level > 0f != isOnStep || center.y - Mathf.Abs(size.y) * 0.5f > level + 0.3f)
					continue;
				Vector2 half = new(Mathf.Abs(size.x) * 0.5f, Mathf.Abs(size.z) * 0.5f);
				mask.PaintContact(new Rect(new Vector2(center.x, center.z) - half, half * 2f), contactReach);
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

		private void OnDestroy()
		{
			groundMask?.Dispose();
			stepMask?.Dispose();
			ClearTiles();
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

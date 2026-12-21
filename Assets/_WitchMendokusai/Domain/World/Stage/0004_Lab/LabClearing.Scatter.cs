using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 빈터 바닥 흩뿌림: 풀잎 (정점 색), 꽃 무리, 고사리. 재질과 생성 방식은 숲 바닥 (ForestFloor.Scatter) 과 같음
	// 풀잎 메시와 판 묶음은 ForestFloor 의 GrassCell, CardBatch 를 그대로 씀. 다른 점은 자리 판정. 숲은 길 하나를 따라가고, 여기는 빈터 제어 텍스처, 흙길, 홀 바닥을 피함
	public partial class LabClearing
	{
		private const int FLOWER_KIND_COUNT = 4;
		// 칸 번호에 곱해 칸마다 다른 난수 씨앗을 만드는 소수
		private const int GRASS_CELL_SEED_STEP = 7919;

		[Header("Scatter")]
		[SerializeField] private TitleTerrain terrain;
		[SerializeField] private Rect scatterArea = new(-48f, -50f, 96f, 104f);
		[Tooltip("홀 바닥에서 이 거리 (m) 안쪽은 비움")]
		[SerializeField] private float hallMargin = 0.4f;
		[Tooltip("포털 (스테이지 안 Portal 컴포넌트) 둘레 이 반경 (m) 안은 풀, 꽃, 고사리를 비움. 바닥 빛 원판이 보이게")]
		[SerializeField] private float portalClearRadius = 1.5f;
		[Tooltip("비운 원 바깥에서 풀이 점점 차오르는 폭 (m)")]
		[SerializeField] private float portalClearFeather = 0.6f;

		[Header("Grass")]
		[SerializeField] private Material grassMaterial;
		[SerializeField] private int grassSeed = 5;
		[SerializeField] private int grassAttempts = 3200000;
		[Tooltip("풀을 묶는 칸 한 변 (m). 칸 단위로 화면 밖 컬링과 거리 LOD 가 걸리므로 작을수록 덜 그림")]
		[SerializeField] private float grassCellSize = 8f;
		[Tooltip("풀잎을 세 묶음으로 나누는 비율 (먼 데서도 남는 묶음, 중간까지 남는 묶음). 나머지는 가까이서만")]
		[SerializeField] private Vector2 grassLodShares = new(0.2f, 0.3f);
		[Tooltip("LODGroup 화면 높이 문턱: 전부, 둘째 묶음까지, 첫 묶음만. 그 아래는 안 그림. 잎 수는 그대로고 먼 칸만 덜 그림 (사용자 2026-11-30 폰 프레임)")]
		[SerializeField] private Vector3 grassLodScreenHeights = new(0.5f, 0.25f, 0.08f);
		[SerializeField] private float grassPathCull = 1.5f;
		[SerializeField] private float grassEarthCull = 0.5f;
		[SerializeField] private float grassClumpScale = 0.12f;
		[SerializeField] private float grassHueScale = 0.04f;
		[Tooltip("빈터 안 풀 키 배율. 숲 쪽은 1")]
		[SerializeField] private float grassClearingHeight = 0.7f;
		[SerializeField] private float grassSink = 0.03f;
		[SerializeField] private Vector2 grassHeightRange = new(0.5f, 0.92f);
		[SerializeField] private Vector2 grassWidthRange = new(0.04f, 0.08f);
		[SerializeField] private Vector2 grassBendRange = new(0.5f, 0.85f);
		[SerializeField] private float grassLeanJitter = 0.5f;
		[SerializeField] private Vector2 grassWind = new(0.32f, 0.2f);
		[SerializeField] private Vector2 grassShadeRange = new(0.5f, 1.05f);
		[SerializeField, Range(0f, 1f)] private float grassFlowerChance = 0.012f;
		[SerializeField] private Color32 grassRootA = new(0x1f, 0x58, 0x0c, 0xff);
		[SerializeField] private Color32 grassRootB = new(0x2a, 0x6a, 0x10, 0xff);
		[SerializeField] private Color32 grassTipA = new(0x8f, 0xd2, 0x2c, 0xff);
		[SerializeField] private Color32 grassTipB = new(0xb9, 0xe2, 0x4c, 0xff);
		[SerializeField] private Color32 grassDryRoot = new(0x7f, 0x9a, 0x3e, 0xff);
		[SerializeField] private Color32 grassDryTip = new(0xb9, 0xc4, 0x6a, 0xff);
		[SerializeField] private Color32[] grassFlowerColors =
		{
			new(0xff, 0xff, 0xff, 0xff), new(0xff, 0xd2, 0x1f, 0xff), new(0xff, 0xd2, 0x1f, 0xff), new(0xff, 0xc8, 0xda, 0xff)
		};

		[Header("Flowers")]
		[Tooltip("흰, 노랑, 분홍, 하늘 순서 4개")]
		[SerializeField] private Material[] flowerMaterials = new Material[FLOWER_KIND_COUNT];
		[SerializeField] private int flowerSeed = 31;
		[SerializeField] private int flowerPatches = 160;
		[SerializeField, Range(0f, 1f)] private float flowerYellowChance = 0.45f;
		[SerializeField] private Vector2 flowerPatchRadius = new(0.8f, 2.4f);
		[SerializeField] private Vector2Int flowerPatchCount = new(40, 130);
		[SerializeField] private Vector2 flowerSize = new(0.2f, 0.32f);
		[SerializeField] private float flowerLift = 0.3f;
		[SerializeField] private float flowerPathMargin = 2.2f;
		[Tooltip("꽃 무리 중심이 놓이는 빈터 경계 거리 (m) 범위. 빈터 안 가장자리와 숲 초입")]
		[SerializeField] private Vector2 flowerEdgeRange = new(-12f, 3f);

		[Header("Ferns")]
		[SerializeField] private Material fernMaterial;
		[SerializeField] private int fernSeed = 77;
		[SerializeField] private int fernPatches = 220;
		[Tooltip("고사리 무리 중심이 놓이는 빈터 경계 거리 (m) 범위. 숲 초입과 나무 아래")]
		[SerializeField] private Vector2 fernEdgeRange = new(-1.5f, 14f);
		[SerializeField] private Vector2Int fernPatchCount = new(3, 9);
		[SerializeField] private float fernPatchSpread = 2.2f;
		[SerializeField] private Vector2 fernSize = new(0.45f, 0.85f);

		private readonly List<Object> generated = new();
		private readonly List<Vector2> portalPoints = new();

		private float GroundHeight(float x, float z) => terrain.HeightAt(x, z);

		private bool IsBlocked(float x, float z, float pathMargin)
			=> DistanceToHall(x, z) < hallMargin || DistanceToPath(x, z) < pathMargin || DistanceToPortal(x, z) < portalClearRadius;

		// 포털 자리를 이 컴포넌트 기준 xz 로 모음. 포털은 스테이지 프리팹의 다른 자식이라 부모 아래를 찾음
		private void CollectPortals()
		{
			portalPoints.Clear();
			Transform stageRoot = transform.parent != null ? transform.parent : transform;
			foreach (Portal portal in stageRoot.GetComponentsInChildren<Portal>(true))
			{
				Vector3 local = transform.InverseTransformPoint(portal.transform.position);
				portalPoints.Add(new Vector2(local.x, local.z));
			}
		}

		private float DistanceToPortal(float x, float z)
		{
			float nearest = float.MaxValue;
			foreach (Vector2 point in portalPoints)
				nearest = Mathf.Min(nearest, Vector2.Distance(point, new Vector2(x, z)));
			return nearest;
		}

		private static float Range01(System.Random random, Vector2 range) => Mathf.Lerp(range.x, range.y, (float)random.NextDouble());

		private static Color32 Shaded(Color32 color, float shade)
			=> new((byte)Mathf.Min(255f, color.r * shade), (byte)Mathf.Min(255f, color.g * shade), (byte)Mathf.Min(255f, color.b * shade), color.a);

		// 엔진 물체를 만지지 않아 작업 스레드에서도 부름. 바닥 칠 (controlPixels) 과 포털 자리가 먼저 있어야 함
		private ForestFloor.GrassCell[,] ComputeGrass()
		{
			int columns = Mathf.CeilToInt(scatterArea.width / grassCellSize);
			int rows = Mathf.CeilToInt(scatterArea.height / grassCellSize);
			// 칸마다 잎을 세 묶음으로 나눔. 겹치는 사본 없이 가까우면 셋, 멀면 하나만 그림
			ForestFloor.GrassCell[,] cells = new ForestFloor.GrassCell[columns * rows, GRASS_LOD_COUNT];
			// 칸마다 난수 씨앗이 따로라 칸끼리 서로 안 기다리고 나눠 계산. 씨앗이 고정이라 매번 같은 풀밭
			// 뽑은 결과를 모으는 목록은 작업마다 하나를 재사용. 칸마다 새로 키우면 버린 배열 때문에 GC 가 자주 돌아 스레드가 다 같이 멈춤
			Parallel.For(0, columns * rows, CreateGrassBuffers, (cellIndex, _, buffers) =>
			{
				ScatterGrassCell(cellIndex, columns, buffers);
				for (int tier = 0; tier < GRASS_LOD_COUNT; tier++)
					cells[cellIndex, tier] = CreateGrassMeshData(buffers[tier]);
				return buffers;
			}, _ => { });
			return cells;
		}

		private static List<GrassSeed>[] CreateGrassBuffers()
		{
			List<GrassSeed>[] buffers = new List<GrassSeed>[GRASS_LOD_COUNT];
			for (int tier = 0; tier < GRASS_LOD_COUNT; tier++)
				buffers[tier] = new List<GrassSeed>();
			return buffers;
		}

		// 작업 스레드에서 부름. 잎 수를 알고 만들어 배열을 한 번만 잡음
		private ForestFloor.GrassCell CreateGrassMeshData(List<GrassSeed> seeds)
		{
			ForestFloor.GrassCell cell = new(seeds.Count);
			foreach (GrassSeed seed in seeds)
				AddBlade(cell, seed);
			return cell;
		}

		// 작업 스레드에서 부름. 칸 하나의 잎 자리를 뽑아 묶음 셋에 담음
		private void ScatterGrassCell(int cellIndex, int columns, List<GrassSeed>[] buffers)
		{
			foreach (List<GrassSeed> buffer in buffers)
				buffer.Clear();
			float xMin = scatterArea.xMin + cellIndex % columns * grassCellSize;
			float zMin = scatterArea.yMin + cellIndex / columns * grassCellSize;
			float width = Mathf.Min(grassCellSize, scatterArea.xMax - xMin);
			float depth = Mathf.Min(grassCellSize, scatterArea.yMax - zMin);
			// 후보 수는 칸 넓이만큼. 합치면 거의 grassAttempts (칸마다 반올림)
			int attempts = Mathf.RoundToInt(grassAttempts * (width * depth / (scatterArea.width * scatterArea.height)));
			System.Random random = new(grassSeed + cellIndex * GRASS_CELL_SEED_STEP);
			for (int attempt = 0; attempt < attempts; attempt++)
			{
				float x = xMin + (float)random.NextDouble() * width;
				float z = zMin + (float)random.NextDouble() * depth;
				if (DistanceToHall(x, z) < hallMargin)
					continue;
				float portalGap = (DistanceToPortal(x, z) - portalClearRadius) / Mathf.Max(portalClearFeather, 0.01f);
				if (portalGap < 1f && (float)random.NextDouble() > portalGap)
					continue;
				Color32 control = ControlAt(x, z);
				float path = control.b / 255f;
				float earth = control.g / 255f;
				if ((float)random.NextDouble() < path * grassPathCull + earth * grassEarthCull)
					continue;
				float clump = ForestFloor.Fractal(x * grassClumpScale, z * grassClumpScale, grassSeed + 76, 3);
				if ((float)random.NextDouble() > clump * 1.1f + 0.1f)
					continue;
				// 뽑는 순서가 곧 배치. 초기화 줄을 바꾸면 풀 모양이 달라짐
				GrassSeed seed = new()
				{
					X = x,
					Z = z,
					Earth = earth,
					Clump = clump,
					Height = Range01(random, grassHeightRange),
					Width = Range01(random, grassWidthRange),
					Angle = (float)random.NextDouble() * Mathf.PI * 2f,
					Bend = Range01(random, grassBendRange),
					LeanX = (float)random.NextDouble(),
					LeanZ = (float)random.NextDouble(),
					IsFlower = random.NextDouble() < grassFlowerChance && earth < 0.4f
				};
				if (seed.IsFlower)
					seed.FlowerColor = grassFlowerColors[random.Next(grassFlowerColors.Length)];
				buffers[GrassTier(random)].Add(seed);
			}
		}

		// 잎 하나의 난수 결과. 지형 높이, 색, 꼭짓점은 AddBlade 가 계산
		private struct GrassSeed
		{
			public float X;
			public float Z;
			public float Earth;
			public float Clump;
			public float Height;
			public float Width;
			public float Angle;
			public float Bend;
			public float LeanX;
			public float LeanZ;
			public bool IsFlower;
			public Color32 FlowerColor;
		}

		// 작업 스레드에서 부름. 엔진 물체를 만지지 않고 값 계산만
		private void AddBlade(ForestFloor.GrassCell cell, in GrassSeed seed)
		{
			float x = seed.X;
			float z = seed.Z;
			float earth = seed.Earth;
			float hue = ForestFloor.Fractal(x * grassHueScale, z * grassHueScale, grassSeed + 78, 2);
			float inClearing = Mathf.Clamp01(-EdgeDistance(x, z) / 4f);
			float height = seed.Height * (0.55f + seed.Clump * 0.8f) * (1f - earth * 0.45f) * Mathf.Lerp(1f, grassClearingHeight, inClearing);
			Vector3 side = new Vector3(Mathf.Cos(seed.Angle), 0f, Mathf.Sin(seed.Angle)) * seed.Width;
			Vector3 lean = new Vector3(grassWind.x + (seed.LeanX - 0.5f) * grassLeanJitter, 0f, grassWind.y + (seed.LeanZ - 0.5f) * grassLeanJitter) * height * seed.Bend;
			Vector3 basePoint = new(x, GroundHeight(x, z) - grassSink, z);
			Color32 root = Color32.Lerp(Color32.Lerp(grassRootA, grassRootB, hue), grassDryRoot, earth);
			Color32 tip = seed.IsFlower ? seed.FlowerColor : Color32.Lerp(Color32.Lerp(grassTipA, grassTipB, hue), grassDryTip, earth * 0.7f);
			float shade = Mathf.Lerp(grassShadeRange.x, grassShadeRange.y, Mathf.Clamp01(seed.Clump * 1.4f - 0.2f));
			root = Shaded(root, shade);
			if (seed.IsFlower == false)
				tip = Shaded(tip, shade);
			Color32 middle = Color32.Lerp(root, tip, 0.55f);
			root.a = 0;
			middle.a = 140;
			tip.a = 255;
			cell.AddBlade(basePoint, side, lean, height, seed.IsFlower, root, middle, tip);
		}

		private const int GRASS_LOD_COUNT = 3;

		// 묶음 0 은 멀리서도, 1 은 중간까지, 2 는 가까이서만 그림
		private int GrassTier(System.Random random)
		{
			double roll = random.NextDouble();
			if (roll < grassLodShares.x)
				return 0;
			return roll < grassLodShares.x + grassLodShares.y ? 1 : 2;
		}

		// 칸 하나에 LODGroup 하나와 묶음 렌더러 셋. LOD 단계 k 는 묶음 0..(2-k) 를 그림
		private void AddGrassCell(int cellIndex, ForestFloor.GrassCell[,] cells)
		{
			MeshRenderer[] tierRenderers = new MeshRenderer[GRASS_LOD_COUNT];
			bool isEmpty = true;
			for (int tier = 0; tier < GRASS_LOD_COUNT; tier++)
			{
				if (cells[cellIndex, tier].IsEmpty)
					continue;
				isEmpty = false;
				tierRenderers[tier] = AddChildMesh($"Grass {cellIndex}.{tier}", cells[cellIndex, tier].ToMesh($"LabGrass{cellIndex}.{tier}"), grassMaterial);
			}
			if (isEmpty)
				return;

			GameObject cell = new("Grass " + cellIndex);
			cell.transform.SetParent(transform, false);
			for (int tier = 0; tier < GRASS_LOD_COUNT; tier++)
				if (tierRenderers[tier] != null)
					tierRenderers[tier].transform.SetParent(cell.transform, false);

			LOD[] lods = new LOD[GRASS_LOD_COUNT];
			for (int level = 0; level < GRASS_LOD_COUNT; level++)
			{
				List<Renderer> shown = new();
				for (int tier = 0; tier < GRASS_LOD_COUNT - level; tier++)
					if (tierRenderers[tier] != null)
						shown.Add(tierRenderers[tier]);
				lods[level] = new LOD(grassLodScreenHeights[level], shown.ToArray());
			}
			LODGroup lodGroup = cell.AddComponent<LODGroup>();
			lodGroup.SetLODs(lods);
			lodGroup.RecalculateBounds();
		}

		private void BuildFlowers()
		{
			System.Random random = new(flowerSeed);
			ForestFloor.CardBatch[] batches = new ForestFloor.CardBatch[FLOWER_KIND_COUNT];
			for (int i = 0; i < FLOWER_KIND_COUNT; i++)
				batches[i] = new ForestFloor.CardBatch();
			for (int patch = 0; patch < flowerPatches; patch++)
			{
				float centerX = scatterArea.xMin + (float)random.NextDouble() * scatterArea.width;
				float centerZ = scatterArea.yMin + (float)random.NextDouble() * scatterArea.height;
				float edge = EdgeDistance(centerX, centerZ);
				if (edge < flowerEdgeRange.x || edge > flowerEdgeRange.y || IsBlocked(centerX, centerZ, flowerPathMargin + 1f))
					continue;
				int kind = random.NextDouble() < flowerYellowChance ? 1 : random.Next(FLOWER_KIND_COUNT);
				float radius = Range01(random, flowerPatchRadius);
				int count = random.Next(flowerPatchCount.x, flowerPatchCount.y);
				for (int k = 0; k < count; k++)
				{
					float angle = (float)random.NextDouble() * Mathf.PI * 2f;
					float distance = Mathf.Sqrt((float)random.NextDouble()) * radius;
					float x = centerX + Mathf.Cos(angle) * distance;
					float z = centerZ + Mathf.Sin(angle) * distance;
					if (IsBlocked(x, z, flowerPathMargin))
						continue;
					float size = Range01(random, flowerSize);
					Vector3 basePoint = new(x, GroundHeight(x, z) + flowerLift * 0.8f, z);
					for (int card = 0; card < 2; card++)
					{
						float cardAngle = (float)random.NextDouble() * Mathf.PI + card * Mathf.PI * 0.5f;
						Vector3 side = new Vector3(Mathf.Cos(cardAngle), 0f, Mathf.Sin(cardAngle)) * size * 0.5f;
						batches[kind].Add(basePoint, side, Vector3.up * (size * 1.3f + flowerLift * 0.2f));
					}
				}
			}
			for (int i = 0; i < FLOWER_KIND_COUNT; i++)
				AddChildMesh("Flowers " + i, batches[i].ToMesh("LabFlowers" + i), flowerMaterials[i]);
		}

		private void BuildFerns()
		{
			System.Random random = new(fernSeed);
			ForestFloor.CardBatch batch = new();
			for (int patch = 0; patch < fernPatches; patch++)
			{
				float centerX = scatterArea.xMin + (float)random.NextDouble() * scatterArea.width;
				float centerZ = scatterArea.yMin + (float)random.NextDouble() * scatterArea.height;
				float edge = EdgeDistance(centerX, centerZ);
				if (edge < fernEdgeRange.x || edge > fernEdgeRange.y || IsBlocked(centerX, centerZ, 3f))
					continue;
				int count = random.Next(fernPatchCount.x, fernPatchCount.y);
				for (int k = 0; k < count; k++)
				{
					float x = centerX + ((float)random.NextDouble() - 0.5f) * fernPatchSpread;
					float z = centerZ + ((float)random.NextDouble() - 0.5f) * fernPatchSpread;
					Vector3 basePoint = new(x, GroundHeight(x, z) - grassSink, z);
					float size = Range01(random, fernSize);
					for (int frond = 0; frond < 4; frond++)
					{
						float angle = frond * Mathf.PI * 0.5f + (float)random.NextDouble() * 0.6f;
						Vector3 direction = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
						Vector3 side = Vector3.Cross(direction, Vector3.up) * size * 0.45f;
						batch.Add(basePoint, side, (direction * 0.75f + Vector3.up * 0.75f) * size);
					}
				}
			}
			AddChildMesh("Ferns", batch.ToMesh("LabFerns"), fernMaterial);
		}

		private MeshRenderer AddChildMesh(string objectName, Mesh mesh, Material material)
		{
			generated.Add(mesh);
			GameObject child = new(objectName);
			child.transform.SetParent(transform, false);
			child.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer childRenderer = child.AddComponent<MeshRenderer>();
			childRenderer.sharedMaterial = material;
			childRenderer.shadowCastingMode = ShadowCastingMode.Off;
			return childRenderer;
		}
	}
}

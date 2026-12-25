using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 쿼드 한 장의 겉모습. 기본값은 그대로 그리기 (더하기, 안 깎임)
	public struct FxQuadLook
	{
		public Color Color;
		// 0 온전, 1 다 깎임
		public float Dissolve;
		public float Seed;
		// 0 더하기, 1 덮기
		public float Cover;
		public float Swirl;
		public float Turn;
		public float Distort;

		public static FxQuadLook Of(Color color, float cover = 0f, float dissolve = 0f, float seed = 0f) => new() { Color = color, Cover = cover, Dissolve = dissolve, Seed = seed };
	}

	// 같은 텍스처를 쓰는 이펙트 쿼드 묶음. 매 프레임 Begin, Add, Commit 으로 다시 채워 층마다 그리기 한 번
	// - 앞에 넣은 쿼드가 먼저 그려짐
	// - 바닥 묶음 (Ground) 은 쿼드 대신 투영 상자를 넣어 지형에 붙음. 수평으로 누운 것만 넣음
	public sealed class FxQuadBatch
	{
		private static readonly int MAIN_TEX_ID = Shader.PropertyToID("_MainTex");
		private static readonly int Z_TEST_ID = Shader.PropertyToID("_ZTest");
		private static readonly int NOISE_TEX_ID = Shader.PropertyToID("_NoiseTex");
		private static readonly int CULL_ID = Shader.PropertyToID("_Cull");
		private static readonly int BODY_COMP_ID = Shader.PropertyToID("_BodyComp");
		private static readonly int GROUND_PROJECTION_ID = Shader.PropertyToID("_GroundProjection");
		private const int BOX_CORNERS = 8;
		private static readonly Rect FULL = new(0f, 0f, 1f, 1f);
		private static readonly Bounds EVERYWHERE = new(Vector3.zero, Vector3.one * 4000f);

		private readonly Mesh mesh;
		private readonly Material material;
		private readonly GameObject target;
		private readonly List<Vector3> positions = new();
		private readonly List<Color> colors = new();
		private readonly List<Vector4> uvs = new();
		private readonly List<Vector4> looks = new();
		private readonly List<int> indices = new();
		// 바닥 묶음만 씀. 상자마다 중심과 반 높이, 반 변 둘, 텍스처 칸
		private readonly List<Vector4> boxCenters = new();
		private readonly List<Vector4> boxAxes = new();
		private readonly List<Vector4> boxCells = new();
		private readonly int[] boxTriangles;
		private readonly Vector3[] boxCorners;
		private readonly bool isGround;

		public Material Material => material;

		// onTop 이면 지형에 안 가려짐 (서 있는 판이 바닥에 잘리지 않게). order 는 스프라이트와 겹치는 차례
		public FxQuadBatch(string name, Transform root, Shader shader, Texture texture, Texture noise, int queue, bool onTop = false, int order = 0)
			: this(name, root, shader, texture, noise, queue, onTop, order, false)
		{
		}

		// 바닥에 눕는 그림 묶음. 깊이로 지형에 투영해 경사에서도 안 묻힘
		public static FxQuadBatch Ground(string name, Transform root, Shader shader, Texture texture, Texture noise, int queue, int order = 0) =>
			new(name, root, shader, texture, noise, queue, true, order, true);

		private FxQuadBatch(string name, Transform root, Shader shader, Texture texture, Texture noise, int queue, bool onTop, int order, bool isGround)
		{
			this.isGround = isGround;
			material = new Material(shader) { name = name, renderQueue = queue };
			material.SetTexture(MAIN_TEX_ID, texture);
			material.SetTexture(NOISE_TEX_ID, noise);
			if (onTop)
				material.SetFloat(Z_TEST_ID, (float)CompareFunction.Always);
			if (isGround)
			{
				material.SetFloat(GROUND_PROJECTION_ID, 1f);
				material.SetFloat(CULL_ID, (float)CullMode.Front);
				material.SetFloat(BODY_COMP_ID, (float)CompareFunction.NotEqual);
				boxCorners = GroundProjectionMesh.Box.vertices;
				boxTriangles = GroundProjectionMesh.Box.triangles;
			}
			mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
			mesh.MarkDynamic();
			target = UltimateFxStage.CreateMeshObject(name, root, mesh, material);
			target.GetComponent<Renderer>().sortingOrder = order;
		}

		public void Begin()
		{
			positions.Clear();
			colors.Clear();
			uvs.Clear();
			looks.Clear();
			boxCenters.Clear();
			boxAxes.Clear();
			boxCells.Clear();
			indices.Clear();
		}

		// center 를 가운데로, halfRight 와 halfUp 은 반 변
		// heightOffset 은 바닥 묶음만 씀. center 의 높이를 잰 자리와 center 의 수평 거리 (m). 멀수록 투영 높이를 키움
		public void Add(Vector3 center, Vector3 halfRight, Vector3 halfUp, in FxQuadLook look, float heightOffset = 0f) => Add(center, halfRight, halfUp, FULL, look, heightOffset);

		public void Add(Vector3 center, Vector3 halfRight, Vector3 halfUp, Rect uv, in FxQuadLook look, float heightOffset = 0f)
		{
			if (isGround)
			{
				AddBox(center, halfRight, halfUp, uv, look, heightOffset);
				return;
			}
			int first = positions.Count;
			positions.Add(center - halfRight - halfUp);
			positions.Add(center - halfRight + halfUp);
			positions.Add(center + halfRight + halfUp);
			positions.Add(center + halfRight - halfUp);
			uvs.Add(new Vector4(uv.xMin, uv.yMin, look.Dissolve, look.Seed));
			uvs.Add(new Vector4(uv.xMin, uv.yMax, look.Dissolve, look.Seed));
			uvs.Add(new Vector4(uv.xMax, uv.yMax, look.Dissolve, look.Seed));
			uvs.Add(new Vector4(uv.xMax, uv.yMin, look.Dissolve, look.Seed));
			Vector4 packed = new(look.Cover, look.Swirl, look.Turn, look.Distort);
			for (int i = 0; i < 4; i++)
			{
				colors.Add(look.Color);
				looks.Add(packed);
			}
			indices.Add(first);
			indices.Add(first + 1);
			indices.Add(first + 2);
			indices.Add(first);
			indices.Add(first + 2);
			indices.Add(first + 3);
		}

		// 투영 상자 하나. center 의 높이가 바닥 높이
		private void AddBox(Vector3 center, Vector3 halfRight, Vector3 halfUp, Rect uv, in FxQuadLook look, float heightOffset)
		{
			int first = positions.Count;
			float reach = heightOffset + Mathf.Max(halfRight.magnitude, halfUp.magnitude);
			float height = GroundProjectionHeight.For(reach);
			Vector4 boxCenter = new(center.x, center.y, center.z, height * 0.5f);
			Vector4 axes = new(halfRight.x, halfRight.z, halfUp.x, halfUp.z);
			Vector4 cell = new(uv.xMin, uv.yMin, uv.width, uv.height);
			Vector4 packed = new(look.Cover, look.Swirl, look.Turn, look.Distort);
			Vector4 erosion = new(0f, 0f, look.Dissolve, look.Seed);
			for (int i = 0; i < BOX_CORNERS; i++)
			{
				Vector3 corner = boxCorners[i];
				positions.Add(center + halfRight * (corner.x * 2f) + halfUp * (corner.z * 2f) + Vector3.up * (corner.y * height));
				colors.Add(look.Color);
				uvs.Add(erosion);
				looks.Add(packed);
				boxCenters.Add(boxCenter);
				boxAxes.Add(axes);
				boxCells.Add(cell);
			}
			// 가로와 세로가 뒤집힌 쌍이면 면 방향도 뒤집힘. 늘 바깥을 보게 되돌림
			bool isMirrored = Vector3.Cross(halfUp, halfRight).y < 0f;
			for (int i = 0; i < boxTriangles.Length; i += 3)
			{
				indices.Add(first + boxTriangles[i]);
				indices.Add(first + boxTriangles[isMirrored ? i + 2 : i + 1]);
				indices.Add(first + boxTriangles[isMirrored ? i + 1 : i + 2]);
			}
		}

		// 시작과 끝을 잇는 띠. 카메라를 향해 폭을 폄. uv.x 는 시작에서 끝
		public void AddStrip(Vector3 from, Vector3 to, float width, Vector3 viewForward, Rect uv, in FxQuadLook look)
		{
			Vector3 half = (to - from) * 0.5f;
			Add(from + half, half, Side(half, viewForward) * (width * 0.5f), uv, look);
		}

		// 진행 방향에 직각이고 화면에서 위쪽을 보는 축
		public static Vector3 Side(Vector3 along, Vector3 viewForward)
		{
			Vector3 side = Vector3.Cross(viewForward, along).normalized;
			return side.y < 0f ? -side : side;
		}

		// 플립북 칸. 왼쪽 위부터
		public static Rect Cell(int index, int columns, int rows)
		{
			float width = 1f / columns;
			float height = 1f / rows;
			return new Rect(index % columns * width, 1f - (index / columns + 1) * height, width, height);
		}

		public void Commit()
		{
			mesh.Clear(true);
			target.SetActive(positions.Count > 0);
			if (positions.Count == 0)
				return;
			mesh.SetVertices(positions);
			mesh.SetColors(colors);
			mesh.SetUVs(0, uvs);
			mesh.SetUVs(1, looks);
			if (isGround)
			{
				mesh.SetUVs(2, boxCenters);
				mesh.SetUVs(3, boxAxes);
				mesh.SetUVs(4, boxCells);
			}
			mesh.SetTriangles(indices, 0, false);
			mesh.bounds = EVERYWHERE;
		}

		public void Clear()
		{
			Begin();
			Commit();
		}

		public void Destroy()
		{
			Object.Destroy(mesh);
			Object.Destroy(material);
		}
	}
}

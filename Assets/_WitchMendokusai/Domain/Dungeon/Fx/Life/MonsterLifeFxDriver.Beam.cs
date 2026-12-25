using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 등장 빛기둥
	// - 기둥: 위가 열린 원기둥 옆면 (WM/SpawnBeam). 땅에서 위로 자라며 밝은 띠가 올라가 높이 (Y 축) 를 읽게 함
	public partial class MonsterLifeFxDriver
	{
		private const string BEAM_KEY = "MonsterSpawnBeam";
		private const int BEAM_SEGMENTS = 24;

		private static readonly int BEAM_COLOR_ID = Shader.PropertyToID("_Color");
		private static readonly int BEAM_SHAPE_ID = Shader.PropertyToID("_Shape");

		private struct Beam
		{
			public GameObject Object;
			public MeshRenderer Renderer;
			public MonsterSpawnStyle Style;
			public Vector3 Ground;
			public float Elapsed;
			public float Radius;
			public float Height;
		}

		private readonly List<Beam> beams = new();
		private System.Func<GameObject> createBeamObject;
		private Mesh beamMesh;

		public int BeamCount => beams.Count;

		/// <summary> 등장 빛기둥 하나 추가. 상한을 넘었거나 재질이 비었으면 아무 일 없음 </summary>
		public void AddBeam(Vector3 groundPosition, MonsterSpawnStyle style, float sizeMultiplier)
		{
			if (style.BeamMaterial == null || beams.Count >= style.MaxBeams)
				return;

			createBeamObject ??= CreateBeamObject;
			GameObject rented = runner.Rent(BEAM_KEY, createBeamObject);
			MeshRenderer meshRenderer = rented.GetComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = style.BeamMaterial;

			Beam beam = new()
			{
				Object = rented,
				Renderer = meshRenderer,
				Style = style,
				Ground = groundPosition,
				Elapsed = 0f,
				Radius = style.BeamRadius * sizeMultiplier,
				Height = style.BeamHeight * Mathf.Max(1f, sizeMultiplier),
			};
			beams.Add(beam);
			ApplyBeam(beam);
		}

		private void UpdateBeams(float deltaTime)
		{
			for (int i = beams.Count - 1; i >= 0; i--)
			{
				Beam beam = beams[i];
				beam.Elapsed += deltaTime;
				if (beam.Elapsed >= beam.Style.BeamSeconds)
				{
					runner.Return(BEAM_KEY, beam.Object);
					int last = beams.Count - 1;
					beams[i] = beams[last];
					beams.RemoveAt(last);
					continue;
				}
				beams[i] = beam;
				ApplyBeam(beam);
			}
		}

		private void ApplyBeam(in Beam beam)
		{
			MonsterSpawnStyle style = beam.Style;
			float progress = beam.Elapsed / style.BeamSeconds;

			float grown = beam.Height * style.BeamHeightCurve.Evaluate(progress);
			float radius = beam.Radius * style.BeamRadiusCurve.Evaluate(progress);
			// 아래 끝은 땅속에 묻어 경사에서 기둥이 뜨지 않게
			Vector3 position = beam.Ground + Vector3.down * style.BeamSink;
			beam.Object.transform.SetPositionAndRotation(position, Quaternion.identity);
			beam.Object.transform.localScale = new Vector3(radius, grown + style.BeamSink, radius);

			Color color = style.BeamColor;
			color.a *= style.BeamAlphaCurve.Evaluate(progress);

			properties.Clear();
			properties.SetColor(BEAM_COLOR_ID, color);
			properties.SetVector(BEAM_SHAPE_ID, new Vector4(style.BeamBandCurve.Evaluate(progress), style.BeamFadePower, style.BeamBandWidth, style.BeamBandStrength));
			beam.Renderer.SetPropertyBlock(properties);
		}

		private GameObject CreateBeamObject()
		{
			if (beamMesh == null)
				beamMesh = BuildBeamMesh();

			GameObject beamObject = new(BEAM_KEY);
			beamObject.AddComponent<MeshFilter>().sharedMesh = beamMesh;
			MeshRenderer meshRenderer = beamObject.AddComponent<MeshRenderer>();
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			return beamObject;
		}

		// 반지름 1, 높이 1 의 옆면 (바닥 y 0). 크기 배율이 곧 반지름과 높이
		private static Mesh BuildBeamMesh()
		{
			Vector3[] vertices = new Vector3[(BEAM_SEGMENTS + 1) * 2];
			Vector2[] uv = new Vector2[vertices.Length];
			int[] triangles = new int[BEAM_SEGMENTS * 6];
			for (int i = 0; i <= BEAM_SEGMENTS; i++)
			{
				float angle = i / (float)BEAM_SEGMENTS * Mathf.PI * 2f;
				float x = Mathf.Cos(angle);
				float z = Mathf.Sin(angle);
				vertices[i * 2] = new Vector3(x, 0f, z);
				vertices[i * 2 + 1] = new Vector3(x, 1f, z);
				uv[i * 2] = new Vector2(i / (float)BEAM_SEGMENTS, 0f);
				uv[i * 2 + 1] = new Vector2(i / (float)BEAM_SEGMENTS, 1f);
			}
			for (int i = 0; i < BEAM_SEGMENTS; i++)
			{
				int bottom = i * 2;
				int triangleStart = i * 6;
				triangles[triangleStart] = bottom;
				triangles[triangleStart + 1] = bottom + 1;
				triangles[triangleStart + 2] = bottom + 2;
				triangles[triangleStart + 3] = bottom + 2;
				triangles[triangleStart + 4] = bottom + 1;
				triangles[triangleStart + 5] = bottom + 3;
			}
			Mesh mesh = new() { name = BEAM_KEY, vertices = vertices, uv = uv, triangles = triangles };
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}

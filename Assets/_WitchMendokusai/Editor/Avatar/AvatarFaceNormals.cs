using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 치비 몸 메시의 얼굴 살 정점에 매끈한 노멀을 넣음. 코와 입 둘레의 굴곡이 빛을 받아 얼굴에 각진 그림자가 생기는 것을 막음
	/// 새 노멀은 좌우로만 휘고 위아래로는 안 휘어서, 해가 높아도 가로 띠가 안 생기고 좌우로 돌 때만 그늘 경계가 지나감. 살짝 위를 봐서 한낮에는 확실히 밝은 쪽
	/// 얼굴 부품 (WM/Avatar Face Part) 은 노멀이 없어 셰이더 WMFaceNormal 이 같은 식으로 만듦. SIDE_BEND, UP_TILT, HALF_WIDTH 를 바꾸면 거기도 같이
	/// 살은 텍스처 색으로 가림. 볼에서 기준색을 읽고 붉은 기 (빨강 - 파랑) 가 기준에 가까운 정점만
	/// 코와 입 둘레는 머리카락이 안 오는 자리라 색을 안 봄 (그려진 입 선이나 하얀 콧등이 빠지지 않게)
	/// 좌표는 키 1, 얼굴이 -Y, 위가 +Z 인 치비 리그 기준. 머리가 더 작은 리그는 headScale (치비 머리 = 1) 로 나눠 같은 수치를 씀. 부품 쪽은 재질의 _HeadScale
	/// </summary>
	public static class AvatarFaceNormals
	{
		// 이 파일의 식이나 수치를 바꾸면 올림. 얼굴 모델이 다시 임포트됨
		public const int VERSION = 2;

		public const float SIDE_BEND = 0.55f;
		public const float UP_TILT = 0.3f;
		public const float HALF_WIDTH = 0.15f;

		// 기준색을 읽는 볼의 범위 (눈 아래, 입 옆)
		private const float CHEEK_UP_MIN = 0.04f;
		private const float CHEEK_UP_MAX = 0.09f;
		private const float CHEEK_SIDE_MIN = 0.03f;
		private const float CHEEK_SIDE_MAX = 0.09f;
		private const float SAMPLE_FACING = 0.5f;
		// 색을 안 보는 코와 입 둘레
		private const float NOSE_UP_MIN = 0.01f;
		private const float NOSE_UP_MAX = 0.11f;
		private const float NOSE_HALF_WIDTH = 0.06f;
		// 머리색을 읽는 앞머리의 범위
		private const float HAIR_UP_MIN = 0.3f;
		private const float HAIR_UP_MAX = 0.36f;
		private const float HAIR_HALF_WIDTH = 0.1f;
		// 기준 대비 붉은 기. 이 사이에서 머리카락에서 살로 넘어감
		private const float SKIN_WARMTH_START = 0.6f;
		private const float SKIN_WARMTH_END = 0.8f;
		// 머리가 피부보다 붉으면 (주황 머리) 하얀 살까지 넓게 받음
		private const float WARM_HAIR = 1.5f;
		private const float PALE_SKIN_WARMTH_START = 0.1f;
		private const float PALE_SKIN_WARMTH_END = 0.3f;
		// 이보다 붉으면 살이 아님 (주황 머리, 금테)
		private const float SKIN_WARMTH_FADE = 1.4f;
		private const float SKIN_WARMTH_MAX = 1.7f;
		private const float SKIN_BRIGHTNESS_MIN = 0.6f;
		// 앞을 보는 정도. 턱 밑은 원래 노멀을 남겨 목 쪽 그늘이 생기게 함. 턱보다 위는 방향을 안 봄 (입과 눈 둘레의 파인 자리가 빠지지 않게)
		private const float FACING_START = 0.1f;
		private const float FACING_END = 0.45f;
		// 머리 살만 따로 있는 메시는 볼 옆까지 넓게. 볼 끝에 살색 그늘 테가 안 생기게
		private const float WHOLE_FACING_START = -0.2f;
		private const float WHOLE_FACING_END = 0.1f;
		private const float CHIN_UP_START = 0.02f;
		private const float CHIN_UP_END = 0.05f;

		/// <summary> 얼굴 정면 (-Y) 에서 좌우로만 휘고 살짝 위를 보는 노멀 </summary>
		public static Vector3 Smooth(Vector3 position)
			=> new Vector3(Mathf.Clamp(position.x / HALF_WIDTH, -1f, 1f) * SIDE_BEND, -1f, UP_TILT).normalized;

		/// <summary> 바꾼 정점 수를 돌려줌. 볼에서 기준색을 못 읽으면 예외 </summary>
		public static int Apply(Mesh mesh, Vector3 head, string texturePath, float headScale = 1f)
		{
			Texture2D texture = new(2, 2);
			try
			{
				texture.LoadImage(File.ReadAllBytes(texturePath));
				Vector3[] vertices = mesh.vertices;
				for (int i = 0; i < vertices.Length; i++)
					vertices[i] = new Vector3(vertices[i].x / headScale, vertices[i].y / headScale, head.z + (vertices[i].z - head.z) / headScale);
				Vector3[] normals = mesh.normals;
				Vector2[] uvs = mesh.uv;
				Color cheek = MedianColor(vertices, normals, uvs, head, texture, IsCheek, mesh.name);
				Color hair = MedianColor(vertices, normals, uvs, head, texture, IsBang, mesh.name);
				bool hairIsWarmer = Warmth(hair) > Warmth(cheek) * WARM_HAIR;
				int changed = 0;
				for (int i = 0; i < vertices.Length; i++)
				{
					float weight = Region(vertices[i], head) * Mathf.Max(Mathf.InverseLerp(FACING_START, FACING_END, -normals[i].y), Mathf.InverseLerp(CHIN_UP_START, CHIN_UP_END, vertices[i].z - head.z));
					if (weight <= 0f)
						continue;
					if (IsNose(vertices[i], head) == false)
						weight *= Skin(texture.GetPixelBilinear(uvs[i].x, uvs[i].y), cheek, hairIsWarmer);
					if (weight <= 0f)
						continue;
					normals[i] = Vector3.Slerp(normals[i], Smooth(vertices[i]), weight).normalized;
					changed++;
				}
				mesh.normals = normals;
				return changed;
			}
			finally
			{
				Object.DestroyImmediate(texture);
			}
		}

		/// <summary> 메시 전체가 머리 살일 때. 앞과 옆을 보는 정점을 모두 바꿈 </summary>
		public static void ApplyWhole(Mesh mesh)
		{
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			for (int i = 0; i < vertices.Length; i++)
				normals[i] = Vector3.Slerp(normals[i], Smooth(vertices[i]), Mathf.InverseLerp(WHOLE_FACING_START, WHOLE_FACING_END, -normals[i].y)).normalized;
			mesh.normals = normals;
		}

		// 범위 안쪽 80% 는 1, 가장자리에서 0 으로
		private static float Region(Vector3 position, Vector3 head)
		{
			AvatarFaceRegionSettings region = AvatarFaceRegionSettings.instance;
			float side = position.x / region.HalfWidth;
			float up = (position.z - head.z - region.CenterUp) / region.HalfHeight;
			return position.y < 0f ? Mathf.InverseLerp(1f, 0.8f, Mathf.Sqrt(side * side + up * up)) : 0f;
		}

		private static float Warmth(Color color) => color.r - color.b;

		private static float Skin(Color color, Color cheek, bool hairIsWarmer)
		{
			if (color.r < cheek.r * SKIN_BRIGHTNESS_MIN)
				return 0f;
			float warmth = Warmth(color) / Warmth(cheek);
			float enter = hairIsWarmer
				? Mathf.InverseLerp(PALE_SKIN_WARMTH_START, PALE_SKIN_WARMTH_END, warmth)
				: Mathf.InverseLerp(SKIN_WARMTH_START, SKIN_WARMTH_END, warmth);
			return enter * Mathf.InverseLerp(SKIN_WARMTH_MAX, SKIN_WARMTH_FADE, warmth);
		}

		private static bool IsNose(Vector3 position, Vector3 head)
			=> Mathf.Abs(position.x) < NOSE_HALF_WIDTH && IsBetween(position.z - head.z, NOSE_UP_MIN, NOSE_UP_MAX);

		private static bool IsCheek(Vector3 position, Vector3 head)
			=> IsBetween(Mathf.Abs(position.x), CHEEK_SIDE_MIN, CHEEK_SIDE_MAX) && IsBetween(position.z - head.z, CHEEK_UP_MIN, CHEEK_UP_MAX);

		private static bool IsBang(Vector3 position, Vector3 head)
			=> Mathf.Abs(position.x) < HAIR_HALF_WIDTH && IsBetween(position.z - head.z, HAIR_UP_MIN, HAIR_UP_MAX);

		private static bool IsBetween(float value, float min, float max) => value >= min && value <= max;

		// 앞을 보는 정점 색의 중앙값. 평균은 안경테나 볼 옆 머리카락 몇 개에 끌려감
		private static Color MedianColor(Vector3[] vertices, Vector3[] normals, Vector2[] uvs, Vector3 head, Texture2D texture, System.Func<Vector3, Vector3, bool> isInside, string meshName)
		{
			List<float> reds = new();
			List<float> greens = new();
			List<float> blues = new();
			for (int i = 0; i < vertices.Length; i++)
			{
				if (vertices[i].y > 0f || -normals[i].y < SAMPLE_FACING || isInside(vertices[i], head) == false)
					continue;
				Color color = texture.GetPixelBilinear(uvs[i].x, uvs[i].y);
				reds.Add(color.r);
				greens.Add(color.g);
				blues.Add(color.b);
			}
			if (reds.Count == 0)
				throw new System.InvalidOperationException("색을 읽을 정점이 없음 (좌표가 치비 리그와 다름): " + meshName);
			return new Color(Median(reds), Median(greens), Median(blues));
		}

		private static float Median(List<float> values)
		{
			values.Sort();
			return values[values.Count / 2];
		}
	}
}

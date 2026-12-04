using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 꺾은선 (마디 위치들) 을 매끈한 관으로 만드는 순수 수학. 촉수와 다리가 막대 이음이 아니라 이어진 한 줄기로 보이게 함
	/// - Smooth: 꺾은선을 Catmull-Rom 곡선으로 부드럽게 (처음과 끝 점은 그대로)
	/// - Radius: 뿌리에서 끝으로 가늘어지는 반지름. 뿌리에 혹 (bulb) 을 줄 수 있음
	/// - 메시 만들기는 TubeMeshBuilder, 트랜스폼은 TubeLimb 몫
	/// </summary>
	public static class TubeMath
	{
		/// <summary> points 를 곡선으로 풀어 output 에 담음. 마디 사이마다 subdivisions 개로 쪼갬 (1 이면 그대로). 시작과 끝은 입력 그대로 </summary>
		public static void Smooth(IReadOnlyList<Vector3> points, int subdivisions, List<Vector3> output)
		{
			output.Clear();
			int count = points.Count;
			if (count == 0)
				return;
			if (count == 1 || subdivisions <= 1)
			{
				for (int i = 0; i < count; i++)
					output.Add(points[i]);
				return;
			}
			for (int i = 0; i < count - 1; i++)
			{
				Vector3 before = points[Mathf.Max(i - 1, 0)];
				Vector3 start = points[i];
				Vector3 end = points[i + 1];
				Vector3 after = points[Mathf.Min(i + 2, count - 1)];
				for (int step = 0; step < subdivisions; step++)
					output.Add(CatmullRom(before, start, end, after, (float)step / subdivisions));
			}
			output.Add(points[count - 1]);
		}

		/// <summary> start 와 end 사이 t (0..1) 의 Catmull-Rom 점. before 와 after 는 이웃 점 </summary>
		public static Vector3 CatmullRom(Vector3 before, Vector3 start, Vector3 end, Vector3 after, float t)
		{
			float squared = t * t;
			float cubed = squared * t;
			return 0.5f * ((2f * start) + (-before + end) * t + (2f * before - 5f * start + 4f * end - after) * squared + (-before + 3f * start - 3f * end + after) * cubed);
		}

		/// <summary>
		/// 관을 따라 t (0 뿌리, 1 끝) 의 반지름. 뿌리 반지름에서 끝 반지름으로 부드럽게 줄고,
		/// 뿌리에서 bulbLength (t 기준) 까지는 bulbRatio 만큼 더 굵게 (0 이면 혹 없음)
		/// </summary>
		public static float Radius(float t, float rootRadius, float tipRadius, float bulbRatio, float bulbLength)
		{
			float clamped = Mathf.Clamp01(t);
			float eased = clamped * clamped * (3f - 2f * clamped);
			float radius = Mathf.Lerp(rootRadius, tipRadius, eased);
			if (bulbRatio > 0f && bulbLength > 0f)
			{
				float bulbT = Mathf.Clamp01(clamped / bulbLength);
				float bulb = 1f - bulbT * bulbT * (3f - 2f * bulbT);
				radius *= 1f + bulbRatio * bulb;
			}
			return radius;
		}
	}
}

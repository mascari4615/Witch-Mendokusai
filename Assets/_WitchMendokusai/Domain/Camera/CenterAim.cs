using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 중앙 조준 수치. CameraManager 인스펙터에서 고침 </summary>
	[Serializable]
	public sealed class CenterAimRules
	{
		[field: SerializeField, Min(0f), Tooltip("피벗 평면에서 이 거리 (m) 이하에서 맞은 것은 무시. 카메라 앞 가까운 나무나 벽이 조준을 막지 않게")]
		public float MinHitDistance { get; private set; } = 1f;

		[field: SerializeField, Min(1f), Tooltip("허공을 볼 때 조준점을 놓는 거리 (m). 레이 시작에서 이만큼 앞")]
		public float MaxAimDistance { get; private set; } = 1000f;

		[field: SerializeField, Tooltip("레이가 맞는 층. 트리거 콜라이더는 늘 무시. 플레이어 자신의 콜라이더는 층과 무관하게 무시")]
		public LayerMask HitLayers { get; private set; } = ~0;

		[field: SerializeField, Min(0f), Tooltip("어깨 시점이 아닐 때 레이 시작 평면의 높이 (m, 발 위치 기준). 가슴 높이쯤")]
		public float BaseRayHeight { get; private set; } = 1.2f;

		[field: SerializeField, Min(0f), Tooltip("어깨 시점이 아닐 때 (쿼터뷰 자유 시점) 조준점의 최소 수평 거리 (m). 캐릭터가 화면 중앙에 서는 시점이라 중앙 레이가 발밑을 맞히면 이 거리만큼 카메라 정면 앞으로 밀어 몸이 조준 방향을 잃지 않게")]
		public float MinReachWithoutShoulder { get; private set; } = 6f;

		[field: SerializeField, Tooltip("적으로 판정하는 층 (조준선이 적 위에 있으면 십자선이 달라짐)")]
		public LayerMask EnemyLayers { get; private set; } = 0;

		[field: SerializeField, Min(0f), Tooltip("보이는 몸 가장자리에서 이만큼 (m) 벗어나도 그 적을 겨눈 것으로 봄")]
		public float EnemyMargin { get; private set; } = 0.2f;

		public CenterAimRules()
		{
		}

		public CenterAimRules(float minHitDistance, float maxAimDistance)
		{
			MinHitDistance = minHitDistance;
			MaxAimDistance = maxAimDistance;
		}
	}

	/// <summary> 레이가 맞은 곳 하나. Distance 는 레이 시작에서 거리, IsIgnored 는 조준 대상에서 뺄 것 (플레이어 자신) </summary>
	public readonly struct CenterAimCandidate
	{
		public readonly float Distance;
		public readonly Vector3 Point;
		public readonly bool IsIgnored;
		public readonly bool IsEnemy;
		// 탄이 향할 바닥 자리. 적이면 그 발밑, 지형이면 맞은 곳
		public readonly Vector3 Foot;
		public readonly Transform Target;

		public CenterAimCandidate(float distance, Vector3 point, bool isIgnored, bool isEnemy = false, Vector3? foot = null, Transform target = null)
		{
			Distance = distance;
			Point = point;
			IsIgnored = isIgnored;
			IsEnemy = isEnemy;
			Target = target;
			Foot = foot ?? point;
		}
	}

	/// <summary> 중앙 조준 결과. HitSurface 가 거짓이면 허공이라 먼 지점으로 대체한 값. HitEnemy 는 조준선이 적을 맞힘 </summary>
	public readonly struct CenterAimResult
	{
		public readonly Vector3 Point;
		public readonly bool HitSurface;
		public readonly bool HitEnemy;
		public readonly Vector3 Foot;
		// 겨눈 적. 없으면 null
		public readonly Transform Target;

		public CenterAimResult(Vector3 point, bool hitSurface, bool hitEnemy = false, Vector3? foot = null, Transform target = null)
		{
			Point = point;
			HitSurface = hitSurface;
			HitEnemy = hitEnemy;
			Target = target;
			Foot = foot ?? point;
		}
	}

	/// <summary>
	/// 중앙 조준의 순수 계산 (물리 질의 없음, 시험용). 조준점은 화면 중앙 레이가 처음 맞은 곳
	/// - 레이 시작점은 카메라가 아니라 피벗을 지나는 평면 위. 카메라와 몸 사이의 벽이나 몸 자신이 레이에 걸리지 않음
	/// - 시작점에서 MinHitDistance 이하의 맞은 곳은 무시. 맞은 곳이 없으면 MaxAimDistance 지점
	/// - 몸 조준 방향은 (조준점 - 조준 원점) 정규화
	/// </summary>
	public static class CenterAim
	{
		/// <summary> 카메라 중앙 레이 위에서 피벗과 같은 깊이인 점. 카메라 위치의 시선 방향 성분을 피벗 깊이로 옮김 </summary>
		public static Vector3 PivotPlaneOrigin(Vector3 cameraPosition, Vector3 cameraForward, Vector3 pivot)
			=> cameraPosition + cameraForward * Vector3.Dot(pivot - cameraPosition, cameraForward);

		/// <summary> 후보 중 무시 대상과 최소 거리 이하를 빼고 가장 가까운 것. 없으면 origin 에서 direction 으로 maxAimDistance 앞 </summary>
		public static CenterAimResult Resolve(Vector3 origin, Vector3 direction, IReadOnlyList<CenterAimCandidate> candidates, float minHitDistance, float maxAimDistance)
		{
			bool found = false;
			CenterAimCandidate nearest = default;
			for (int i = 0; i < candidates.Count; i++)
			{
				CenterAimCandidate candidate = candidates[i];
				if (candidate.IsIgnored || candidate.Distance <= minHitDistance)
					continue;
				if (found == false || candidate.Distance < nearest.Distance)
				{
					nearest = candidate;
					found = true;
				}
			}
			return found
				? new CenterAimResult(nearest.Point, true, nearest.IsEnemy, nearest.Foot, nearest.Target)
				: new CenterAimResult(origin + direction * maxAimDistance, false);
		}

		/// <summary>
		/// 조준점의 수평 거리가 minReach 보다 가까우면 (캐릭터가 중앙에 서는 시점의 발밑) 몸에서 forwardFlat 방향 minReach 앞으로 밀어냄.
		/// 높이는 조준점 그대로. forwardFlat 이 수평 성분이 없으면 그대로 돌려줌
		/// </summary>
		public static Vector3 PushOutFromBody(Vector3 bodyPosition, Vector3 aimPoint, Vector3 forwardFlat, float minReach)
		{
			Vector3 flat = aimPoint - bodyPosition;
			flat.y = 0f;
			forwardFlat.y = 0f;
			if (flat.magnitude >= minReach || forwardFlat.sqrMagnitude <= Vector3.kEpsilon)
				return aimPoint;
			Vector3 pushed = bodyPosition + forwardFlat.normalized * minReach;
			pushed.y = aimPoint.y;
			return pushed;
		}

		/// <summary> 탄 방향. (조준점 - 발사 위치) 정규화. 둘이 겹치면 fallbackDirection </summary>
		public static Vector3 ShotDirection(Vector3 muzzle, Vector3 aimPoint, Vector3 fallbackDirection)
		{
			Vector3 toAim = aimPoint - muzzle;
			return toAim.magnitude <= Vector3.kEpsilon ? fallbackDirection : toAim.normalized;
		}

		/// <summary> 수평 방향 flat 에 source 의 위아래 기울기를 입힘. 부채꼴로 벌린 탄도 조준한 높이로 날아가게 </summary>
		public static Vector3 WithPitchOf(Vector3 flat, Vector3 source)
		{
			flat.y = 0f;
			if (flat.sqrMagnitude <= Vector3.kEpsilon || source.sqrMagnitude <= Vector3.kEpsilon)
				return flat;
			float height = source.normalized.y;
			return flat.normalized * Mathf.Sqrt(1f - height * height) + Vector3.up * height;
		}

		/// <summary> 발사 위치. 몸 원점에서 어깨 높이로 올리고 조준점 쪽 (수평) 으로 forwardDistance 앞. 수평 거리가 없으면 fallbackForward 쪽 </summary>
		public static Vector3 MuzzlePosition(Vector3 origin, Vector3 aimPoint, float height, float forwardDistance, Vector3 fallbackForward)
		{
			Vector3 flat = aimPoint - origin;
			flat.y = 0f;
			if (flat.magnitude <= Vector3.kEpsilon)
			{
				flat = fallbackForward;
				flat.y = 0f;
			}
			return origin + Vector3.up * height + flat.normalized * forwardDistance;
		}
	}
}

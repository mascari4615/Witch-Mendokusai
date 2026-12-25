using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 조준 위치의 출처. 값은 저장하지 않음 </summary>
	public enum AimSource
	{
		None = 0,
		// 마우스 포인터가 가리킨 월드 위치
		Pointer = 1,
		// 가장 가까운 적 (조준 모드, 손가락 모드)
		Target = 2,
		// 손가락 모드에서 대상이 없을 때 바라보는 방향
		Look = 3,
		// 전투 시야 화면 중앙 조준점
		Center = 4,
	}

	/// <summary> 조준 위치와 출처. OnSurface 가 거짓이면 아무것도 안 맞아 먼 지점으로 대체한 값 </summary>
	public readonly struct AimResult
	{
		public readonly Vector3 Position;
		public readonly AimSource Source;
		public readonly bool OnSurface;
		// 탄이 향할 바닥 자리. 적이면 그 발밑. 탄은 발에서 일정한 높이로 떠서 가므로 발에서 발로 재야 비탈에서도 맞음
		public readonly Vector3 Foot;

		// 조준한 적. 없으면 null
		public readonly Transform Target;

		public AimResult(Vector3 position, AimSource source, bool onSurface, Vector3? foot = null, Transform target = null)
		{
			Position = position;
			Source = source;
			OnSurface = onSurface;
			Foot = foot ?? position;
			Target = target;
		}
	}

	public class PlayerAim
	{
		private GameObject lastAutoTarget;

		private readonly Transform playerTr;
		private readonly List<List<GameObject>> targetLists;
		private readonly InputManager inputManager;

		// 자동 조준 탐색 최대 거리. Player 의 [SerializeField] 에서 주입 — POCO 라 자체 노출 불가.
		private readonly float maxAimDistance;
		private readonly int unitLayerMask;

		public PlayerAim(Transform transform, InputManager inputManager, float maxAimDistance, params List<GameObject>[] targets)
		{
			playerTr = transform;
			this.inputManager = inputManager;
			this.maxAimDistance = maxAimDistance;
			targetLists = new(targets);
			unitLayerMask = LayerMask.GetMask("UNIT");
		}

		public GameObject GetNearestTarget()
		{
			bool TryItsNearest(GameObject target, float minDistance, out float distance)
			{
				Vector3 actualTargetPosition = target.transform.position + Vector3.up * 0.5f;

				distance = Vector3.Distance(playerTr.position, actualTargetPosition);
				Vector3 direction = actualTargetPosition - playerTr.position;

				if (distance >= minDistance || LayeredDungeonTerrain.BlocksBodies(playerTr.position, target.transform.position))
					return false;

				// Debug.DrawRay(transform.position, direction, Color.red, 0.1f);
				if (Physics.Raycast(playerTr.position, direction, out RaycastHit hit, distance, unitLayerMask) == false)
					return false;

				if (hit.collider.gameObject != target)
				{
					// Debug.Log($"Hit Object : {hit.collider.gameObject.name}, Target Object : {target.name}");
					return false;
				}

				return true;
			}

			GameObject nearestAutoTarget = null;
			float minDistance = maxAimDistance;

			// 최적화 : 마지막 오토 타겟을 먼저 검사
			// 마지막 오토 타겟이 여전히 가장 가까울 확률이 높기 때문에
			// 미리 검사하면 minDistance를 처음부터 작게 시작할 수 있음
			if (lastAutoTarget != null)
			{
				if (lastAutoTarget.activeSelf == false)
					lastAutoTarget = null;
				else if (TryItsNearest(lastAutoTarget, minDistance, out float distance))
				{
					nearestAutoTarget = lastAutoTarget;
					minDistance = distance;
				}
			}

			// 그 다음 나머지 타겟들 검사
			foreach (List<GameObject> targets in targetLists)
			foreach (GameObject target in targets)
			{
				if (TryItsNearest(target, minDistance, out float distance))
				{
					nearestAutoTarget = target;
					minDistance = distance;
				}
			}

			lastAutoTarget = nearestAutoTarget;
			return nearestAutoTarget;
		}

		// 한 프레임에 탐색한 최근접 대상을 받아 조준 위치 계산, 대상 재탐색 없음
		// 우선순위는 ChooseSource. lookDirection 은 손가락 모드에서 대상이 없을 때 쓰는 바라보는 방향
		public AimResult Resolve(GameObject nearestTarget, bool useAutoAim, bool isTouchMode, Vector3 lookDirection)
		{
			CenterAimResult centerAim = default;
			bool isCenterAimActive = isTouchMode == false
				&& CameraManager.TryGetExistingInstance(out CameraManager cameraManager)
				&& cameraManager.TryGetCenterAim(out centerAim);

			switch (ChooseSource(isTouchMode, useAutoAim, nearestTarget != null, isCenterAimActive))
			{
				case AimSource.Target:
					return new AimResult(nearestTarget.transform.position, AimSource.Target, true, target: nearestTarget.transform);
				case AimSource.Look:
					// 마우스 없는 조준 (손가락 모드). 대상이 없으면 바라보는 방향
					return new AimResult(playerTr.position + lookDirection, AimSource.Look, true);
				case AimSource.Center:
					return new AimResult(centerAim.Point, AimSource.Center, centerAim.HitSurface, centerAim.Foot, centerAim.Target);
				default:
					return new AimResult(inputManager.MouseWorldPosition, AimSource.Pointer, inputManager.HasMouseWorldHit);
			}
		}

		/// <summary>
		/// 조준 위치의 출처 선택 (순수 함수, 시험용)
		/// - 손가락 모드: 가장 가까운 적, 없으면 바라보는 방향
		/// - 그 밖: 조준 모드 (Y) 의 가장 가까운 적 > 중앙 조준 (전투 시야, 마우스 잠금) > 포인터
		/// </summary>
		public static AimSource ChooseSource(bool isTouchMode, bool useAutoAim, bool hasNearestTarget, bool isCenterAimActive)
		{
			if (isTouchMode)
				return hasNearestTarget ? AimSource.Target : AimSource.Look;
			if (useAutoAim && hasNearestTarget)
				return AimSource.Target;
			return isCenterAimActive ? AimSource.Center : AimSource.Pointer;
		}

		public Vector3 CalcAimDirection(Vector3 aimPosition)
		{
			return (aimPosition - playerTr.position).normalized;
		}
	}
}
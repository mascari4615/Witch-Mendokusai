using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace WitchMendokusai
{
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
		public Vector3 CalcAim(GameObject nearestTarget, bool useAutoAim)
		{
			return useAutoAim && (nearestTarget != null) ?
				nearestTarget.transform.position :
				inputManager.MouseWorldPosition;
		}

		// 마우스 없는 조준 (손가락 모드). 가장 가까운 적, 없으면 바라보는 방향
		public Vector3 CalcNearestOrLookAim(GameObject nearestTarget, Vector3 lookDirection)
		{
			return nearestTarget != null ?
				nearestTarget.transform.position :
				playerTr.position + lookDirection;
		}

		public Vector3 CalcAimDirection(Vector3 aimPosition)
		{
			return (aimPosition - playerTr.position).normalized;
		}
	}
}
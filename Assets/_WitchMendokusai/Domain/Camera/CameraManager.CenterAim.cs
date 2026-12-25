using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 중앙 조준. 전투 시야 (어깨 시점) 에서 마우스가 잠겨 시선을 쥔 동안 조준점은 화면 중앙 레이가 처음 맞은 곳
	// - 계산 규칙은 CenterAim (순수 함수). 여기는 카메라 자세를 읽고 물리 질의를 하는 얇은 적용
	// - 읽는 쪽은 PlayerAim 한 곳. 크로스헤어 (CombatCrosshairView) 도 같은 판정으로 보임
	public partial class CameraManager
	{
		[Header("중앙 조준")]
		[Tooltip("전투 시야 중앙 조준 수치. 최소 맞춤 거리, 허공 대체 거리, 레이가 맞는 층")]
		[SerializeField] private CenterAimRules centerAimRules = new();

		// 적 층을 인스펙터에 안 골랐으면 UNIT 층 (몬스터와 플레이어가 속한 층. 플레이어 자신은 후보에서 따로 빠짐)
		private int EnemyAimMask => centerAimRules.EnemyLayers.value != 0 ? centerAimRules.EnemyLayers.value : LayerMask.GetMask("UNIT");

		private RaycastHit[] centerAimHits = new RaycastHit[16];
		private readonly List<CenterAimCandidate> centerAimCandidates = new();

		/// <summary>
		/// 중앙 조준 중. 마우스가 시선을 쥐고 잠긴 자유 시점 (3인칭, 손가락 조작 아님) 이면 늘 켜짐. 크로스헤어 표시와 같은 조건.
		/// 잠긴 커서의 포인터 자리는 믿을 수 없어서 (마지막 자리에 멈춤) 조준은 늘 화면 중앙 레이
		/// </summary>
		public bool IsCenterAimActive => isCursorLockedForLook
			&& ControlMode == CameraControlMode.MouseLook
			&& Perspective == CameraPerspective.ThirdPerson
			&& IsDialogueFocused == false
			&& IsExternallyControlled == false;

		// 몬스터는 충돌체보다 보이는 몸이 커서 보이는 몸으로도 잼. 앞을 가린 땅이 더 가까우면 Resolve 가 땅을 고름
		private void AddVisibleBodies(Vector3 origin, Vector3 forward)
		{
			List<GameObject> monsters = ObjectBufferManager.GetObjects(ObjectType.Monster);
			for (int i = 0; i < monsters.Count; i++)
			{
				if (monsters[i].TryGetComponent(out MonsterObject monster) == false || monster.IsHidden || monster.IsAlive == false)
					continue;
				if (monster.VisibleShape.Raycast(origin, forward, centerAimRules.EnemyMargin, out float entry, out Vector3 point) && entry <= centerAimRules.MaxAimDistance)
					centerAimCandidates.Add(new CenterAimCandidate(entry, point, false, true, monster.transform.position, monster.transform));
			}
		}

		/// <summary> 화면 중앙 조준점. 중앙 조준 중이 아니면 거짓. 직전 LateUpdate 가 낸 카메라 자세로 계산 (플레이어 Update 가 카메라보다 앞) </summary>
		public bool TryGetCenterAim(out CenterAimResult result)
		{
			result = default;
			if (IsCenterAimActive == false || target == null || cinemachineBrain.OutputCamera == null)
				return false;

			Transform cameraTransform = cinemachineBrain.OutputCamera.transform;
			Vector3 forward = cameraTransform.forward;
			// 어깨 시점은 그 피벗 높이, 평소 시점은 가슴 높이 (레이 시작 평면의 기준)
			Vector3 pivot = target.position + Vector3.up * (IsShoulderViewActive ? shoulderProfile.PivotHeight : centerAimRules.BaseRayHeight);
			Vector3 origin = CenterAim.PivotPlaneOrigin(cameraTransform.position, forward, pivot);
			Ray ray = new(origin, forward);

			// 표본 포화 시 확장 후 재조회, 가까운 맞은 곳 누락 방지
			int hitCount;
			while ((hitCount = Physics.RaycastNonAlloc(ray, centerAimHits, centerAimRules.MaxAimDistance, centerAimRules.HitLayers, QueryTriggerInteraction.Ignore)) == centerAimHits.Length)
				Array.Resize(ref centerAimHits, centerAimHits.Length * 2);

			centerAimCandidates.Clear();
			for (int i = 0; i < hitCount; i++)
			{
				RaycastHit hit = centerAimHits[i];
				bool isEnemy = (EnemyAimMask & (1 << hit.collider.gameObject.layer)) != 0;
				centerAimCandidates.Add(new CenterAimCandidate(hit.distance, hit.point, hit.collider.transform.IsChildOf(target),
					isEnemy, isEnemy ? hit.collider.transform.position : hit.point, isEnemy ? hit.collider.transform : null));
			}
			AddVisibleBodies(origin, forward);

			result = CenterAim.Resolve(origin, forward, centerAimCandidates, centerAimRules.MinHitDistance, centerAimRules.MaxAimDistance);
			if (IsShoulderViewActive == false && result.HitEnemy == false)
			{
				Vector3 pushed = CenterAim.PushOutFromBody(target.position, result.Point, FlatYawRotation * Vector3.forward, centerAimRules.MinReachWithoutShoulder);
				result = new CenterAimResult(pushed, result.HitSurface, false);
			}
			return true;
		}
	}
}

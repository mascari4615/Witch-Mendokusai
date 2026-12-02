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

		private RaycastHit[] centerAimHits = new RaycastHit[16];
		private readonly List<CenterAimCandidate> centerAimCandidates = new();

		/// <summary> 중앙 조준 중. 어깨 시점 (전투 시야 + 어깨 스타일) 이 켜져 있고 마우스가 잠긴 동안. 크로스헤어 표시와 같은 조건 </summary>
		public bool IsCenterAimActive => IsShoulderViewActive && isCursorLockedForLook;

		/// <summary> 화면 중앙 조준점. 중앙 조준 중이 아니면 거짓. 직전 LateUpdate 가 낸 카메라 자세로 계산 (플레이어 Update 가 카메라보다 앞) </summary>
		public bool TryGetCenterAim(out CenterAimResult result)
		{
			result = default;
			if (IsCenterAimActive == false || target == null || cinemachineBrain.OutputCamera == null)
				return false;

			Transform cameraTransform = cinemachineBrain.OutputCamera.transform;
			Vector3 forward = cameraTransform.forward;
			Vector3 pivot = target.position + Vector3.up * shoulderProfile.PivotHeight;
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
				centerAimCandidates.Add(new CenterAimCandidate(hit.distance, hit.point, hit.collider.transform.IsChildOf(target)));
			}

			result = CenterAim.Resolve(origin, forward, centerAimCandidates, centerAimRules.MinHitDistance, centerAimRules.MaxAimDistance);
			return true;
		}
	}
}

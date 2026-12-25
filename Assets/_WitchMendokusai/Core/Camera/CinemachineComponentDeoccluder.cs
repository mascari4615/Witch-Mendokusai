using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// GroundSurface 표면 기반 가림 해소. Body 계산 뒤 첫 가림부터 안전 거리 제한.
	/// 장애물 소실 시 거리 복원만 보간. 이동과 카메라 표면 규칙 공유.
	/// </summary>
	[AddComponentMenu("Cinemachine/Extensions/WM Component Deoccluder")]
	[SaveDuringPlay]
	public class CinemachineComponentDeoccluder : CinemachineExtension
	{
		[Tooltip("Broad-phase Physics 검사 레이어 — Everything 그대로 두고 GroundSurface 컴포넌트로 최종 필터")]
		[SerializeField] private LayerMask broadMask = ~0;

		[Tooltip("카메라를 구체로 간주 — 벽에 살짝 띄움. 작을수록 모서리 스침 둔감")]
		[Range(0.01f, 1f)]
		[SerializeField] private float cameraRadius = 0.08f;

		[Tooltip("충돌면과 카메라 구체 사이 여유 거리")]
		[SerializeField] private float collisionPadding = 0.02f;
		[SerializeField, Range(1, 8)] private int overlapIterations = 4;
		[Tooltip("현재 회전 방향의 사전 충돌 검사 시간. 0이면 즉시 안전 제한만 사용")]
		[SerializeField, Range(0f, 0.5f)] private float anticipationTime = 0.25f;
		[SerializeField, Range(2, 16)] private int anticipationSamples = 8;
		[SerializeField, Range(1, 6)] private int anticipationRefinements = 4;
		[SerializeField, Range(0f, 60f)] private float maximumAnticipationAngle = 30f;

		[Tooltip("trigger collider 도 가림으로 인정할지")]
		[SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;


		[Tooltip("가림 풀려 멀어질 때 부드러움 (초) — 보통 damping 보다 더 김. 0.3~0.8 추천")]
		[Range(0f, 2f)]
		[SerializeField] private float smoothingTime = 0.5f;

		[Header("Ground lift")]
		[Tooltip("카메라 아래 언덕 땅 (CameraLiftGround) 위로 띄울 높이 (m). 언덕이 카메라 자리를 덮으면 카메라를 위로 올림")]
		[SerializeField, Min(0f)] private float groundClearance = 1.5f;
		[Tooltip("땅 높이를 재는 광선 시작 높이. 카메라 위로 (m)")]
		[SerializeField, Min(0f)] private float groundProbeHeight = 40f;
		[Tooltip("이보다 가파른 면은 벽으로 봄 (도). 벽은 위로 넘지 않고 카메라를 앞으로 당김")]
		[SerializeField, Range(0f, 89f)] private float liftMaxSlope = 50f;
		[Tooltip("언덕 위로 올라가는 데 걸리는 시간 (초). 그동안은 당기기가 땅을 막음")]
		[SerializeField, Range(0f, 1f)] private float liftRiseTime = 0.12f;

		[Header("Look up")]
		[Tooltip("올려다볼 때 땅 위로 남길 높이 (m). 이보다 낮아지지 않게 카메라를 대상 쪽으로 당김")]
		[SerializeField, Min(0f)] private float lookUpClearance = 0.3f;
		[Tooltip("올려다볼 때 당겨도 남길 최소 거리 (m)")]
		[SerializeField, Min(0f)] private float lookUpMinDistance = 1.8f;
		[Tooltip("띄우기에서 당기기로 다 넘어가는 올려다보는 정도 (카메라에서 대상으로의 방향 y)")]
		[SerializeField, Range(0.01f, 0.5f)] private float lookUpBlendRange = 0.15f;


		[Header("Debug")]
		[Tooltip("Scene view 에 카메라-LookAt 선·hit 지점·구체 표시. Play 중 Scene view 에서 보임. Game view 도 보고 싶으면 Game 탭 상단 Gizmos 토글 ON.")]
		[SerializeField] private bool showDebugGizmos = false;

		[Tooltip("hit 지점 구체 색")]
		[SerializeField] private Color hitColor = new(1f, 0.3f, 0.2f, 0.9f);

		[Tooltip("미가림 카메라 광선 색")]
		[SerializeField] private Color clearColor = new(0.3f, 1f, 0.4f, 0.6f);

		private const int HIT_BUFFER_SIZE = 16;
		private static readonly RaycastHit[] HIT_BUFFER = new RaycastHit[HIT_BUFFER_SIZE];
		private readonly Collider[] overlapBuffer = new Collider[HIT_BUFFER_SIZE];
		private SphereCollider penetrationProbe;

		private readonly Dictionary<CinemachineVirtualCameraBase, VcamState> stateByVcam = new();

		private struct VcamState
		{
			public float currentDistance;
			public float velocity;
			public Vector3 previousDirection;
			public float currentLift;
			public float liftVelocity;

			// Debug 캐시 — OnDrawGizmos 가 Body callback 안에서 그릴 수 없어 마지막 값 보관
			public Vector3 debugTarget;
			public Vector3 debugDirection;
			public float debugDesiredDistance;
			public float debugOccludedDistance;
			public bool debugWasOccluded;
		}

		protected override void PostPipelineStageCallback(
			CinemachineVirtualCameraBase vcam,
			CinemachineCore.Stage stage,
			ref CameraState state,
			float deltaTime)
		{
			if (stage != CinemachineCore.Stage.Body)
				return;

			if (state.HasLookAt() == false)
				return;

			float nearHeight = state.Lens.NearClipPlane * Mathf.Tan(state.Lens.FieldOfView * Mathf.Deg2Rad * 0.5f);
			float nearWidth = nearHeight * state.Lens.Aspect;
			float probeRadius = Mathf.Max(cameraRadius, new Vector3(nearWidth, nearHeight, state.Lens.NearClipPlane).magnitude);
			Vector3 target = ResolveTarget(state.ReferenceLookAt, probeRadius);
			bool hasState = stateByVcam.TryGetValue(vcam, out VcamState vcamState);

			// 언덕 땅 위로 올림. 오를 때 짧게, 내릴 때 길게 보간
			float lift = GroundLift(target, state.RawPosition);
			float liftTime = lift > vcamState.currentLift ? liftRiseTime : smoothingTime;
			if (hasState == false || deltaTime <= 0f || liftTime <= 0.0001f)
			{
				vcamState.currentLift = lift;
				vcamState.liftVelocity = 0f;
			}
			else
			{
				vcamState.currentLift = Mathf.SmoothDamp(vcamState.currentLift, lift, ref vcamState.liftVelocity, liftTime, Mathf.Infinity, deltaTime);
			}

			// 올려다볼 때 (카메라가 대상보다 아래) 위로 띄우면 대상이 화면 밖으로 밀림. 띄우기를 줄이고 아래에서 거리를 당김
			float lookUp = LookUpWeight(state.RawPosition - target, lookUpBlendRange);
			Vector3 delta = state.RawPosition + (Vector3.up * (vcamState.currentLift * (1f - lookUp))) - target;
			float desiredDistance = delta.magnitude;
			if (desiredDistance < 0.0001f)
				return;
			Vector3 direction = delta / desiredDistance;

			float occludedDistance = SafeDistance(target, direction, probeRadius, desiredDistance, true);
			if (vcam.TryGetComponent(out MCamera camera) && camera.OrbitProfile?.LimitDistance != null)
				occludedDistance = Mathf.Min(occludedDistance, camera.OrbitProfile.LimitDistance(target, direction, desiredDistance));

			// lift 가 0 이면 땅이 충분히 아래라 당길 일이 없음
			float floorHeight = lift > 0f ? state.RawPosition.y + lift - groundClearance + lookUpClearance : float.NegativeInfinity;
			if (lookUp > 0f)
				occludedDistance = Mathf.Min(occludedDistance, LookUpDistance(target.y, direction.y, floorHeight, lookUpMinDistance, desiredDistance));

			if (hasState == false)
			{
				vcamState.currentDistance = desiredDistance;
				vcamState.velocity = 0f;
				vcamState.previousDirection = direction;
			}

			// 안전 거리는 첫 프레임부터 적용. 보간은 벽에서 멀어지는 복원에만 사용
			float targetDistance = occludedDistance;
			if (deltaTime > 0f && anticipationTime > 0f && occludedDistance >= desiredDistance)
			{
				Quaternion rotation = Quaternion.FromToRotation(vcamState.previousDirection, direction);
				float angle = Vector3.Angle(vcamState.previousDirection, direction);
				if (angle > 0.001f)
				{
					float prediction = Mathf.Min(anticipationTime / deltaTime, maximumAnticipationAngle / angle);
					float clearFraction = 0f;
					for (int sample = 1; sample <= anticipationSamples; sample++)
					{
						float fraction = (float)sample / anticipationSamples;
						Vector3 predicted = Quaternion.SlerpUnclamped(Quaternion.identity, rotation, prediction * fraction) * direction;
						float clearance = SafeDistance(target, predicted, probeRadius, desiredDistance);
						if (clearance >= desiredDistance)
						{
							clearFraction = fraction;
							continue;
						}
						// 첫 가림 경계 세분화. 표본 번호가 바뀔 때 거리 계단 발생 방지
						for (int refinement = 0; refinement < anticipationRefinements; refinement++)
						{
							float middle = (clearFraction + fraction) * 0.5f;
							predicted = Quaternion.SlerpUnclamped(Quaternion.identity, rotation, prediction * middle) * direction;
							float middleClearance = SafeDistance(target, predicted, probeRadius, desiredDistance);
							if (middleClearance >= desiredDistance)
								clearFraction = middle;
							else
							{
								fraction = middle;
								clearance = middleClearance;
							}
						}
						targetDistance = Mathf.Min(targetDistance, Mathf.Lerp(clearance, desiredDistance, fraction));
						break;
					}
				}
			}
			vcamState.previousDirection = direction;
			bool pullingIn = targetDistance < vcamState.currentDistance;
			float smoothTime = pullingIn ? 0f : smoothingTime;

			if (deltaTime > 0f && smoothTime > 0.0001f)
			{
				vcamState.currentDistance = Mathf.SmoothDamp(
					vcamState.currentDistance,
					targetDistance,
					ref vcamState.velocity,
					smoothTime,
					Mathf.Infinity,
					deltaTime);
			}
			else
			{
				vcamState.currentDistance = targetDistance;
				vcamState.velocity = 0f;
			}

			vcamState.debugTarget = target;
			vcamState.debugDirection = direction;
			vcamState.debugDesiredDistance = desiredDistance;
			vcamState.debugOccludedDistance = occludedDistance;
			vcamState.debugWasOccluded = occludedDistance < desiredDistance;

			stateByVcam[vcam] = vcamState;

			Vector3 position = target + (direction * vcamState.currentDistance);
			// 최소 거리에서도 땅 밑이면 마지막으로 띄움
			if (lookUp > 0f)
				position.y = Mathf.Max(position.y, floorHeight);
			state.RawPosition = position;

			if (showDebugGizmos)
			{
				Color rayColor = vcamState.debugWasOccluded ? hitColor : clearColor;
				// LookAt → 원래 의도 위치 (어두운 색 — "원거리 의도")
				Debug.DrawLine(target, target + (direction * desiredDistance), rayColor * 0.4f);
				// LookAt → 실제 카메라 위치 (밝은 색 — "현 carbon")
				Debug.DrawLine(target, target + (direction * vcamState.currentDistance), rayColor);
				if (vcamState.debugWasOccluded)
				{
					Vector3 hitPoint = target + (direction * occludedDistance);
					Debug.DrawLine(hitPoint + Vector3.up * 0.2f, hitPoint - Vector3.up * 0.2f, hitColor);
					Debug.DrawLine(hitPoint + Vector3.right * 0.2f, hitPoint - Vector3.right * 0.2f, hitColor);
					Debug.DrawLine(hitPoint + Vector3.forward * 0.2f, hitPoint - Vector3.forward * 0.2f, hitColor);
				}
			}
		}

		private float SafeDistance(Vector3 target, Vector3 direction, float radius, float distance, bool requestFade = false)
		{
			int count = Physics.SphereCastNonAlloc(target, radius, direction, HIT_BUFFER, distance, broadMask, triggerInteraction);
			RaycastHit[] hits = HIT_BUFFER;
			// NonAlloc 포화 시 전체 표본 재조회. 가까운 벽 누락 방지
			if (count == hits.Length)
			{
				hits = Physics.SphereCastAll(target, radius, direction, distance, broadMask, triggerInteraction);
				count = hits.Length;
			}
			for (int index = 0; index < count; index++)
			{
				if (FadeInsteadOfPull(hits[index].collider, requestFade))
					continue;
				if (hits[index].collider.GetComponentInParent<GroundSurface>() != null)
					distance = Mathf.Min(distance, Mathf.Max(0f, hits[index].distance - collisionPadding));
			}
			return distance;
		}

		/// <summary> 카메라가 대상보다 아래인 정도. 0 이면 수평 위, 1 이면 당기기만 사용 </summary>
		public static float LookUpWeight(Vector3 fromTarget, float blendRange)
			=> Mathf.Clamp01(-fromTarget.normalized.y / blendRange);

		/// <summary> 대상에서 direction 으로 나갈 때 floorHeight 위에 남는 거리 </summary>
		public static float LookUpDistance(float targetHeight, float directionY, float floorHeight, float minimum, float desired)
		{
			if (directionY >= 0f || float.IsNegativeInfinity(floorHeight))
				return desired;
			float limit = (targetHeight - floorHeight) / -directionY;
			return Mathf.Min(desired, Mathf.Max(minimum, limit));
		}

		// 카메라 자리의 CameraLiftGround 땅 기준, 띄울 높이 (m). 없으면 0
		// - 대상에서 카메라까지 트여 있으면 발밑 여유만 봄. 머리 위 지붕이나 다리는 안 셈
		// - 벽 (가파른 면) 이 막으면 0. 꼭대기로 튀지 않고 당기기가 맡음
		// - 언덕 (완만한 면) 이 막으면 그 언덕이 올라올 수 있는 높이까지만 봄
		private float GroundLift(Vector3 target, Vector3 position)
		{
			float probeHeight = 0.05f;
			Vector3 toCamera = position - target;
			if (TryGetLiftGround(target, toCamera, toCamera.magnitude, out RaycastHit blocking))
			{
				if (blocking.normal.y < Mathf.Cos(liftMaxSlope * Mathf.Deg2Rad))
					return 0f;
				Vector3 remaining = position - blocking.point;
				remaining.y = 0f;
				float highest = blocking.point.y + (remaining.magnitude * Mathf.Tan(liftMaxSlope * Mathf.Deg2Rad)) + 0.05f;
				probeHeight = Mathf.Min(groundProbeHeight, highest - position.y);
			}
			if (probeHeight <= 0f)
				return 0f;
			return TryGetLiftGround(position + (Vector3.up * probeHeight), Vector3.down, probeHeight + groundClearance, out RaycastHit ground)
				? Mathf.Max(0f, ground.point.y + groundClearance - position.y)
				: 0f;
		}

		// 가장 먼저 닿는 CameraLiftGround
		private bool TryGetLiftGround(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
		{
			nearest = default;
			RaycastHit[] hits = HIT_BUFFER;
			int count = Physics.RaycastNonAlloc(origin, direction, hits, distance, broadMask, QueryTriggerInteraction.Ignore);
			// NonAlloc 포화 시 전체 표본 재조회
			if (count == hits.Length)
			{
				hits = Physics.RaycastAll(origin, direction, distance, broadMask, QueryTriggerInteraction.Ignore);
				count = hits.Length;
			}
			bool found = false;
			for (int index = 0; index < count; index++)
			{
				if ((found && hits[index].distance >= nearest.distance) || hits[index].collider.GetComponentInParent<CameraLiftGround>() == null)
					continue;
				nearest = hits[index];
				found = true;
			}
			return found;
		}

		private static bool FadeInsteadOfPull(Collider surface, bool requestFade)
		{
			CameraFadeObstacle obstacle = surface.GetComponent<CameraFadeObstacle>();
			if (obstacle == null || obstacle.CanFade == false)
				return false;
			if (requestFade)
				obstacle.RequestFade();
			return true;
		}

		private Vector3 ResolveTarget(Vector3 target, float radius)
		{
			if (penetrationProbe == null)
			{
				GameObject probeObject = new("Camera clearance probe") { hideFlags = HideFlags.HideAndDontSave };
				penetrationProbe = probeObject.AddComponent<SphereCollider>();
				penetrationProbe.isTrigger = true;
				penetrationProbe.enabled = false;
			}
			penetrationProbe.radius = radius;
			for (int iteration = 0; iteration < overlapIterations; iteration++)
			{
				int count = Physics.OverlapSphereNonAlloc(target, radius, overlapBuffer, broadMask, triggerInteraction);
				Collider[] overlaps = overlapBuffer;
				if (count == overlaps.Length)
				{
					overlaps = Physics.OverlapSphere(target, radius, broadMask, triggerInteraction);
					count = overlaps.Length;
				}
				bool moved = false;
				for (int index = 0; index < count; index++)
				{
					Collider surface = overlaps[index];
					if (FadeInsteadOfPull(surface, true))
						continue;
					if (surface.GetComponentInParent<GroundSurface>() == null)
						continue;
					// 비활성 콜라이더의 침투 결과는 false. 계산 동안만 활성화, 물리 tick에는 비활성
					penetrationProbe.enabled = true;
					bool penetrating;
					Vector3 direction;
					float distance;
					try
					{
						penetrating = Physics.ComputePenetration(penetrationProbe, target, Quaternion.identity,
							surface, surface.transform.position, surface.transform.rotation, out direction, out distance);
					}
					finally
					{
						penetrationProbe.enabled = false;
					}
					if (penetrating)
					{
						target += direction * (distance + collisionPadding);
						moved = true;
					}
				}
				if (moved == false)
					break;
			}
			return target;
		}

		private void OnDrawGizmos()
		{
			if (showDebugGizmos == false)
				return;

			foreach (KeyValuePair<CinemachineVirtualCameraBase, VcamState> kv in stateByVcam)
			{
				VcamState s = kv.Value;
				Vector3 currentPos = s.debugTarget + (s.debugDirection * s.currentDistance);
				Vector3 desiredPos = s.debugTarget + (s.debugDirection * s.debugDesiredDistance);

				// 현재 카메라 위치 구체 (radius 시각화)
				Gizmos.color = s.debugWasOccluded ? hitColor : clearColor;
				Gizmos.DrawWireSphere(currentPos, cameraRadius);

				// 원래 의도 위치 구체 (어둡게)
				Gizmos.color = clearColor * 0.4f;
				Gizmos.DrawWireSphere(desiredPos, cameraRadius * 0.6f);

				// hit 지점 구체
				if (s.debugWasOccluded)
				{
					Vector3 hitPos = s.debugTarget + (s.debugDirection * s.debugOccludedDistance);
					Gizmos.color = hitColor;
					Gizmos.DrawWireSphere(hitPos, cameraRadius * 0.8f);
				}
			}
		}

		protected override void OnDestroy()
		{
			if (penetrationProbe != null)
			{
				if (Application.isPlaying)
					Destroy(penetrationProbe.gameObject);
				else
					DestroyImmediate(penetrationProbe.gameObject);
			}
			stateByVcam.Clear();
			base.OnDestroy();
		}
	}
}

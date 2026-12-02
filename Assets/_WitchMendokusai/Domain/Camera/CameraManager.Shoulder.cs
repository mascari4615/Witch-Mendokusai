using UnityEngine;

namespace WitchMendokusai
{
	// 전투 시야 (어깨 너머 자유 시점). 전투 상태 (CombatViewState) 중 좌클릭 누름 동안만 어깨 시점으로 전환, 떼거나 전투가 끝나면 평소 시점으로 복귀
	// - 평소 시점과의 차이는 MCamera 외부 구동 (BeginDriven, ApplyDriven) 으로 씀. 궤도 설정 (OrbitCameraProfile) 은 다른 주인의 것이라 안 씀
	// - 훑기, 이동, 탐험, 실내 (궤도 설정), 자유 위치 카메라가 쥔 동안은 즉시 양보. 대화 샷과 외부 임대는 부드럽게 나옴
	// - 터치 모드, 고정 시점 (PointAndClick), 1인칭, 쿼터뷰 스타일 (설정) 은 평소 시점 그대로
	// - 전투 시점 동안 휠은 어깨 거리 배율을 바꿈 (CameraManager.WheelZoom)
	public partial class CameraManager
	{
		[Header("전투 시야 (어깨 너머)")]
		[Tooltip("전투 중 판정 수치. 전투 행동 뒤 유지 시간")]
		[SerializeField] private CombatViewRules combatRules = new();

		[Tooltip("어깨 너머 시점 수치. 거리, 피벗 높이, FOV, 피치 한계, 전환 시간, 어깨 오프셋 단계")]
		[SerializeField] private ShoulderViewProfile shoulderProfile = new();

		private CombatViewState combatState;
		private CombatViewStyle combatStyle;
		private ShoulderSide shoulderSide;
		private int shoulderOffsetStep;
		private PlayerObject combatPlayer;
		private UnitHealth combatPlayerHealth;

		private MCamera shoulderCamera;
		private float shoulderProgress; // 0 (평소) 에서 1 (어깨) 까지 선형 진행. 출력은 SmoothStep 을 거침
		private bool shoulderWanted;
		private float shoulderPitch; // 어깨 시점의 마우스 기울기 (도, 아래가 양수). 평소 기울기 (pitch) 는 그대로 보존
		private float sprintFovFactor = 1f;
		private float sprintFovVelocity;
		private float shoulderLookScale = 1f;

		/// <summary> 전투 중 판정. 전투 행동 (공격, 스킬, 피격, 처치) 이 있을 때만 켜짐. 던전 여부와 무관, 터치 모드에서는 꺼짐 </summary>
		public void NotifyCombatAction() => combatState?.NotifyAction(Time.time);

		/// <summary> 전투 중 판정 상태 </summary>
		public CombatViewState CombatState => combatState;

		/// <summary> 어깨 시점이 켜져 있거나 들어가는 중. 몸 방향 (PlayerRotation) 이 물음 </summary>
		public bool IsShoulderViewActive => shoulderWanted && shoulderProgress > 0f;

		// 어깨 시점의 기울기가 섞이는 동안의 기울기. 평소에는 pitch 그대로
		private float EffectivePitch => shoulderProgress > 0f
			? Mathf.Lerp(pitch, shoulderPitch, Mathf.SmoothStep(0f, 1f, shoulderProgress))
			: pitch;

		private void InitCombatView()
		{
			combatState = new CombatViewState(combatRules);
			LoadCombatViewSettings();
			CombatViewSettings.Changed += LoadCombatViewSettings;
			EventBusBridge.Subscribe<MonsterKilledEvent>(OnMonsterKilledForCombat);
		}

		private void DisposeCombatView()
		{
			// 중복 인스턴스는 Awake 에서 파괴돼 InitCombatView 를 안 거쳤어도 플레이어 구독은 풀어야 함
			UnbindCombatPlayer();
			if (combatState == null)
				return;
			CombatViewSettings.Changed -= LoadCombatViewSettings;
			EventBusBridge.Unsubscribe<MonsterKilledEvent>(OnMonsterKilledForCombat);
		}

		private void LoadCombatViewSettings()
		{
			combatStyle = CombatViewSettings.Style;
			shoulderSide = CombatViewSettings.Side;
			shoulderOffsetStep = CombatViewSettings.OffsetStep;
		}

		private void BindCombatPlayer(Transform playerTransform)
		{
			UnbindCombatPlayer();
			combatPlayer = playerTransform.GetComponent<PlayerObject>();
			combatPlayerHealth = combatPlayer.Health;
			combatPlayerHealth.OnTakeDamage += OnPlayerDamagedForCombat;
		}

		private void UnbindCombatPlayer()
		{
			if (combatPlayerHealth != null)
				combatPlayerHealth.OnTakeDamage -= OnPlayerDamagedForCombat;
			combatPlayer = null;
			combatPlayerHealth = null;
		}

		// 가격 이벤트는 따로 없어 처치를 가격으로 셈. 공격과 스킬 사용은 PlayerRotation.NotifyAimActivity 가 NotifyCombatAction 으로 알림
		private void OnMonsterKilledForCombat(MonsterKilledEvent evt) => combatState.NotifyAction(Time.time);

		private void OnPlayerDamagedForCombat(DamageInfo damageInfo) => combatState.NotifyAction(Time.time);

		// 입력 처리 전. 전투 상태 갱신, 어깨 시점 진행 갱신, 구동 시작과 끝
		private void UpdateShoulderView()
		{
			if (curCamera == null || inputManager == null)
				return;

			bool hasPlayer = target != null && combatPlayer != null;
			combatState.Tick(Time.time, hasPlayer && inputManager.IsTouchMode == false);

			// 다른 주인이 카메라 값을 쥐면 그 주인이 현재 값에서 이어받음
			// 훑기, 이동, 실내 등 명시한 궤도 설정 (OrbitProfile) 은 양보. 탐험 시점 (연구소 안) 은 전투 시야가 덮음
			if (OrbitProfile != null || IsSweepView || IsFreePositionMode)
			{
				ReleaseShoulderView(false);
				return;
			}

			// 어깨 시점이 성립하지 않는 조작과 시점
			if (ControlMode != CameraControlMode.MouseLook || Perspective != CameraPerspective.ThirdPerson || inputManager.IsTouchMode)
			{
				ReleaseShoulderView(true);
				return;
			}

			// 전투 중 좌클릭 누름은 전투 행동의 연속. 누른 시간만큼 전투 유지
			bool isHoldingAim = isCursorLockedForLook && inputManager.IsMouseLeftButtonPressed;
			LogAimBlockedForDiagnosis(isHoldingAim);
			if (combatState.IsActive && isHoldingAim)
				combatState.NotifyAction(Time.time);

			// 견착: 전투 중 좌클릭 누름 동안만 어깨 시점. 전투 상태 자체는 카메라를 안 바꿈 (사용자 2026-12-02 23:33)
			shoulderWanted = combatState.IsActive
				&& isHoldingAim
				&& combatStyle == CombatViewStyle.Shoulder
				&& IsDialogueFocused == false
				&& IsExternallyControlled == false;

			float previousProgress = shoulderProgress;
			float step = shoulderProfile.BlendSeconds <= 0f ? 1f : Time.unscaledDeltaTime / shoulderProfile.BlendSeconds;
			shoulderProgress = Mathf.MoveTowards(shoulderProgress, shoulderWanted ? 1f : 0f, step);

			if (previousProgress <= 0f && shoulderProgress > 0f)
				BeginShoulderView();
			else if (previousProgress > 0f && shoulderProgress <= 0f)
				ReleaseShoulderView(true);
		}

		// 임시 진단 (2026-12-03): 좌클릭을 눌렀는데 견착이 안 켜질 때 이유를 콘솔에 남김. 원인 확인 뒤 지움
		private float nextAimBlockedLogTime;

		private void LogAimBlockedForDiagnosis(bool isHoldingAim)
		{
			bool isPressed = inputManager.IsMouseLeftButtonPressed;
			if (isPressed == false || (isHoldingAim && combatState.IsActive) || Time.unscaledTime < nextAimBlockedLogTime)
				return;
			nextAimBlockedLogTime = Time.unscaledTime + 1f;
			Debug.Log($"[ShoulderDiag] 좌클릭 누름, 견착 안 됨. combat={combatState.IsActive} lockedForLook={isCursorLockedForLook} focused={Application.isFocused} pointerUI={GameConditionBridge.Get(GameConditionType.IsPointerUIOpen)} paused={GameConditionBridge.Get(GameConditionType.IsPaused)} style={combatStyle} dialogue={IsDialogueFocused} external={IsExternallyControlled}");
		}

		private void BeginShoulderView()
		{
			shoulderCamera = curCamera;
			shoulderCamera.BeginDriven();
			shoulderPitch = shoulderProfile.ClampPitch(shoulderProfile.EntryPitch);
			sprintFovFactor = 1f;
			sprintFovVelocity = 0f;
			shoulderLookScale = 1f;
		}

		// 구동을 끝냄. restoreBase 거짓은 다른 주인이 현재 값에서 이어받는 경우
		private void ReleaseShoulderView(bool restoreBase)
		{
			shoulderWanted = false;
			shoulderProgress = 0f;
			shoulderLookScale = 1f;
			if (shoulderCamera == null)
				return;
			shoulderCamera.EndDriven(restoreBase);
			shoulderCamera = null;
		}

		// 시점 입력의 기울기 부분. 어깨 시점이 쥔 동안은 어깨 기울기, 아니면 평소 기울기
		private void ApplyPitchDelta(float delta)
		{
			if (IsShoulderViewActive)
				shoulderPitch = shoulderProfile.ClampPitch(shoulderPitch + delta);
			else
				pitch = Mathf.Clamp(pitch + delta, minPitch, maxPitch);
		}

		// 회전 뒤 최종 카메라 계산 앞. 평소 값과 어깨 값을 섞어 vcam 에 씀 (MCamera 의 평소 계산 뒤라 이 값이 이김)
		private void ApplyShoulderPose()
		{
			if (shoulderCamera == null || target == null)
				return;

			float blend = Mathf.SmoothStep(0f, 1f, shoulderProgress);
			shoulderZoomCurrent = Mathf.SmoothDamp(shoulderZoomCurrent, shoulderZoomTarget, ref shoulderZoomVelocity, shoulderWheelZoomSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
			bool isSprinting = combatPlayer.UnitStat[UnitStatType.IS_SPRINTING] > 0;
			float sprintTarget = isSprinting ? shoulderProfile.SprintFovMultiplier : 1f;
			sprintFovFactor = Mathf.SmoothDamp(sprintFovFactor, sprintTarget, ref sprintFovVelocity, shoulderProfile.SprintFovSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

			float localPitch = Mathf.Lerp(shoulderCamera.BaseLocalPitch, 0f, blend);
			float totalPitch = Mathf.Lerp(pitch, shoulderPitch, blend) + localPitch;
			ShoulderViewValues shoulder = shoulderProfile.Evaluate(totalPitch, sprintFovFactor, shoulderSide, shoulderOffsetStep);

			// 따라가는 점 (던전은 머리, 마을은 발) 이 달라도 피벗이 플레이어 발 위 PivotHeight 가 되게, 따라가는 점 기준으로 환산
			Transform follow = shoulderCamera.CinemachineCamera.Follow;
			Vector3 pivot = target.position + Vector3.up * shoulder.PivotHeight;
			Vector3 lateral = Quaternion.Euler(0f, yaw, 0f) * (Vector3.right * shoulder.LateralOffset);
			Vector3 shoulderOffset = Quaternion.Inverse(follow.rotation) * (pivot + lateral - follow.position);

			float fieldOfView = Mathf.Lerp(shoulderCamera.BaseFieldOfView, shoulder.FieldOfView, blend);
			shoulderCamera.ApplyDriven(
				Mathf.Lerp(shoulderCamera.BaseDistance, shoulder.Distance * shoulderZoomCurrent, blend),
				fieldOfView,
				Vector3.Lerp(shoulderCamera.BaseTargetOffset, shoulderOffset, blend),
				Vector3.Lerp(shoulderCamera.BaseDamping, shoulderProfile.FollowDamping, blend),
				localPitch);

			shoulderLookScale = Mathf.Lerp(1f, shoulderProfile.LookScale(fieldOfView, isSprinting), blend);
		}
	}
}

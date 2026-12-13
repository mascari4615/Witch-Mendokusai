using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 현재 보스 체력 표시. 보스 등장 사건으로 대상을 찾고 처치 뒤 숨김
	// 등장과 퇴장은 실제 시간으로 흐려지며 살짝 미끄러짐 (히트스톱 중에도 진행)
	public class UIBossHpBar : MonoBehaviour
	{
		[SerializeField] private Image hpBar;
		[SerializeField] private CanvasGroup canvasGroup;
		[SerializeField] private TextMeshProUGUI hpBarText;
		[SerializeField] private TextMeshProUGUI nameText;
		[SerializeField, Min(0f), Tooltip("나타나는 데 걸리는 시간 (초, 실제 시간)")] private float showSeconds = 0.35f;
		[SerializeField, Min(0f), Tooltip("사라지는 데 걸리는 시간 (초, 실제 시간)")] private float hideSeconds = 0.5f;
		[SerializeField, Tooltip("숨은 상태의 자리. 제자리에서 이만큼 떨어진 곳에서 미끄러져 들어옴 (캔버스 단위)")] private Vector2 hiddenOffset = new(0f, 24f);
		[SerializeField, Min(0.1f), Tooltip("체력 막대 보간 속도")] private float fillLerpSpeed = 10f;
		[SerializeField, Min(0f), Tooltip("피격 시 체력바 번쩍임과 펀치 지속 시간 (초, 실제 시간)")] private float hitFlashSeconds = 0.14f;
		[SerializeField, Tooltip("피격 시 체력바 번쩍임 색")] private Color hitFlashColor = new(1f, 0.92f, 0.72f, 1f);
		[SerializeField, Range(0f, 0.2f), Tooltip("피격 시 체력바 세로 펀치 크기 비율")] private float hitPunchScale = 0.045f;
		[SerializeField, Range(0f, 1f), Tooltip("저체력 강조 시작 비율")] private float lowHpThreshold = 0.25f;
		[SerializeField, Tooltip("저체력 맥동 강조 색")] private Color lowHpColor = new(1f, 0.22f, 0.22f, 1f);
		[SerializeField, Min(0f), Tooltip("저체력 맥동 속도 (초당 라디안)")] private float lowHpPulseSpeed = 7f;
		[SerializeField, Min(0f), Tooltip("피격 후 잔상 체력바가 머무는 시간 (초, 실제 시간)")] private float trailHoldSeconds = 0.22f;
		[SerializeField, Min(0.05f), Tooltip("잔상 체력바가 줄어드는 속도 (초당 비율)")] private float trailDrainSpeed = 0.9f;
		[SerializeField, Tooltip("잔상 체력바 색")] private Color trailBarColor = new(1f, 0.72f, 0.25f, 0.9f);
		[SerializeField, Min(0f), Tooltip("페이즈 전환 시 강조 지속 시간 (초, 실제 시간)")] private float phaseFlashSeconds = 0.32f;
		[SerializeField, Tooltip("페이즈 전환 시 강조 색")] private Color phaseFlashColor = new(1f, 0.42f, 0.24f, 1f);
		[SerializeField, Min(0f), Tooltip("보스 첫 등장 시 체력바 탄성 펀치 지속 시간 (초, 실제 시간)")] private float entrancePunchSeconds = 0.26f;
		[SerializeField, Range(0f, 0.25f), Tooltip("보스 첫 등장 시 체력바 확대 비율")] private float entrancePunchScale = 0.08f;

		private MonsterObject target;
		private int shownCurrent = -1;
		private int shownMax = -1;
		private float targetFill;
		private float displayedFill;
		private float trailFill;
		private float trailHoldRemaining;
		private float hitFlashRemaining;
		private float phaseFlashRemaining;
		private float entrancePunchRemaining;
		private int currentPhaseNumber = 1;
		private string baseBossName = string.Empty;
		private Image damageTrailBar;
		private Color baseBarColor = Color.white;
		private RectTransform slideTarget;
		private Vector2 restPosition;
		private Vector3 restScale = Vector3.one;
		// 0 숨음, 1 다 보임
		private float visibility;

		private void Awake()
		{
			slideTarget = (RectTransform)canvasGroup.transform;
			restPosition = slideTarget.anchoredPosition;
			restScale = slideTarget.localScale;
			if (hpBar != null)
			{
				baseBarColor = hpBar.color;
				EnsureDamageTrailBar();
			}
		}

		private void OnEnable()
		{
			EventBusBridge.Subscribe<BossSpawnedEvent>(OnBossSpawned);
			EventBusBridge.Subscribe<BossPhaseChangedEvent>(OnBossPhaseChanged);
			ApplyVisibility(0f);
			FindBoss();
		}

		private void OnDisable()
		{
			EventBusBridge.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
			EventBusBridge.Unsubscribe<BossPhaseChangedEvent>(OnBossPhaseChanged);
			target = null;
			hitFlashRemaining = 0f;
			phaseFlashRemaining = 0f;
			entrancePunchRemaining = 0f;
			trailHoldRemaining = 0f;
			currentPhaseNumber = 1;
			baseBossName = string.Empty;
			if (slideTarget != null)
				slideTarget.localScale = restScale;
			if (hpBar != null)
				hpBar.color = baseBarColor;
			ApplyVisibility(0f);
		}

		private void OnBossSpawned(BossSpawnedEvent evt) => FindBoss();

		private void OnBossPhaseChanged(BossPhaseChangedEvent evt)
		{
			if (target == null)
				return;
			if (evt.Monster != null && target.UnitData != evt.Monster)
				return;

			currentPhaseNumber = Mathf.Max(1, evt.PhaseNumber);
			if (nameText != null)
				nameText.text = FormatBossNameWithPhase(baseBossName, currentPhaseNumber);
			phaseFlashRemaining = phaseFlashSeconds;
			hitFlashRemaining = Mathf.Max(hitFlashRemaining, phaseFlashSeconds);
		}

		private void FindBoss()
		{
			target = null;
			List<GameObject> monsters = ObjectBufferManager.GetObjects(ObjectType.Monster);
			for (int i = 0; i < monsters.Count; i++)
			{
				GameObject monster = monsters[i];
				if (monster == null || monster.activeInHierarchy == false)
					continue;
				if (monster.TryGetComponent(out MonsterObject monsterObject) == false || monsterObject.UnitData.Type != MonsterType.Boss)
					continue;
				if (monsterObject.UnitStat[UnitStatType.HP_CUR] <= 0)
					continue;

				target = monsterObject;
				baseBossName = target.UnitData.Name;
				currentPhaseNumber = 1;
				nameText.text = FormatBossNameWithPhase(baseBossName, currentPhaseNumber);
				shownCurrent = -1;
				shownMax = -1;
				int max = target.UnitStat[UnitStatType.HP_MAX];
				int cur = target.UnitStat[UnitStatType.HP_CUR];
				targetFill = max > 0 ? Mathf.Clamp01((float)cur / max) : 0f;
				displayedFill = targetFill;
				trailFill = targetFill;
				trailHoldRemaining = 0f;
				phaseFlashRemaining = 0f;
				entrancePunchRemaining = entrancePunchSeconds;
				hpBar.fillAmount = displayedFill;
				if (damageTrailBar != null)
					damageTrailBar.fillAmount = trailFill;
				return;
			}
		}

		private void Update()
		{
			bool show = UpdateTarget();
			UpdateBarFeedback(show);
			float seconds = show ? showSeconds : hideSeconds;
			float goal = show ? 1f : 0f;
			if (Mathf.Approximately(visibility, goal))
				return;
			ApplyVisibility(seconds > 0f ? Mathf.MoveTowards(visibility, goal, Time.unscaledDeltaTime / seconds) : goal);
		}

		// 대상의 체력을 읽어 막대를 갱신. 보여야 하면 true
		private bool UpdateTarget()
		{
			if (target == null)
				return false;

			int current = target.UnitStat[UnitStatType.HP_CUR];
			int max = target.UnitStat[UnitStatType.HP_MAX];
			bool gone = target.gameObject.activeInHierarchy == false || current <= 0;
			if (gone)
			{
				FindBoss();
				if (target != null)
					return UpdateTarget();
				// 빈 막대로 사라짐
				targetFill = 0f;
				displayedFill = 0f;
				trailFill = 0f;
				hpBar.fillAmount = 0f;
				if (damageTrailBar != null)
					damageTrailBar.fillAmount = 0f;
				if (shownMax > 0)
					hpBarText.text = $"0 / {shownMax}";
				return false;
			}
			if (max <= 0)
				return false;

			if (current != shownCurrent || max != shownMax)
			{
				bool damaged = shownCurrent > 0 && current < shownCurrent;
				shownCurrent = current;
				shownMax = max;
				hpBarText.text = $"{current} / {max}";
				targetFill = Mathf.Clamp01((float)current / max);
				if (damaged)
				{
					hitFlashRemaining = hitFlashSeconds;
					trailHoldRemaining = trailHoldSeconds;
				}
				else if (targetFill > trailFill)
				{
					trailFill = targetFill;
					trailHoldRemaining = 0f;
				}
			}
			return true;
		}

		private void UpdateBarFeedback(bool show)
		{
			if (hpBar == null)
				return;
			float dt = Time.unscaledDeltaTime;
			if (hitFlashRemaining > 0f)
				hitFlashRemaining = Mathf.Max(0f, hitFlashRemaining - dt);
			if (phaseFlashRemaining > 0f)
				phaseFlashRemaining = Mathf.Max(0f, phaseFlashRemaining - dt);
			if (entrancePunchRemaining > 0f)
				entrancePunchRemaining = Mathf.Max(0f, entrancePunchRemaining - dt);
			if (show)
			{
				float lerpT = 1f - Mathf.Exp(-fillLerpSpeed * dt);
				displayedFill = Mathf.Lerp(displayedFill, targetFill, lerpT);
				if (Mathf.Abs(displayedFill - targetFill) < 0.001f)
					displayedFill = targetFill;
				hpBar.fillAmount = displayedFill;

				if (trailHoldRemaining > 0f)
					trailHoldRemaining = Mathf.Max(0f, trailHoldRemaining - dt);
				trailFill = ComputeDamageTrailFill(trailFill, targetFill, trailHoldRemaining, trailDrainSpeed, dt);
				if (damageTrailBar != null)
					damageTrailBar.fillAmount = trailFill;
			}
			float flashRatio = hitFlashSeconds > 0f ? Mathf.Clamp01(hitFlashRemaining / hitFlashSeconds) : 0f;
			float phaseRatio = phaseFlashSeconds > 0f ? Mathf.Clamp01(phaseFlashRemaining / phaseFlashSeconds) : 0f;
			Color activeFlashColor = phaseRatio > 0f ? Color.Lerp(hitFlashColor, phaseFlashColor, phaseRatio) : hitFlashColor;
			float activeFlashRatio = Mathf.Max(flashRatio, phaseRatio);
			hpBar.color = ComputeBarVisualColor(baseBarColor, lowHpColor, activeFlashColor, targetFill, lowHpThreshold, lowHpPulseSpeed, activeFlashRatio, Time.unscaledTime);
			if (slideTarget != null)
			{
				float hitPunch = ComputeHitPunchScale(activeFlashRatio, hitPunchScale * (phaseRatio > 0f ? 1.6f : 1f));
				float entranceRatio = entrancePunchSeconds > 0f ? Mathf.Clamp01(entrancePunchRemaining / entrancePunchSeconds) : 0f;
				float entrancePunch = ComputeHitPunchScale(entranceRatio, entrancePunchScale);
				float combinedY = hitPunch * entrancePunch;
				float combinedX = entrancePunch;
				slideTarget.localScale = new Vector3(restScale.x * combinedX, restScale.y * combinedY, restScale.z);
			}
		}

		// hpBar 바로 뒤에 잔상 체력바 동적 생성
		private void EnsureDamageTrailBar()
		{
			if (damageTrailBar != null || hpBar == null || hpBar.transform.parent == null)
				return;

			GameObject trailObj = new("BossHpDamageTrail");
			trailObj.transform.SetParent(hpBar.transform.parent, false);
			trailObj.transform.SetSiblingIndex(hpBar.transform.GetSiblingIndex());

			RectTransform srcRect = hpBar.rectTransform;
			RectTransform dstRect = trailObj.AddComponent<RectTransform>();
			dstRect.anchorMin = srcRect.anchorMin;
			dstRect.anchorMax = srcRect.anchorMax;
			dstRect.pivot = srcRect.pivot;
			dstRect.anchoredPosition = srcRect.anchoredPosition;
			dstRect.sizeDelta = srcRect.sizeDelta;
			dstRect.localRotation = srcRect.localRotation;
			dstRect.localScale = srcRect.localScale;

			Image trailImage = trailObj.AddComponent<Image>();
			trailImage.sprite = hpBar.sprite;
			trailImage.type = hpBar.type;
			trailImage.fillMethod = hpBar.fillMethod;
			trailImage.fillOrigin = hpBar.fillOrigin;
			trailImage.fillClockwise = hpBar.fillClockwise;
			trailImage.preserveAspect = hpBar.preserveAspect;
			trailImage.raycastTarget = false;
			trailImage.color = trailBarColor;
			trailImage.fillAmount = trailFill;
			damageTrailBar = trailImage;
		}

		// 피격 후 대기 시간이 끝난 뒤 잔상 체력바가 목표 비율까지 따라 내려오는 값 계산
		public static float ComputeDamageTrailFill(float currentTrailFill, float targetFill, float holdRemaining, float drainSpeed, float deltaTime)
		{
			float clampedTarget = Mathf.Clamp01(targetFill);
			float clampedCurrent = Mathf.Clamp01(currentTrailFill);
			if (clampedCurrent <= clampedTarget)
				return clampedTarget;
			if (holdRemaining > 0f || deltaTime <= 0f || drainSpeed <= 0f)
				return clampedCurrent;
			return Mathf.Max(clampedTarget, clampedCurrent - drainSpeed * deltaTime);
		}

		// 보스 이름에 2페이즈 이상 단계 표기 조합
		public static string FormatBossNameWithPhase(string bossName, int phaseNumber)
		{
			string safeName = string.IsNullOrEmpty(bossName) ? string.Empty : bossName;
			if (phaseNumber <= 1)
				return safeName;
			return string.IsNullOrEmpty(safeName) ? $"[PHASE {phaseNumber}]" : $"{safeName}  [PHASE {phaseNumber}]";
		}

		// 피격 번쩍임과 저체력 맥동을 합친 체력 막대 색
		public static Color ComputeBarVisualColor(Color baseColor, Color lowHpColor, Color hitFlashColor, float hpRatio, float lowHpThreshold, float lowHpPulseSpeed, float hitFlashRatio, float time)
		{
			Color color = baseColor;
			if (hpRatio > 0f && hpRatio <= lowHpThreshold && lowHpThreshold > 0f)
			{
				float pulse = 0.5f + 0.5f * Mathf.Sin(time * lowHpPulseSpeed);
				color = Color.Lerp(baseColor, lowHpColor, pulse * 0.65f);
			}
			if (hitFlashRatio > 0f)
				color = Color.Lerp(color, hitFlashColor, Mathf.Clamp01(hitFlashRatio));
			return color;
		}

		// 피격 순간 체력바 세로 펀치 배율
		public static float ComputeHitPunchScale(float hitFlashRatio, float punchScale)
			=> 1f + Mathf.Clamp01(hitFlashRatio) * Mathf.Max(0f, punchScale);

		private void ApplyVisibility(float value)
		{
			visibility = value;
			float eased = Mathf.SmoothStep(0f, 1f, value);
			canvasGroup.alpha = eased;
			slideTarget.anchoredPosition = restPosition + hiddenOffset * (1f - eased);
		}
	}
}

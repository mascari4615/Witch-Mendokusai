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

		private MonsterObject target;
		private int shownCurrent = -1;
		private int shownMax = -1;
		private float targetFill;
		private float displayedFill;
		private float hitFlashRemaining;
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
				baseBarColor = hpBar.color;
		}

		private void OnEnable()
		{
			EventBusBridge.Subscribe<BossSpawnedEvent>(OnBossSpawned);
			ApplyVisibility(0f);
			FindBoss();
		}

		private void OnDisable()
		{
			EventBusBridge.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
			target = null;
			hitFlashRemaining = 0f;
			if (slideTarget != null)
				slideTarget.localScale = restScale;
			if (hpBar != null)
				hpBar.color = baseBarColor;
			ApplyVisibility(0f);
		}

		private void OnBossSpawned(BossSpawnedEvent evt) => FindBoss();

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
				nameText.text = target.UnitData.Name;
				shownCurrent = -1;
				shownMax = -1;
				int max = target.UnitStat[UnitStatType.HP_MAX];
				int cur = target.UnitStat[UnitStatType.HP_CUR];
				targetFill = max > 0 ? Mathf.Clamp01((float)cur / max) : 0f;
				displayedFill = targetFill;
				hpBar.fillAmount = displayedFill;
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
				hpBar.fillAmount = 0f;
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
					hitFlashRemaining = hitFlashSeconds;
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
			if (show)
			{
				float lerpT = 1f - Mathf.Exp(-fillLerpSpeed * dt);
				displayedFill = Mathf.Lerp(displayedFill, targetFill, lerpT);
				if (Mathf.Abs(displayedFill - targetFill) < 0.001f)
					displayedFill = targetFill;
				hpBar.fillAmount = displayedFill;
			}
			float flashRatio = hitFlashSeconds > 0f ? Mathf.Clamp01(hitFlashRemaining / hitFlashSeconds) : 0f;
			hpBar.color = ComputeBarVisualColor(baseBarColor, lowHpColor, hitFlashColor, targetFill, lowHpThreshold, lowHpPulseSpeed, flashRatio, Time.unscaledTime);
			if (slideTarget != null)
			{
				float punch = ComputeHitPunchScale(flashRatio, hitPunchScale);
				slideTarget.localScale = new Vector3(restScale.x, restScale.y * punch, restScale.z);
			}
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

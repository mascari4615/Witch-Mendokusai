using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 아래 가운데 체력 묶음: 레벨과 체력 숫자 한 줄, 그 아래 얇은 체력 막대와 더 얇은 경험치 막대. 그리기만 맡고 값은 PlayerVitalsHudBinder 가 넘김
	// 체력이 줄면 앞 막대는 바로, 뒤 막대는 늦게 따라 줄고 숫자가 흔들림. 모양과 시간은 PlayerVitalsHud.uss
	public class PlayerVitalsHud : VisualElement
	{
		public const string USS_ROOT = "wm-vitals";
		public const string USS_HIT = USS_ROOT + "--hit";
		public const string USS_LOW = USS_ROOT + "--low";
		public const string USS_EXTRA_ROW = USS_ROOT + "--extra-row";
		public const string USS_ROW = USS_ROOT + "__row";
		public const string USS_LEVEL_NAME = USS_ROOT + "__level-name";
		public const string USS_LEVEL = USS_ROOT + "__level";
		public const string USS_HEALTH = USS_ROOT + "__health";
		public const string USS_HEALTH_MAX = USS_ROOT + "__health-max";
		public const string USS_BAR = USS_ROOT + "__bar";
		public const string USS_TRAIL = USS_ROOT + "__trail";
		public const string USS_FILL = USS_ROOT + "__fill";
		public const string USS_EXP = USS_ROOT + "__exp";
		public const string USS_EXP_FILL = USS_ROOT + "__exp-fill";
		public const string USS_EXP_FILL_INSTANT = USS_EXP_FILL + "--instant";

		private const string LEVEL_NAME = "LV";

		private static readonly CustomStyleProperty<int> HIT_MILLISECONDS_PROPERTY = new("--wm-vitals-hit-milliseconds");
		private static readonly CustomStyleProperty<float> LOW_RATIO_PROPERTY = new("--wm-vitals-low-ratio");

		private readonly VisualElement healthTrail = MakePart(USS_TRAIL);
		private readonly VisualElement healthFill = MakePart(USS_FILL);
		private readonly VisualElement expFill = MakePart(USS_EXP_FILL);
		private readonly SoftShadowLabel levelLabel = MakeLabel(USS_LEVEL);
		private readonly SoftShadowLabel healthLabel = MakeLabel(USS_HEALTH);
		private readonly SoftShadowLabel healthMaxLabel = MakeLabel(USS_HEALTH_MAX);

		private int hitMilliseconds;
		private float lowRatio;
		private IVisualElementScheduledItem hitOff;
		private bool hasShown;
		private PlayerVitals shown;

		public PlayerVitalsHud()
		{
			name = "PlayerVitalsHud";
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_ROOT);

			SoftShadowLabel levelName = MakeLabel(USS_LEVEL_NAME);
			levelName.Text = LEVEL_NAME;
			VisualElement row = MakePart(USS_ROW);
			row.Add(levelName);
			row.Add(levelLabel);
			row.Add(healthLabel);
			row.Add(healthMaxLabel);

			VisualElement bar = MakePart(USS_BAR);
			bar.Add(healthTrail);
			bar.Add(healthFill);

			VisualElement exp = MakePart(USS_EXP);
			exp.Add(expFill);

			Add(row);
			Add(bar);
			Add(exp);

			RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
		}

		private void OnCustomStyleResolved(CustomStyleResolvedEvent styleEvent)
		{
			// USS 에 값이 없으면 바로 실패. 수치를 코드에 따로 박지 않음
			if (styleEvent.customStyle.TryGetValue(HIT_MILLISECONDS_PROPERTY, out hitMilliseconds) == false)
				throw new InvalidOperationException("PlayerVitalsHud.uss 에 --wm-vitals-hit-milliseconds 없음");
			if (styleEvent.customStyle.TryGetValue(LOW_RATIO_PROPERTY, out lowRatio) == false)
				throw new InvalidOperationException("PlayerVitalsHud.uss 에 --wm-vitals-low-ratio 없음");
			ApplyLow();
		}

		// 시험과 USS 없는 화면용. 스타일 대신 값을 직접 지정
		public void SetThresholds(int hitHoldMilliseconds, float lowHealthRatio)
		{
			hitMilliseconds = hitHoldMilliseconds;
			lowRatio = lowHealthRatio;
		}

		// 인물에 따라 붙는 맨 아래 줄 (숙련 막대). 체력 줄이 그만큼 올라감. 먼저 그려서 연출이 체력 숫자와 막대를 덮지 않음
		public void AttachExtraRow(VisualElement extraRow)
		{
			Insert(0, extraRow);
			AddToClassList(USS_EXTRA_ROW);
		}

		public void DetachExtraRow(VisualElement extraRow)
		{
			extraRow.RemoveFromHierarchy();
			RemoveFromClassList(USS_EXTRA_ROW);
		}

		// 인물이 바뀌면 다음 값은 반응 없이 바로 채움
		public void ResetShown() => hasShown = false;

		public void Show(PlayerVitals vitals)
		{
			if (hasShown && vitals.Equals(shown))
				return;

			PlayerVitals previous = shown;
			bool isFirst = hasShown == false;
			shown = vitals;
			hasShown = true;

			levelLabel.Text = vitals.Level.ToString();
			healthLabel.Text = vitals.Health.ToString();
			healthMaxLabel.Text = "/ " + vitals.HealthMax;

			// 앞뒤 막대는 같은 너비를 받고, 늦게 따라가는 차이는 USS transition
			Length healthWidth = Length.Percent(vitals.HealthRatio * 100f);
			healthFill.style.width = healthWidth;
			healthTrail.style.width = healthWidth;

			// 레벨이 오르면 경험치는 뒤로 흐르지 않고 바로 새 값
			expFill.EnableInClassList(USS_EXP_FILL_INSTANT, isFirst || vitals.Level != previous.Level);
			expFill.style.width = Length.Percent(vitals.ExpRatio * 100f);

			ApplyLow();
			if (isFirst == false && vitals.Health < previous.Health)
				PlayHit();
		}

		private void ApplyLow() => EnableInClassList(USS_LOW, hasShown && shown.HealthRatio <= lowRatio);

		// 클래스를 잠깐 켰다 끔. 돌아오는 움직임은 USS transition
		private void PlayHit()
		{
			hitOff?.Pause();
			AddToClassList(USS_HIT);
			hitOff = schedule.Execute(() => RemoveFromClassList(USS_HIT)).StartingIn(hitMilliseconds);
		}

		private static VisualElement MakePart(string className)
		{
			VisualElement part = new() { pickingMode = PickingMode.Ignore };
			part.AddToClassList(className);
			return part;
		}

		private static SoftShadowLabel MakeLabel(string className)
		{
			SoftShadowLabel label = new();
			label.AddToClassList(className);
			return label;
		}
	}
}

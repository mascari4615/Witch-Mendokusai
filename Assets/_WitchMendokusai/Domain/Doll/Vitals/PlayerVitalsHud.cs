using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 왼쪽 아래 체력 묶음: 마름모 초상, 그 둘레를 도는 경험치, 아래 꼭지의 레벨, 오른쪽으로 뻗은 체력 띠. 그리기만 맡고 값은 PlayerVitalsHudBinder 가 넘김
	// 체력이 줄면 앞 띠는 바로, 뒤 띠는 늦게 따라 줄고 초상이 흔들림. 모양과 시간은 PlayerVitalsHud.uss
	public class PlayerVitalsHud : VisualElement
	{
		public const string USS_ROOT = "wm-vitals";
		public const string USS_HIT = USS_ROOT + "--hit";
		public const string USS_LOW = USS_ROOT + "--low";
		public const string USS_PORTRAIT = USS_ROOT + "__portrait";
		public const string USS_MASK = USS_ROOT + "__mask";
		public const string USS_FACE = USS_ROOT + "__face";
		public const string USS_HURT = USS_ROOT + "__hurt";
		public const string USS_PORTRAIT_BACK = USS_ROOT + "__portrait-back";
		public const string USS_PORTRAIT_RIM = USS_ROOT + "__portrait-rim";
		public const string USS_EXP = USS_ROOT + "__exp";
		public const string USS_LEVEL_PLATE = USS_ROOT + "__level-plate";
		public const string USS_BODY = USS_ROOT + "__body";
		public const string USS_ROW = USS_ROOT + "__row";
		public const string USS_LEVEL = USS_ROOT + "__level";
		public const string USS_HEALTH = USS_ROOT + "__health";
		public const string USS_HEALTH_MAX = USS_ROOT + "__health-max";
		public const string USS_TRACK = USS_ROOT + "__track";
		public const string USS_BAR = USS_ROOT + "__bar";
		public const string USS_DANGER_MARK = USS_ROOT + "__danger-mark";
		public const string USS_TRAIL = USS_ROOT + "__trail";
		public const string USS_FILL = USS_ROOT + "__fill";

		private static readonly CustomStyleProperty<int> HIT_MILLISECONDS_PROPERTY = new("--wm-vitals-hit-milliseconds");
		private static readonly CustomStyleProperty<float> LOW_RATIO_PROPERTY = new("--wm-vitals-low-ratio");

		private readonly VisualElement face = MakePart(USS_FACE);
		private readonly VisualElement healthTrail = MakePlate(USS_TRAIL, isLeftFlat: true);
		private readonly VisualElement healthFill = MakePlate(USS_FILL, isLeftFlat: true);
		private readonly DiamondGauge expGauge = new();
		private readonly Label levelLabel = MakeLabel(USS_LEVEL);
		private readonly Label healthLabel = MakeLabel(USS_HEALTH);
		private readonly Label healthMaxLabel = MakeLabel(USS_HEALTH_MAX);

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

			VisualElement mask = MakePart(USS_MASK);
			mask.Add(face);
			mask.Add(MakePart(USS_HURT));
			VisualElement portrait = MakePart(USS_PORTRAIT);
			expGauge.AddToClassList(USS_EXP);
			VisualElement levelPlate = MakePlate(USS_LEVEL_PLATE);
			levelPlate.Add(levelLabel);
			portrait.Add(MakePlate(USS_PORTRAIT_BACK));
			portrait.Add(mask);
			// 테가 얼굴을 자른 가장자리를 덮음
			portrait.Add(MakePlate(USS_PORTRAIT_RIM));
			portrait.Add(expGauge);
			portrait.Add(levelPlate);

			VisualElement row = MakePart(USS_ROW);
			row.Add(healthLabel);
			row.Add(healthMaxLabel);

			VisualElement bar = MakePart(USS_BAR);
			bar.Add(healthTrail);
			bar.Add(healthFill);
			bar.Add(MakePlate(USS_DANGER_MARK, isLeftFlat: true));

			VisualElement body = MakePart(USS_BODY);
			body.Add(MakePlate(USS_TRACK, isLeftFlat: true));
			body.Add(bar);
			body.Add(row);
			// 띠의 왼쪽 끝이 초상 밑으로 들어가서 초상이 나중
			Add(body);
			Add(portrait);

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

		// 인물이 바뀌면 다음 값은 반응 없이 바로 채움
		public void SetPortrait(Sprite portrait)
		{
			face.style.backgroundImage = new StyleBackground(portrait);
			hasShown = false;
		}

		// 3D 모델에서 찍은 얼굴. 같은 인물을 다시 찍은 것이라 체력 반응은 그대로
		public void SetPortraitTexture(Texture portrait)
		{
			face.style.backgroundImage = portrait is RenderTexture renderTexture
				? new StyleBackground(Background.FromRenderTexture(renderTexture))
				: new StyleBackground(StyleKeyword.None);
		}

		public void Show(PlayerVitals vitals)
		{
			if (hasShown && vitals.Equals(shown))
				return;

			PlayerVitals previous = shown;
			bool isFirst = hasShown == false;
			shown = vitals;
			hasShown = true;

			levelLabel.text = vitals.Level.ToString();
			healthLabel.text = vitals.Health.ToString();
			healthMaxLabel.text = "/ " + vitals.HealthMax;

			// 앞뒤 띠는 같은 너비를 받고, 늦게 따라가는 차이는 USS transition
			Length healthWidth = Length.Percent(vitals.HealthRatio * 100f);
			healthFill.style.width = healthWidth;
			healthTrail.style.width = healthWidth;

			// 레벨이 오르면 경험치는 뒤로 흐르지 않고 바로 새 값
			expGauge.SetRatio(vitals.ExpRatio, isFirst || vitals.Level != previous.Level);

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

		private static VisualElement MakePart(params string[] classNames)
		{
			VisualElement part = new() { pickingMode = PickingMode.Ignore };
			foreach (string className in classNames)
				part.AddToClassList(className);
			return part;
		}

		private static VisualElement MakePlate(string className, bool isLeftFlat = false)
		{
			DiamondPlate plate = new(isLeftFlat);
			plate.AddToClassList(className);
			return plate;
		}

		private static Label MakeLabel(string className)
		{
			Label label = new() { pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);
			return label;
		}
	}
}

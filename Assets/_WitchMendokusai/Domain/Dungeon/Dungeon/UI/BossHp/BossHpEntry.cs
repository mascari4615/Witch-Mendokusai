using System;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 보스 하나의 이름, 페이즈 (작은 마름모, 지난 단계까지 채움), 체력 막대. 그리기만 맡음. 모양과 시간은 BossHpHud.uss
	// 체력이 줄면 앞 막대는 바로, 뒤 막대는 늦게 따라 줄고 앞 막대가 번쩍임
	public class BossHpEntry : VisualElement
	{
		public const string USS_ROOT = "wm-boss-hp__entry";
		// 나타나기 전과 사라지는 중
		public const string USS_OUT = USS_ROOT + "--out";
		public const string USS_HIT = USS_ROOT + "--hit";
		public const string USS_PHASE_CHANGED = USS_ROOT + "--phase";
		public const string USS_LOW = USS_ROOT + "--low";
		public const string USS_HEAD = "wm-boss-hp__head";
		public const string USS_NAME = "wm-boss-hp__name";
		public const string USS_PIPS = "wm-boss-hp__pips";
		public const string USS_PIP = "wm-boss-hp__pip";
		public const string USS_PIP_ON = USS_PIP + "--on";
		public const string USS_BAR = "wm-boss-hp__bar";
		public const string USS_TRAIL = "wm-boss-hp__trail";
		public const string USS_FILL = "wm-boss-hp__fill";

		private static readonly CustomStyleProperty<int> HIT_MILLISECONDS_PROPERTY = new("--wm-boss-hp-hit-milliseconds");
		private static readonly CustomStyleProperty<int> PHASE_MILLISECONDS_PROPERTY = new("--wm-boss-hp-phase-milliseconds");
		private static readonly CustomStyleProperty<int> OUT_MILLISECONDS_PROPERTY = new("--wm-boss-hp-out-milliseconds");
		private static readonly CustomStyleProperty<float> LOW_RATIO_PROPERTY = new("--wm-boss-hp-low-ratio");

		private readonly VisualElement pips = MakePart(USS_PIPS);
		private readonly VisualElement trail = MakePart(USS_TRAIL);
		private readonly VisualElement fill = MakePart(USS_FILL);
		private int hitMilliseconds;
		private int phaseMilliseconds;
		private int outMilliseconds;
		private float lowRatio;
		private IVisualElementScheduledItem hitOff;
		private IVisualElementScheduledItem phaseOff;
		// 0 보다 작으면 아직 값 없음
		private float shownRatio = -1f;

		public int Phase { get; private set; } = 1;
		public float Ratio => shownRatio;

		/// <param name="phaseCount">단계 수. 하나뿐이면 마름모 없음</param>
		public BossHpEntry(string bossName, int phaseCount)
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_ROOT);
			AddToClassList(USS_OUT);

			SoftShadowLabel nameLabel = new() { Text = bossName };
			nameLabel.AddToClassList(USS_NAME);
			VisualElement head = MakePart(USS_HEAD);
			head.Add(nameLabel);
			head.Add(pips);
			for (int i = 0; phaseCount > 1 && i < phaseCount; i++)
				pips.Add(MakePart(USS_PIP));
			FillPips();

			VisualElement bar = MakePart(USS_BAR);
			bar.Add(trail);
			bar.Add(fill);
			Add(head);
			Add(bar);

			RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
			// 숨은 모습이 한 번 그려진 뒤에 떼야 USS transition 이 돎
			RegisterCallbackOnce<GeometryChangedEvent>(_ => schedule.Execute(() => RemoveFromClassList(USS_OUT)));
		}

		private void OnCustomStyleResolved(CustomStyleResolvedEvent styleEvent)
		{
			// USS 에 값이 없으면 바로 실패. 수치를 코드에 따로 박지 않음
			if (styleEvent.customStyle.TryGetValue(HIT_MILLISECONDS_PROPERTY, out hitMilliseconds) == false)
				throw new InvalidOperationException("BossHpHud.uss 에 --wm-boss-hp-hit-milliseconds 없음");
			if (styleEvent.customStyle.TryGetValue(PHASE_MILLISECONDS_PROPERTY, out phaseMilliseconds) == false)
				throw new InvalidOperationException("BossHpHud.uss 에 --wm-boss-hp-phase-milliseconds 없음");
			if (styleEvent.customStyle.TryGetValue(OUT_MILLISECONDS_PROPERTY, out outMilliseconds) == false)
				throw new InvalidOperationException("BossHpHud.uss 에 --wm-boss-hp-out-milliseconds 없음");
			if (styleEvent.customStyle.TryGetValue(LOW_RATIO_PROPERTY, out lowRatio) == false)
				throw new InvalidOperationException("BossHpHud.uss 에 --wm-boss-hp-low-ratio 없음");
			ApplyLow();
		}

		// 시험과 USS 없는 화면용
		public void SetLowRatio(float ratio) => lowRatio = ratio;

		public void SetRatio(float ratio)
		{
			if (ratio == shownRatio)
				return;
			bool isDamaged = ratio < shownRatio;
			shownRatio = ratio;
			// 앞뒤 막대는 같은 너비를 받고, 늦게 따라가는 차이는 USS transition
			Length width = Length.Percent(ratio * 100f);
			fill.style.width = width;
			trail.style.width = width;
			ApplyLow();
			if (isDamaged)
				Flash(USS_HIT, hitMilliseconds, ref hitOff);
		}

		public void SetPhase(int phase)
		{
			Phase = phase;
			FillPips();
			Flash(USS_PHASE_CHANGED, phaseMilliseconds, ref phaseOff);
		}

		// 빈 막대로 사라짐
		public void Leave()
		{
			SetRatio(0f);
			AddToClassList(USS_OUT);
			schedule.Execute(RemoveFromHierarchy).StartingIn(outMilliseconds);
		}

		private void FillPips()
		{
			for (int i = 0; i < pips.childCount; i++)
				pips[i].EnableInClassList(USS_PIP_ON, i < Phase);
		}

		private void ApplyLow() => EnableInClassList(USS_LOW, shownRatio >= 0f && shownRatio <= lowRatio);

		// 클래스를 잠깐 켰다 끔. 돌아오는 움직임은 USS transition
		private void Flash(string className, int milliseconds, ref IVisualElementScheduledItem off)
		{
			off?.Pause();
			AddToClassList(className);
			off = schedule.Execute(() => RemoveFromClassList(className)).StartingIn(milliseconds);
		}

		private static VisualElement MakePart(string className)
		{
			VisualElement part = new() { pickingMode = PickingMode.Ignore };
			part.AddToClassList(className);
			return part;
		}
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 던전 오른쪽 위 묶음: 남은 시간, 난이도와 다음 단계 막대, 목표, 다음 정예나 웨이브. 그리기만 맡고 값은 UIDungeonRuntime 이 넘김
	// 모든 줄의 왼쪽 끝과 오른쪽 끝이 막대와 같음. 모양과 시간은 DungeonRunHud.uss
	public class DungeonRunHud : VisualElement
	{
		public const string USS_ROOT = "wm-run-hud";
		public const string USS_FEVER = USS_ROOT + "--fever";
		public const string USS_ROW = USS_ROOT + "__row";
		public const string USS_TIME_ROW = USS_ROOT + "__time-row";
		public const string USS_STATE = USS_ROOT + "__state";
		public const string USS_TIME = USS_ROOT + "__time";
		public const string USS_NAME = USS_ROOT + "__name";
		public const string USS_VALUE = USS_ROOT + "__value";
		public const string USS_FILL = USS_ROOT + "__fill";
		public const string USS_DIFFICULTY = USS_ROOT + "__difficulty";
		public const string USS_STEP_BAR = USS_ROOT + "__step-bar";
		public const string USS_OBJECTIVES = USS_ROOT + "__objectives";
		public const string USS_CHECK = USS_ROOT + "__check";
		public const string USS_OBJECTIVE_DONE = USS_ROOT + "__objective--done";
		public const string USS_NEXT = USS_ROOT + "__next";
		public const string USS_NEXT_SOON = USS_NEXT + "--soon";
		public const string USS_NEXT_ICON = USS_ROOT + "__next-icon";
		// 숫자나 이름이 잠깐 커짐
		public const string USS_PULSE = USS_ROOT + "__pulse";

		private static readonly CustomStyleProperty<int> PULSE_MILLISECONDS_PROPERTY = new("--wm-run-hud-pulse-milliseconds");

		private readonly SoftShadowLabel state = MakeLabel(USS_STATE);
		private readonly SoftShadowLabel time = MakeLabel(USS_TIME);
		private readonly SoftShadowLabel difficulty = MakeLabel(USS_NAME);
		private readonly SoftShadowLabel difficultyRemain = MakeLabel(USS_VALUE);
		private readonly VisualElement stepFill = MakePart(USS_FILL);
		private readonly VisualElement objectives = MakePart(USS_OBJECTIVES);
		private readonly List<SoftShadowLabel> objectiveNames = new();
		private readonly VisualElement next = MakePart(USS_ROW);
		private readonly VisualElement nextIcon = MakePart(USS_NEXT_ICON);
		private readonly SoftShadowLabel nextName = MakeLabel(USS_NAME);
		private readonly SoftShadowLabel nextRemain = MakeLabel(USS_VALUE);

		private int pulseMilliseconds;

		public DungeonRunHud()
		{
			name = "DungeonRunHud";
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_ROOT);

			VisualElement timeRow = MakePart(USS_TIME_ROW);
			timeRow.Add(state);
			timeRow.Add(time);

			VisualElement difficultyRow = MakePart(USS_ROW);
			difficultyRow.AddToClassList(USS_DIFFICULTY);
			difficultyRow.Add(difficulty);
			difficultyRow.Add(difficultyRemain);

			VisualElement stepBar = MakePart(USS_STEP_BAR);
			stepBar.Add(stepFill);

			next.AddToClassList(USS_NEXT);
			next.Add(nextIcon);
			next.Add(nextName);
			next.Add(nextRemain);
			HideNextEvent();

			Add(timeRow);
			Add(difficultyRow);
			Add(stepBar);
			Add(objectives);
			Add(next);

			RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
		}

		private void OnCustomStyleResolved(CustomStyleResolvedEvent styleEvent)
		{
			// USS 에 값이 없으면 바로 실패. 수치를 코드에 따로 박지 않음
			if (styleEvent.customStyle.TryGetValue(PULSE_MILLISECONDS_PROPERTY, out pulseMilliseconds) == false)
				throw new InvalidOperationException("DungeonRunHud.uss 에 --wm-run-hud-pulse-milliseconds 없음");
		}

		public void SetVisible(bool isVisible) => style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

		/// <param name="stateText">시간 왼쪽의 상태 (피버, 도전 종, 보스전). 없으면 빈 글자</param>
		public void SetTime(string timeText, string stateText, bool isFever)
		{
			time.Text = timeText;
			state.Text = stateText;
			EnableInClassList(USS_FEVER, isFever);
		}

		public void PulseTime() => Pulse(time);

		public void SetDifficulty(string difficultyName, Color color)
		{
			difficulty.Text = difficultyName;
			stepFill.style.backgroundColor = color;
		}

		public void PulseDifficulty() => Pulse(difficulty);

		public void SetDifficultyProgress(float ratio) => SetFill(stepFill, ratio);

		public void SetDifficultyRemain(string remainText) => difficultyRemain.Text = remainText;

		public void SetObjectiveCount(int count)
		{
			while (objectiveNames.Count < count)
			{
				SoftShadowLabel objectiveName = MakeLabel(USS_NAME);
				VisualElement row = MakePart(USS_ROW);
				row.Add(MakePart(USS_CHECK));
				row.Add(objectiveName);
				objectives.Add(row);
				objectiveNames.Add(objectiveName);
			}
			while (objectiveNames.Count > count)
			{
				objectives.RemoveAt(objectiveNames.Count - 1);
				objectiveNames.RemoveAt(objectiveNames.Count - 1);
			}
		}

		public void SetObjective(int index, string objectiveName, bool isDone)
		{
			objectiveNames[index].Text = objectiveName;
			objectives[index].EnableInClassList(USS_OBJECTIVE_DONE, isDone);
		}

		public void SetNextEvent(UnityEngine.Sprite icon, string eventName, string remainText)
		{
			next.style.display = DisplayStyle.Flex;
			nextIcon.style.backgroundImage = new StyleBackground(icon);
			nextName.Text = eventName;
			nextRemain.Text = remainText;
		}

		/// <param name="scale">임박 맥동 배율. 줄 폭은 그대로 두고 남은 시간만 커짐</param>
		public void SetNextEventSoon(bool isSoon, float scale)
		{
			next.EnableInClassList(USS_NEXT_SOON, isSoon);
			nextRemain.style.scale = new Scale(new Vector2(scale, scale));
		}

		public void HideNextEvent() => next.style.display = DisplayStyle.None;

		private static void SetFill(VisualElement fill, float ratio) => fill.style.width = Length.Percent(Mathf.Clamp01(ratio) * 100f);

		// 클래스를 잠깐 켰다 끔. 돌아오는 움직임은 USS transition
		private void Pulse(VisualElement target)
		{
			target.AddToClassList(USS_PULSE);
			target.schedule.Execute(() => target.RemoveFromClassList(USS_PULSE)).StartingIn(pulseMilliseconds);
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

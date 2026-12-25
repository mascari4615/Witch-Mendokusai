using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 결과 화면의 값 하나: 이름, 신기록 표시, 세어 올라가는 숫자
	public class ResultValue
	{
		public const string USS_RECORD_ON = "wm-result__record--on";

		private readonly VisualElement root;
		private readonly VisualElement number;
		private readonly Label valueLabel;
		private readonly Label recordLabel;
		private readonly Func<int, string> format;

		public string Text => valueLabel.text;
		public bool IsRecordShown => recordLabel.ClassListContains(USS_RECORD_ON);

		public ResultValue(VisualElement parent, string valueName, Func<int, string> format)
		{
			this.format = format;
			root = MenuWindow.Part(parent, "wm-result__value");
			VisualElement head = MenuWindow.Part(root, "wm-result__value-head");
			MenuWindow.Text(head, "wm-result__name").text = valueName;
			recordLabel = MenuWindow.Text(head, "wm-result__record");
			recordLabel.text = "신기록";
			number = MenuWindow.Part(root, "wm-result__number");
			valueLabel = MenuWindow.Text(number, "wm-result__number-text");
		}

		public void AddCoin()
		{
			VisualElement coin = MenuWindow.Part(number, "wm-menu-coin");
			coin.SendToBack();
		}

		/// <summary>start 에 나타나 duration 동안 세고, 다 세면 신기록 표시</summary>
		public void AppendTo(Sequence sequence, int target, bool isRecord, float start, float duration)
		{
			root.AddToClassList(DungeonResultPanel.USS_VALUE_HIDDEN);
			recordLabel.RemoveFromClassList(USS_RECORD_ON);
			number.style.scale = StyleKeyword.Null;
			valueLabel.text = format(0);
			int current = 0;
			sequence.InsertCallback(start, () => root.RemoveFromClassList(DungeonResultPanel.USS_VALUE_HIDDEN));
			sequence.Insert(start, DOTween.To(() => current, value =>
			{
				current = value;
				valueLabel.text = format(value);
			}, target, duration).SetEase(Ease.OutQuad));
			sequence.InsertCallback(start + duration, () =>
			{
				valueLabel.text = format(target);
				recordLabel.EnableInClassList(USS_RECORD_ON, isRecord);
			});
		}

		public void Celebrate(float amount, float duration, object tweenTarget)
		{
			float progress = 0f;
			DOTween.To(() => progress, value =>
			{
				progress = value;
				number.style.scale = new Scale(Vector2.one * (1f + amount * Mathf.Sin(value * Mathf.PI)));
			}, 1f, duration).SetUpdate(true).SetTarget(tweenTarget);
			UISparkle.Burst(number);
		}
	}
}

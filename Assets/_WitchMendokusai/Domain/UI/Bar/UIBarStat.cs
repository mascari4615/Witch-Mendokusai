using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	public abstract class UIBarStat<T> : MonoBehaviour where T : System.Enum
	{
		[SerializeField] private Image bar;
		[SerializeField] private TextMeshProUGUI text;

		[SerializeField] private T curType;
		[SerializeField] private T maxType;
		[SerializeField] private T textType;

		[SerializeField] private float lerpSpeed = 5f;
		[SerializeField] private bool isExpType;
		[SerializeField] private string textFormat = "{0}";

		private Stat<T> currentStat;
		private bool isLerping;
		private float lerpOrigin;
		private float lerpTarget;
		private float lerpT;
		private int lastTextValue;
		private int lastMaxValue;
		private bool hasAppliedText;

		private int Text => currentStat[textType];
		private int Cur => currentStat[curType];
		private int Max => currentStat[maxType];

		protected void BindStat(Stat<T> stat)
		{
			if (currentStat != null)
			{
				currentStat.RemoveListener(textType, UpdateUI);
				currentStat.RemoveListener(curType, UpdateUI);
				currentStat.RemoveListener(maxType, UpdateUI);
			}

			currentStat = stat;
			hasAppliedText = false;

			if (stat == null)
			{
				isLerping = false;
				return;
			}

			stat.AddListener(textType, UpdateUI);
			stat.AddListener(curType, UpdateUI);
			stat.AddListener(maxType, UpdateUI);

			UpdateUI();
		}

		public void UpdateUI()
		{
			if (currentStat == null)
				return;

			int curMax = Max;
			int curText = Text;
			float target = curMax == 0 ? 0f : Mathf.Clamp01((float)Cur / curMax);

			if (hasAppliedText == false || curText != lastTextValue || curMax != lastMaxValue)
			{
				hasAppliedText = true;
				lastTextValue = curText;
				lastMaxValue = curMax;
				text.text = string.Format(textFormat, curText, curMax);
			}

			if (gameObject.activeInHierarchy == false)
			{
				isLerping = false;
				bar.fillAmount = target;
				return;
			}

			float origin = bar.fillAmount;
			if (isExpType && origin > target)
				origin = 0f;

			if (Mathf.Approximately(origin, target))
			{
				isLerping = false;
				bar.fillAmount = target;
				return;
			}

			lerpOrigin = origin;
			lerpTarget = target;
			lerpT = 0f;
			isLerping = true;
		}

		private void Update()
		{
			if (isLerping == false)
				return;

			lerpT += Time.deltaTime * lerpSpeed;
			if (lerpT >= 1f)
			{
				bar.fillAmount = lerpTarget;
				isLerping = false;
				return;
			}
			bar.fillAmount = Mathf.Lerp(lerpOrigin, lerpTarget, lerpT);
		}

		private void OnDisable()
		{
			isLerping = false;
		}

		protected virtual void OnDestroy()
		{
			BindStat(null);
		}
	}
}

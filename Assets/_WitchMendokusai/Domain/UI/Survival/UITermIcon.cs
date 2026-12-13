using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// TMP 글자 왼쪽의 용어 아이콘. 스프라이트는 SurvivalUITheme.Terms 표, 색은 글자 색
	public class UITermIcon : MonoBehaviour
	{
		private TextMeshProUGUI label;
		private SurvivalUITheme theme;
		private RectTransform iconRect;
		private Image image;
		private string lastText;
		private float lastFontSize = -1f;
		private Color lastColor;
		private bool hasAppliedColor;

		public static void Attach(TextMeshProUGUI label, SurvivalUITheme theme, SurvivalTerm term)
		{
			UITermIcon termIcon = label.GetComponent<UITermIcon>();
			if (termIcon == null)
			{
				termIcon = label.gameObject.AddComponent<UITermIcon>();
				termIcon.Build(label, theme);
			}
			Sprite nextSprite = theme.TermIcon(term);
			if (termIcon.image.sprite != nextSprite)
				termIcon.image.sprite = nextSprite;
		}

		private void Build(TextMeshProUGUI targetLabel, SurvivalUITheme targetTheme)
		{
			label = targetLabel;
			theme = targetTheme;
			GameObject icon = new("[Image] TermIcon", typeof(RectTransform), typeof(Image));
			icon.layer = label.gameObject.layer;
			iconRect = icon.GetComponent<RectTransform>();
			iconRect.SetParent(label.transform, false);
			iconRect.anchorMin = label.rectTransform.pivot;
			iconRect.anchorMax = label.rectTransform.pivot;
			image = icon.GetComponent<Image>();
			image.raycastTarget = false;
			image.preserveAspect = true;
		}

		private void OnEnable()
		{
			lastText = null;
			lastFontSize = -1f;
			hasAppliedColor = false;
		}

		private void LateUpdate()
		{
			if (label == null || image == null || theme == null || iconRect == null)
				return;
			string text = label.text;
			bool hasText = string.IsNullOrEmpty(text) == false;
			if (image.enabled != hasText)
				image.enabled = hasText;
			if (hasText == false)
				return;

			float fontSize = label.fontSize;
			bool layoutDirty = text != lastText || Mathf.Approximately(fontSize, lastFontSize) == false;
			if (layoutDirty)
			{
				float size = fontSize * theme.TermIconSizeRatio;
				float gap = fontSize * theme.TermIconGapRatio;
				Vector4 margin = label.margin;
				if (Mathf.Approximately(margin.x, size + gap) == false)
				{
					margin.x = size + gap;
					label.margin = margin;
				}
				lastText = text;
				lastFontSize = fontSize;
				label.ForceMeshUpdate();

				Bounds bounds = label.textBounds;
				iconRect.sizeDelta = new Vector2(size, size);
				iconRect.anchoredPosition = new Vector2(bounds.min.x - gap - size * 0.5f, bounds.center.y);
			}

			Color labelColor = label.color;
			if (hasAppliedColor == false || labelColor != lastColor)
			{
				hasAppliedColor = true;
				lastColor = labelColor;
				image.color = labelColor;
			}
		}
	}
}

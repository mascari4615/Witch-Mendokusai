using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 강화 카드 한 장. 칸 높이는 USS 에서 고정해 카드마다 글자와 아이콘 자리가 같음
	public class CardTooltipElement : VisualElement
	{
		private const string ROOT = "wm-cardtip";
		private const string EVOLUTION_TAG = "진화";
		private const string CONDITION_HEAD = "진화 조건";
		private static readonly CustomStyleProperty<float> NameSize = new("--wm-cardtip-name-size");
		// 효과 문장에서 이 말까지가 때, 그 뒤가 하는 일. 하는 일만 줄을 바꿔 카드 색
		private const string TRIGGER_END = "마다 ";
		private static readonly CustomStyleProperty<Color> AccentColor = new("--wm-cardtip-accent");
		private static readonly CustomStyleProperty<float> TiltAngle = new("--wm-cardtip-tilt");

		private readonly VisualElement face;
		private readonly VisualElement icon;
		private readonly VisualElement tag;
		private readonly Label nameLabel;
		private readonly VisualElement stats;
		private readonly VisualElement effect;
		private readonly Label effectText;
		private readonly Label condition;
		private string conditionText;
		private string special;
		private readonly VisualElement level;

		// 가리키는 자리. 가운데가 0, 끝이 ±1 (y 는 아래가 +). 안 가리키면 0
		public Vector2 PointerOffset { get; private set; }
		public bool IsPointed { get; private set; }
		public float TiltDegrees => customStyle.TryGetValue(TiltAngle, out float degrees) ? degrees : 0f;
		public VisualElement Face => face;

		public CardTooltipElement()
		{
			AddToClassList(ROOT);
			focusable = true;

			face = Add(this, new CardTooltipBackdrop(), "face");
			VisualElement art = Add(face, new CardTooltipArtFrame(), "art");
			icon = Add(art, new VisualElement(), "icon");
			tag = Add(face, new CardChoiceShape(false), "tag");
			Add(tag, new Label(EVOLUTION_TAG), "tag-text");
			Add(face, new VisualElement(), "rule");
			// 이름, 수치, 효과 칸의 높이가 고정이라 아래 칸 자리는 카드마다 같음
			VisualElement body = Add(face, new VisualElement(), "body");
			nameLabel = Add(body, new Label(), "name");
			stats = Add(body, new VisualElement(), "stats");
			effect = Add(body, new VisualElement(), "effect");
			Add(effect, new VisualElement(), "effect-icon");
			effectText = Add(effect, new Label(), "effect-text");
			VisualElement foot = Add(face, new VisualElement(), "foot");
			condition = Add(foot, new Label(), "condition");
			level = Add(foot, new VisualElement(), "level");

			// 그림은 판정 대상이 아님. 눌림과 가리킴은 카드 뿌리 하나가 받음
			this.Query<VisualElement>().ForEach(element => element.pickingMode = element == this ? PickingMode.Position : PickingMode.Ignore);

			// 조건 머리말 색은 카드 색. USS 가 풀린 뒤에야 알 수 있음
			RegisterCallback<CustomStyleResolvedEvent>(_ =>
			{
				ShowCondition();
				ShowSpecial();
			});
			nameLabel.RegisterCallback<GeometryChangedEvent>(_ => FitName());
			RegisterCallback<PointerMoveEvent>(OnPointerMove);
			RegisterCallback<PointerEnterEvent>(_ => IsPointed = true);
			RegisterCallback<PointerLeaveEvent>(_ =>
			{
				IsPointed = false;
				PointerOffset = Vector2.zero;
			});
		}

		public void Bind(CardTooltipModel model, Sprite sprite)
		{
			EnableInClassList($"{ROOT}--common", model.Rarity == CardRarity.Common);
			EnableInClassList($"{ROOT}--rare", model.Rarity == CardRarity.Rare);
			EnableInClassList($"{ROOT}--epic", model.Rarity == CardRarity.Epic);

			icon.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);

			EnableInClassList($"{ROOT}--evolution", model.IsEvolution);
			tag.style.display = model.IsEvolution ? DisplayStyle.Flex : DisplayStyle.None;
			nameLabel.text = model.Name;
			// 칸 폭은 그대로라 크기 변화 알림이 다시 오지 않음. 다음 갱신 때 맞춤
			nameLabel.schedule.Execute(FitName);

			stats.Clear();
			foreach (CardTooltipModel.StatLine line in model.Stats)
			{
				VisualElement row = Add(stats, new VisualElement(), "stat");
				AddMark(row, "stat-icon").AddToClassList($"{ROOT}__stat-icon--{line.Icon.ToString().ToLowerInvariant()}");
				Add(row, new Label(line.Value), "stat-value");
				Add(row, new Label(line.Label), "stat-name");
				row.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
			}

			// 아이콘으로 못 적는 효과만 글. 그때는 그 효과의 이름도 같이
			// 칸은 비어 있어도 남김. 아래 구분선과 점 줄 높이가 카드마다 같게
			effect.style.visibility = string.IsNullOrEmpty(model.Special) ? Visibility.Hidden : Visibility.Visible;
			special = model.Special;
			ShowSpecial();

			// 조건 문장이 있는 카드는 단계 대신 그 문장
			conditionText = model.Condition;
			condition.style.display = conditionText == null ? DisplayStyle.None : DisplayStyle.Flex;
			level.style.display = conditionText == null ? DisplayStyle.Flex : DisplayStyle.None;
			ShowCondition();

			level.Clear();
			for (int i = 0; i < model.MaxStack; i++)
				Fill(AddMark(level, "segment"), "segment", i, model.Stack, model.NextStack);
		}

		// 긴 이름은 잘리지 않게 칸 폭까지 글자를 줄임. 짧은 이름은 원래 크기
		private void FitName()
		{
			float available = nameLabel.contentRect.width;
			if (customStyle.TryGetValue(NameSize, out float largest) == false || float.IsNaN(available) || available <= 0f)
				return;
			float width = nameLabel.MeasureTextSize(nameLabel.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
			if (width <= 0f)
				return;
			float fitted = Mathf.Floor(nameLabel.resolvedStyle.fontSize * available / width);
			nameLabel.style.fontSize = Mathf.Min(largest, fitted);
		}

		private void ShowCondition()
		{
			if (conditionText == null)
				return;
			condition.text = $"{Accent(CONDITION_HEAD)} {conditionText}";
		}

		private void ShowSpecial()
		{
			if (string.IsNullOrEmpty(special))
			{
				effectText.text = string.Empty;
				return;
			}
			int split = special.IndexOf(TRIGGER_END, StringComparison.Ordinal);
			effectText.text = split < 0 ? special
				: $"{special.Substring(0, split + TRIGGER_END.Length).TrimEnd()}\n{Accent(special.Substring(split + TRIGGER_END.Length))}";
		}

		private string Accent(string text)
			=> customStyle.TryGetValue(AccentColor, out Color accent) ? $"<color=#{ColorUtility.ToHtmlStringRGB(accent)}>{text}</color>" : text;

		private static void Fill(VisualElement mark, string part, int index, int owned, int next)
		{
			mark.EnableInClassList($"{ROOT}__{part}--owned", index < owned);
			mark.EnableInClassList($"{ROOT}__{part}--next", index >= owned && index < next);
		}

		private static VisualElement AddMark(VisualElement parent, string part)
		{
			VisualElement mark = Add(parent, new VisualElement(), part);
			mark.pickingMode = PickingMode.Ignore;
			return mark;
		}

		// 화면 안의 카드는 눌림과 가리킴만 받음. 기울기는 CardTiltStage 의 3D 카드가 그림
		private void OnPointerMove(PointerMoveEvent evt)
		{
			Vector2 size = layout.size;
			if (size.x <= 0f || size.y <= 0f)
				return;
			Vector2 local = evt.localPosition;
			PointerOffset = new Vector2(local.x / size.x * 2f - 1f, local.y / size.y * 2f - 1f);
		}

		private static T Add<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"{ROOT}__{part}");
			parent.Add(child);
			return child;
		}
	}
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 강화 카드 한 장. 칸 높이는 USS 에서 고정해 카드마다 글자와 아이콘 자리가 같음
	public class CardTooltipElement : VisualElement
	{
		private const string ROOT = "wm-cardtip";
		public const string HINT_GAP = "  |  ";

		private readonly VisualElement face;
		private readonly VisualElement icon;
		private readonly VisualElement gems;
		private readonly VisualElement stats;
		private readonly VisualElement effect;
		private readonly Label effectName;
		private readonly Label effectText;
		private readonly VisualElement unlock;
		private readonly VisualElement unlockPips;
		private readonly VisualElement level;

		// 카드에서 뺀 이름과 수치 뜻. 화면이 초점 카드의 것을 아래 한 줄에 보임
		public string Hint { get; private set; }

		public CardTooltipElement()
		{
			AddToClassList(ROOT);
			focusable = true;

			face = Add(this, new CardTooltipBackdrop(), "face");
			gems = Add(face, new VisualElement(), "gems");
			VisualElement art = Add(face, new VisualElement(), "art");
			Add(art, new VisualElement(), "diamond");
			icon = Add(art, new VisualElement(), "icon");
			Add(face, new VisualElement(), "rule");
			// 수치 줄과 효과 글은 높이가 고정된 칸을 위에서부터 채움. 아래 칸 자리는 카드마다 같음
			VisualElement body = Add(face, new VisualElement(), "body");
			stats = Add(body, new VisualElement(), "stats");
			effect = Add(body, new VisualElement(), "effect");
			effectName = Add(effect, new Label(), "effect-name");
			effectText = Add(effect, new Label(), "effect-text");
			VisualElement foot = Add(face, new VisualElement(), "foot");
			unlock = Add(foot, new VisualElement(), "unlock");
			Add(unlock, new VisualElement(), "unlock-icon");
			unlockPips = Add(unlock, new VisualElement(), "pips");
			level = Add(foot, new VisualElement(), "level");

			// 그림은 판정 대상이 아님. 눌림과 가리킴은 카드 뿌리 하나가 받음
			this.Query<VisualElement>().ForEach(element => element.pickingMode = element == this ? PickingMode.Position : PickingMode.Ignore);

			RegisterCallback<PointerMoveEvent>(OnPointerMove);
			RegisterCallback<PointerLeaveEvent>(_ => Tilt(Vector2.zero));
		}

		public void Bind(CardTooltipModel model, Sprite sprite)
		{
			EnableInClassList($"{ROOT}--common", model.Rarity == CardRarity.Common);
			EnableInClassList($"{ROOT}--rare", model.Rarity == CardRarity.Rare);
			EnableInClassList($"{ROOT}--epic", model.Rarity == CardRarity.Epic);

			icon.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);

			gems.Clear();
			int gemCount = model.Rarity switch { CardRarity.Epic => 3, CardRarity.Rare => 2, _ => 1 };
			for (int i = 0; i < gemCount; i++)
				AddMark(gems, "gem");

			stats.Clear();
			List<string> hint = new() { model.Name };
			foreach (CardTooltipModel.StatLine line in model.Stats)
			{
				VisualElement row = Add(stats, new VisualElement(), "stat");
				AddMark(row, "stat-icon").AddToClassList($"{ROOT}__stat-icon--{line.Icon.ToString().ToLowerInvariant()}");
				Add(row, new Label(line.Value), "stat-value");
				row.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
				hint.Add($"{line.Label} {line.Value}");
			}

			// 아이콘으로 못 적는 효과만 글. 그때는 그 효과의 이름도 같이
			effect.style.display = string.IsNullOrEmpty(model.Special) ? DisplayStyle.None : DisplayStyle.Flex;
			effectName.text = $"★ {model.Name}";
			effectText.text = model.Special ?? string.Empty;

			unlock.style.visibility = model.UnlockRequired > 0 ? Visibility.Visible : Visibility.Hidden;
			unlockPips.Clear();
			for (int i = 0; i < model.UnlockRequired; i++)
				Fill(AddMark(unlockPips, "pip"), "pip", i, model.UnlockBefore, model.UnlockAfter);
			if (model.UnlockRequired > 0)
				hint.Add($"진화 {model.UnlockName} {model.UnlockAfter}/{model.UnlockRequired}");

			level.Clear();
			for (int i = 0; i < model.MaxStack; i++)
				Fill(AddMark(level, "segment"), "segment", i, model.Stack, model.NextStack);

			Hint = string.Join(HINT_GAP, hint);
		}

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

		// 가리키는 자리 쪽이 눌려 들어가는 기울기. pointer 는 가운데가 0, 끝이 ±1
		public void Tilt(Vector2 pointer)
		{
			if (customStyle.TryGetValue(new CustomStyleProperty<float>("--wm-cardtip-tilt"), out float degrees) == false)
				return;
			Quaternion rotation = Quaternion.Euler(pointer.y * degrees, -pointer.x * degrees, 0f);
			face.style.rotate = new UnityEngine.UIElements.Rotate(rotation);
		}

		private void OnPointerMove(PointerMoveEvent evt)
		{
			Vector2 size = layout.size;
			if (size.x <= 0f || size.y <= 0f)
				return;
			Vector2 local = evt.localPosition;
			Tilt(new Vector2(local.x / size.x * 2f - 1f, local.y / size.y * 2f - 1f));
		}

		private static T Add<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"{ROOT}__{part}");
			parent.Add(child);
			return child;
		}
	}
}

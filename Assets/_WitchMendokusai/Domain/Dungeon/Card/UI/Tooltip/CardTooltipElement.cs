using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 강화 카드 한 장. 칸 높이는 USS 에서 고정해 카드마다 글자와 아이콘 자리가 같음
	public class CardTooltipElement : VisualElement
	{
		private const string ROOT = "wm-cardtip";

		private readonly VisualElement face;
		private readonly VisualElement icon;
		private readonly Label rarity;
		private readonly Label nameLabel;
		private readonly VisualElement stats;
		private readonly Label special;
		private readonly Label condition;
		private readonly Label level;
		private readonly VisualElement pips;

		public CardTooltipElement()
		{
			AddToClassList(ROOT);
			focusable = true;

			face = Add(this, new CardTooltipBackdrop(), "face");
			VisualElement art = Add(face, new VisualElement(), "art");
			VisualElement frame = Add(art, new CardTooltipFrame(), "frame");
			icon = Add(frame, new VisualElement(), "icon");
			Add(face, new VisualElement(), "inset");
			rarity = Add(face, new Label(), "rarity");
			Add(face, new VisualElement(), "rule");
			nameLabel = Add(face, new Label(), "name");
			// 수치 줄과 글은 한 칸을 위에서부터 채움. 칸 높이가 고정이라 아래 자리는 카드마다 같음
			VisualElement body = Add(face, new VisualElement(), "body");
			stats = Add(body, new VisualElement(), "stats");
			special = Add(body, new Label(), "special");
			VisualElement foot = Add(face, new VisualElement(), "foot");
			condition = Add(foot, new Label(), "cond");
			VisualElement levelRow = Add(foot, new VisualElement(), "level-row");
			level = Add(levelRow, new Label(), "level");
			pips = Add(levelRow, new VisualElement(), "pips");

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
			rarity.text = model.Rarity switch { CardRarity.Epic => "영웅", CardRarity.Rare => "희귀", _ => "일반" };
			nameLabel.text = model.Name;

			stats.Clear();
			foreach (CardTooltipModel.StatLine line in model.Stats)
			{
				VisualElement row = Add(stats, new VisualElement(), "stat");
				Add(row, new VisualElement(), "stat-icon").AddToClassList($"{ROOT}__stat-icon--{line.Icon.ToString().ToLowerInvariant()}");
				Add(row, new Label(line.Value), "stat-value");
				Add(row, new Label(line.Label), "stat-label");
				row.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
			}

			special.text = model.Special ?? string.Empty;
			condition.text = model.Condition ?? string.Empty;
			level.text = $"단계 {model.NextStack} / {model.MaxStack}";

			pips.Clear();
			for (int i = 0; i < model.MaxStack; i++)
			{
				VisualElement pip = Add(pips, new VisualElement(), "pip");
				pip.pickingMode = PickingMode.Ignore;
				pip.EnableInClassList($"{ROOT}__pip--owned", i < model.Stack);
				pip.EnableInClassList($"{ROOT}__pip--next", i >= model.Stack && i < model.NextStack);
			}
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

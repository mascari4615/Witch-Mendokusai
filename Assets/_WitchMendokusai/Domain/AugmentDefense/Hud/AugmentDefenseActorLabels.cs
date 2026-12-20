using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>유닛 머리 위 표시. 별과 다음 기술까지 남은 공격 수. 합성한 유닛과 고른 유닛만, 다 띄우면 모인 유닛의 얼굴을 덮음</summary>
	public sealed class AugmentDefenseActorLabels
	{
		private sealed class Tag
		{
			public VisualElement Root;
			public Label Stars;
			public readonly List<VisualElement> Pips = new();
			public bool IsSeen;
		}

		private readonly AugmentDefenseHudContext context;
		private readonly VisualElement layer;
		private readonly Dictionary<int, Tag> tags = new();
		private readonly List<int> gone = new();

		public AugmentDefenseActorLabels(VisualElement parent, AugmentDefenseHudContext context)
		{
			this.context = context;
			layer = AugmentDefenseHudKit.Box(parent, "ad-labels");
		}

		public void Refresh(AugmentDefenseActorView actors, Camera camera)
		{
			AugmentDefenseHudKit.Show(layer, context.Session.IsPlacing == false);
			foreach (Tag tag in tags.Values)
				tag.IsSeen = false;
			foreach (AugmentDefenseUnit unit in context.Run.Board.Units)
			{
				bool isWorthShowing = unit.Level > 1 || unit == context.Session.SelectedUnit;
				if (isWorthShowing && actors.TryGetUnitTop(unit.Id, out Vector3 _, out Vector3 head))
					Draw(unit, head, camera);
			}

			gone.Clear();
			foreach (KeyValuePair<int, Tag> pair in tags)
			{
				if (pair.Value.IsSeen == false)
					gone.Add(pair.Key);
			}
			foreach (int id in gone)
			{
				tags[id].Root.RemoveFromHierarchy();
				tags.Remove(id);
			}
		}

		private void Draw(AugmentDefenseUnit unit, Vector3 head, Camera camera)
		{
			if (tags.TryGetValue(unit.Id, out Tag tag) == false)
			{
				tag = Create(unit);
				tags.Add(unit.Id, tag);
			}
			tag.IsSeen = true;
			tag.Stars.text = AugmentDefenseHudKit.Stars(unit.Level);
			for (int i = 0; i < tag.Pips.Count; i++)
				tag.Pips[i].EnableInClassList("ad-label__pip--on", i < unit.Shots % tag.Pips.Count);

			Vector2 position = layer.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, head, camera));
			tag.Root.style.translate = new Translate(position.x, position.y);
		}

		private Tag Create(AugmentDefenseUnit unit)
		{
			Tag tag = new() { Root = AugmentDefenseHudKit.Box(layer, "ad-label") };
			VisualElement body = AugmentDefenseHudKit.Box(tag.Root, "ad-label__body");
			VisualElement family = AugmentDefenseHudKit.Icon(body, AugmentDefenseHudKit.FamilyIcon(unit.Definition.Family));
			family.AddToClassList("ad-icon--small");
			family.style.unityBackgroundImageTintColor = context.Settings.Family(unit.Definition.Family);
			tag.Stars = AugmentDefenseHudKit.Text(body, "ad-label__stars");
			for (int i = 0; i < unit.Definition.Skill.Every; i++)
				tag.Pips.Add(AugmentDefenseHudKit.Box(body, "ad-label__pip"));
			return tag;
		}
	}
}

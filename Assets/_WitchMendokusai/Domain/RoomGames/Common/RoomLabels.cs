using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>무대 위 한 자리에 붙어 다니는 글</summary>
	public sealed class RoomLabel
	{
		public VisualElement Root { get; set; }
		public Label Text { get; set; }

		/// <summary>무대 기준 자리</summary>
		public Vector3 Position { get; set; }

		/// <summary>방금 바뀐 정도. 1 에서 0 으로 줄며 그만큼 크게 보임</summary>
		public float Pulse { get; set; }
		public string Look { get; set; } = string.Empty;
	}

	/// <summary>물건 위 숫자와 떠오르는 글. 자리는 매 프레임 카메라로 다시 맞춤</summary>
	public sealed class RoomLabels
	{
		private const float PULSE_SECONDS = 0.26f;
		private const float PULSE_SIZE = 0.7f;
		private const float RISE = 46f;

		private sealed class Floating
		{
			public RoomLabel Label;
			public float Age;
			public float Seconds;
		}

		private readonly Transform stage;
		private readonly VisualElement layer;
		private readonly List<RoomLabel> labels = new();
		private readonly List<Floating> floatings = new();

		public RoomLabels(VisualElement parent, Transform stage)
		{
			this.stage = stage;
			layer = RoomHudKit.Box(parent, "rg-labels");
		}

		public int FloatingCount => floatings.Count;

		public RoomLabel Add(string text, Vector3 position, string look = "")
		{
			RoomLabel label = new() { Root = RoomHudKit.Box(layer, "rg-label"), Position = position };
			label.Text = RoomHudKit.Text(label.Root, "rg-label__text", text);
			SetLook(label, look);
			labels.Add(label);
			return label;
		}

		public static void Set(RoomLabel label, string text, string look)
		{
			label.Text.text = text;
			label.Pulse = 1f;
			SetLook(label, look);
		}

		public void Remove(RoomLabel label)
		{
			label.Root.RemoveFromHierarchy();
			labels.Remove(label);
		}

		/// <summary>한 번 떠올랐다 사라지는 글</summary>
		public void Float(string text, Vector3 position, float seconds, string look = "")
		{
			RoomLabel label = Add(text, position, look);
			label.Root.AddToClassList("rg-label--floating");
			floatings.Add(new Floating { Label = label, Seconds = seconds });
		}

		public void Clear()
		{
			layer.Clear();
			labels.Clear();
			floatings.Clear();
		}

		public void Tick(float seconds, Camera camera)
		{
			for (int i = floatings.Count - 1; i >= 0; i--)
			{
				Floating floating = floatings[i];
				floating.Age += seconds;
				if (floating.Age < floating.Seconds)
					continue;
				Remove(floating.Label);
				floatings.RemoveAt(i);
			}
			foreach (RoomLabel label in labels)
			{
				Vector2 point = RoomHudKit.PanelPoint(layer, stage.TransformPoint(label.Position), camera);
				label.Root.style.translate = new Translate(point.x, point.y);
				label.Pulse = Mathf.Max(0f, label.Pulse - (seconds / PULSE_SECONDS));
				label.Text.style.scale = new Scale(Vector2.one * (1f + (label.Pulse * PULSE_SIZE)));
			}
			foreach (Floating floating in floatings)
			{
				float progress = floating.Age / floating.Seconds;
				floating.Label.Text.style.translate = new Translate(0f, -RISE * (1f - ((1f - progress) * (1f - progress))));
				floating.Label.Text.style.opacity = 1f - (progress * progress);
			}
		}

		private static void SetLook(RoomLabel label, string look)
		{
			if (label.Look == look)
				return;
			if (label.Look.Length > 0)
				label.Text.RemoveFromClassList($"rg-label__text--{label.Look}");
			if (look.Length > 0)
				label.Text.AddToClassList($"rg-label__text--{look}");
			label.Look = look;
		}
	}
}

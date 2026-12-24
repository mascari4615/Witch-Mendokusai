using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>화면 위로 떴다 사라지는 글. 누른 자리의 수, 가운데 큰 글, 이사할 때 집 이름</summary>
	public sealed class NoWorkEffects
	{
		private const int POP_LIMIT = 26;
		private const float POP_SECONDS = 0.65f;
		private const float BIG_POP_SECONDS = 1.1f;
		private const float TOAST_SECONDS = 1.9f;
		private const float BANNER_SECONDS = 2.6f;

		private sealed class Pop
		{
			public Label Text;
			public Vector2 From;
			public Vector2 To;
			public float Size;
			public float Seconds;
			public float Age;
		}

		private readonly VisualElement layer;
		private readonly Label toast;
		private readonly VisualElement banner;
		private readonly Label bannerName;
		private readonly Label bannerLine;
		private readonly List<Pop> pops = new();
		private float toastAge = TOAST_SECONDS;
		private float bannerAge = BANNER_SECONDS;

		public NoWorkEffects(VisualElement parent)
		{
			layer = RoomHudKit.Box(parent, "nw-layer");
			toast = RoomHudKit.Text(layer, "nw-toast");
			banner = RoomHudKit.Box(layer, "nw-banner");
			bannerName = RoomHudKit.Text(banner, "nw-banner__name");
			bannerLine = RoomHudKit.Text(banner, "nw-banner__line");
			RoomHudKit.Show(toast, false);
			RoomHudKit.Show(banner, false);
		}

		/// <summary>point 는 패널 좌표</summary>
		public void PopAt(Vector2 point, string text, bool isBig)
		{
			if (pops.Count >= POP_LIMIT)
				return;
			Vector2 local = layer.WorldToLocal(point);
			float across = Mathf.Clamp(local.x + Random.Range(-35f, 35f) - 20f, 6f, Mathf.Max(6f, layer.layout.width - (isBig ? 190f : 90f)));
			Label label = RoomHudKit.Text(layer, "nw-pop", text);
			label.EnableInClassList("nw-pop--big", isBig);
			Pop pop = new()
			{
				Text = label,
				From = new Vector2(across, local.y - 30f),
				To = new Vector2(across + Random.Range(-20f, 20f), local.y - (isBig ? 190f : 120f)),
				Size = isBig ? 1.6f : 1.2f,
				Seconds = isBig ? BIG_POP_SECONDS : POP_SECONDS,
			};
			pops.Add(pop);
			Draw(pop);
		}

		/// <summary>룰렛이 떠 있으면 그 아래로 비킴</summary>
		public void Toast(string text, bool isLow)
		{
			toast.text = text;
			toast.EnableInClassList("nw-toast--low", isLow);
			toastAge = 0f;
			RoomHudKit.Show(toast, true);
			DrawToast();
		}

		public void ShowBanner(string name, string line)
		{
			bannerName.text = name;
			bannerLine.text = line;
			bannerAge = 0f;
			RoomHudKit.Show(banner, true);
			DrawBanner();
		}

		public void Tick(float seconds)
		{
			for (int i = pops.Count - 1; i >= 0; i--)
			{
				Pop pop = pops[i];
				pop.Age += seconds;
				if (pop.Age < pop.Seconds)
				{
					Draw(pop);
					continue;
				}
				pop.Text.RemoveFromHierarchy();
				pops.RemoveAt(i);
			}
			if (toastAge < TOAST_SECONDS)
			{
				toastAge += seconds;
				RoomHudKit.Show(toast, toastAge < TOAST_SECONDS);
				DrawToast();
			}
			if (bannerAge < BANNER_SECONDS)
			{
				bannerAge += seconds;
				RoomHudKit.Show(banner, bannerAge < BANNER_SECONDS);
				DrawBanner();
			}
		}

		private static void Draw(Pop pop)
		{
			float rest = 1f - (pop.Age / pop.Seconds);
			float progress = 1f - (rest * rest * rest);
			Vector2 position = Vector2.Lerp(pop.From, pop.To, progress);
			pop.Text.style.translate = new Translate(position.x, position.y);
			pop.Text.style.scale = new Scale(Vector2.one * Mathf.Lerp(pop.Size, 1f, progress));
			pop.Text.style.opacity = 1f - progress;
		}

		private void DrawToast()
		{
			float progress = toastAge / TOAST_SECONDS;
			float entering = Mathf.Clamp01(progress / 0.12f);
			float leaving = Mathf.Clamp01((progress - 0.75f) / 0.25f);
			toast.style.scale = new Scale(Vector2.one * Mathf.Lerp(1.8f, 1f, entering));
			toast.style.opacity = entering * (1f - leaving);
			toast.style.translate = new Translate(0f, -30f * leaving);
		}

		private void DrawBanner()
		{
			float progress = bannerAge / BANNER_SECONDS;
			float entering = Mathf.Clamp01(progress / 0.15f);
			float leaving = Mathf.Clamp01((progress - 0.8f) / 0.2f);
			banner.style.opacity = entering * (1f - leaving);
			banner.style.translate = new Translate(0f, 40f * (1f - entering));
		}
	}
}

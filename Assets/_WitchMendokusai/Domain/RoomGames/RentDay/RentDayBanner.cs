using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>화면 가운데 큰 글. 번 돈, 합쳐짐, 이사 온 집</summary>
	public sealed class RentDayBanner
	{
		private const float SECONDS = 1.5f;
		private const float POP_SECONDS = 0.15f;
		private const float FADE_SECONDS = 0.33f;

		private readonly VisualElement notice;
		private readonly Label title;
		private readonly Label text;
		private readonly VisualElement house;
		private readonly Label houseName;
		private readonly Label houseText;
		private float left;

		public RentDayBanner(VisualElement parent)
		{
			notice = RoomHudKit.Box(parent, "rd-banner");
			title = RoomHudKit.Text(notice, "rd-banner__title");
			text = RoomHudKit.Text(notice, "rd-banner__text");
			house = RoomHudKit.Box(parent, "rd-banner");
			house.AddToClassList("rd-banner--house");
			houseName = RoomHudKit.Text(house, "rd-banner__title");
			houseText = RoomHudKit.Text(house, "rd-banner__text");
			RoomHudKit.Show(notice, false);
			HideHouse();
		}

		public void Announce(string shownTitle, string shownText = "")
		{
			title.text = shownTitle;
			text.text = shownText;
			left = SECONDS;
			RoomHudKit.Show(notice, true);
			Tick(0f);
		}

		public void ShowHouse(string name, string line)
		{
			left = 0f;
			RoomHudKit.Show(notice, false);
			houseName.text = name;
			houseText.text = line;
			RoomHudKit.Show(house, true);
		}

		public void HideHouse() => RoomHudKit.Show(house, false);

		public void Tick(float seconds)
		{
			if (left <= 0f)
				return;
			left -= seconds;
			float shown = Mathf.Clamp01((SECONDS - left) / POP_SECONDS);
			notice.style.scale = new Scale(Vector2.one * Mathf.LerpUnclamped(0.6f, 1f, shown + (Mathf.Sin(shown * Mathf.PI) * 0.3f)));
			notice.style.opacity = Mathf.Min(shown, Mathf.Clamp01(left / FADE_SECONDS));
			if (left <= 0f)
				RoomHudKit.Show(notice, false);
		}
	}
}

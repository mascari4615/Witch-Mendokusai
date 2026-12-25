using UnityEngine;
using UnityEngine.UIElements;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 별 보는 언덕 화면. 왼쪽에 오늘 밤 별자리를 잇는 판 (StarBoard), 오른쪽에 이름, 안내, 찾은 별자리 목록
	// - 낮이거나 오늘 밤 이미 봤으면 빈 하늘과 언제 다시 오면 되는지
	// - 열어 둔 채 밤이 되거나 날이 밝으면 판을 다시 세움 (REFRESH_MS 마다 시각을 봄)
	// - 방향 키로 별과 닫기를 오가고 확인 키로 누름
	// - 다 이으면 그 자리에서 별 조각과 오늘의 점을 받음. 닫으면 그만 (이은 선은 버려도 벌 없음)
	public sealed class UIStarPanel : MenuWindowPanel
	{
		private const string BLOCK = "wm-hs-star";
		private const long REFRESH_MS = 1000;
		private const long FOCUS_DELAY_MS = 50;

		private HomesteadManager manager;
		private StarLink link;
		private bool finished;
		private bool lastStarHour;
		private Label title;
		private Label message;
		private Label atlasHead;
		private StarBoard board;
		private VisualElement atlas;
		private Button closeButton;
		private IVisualElementScheduledItem ticker;

		public override string Name => "별 보기";
		protected override string WindowId => "HomesteadStars";

		private HomesteadSim Sim => manager.Sim;

		public void Open(HomesteadManager owner) => manager = owner;

		protected override void Build()
		{
			Window.styleSheets.Add(HomesteadArt.Instance.StyleSheet);
			Window.AddToClassList(BLOCK);

			VisualElement header = MenuWindow.Part(Window.Stage, "wm-menu-title");
			header.AddToClassList(BLOCK + "__header");
			MenuWindow.Text(header, "wm-menu-title__name").text = Name;

			board = new StarBoard();
			board.Pressed += Press;
			Window.Stage.Add(board);

			VisualElement detail = MenuWindow.Part(Window.Stage, "wm-menu-detail");
			detail.AddToClassList(MenuWindow.TILE_CLASS);
			title = MenuWindow.Text(detail, "wm-menu-detail__name");
			message = MenuWindow.Text(detail, BLOCK + "__message");
			atlasHead = MenuWindow.Text(detail, BLOCK + "__atlas-head");
			atlas = MenuWindow.Part(detail, BLOCK + "__atlas");

			closeButton = Window.AddCloseButton();
			Window.InitialFocus = () => link != null && finished == false ? board.Stars[0] : closeButton;
			Window.OnOpened += StartWatching;
			Window.OnClosed += StopWatching;
			ticker = Window.schedule.Execute(Tick).Every(REFRESH_MS);
			ticker.Pause();
		}

		private void StartWatching()
		{
			MobileControlsView.Hold(this, true);
			Begin();
			ticker.Resume();
		}

		private void StopWatching()
		{
			ticker.Pause();
			MobileControlsView.Hold(this, false);
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
			MobileControlsView.Hold(this, false);
		}

		private void Begin()
		{
			link = null;
			finished = false;
			lastStarHour = Sim.IsStarHour(manager.Hour);
			HomesteadResult can = Sim.CanStargaze(manager.Hour, manager.CalendarDay);
			if (can.Ok)
			{
				link = Sim.StartStarLink(manager.Season, manager.Hour, manager.CalendarDay);
				board.Show(link);
			}
			else
			{
				board.ShowEmpty();
			}
			title.text = link != null ? NameOf(link.Constellation) : "빈 하늘";
			message.text = link != null ? "별을 눌러 흐린 선을 따라 이으세요." : ClosedText(can);
			RefreshAtlas();
			// 별을 새로 만들었으므로 자리가 잡힌 뒤에
			Window.schedule.Execute(() =>
			{
				if (Window.IsOpen)
					Window.InitialFocus().Focus();
			}).ExecuteLater(FOCUS_DELAY_MS);
		}

		// 열어 둔 채 밤과 낮이 바뀌면 다시 세움. 받은 결과 글은 그대로 둠
		private void Tick()
		{
			if (finished || manager == null)
				return;
			bool starHour = Sim.IsStarHour(manager.Hour);
			if (starHour == lastStarHour)
				return;
			Begin();
			if (starHour == false)
				message.text = $"날이 밝았습니다. {message.text}";
		}

		private string NameOf(ConstellationDef constellation) => Sim.IsConstellationFound(constellation.Id) ? constellation.Name : "???";

		private string ClosedText(HomesteadResult can)
		{
			StarTuning tuning = Sim.Catalog.StarTuning;
			if (can.Failure == HomesteadFailure.AlreadyDone)
				return Sim.HasOmen ? $"오늘 밤 하늘은 이미 봤습니다. {OmenLine(Sim.OmenConstellation)}" : "오늘 밤 하늘은 이미 봤습니다. 내일 밤에 또 오세요.";
			return $"별은 밤에 보입니다 ({tuning.FromHour}시부터 {tuning.ToHour}시 전). 지금 {manager.Hour}시";
		}

		private static string OmenLine(ConstellationDef omen) => $"오늘의 점: {omen.Saying}. 다음 던전 한 판 {HomesteadText.OmenText(omen.Omen, omen.Value)}";

		private void Press(int star)
		{
			if (link == null || link.IsDone)
				return;
			int line = link.Press(star);
			board.Refresh();
			if (line < 0)
				return;
			if (link.IsDone == false)
			{
				UiSfx.Play(UiSfxEvent.Confirm);
				return;
			}
			Finish();
		}

		private void Finish()
		{
			ConstellationDef found = link.Constellation;
			int shards = Sim.ShardsFor(found.Id);
			bool first = Sim.IsConstellationFound(found.Id) == false;
			bool replacesOmen = Sim.HasOmen;
			HomesteadResult result = Sim.FinishStargaze(link, manager.Hour, manager.CalendarDay);
			if (result.Ok == false)
			{
				UiSfx.Play(UiSfxEvent.PurchaseFail);
				Begin();
				return;
			}
			finished = true;
			manager.Save();
			UiSfx.Play(UiSfxEvent.LevelUp);
			string shardName = Sim.Catalog.Get<GoodsDef>(Sim.Catalog.StarTuning.Shard).Name;
			title.text = $"{found.Name} 자리{(first ? " (처음 찾음)" : string.Empty)}";
			message.text = $"{shardName} +{shards}. {OmenLine(found)}{(replacesOmen ? " (아직 안 쓴 앞의 점은 이 점으로 바뀝니다)" : string.Empty)}";
			RefreshAtlas();
			closeButton.Focus();
		}

		// 찾은 별자리는 이름, 못 찾은 것은 흐린 ???. 오늘 밤 별자리는 밝게
		private void RefreshAtlas()
		{
			atlas.Clear();
			atlasHead.text = $"별자리 {Sim.State.Constellations.Count} / {Sim.Catalog.Constellations.Count}";
			foreach (ConstellationDef constellation in Sim.Catalog.Constellations)
			{
				bool found = Sim.IsConstellationFound(constellation.Id);
				VisualElement entry = MenuWindow.Part(atlas, BLOCK + "__atlas-entry");
				MenuWindow.Text(entry, BLOCK + "__atlas-season").text = HomesteadText.Season(constellation.Season);
				MenuWindow.Text(entry, BLOCK + "__atlas-name").text = found ? constellation.Name : "???";
				entry.EnableInClassList(BLOCK + "__atlas-entry--unknown", found == false);
				entry.EnableInClassList(BLOCK + "__atlas-entry--tonight", link != null && link.Constellation == constellation);
			}
		}

		public override void UpdateUI()
		{
		}
	}
}

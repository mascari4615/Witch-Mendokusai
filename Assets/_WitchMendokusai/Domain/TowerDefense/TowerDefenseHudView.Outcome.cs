using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
// ★ 좌표는 판정 쪽 (TASK-WM-214) — 엔진으로 나갈 땐 자동, 엔진에서 받을 땐 캐스트.
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 Outcome 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		private VisualElement runStatsPanel; // 결과 화면의 기록판 — 판이 끝나야 펴진다.
		private readonly Label bannerLabel;
		private Label relicLabel;
		// 웨이브 사이 드래프트 — 카드가 걸리면 화면 한가운데를 막는다(고르기 전엔 아무것도 못 한다).
		private Label boonSummaryLabel;

		/// <summary> 지금까지 고른 것 — 자원 띠 바로 아래. 안 보이면 「내가 뭘 골랐더라」가 판 내내 미궁이 된다. </summary>
		private static VisualElement BuildBoonSummary(out Label summary)
		{
			VisualElement wrapper = new VisualElement { name = "BoonSummary", pickingMode = PickingMode.Ignore };
			wrapper.AddToClassList("wm-td-boon-summary");
			summary = MenuWindow.Text(wrapper, "wm-td-boon-summary__text");
			summary.style.display = DisplayStyle.None;
			return wrapper;
		}

		private VisualElement BuildBanner(out Label banner, out Button restartButton)
		{
			VisualElement wrapper = new VisualElement { name = "BannerWrapper", pickingMode = PickingMode.Ignore };
			wrapper.AddToClassList("wm-td-outcome");
			wrapper.style.display = DisplayStyle.None;
			TowerDefenseOverlay.KeepNavigationInside(wrapper);
			bannerWrapper = wrapper;

			VisualElement card = MenuWindow.Part(wrapper, "wm-td-outcome__card");
			card.AddToClassList(MenuWindow.TILE_CLASS);
			banner = MenuWindow.Text(card, "wm-td-outcome__banner");
			survivedLabel = MenuWindow.Text(card, "wm-td-outcome__survived");
			recordLabel = MenuWindow.Text(card, "wm-td-outcome__record");
			runStatsPanel = MenuWindow.Part(card, "wm-td-outcome__stats");
			runStatsPanel.name = "RunStats";
			runStatsPanel.style.display = DisplayStyle.None;
			relicLabel = MenuWindow.Text(card, "wm-td-outcome__relic");
			relicLabel.style.display = DisplayStyle.None;

			VisualElement buttons = MenuWindow.Part(card, "wm-td-button-row");
			pullButton = AddActionButton(buttons, "인형 뽑기", () => PullRequested());
			pullButton.AddToClassList("wm-td-button--big");
			pullButton.style.display = DisplayStyle.None;
			restartButton = AddActionButton(buttons, "다시 도전", () => RestartRequested());
			restartButton.AddToClassList("wm-td-button--big");
			restartButton.AddToClassList("wm-td-button--main");
			outcomeRestartButton = restartButton;
			// 결과가 뜨면 구석의 메뉴 버튼이 없어, 손가락이 나갈 길은 여기뿐
			AddActionButton(buttons, "판 나가기", () => ExitRequested()).AddToClassList("wm-td-button--big");
			seedLabel = MenuWindow.Text(card, "wm-td-outcome__seed");
			return wrapper;
		}

		/// <summary>
		/// 매치 종료 배너. 무한 모드 패배 = 버틴 웨이브 수가 곧 점수 —
		/// 기록 갱신 여부까지 말해야 「다시 도전」이 이유를 갖는다.
		/// </summary>
		public void ShowOutcome(TowerDefenseOutcome outcome, int survivedSeconds, int nestsDestroyed, int score, int best,
			int lairsAwakened, int lairsCleared,
			bool isNewRecord, int relicsGained, int relicBalance, bool canPull, TowerDefenseMatchSummary? summary = null)
		{
			SetBannerVisible(true);
			SetBestRecord(best);
			ShowRelicResult(relicsGained, relicBalance, canPull);

			// 이겼나 졌나의 말은 화면 밖 규칙 (TowerDefenseOutcomeText) 의 첫 줄. 성적은 크기를 갈라 아래에 따로
			string survived = FormatDuration(survivedSeconds);
			bannerLabel.text = TowerDefenseOutcomeText.Build(outcome, survived, nestsDestroyed, score, best, isNewRecord).Split('\n')[0];
			survivedLabel.text = outcome == TowerDefenseOutcome.Victory ? survived : survived + " 버팀";
			recordLabel.text = "최고 기록 경신";
			recordLabel.style.display = isNewRecord ? DisplayStyle.Flex : DisplayStyle.None;

			runStatsPanel.Clear();
			AddRunStat("점수", score.ToString());
			AddRunStat(isNewRecord ? "이전 최고 점수" : "최고 점수", best.ToString());
			AddRunStat("넘긴 웨이브", waveValue.text);
			AddRunStat("부순 둥지", nestsDestroyed.ToString());
			// 파고든 깊이 표시 자리. 세기만 하고 안 나오던 값
			AddRunStat("깨운 서식지", lairsAwakened.ToString());
			AddRunStat("쓸어낸 서식지", lairsCleared.ToString());
			AddRunStat("남은 마수", enemyValue.text);
			if (summary.HasValue)
				AddSummary(summary.Value);
			seedLabel.text = summary.HasValue ? "씨앗 " + summary.Value.Seed : string.Empty;
			runStatsPanel.style.display = DisplayStyle.Flex;
		}

		/// <summary>
		/// 판이 끝난 뒤에야 펴는 기록판 — 버틴 시간·웨이브·처치·기록.
		///
		/// ★ 판이 도는 동안에는 이 숫자들을 화면에 안 붙인다 (사용자 지시: "런타임에 표시 안했으면
		///   좋겠음 … 게임 끝났을때 통계처럼 공개하는게 맞음. Like RiskofRain 2").
		///   계산은 내내 돌고 있었다 — *보여주는 시점*만 끝으로 옮긴 것이다.
		/// </summary>
		private void AddSummary(TowerDefenseMatchSummary summary)
		{
			AddRunStat("가장 많던 마수", summary.PeakEnemies.ToString());
			AddRunStat("잡은 마수", summary.Killed.ToString());
			AddRunStat("샌 마수", summary.Leaked.ToString());
			AddRunStat("지은 건물", summary.Built.ToString());
			AddRunStat("잃은 건물", summary.Lost.ToString());
			AddRunStat("마수 강도", summary.Pressure.ToString("0.0") + "배");
		}

		private void AddRunStat(string caption, string value)
		{
			VisualElement row = MenuWindow.Part(runStatsPanel, "wm-td-outcome__stat");
			MenuWindow.Text(row, "wm-td-outcome__caption").text = caption;
			MenuWindow.Text(row, "wm-td-outcome__value").text = value;
		}

		private Label survivedLabel;
		private Label recordLabel;
		private Label seedLabel;

		private Button outcomeRestartButton;

		/// <summary> 결말 화면 껍데기 — 보임/숨김의 주인(안쪽 구조와 무관하게 이것만 토글한다). </summary>
		private VisualElement bannerWrapper;

		/// <summary> 초 → 「3분 20초」. 숫자만 던지면 몇 분인지 사람이 암산해야 한다. </summary>
		private static string FormatDuration(int seconds)
		{
			if (seconds < 60)
				return seconds + "초";
			return seconds / 60 + "분 " + seconds % 60 + "초";
		}

		/// <summary>
		/// 결말 화면의 유물·뽑기 — 「이번 판에서 무엇을 얻었고, 그걸로 무엇을 할 수 있나」가
		/// 끝나는 화면 안에서 닫혀야 다시 도전할 이유가 생긴다.
		/// </summary>
		private void ShowRelicResult(int relicsGained, int relicBalance, bool canPull)
		{
			if (relicLabel == null)
				return;

			relicLabel.text = "유물 +" + relicsGained + ", 보유 " + relicBalance;
			relicLabel.style.display = DisplayStyle.Flex;
			pullButton.SetEnabled(canPull);
			pullButton.style.display = DisplayStyle.Flex;
			pullButton.text = "인형 뽑기";
		}

		/// <summary> 뽑기 결과 — 무엇이 나왔는지 그 자리에서 말한다. </summary>
		public void ShowPullResult(TowerDefenseTowerArchetype pulled, int relicBalance, bool canPull)
		{
			if (relicLabel == null)
				return;

			relicLabel.text = (pulled != null ? pulled.DisplayName + " 획득" : "인형 획득")
				+ ", 유물 " + relicBalance;
			pullButton.SetEnabled(canPull);
		}

		/// <summary> 최고 기록 — 점수(초 환산). 기록 없으면 「-」. </summary>
		public void SetBestRecord(int bestScore)
		{
			bestValue.text = bestScore > 0 ? FormatDuration(bestScore) : "-";
		}

		private bool IsBannerOpen => bannerWrapper.style.display == DisplayStyle.Flex;

		private void SetBannerVisible(bool visible)
		{
			if (bannerWrapper != null)
				TowerDefenseOverlay.SetOpen(bannerWrapper, visible, outcomeRestartButton);
		}
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 생존 모드 사건을 화면 띠로 알림. 정예와 무리의 예고와 시작, 보스 예고와 등장
	/// - 던전이 있는 씬에서 SceneLifetimeScope 가 만듦 (SurvivalFeel 과 같은 길)
	/// - 어느 띠에 어떤 글인지는 ResourceManager.SurvivalAnnounce 에셋
	/// </summary>
	public class SurvivalAnnouncer : MonoBehaviour
	{
		private ResourceManager resourceManager;
		// 띠 에셋별 마지막 재생의 중단 함수
		private readonly Dictionary<CombatFx, Action> stops = new();
		private int streak;
		private float lastKillTime = float.NegativeInfinity;
		private int nextThresholdIndex;

		private SurvivalAnnounceSettings Settings => resourceManager.SurvivalAnnounce;

		[Inject]
		public void Construct(ResourceManager resourceManager)
		{
			this.resourceManager = resourceManager;
			EventBusBridge.Subscribe<SurvivalEventAnnouncedEvent>(OnEventAnnounced);
			EventBusBridge.Subscribe<SurvivalEventStartedEvent>(OnEventStarted);
			EventBusBridge.Subscribe<BossAnnouncedEvent>(OnBossAnnounced);
			EventBusBridge.Subscribe<BossSpawnedEvent>(OnBossSpawned);
			EventBusBridge.Subscribe<DifficultyRaisedEvent>(OnDifficultyRaised);
			EventBusBridge.Subscribe<EliteKilledEvent>(OnEliteKilled);
			EventBusBridge.Subscribe<MonsterKilledEvent>(OnMonsterKilled);
		}

		private void OnDestroy()
		{
			EventBusBridge.Unsubscribe<SurvivalEventAnnouncedEvent>(OnEventAnnounced);
			EventBusBridge.Unsubscribe<SurvivalEventStartedEvent>(OnEventStarted);
			EventBusBridge.Unsubscribe<BossAnnouncedEvent>(OnBossAnnounced);
			EventBusBridge.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
			EventBusBridge.Unsubscribe<DifficultyRaisedEvent>(OnDifficultyRaised);
			EventBusBridge.Unsubscribe<EliteKilledEvent>(OnEliteKilled);
			EventBusBridge.Unsubscribe<MonsterKilledEvent>(OnMonsterKilled);
			// 씬을 떠날 때 떠 있던 띠를 치움. 끝난 띠의 중단 함수는 불러도 무해
			foreach (Action stop in stops.Values)
				stop.Invoke();
			stops.Clear();
		}

		private void OnEventAnnounced(SurvivalEventAnnouncedEvent announced)
		{
			SurvivalAnnounceLine line = announced.Type == SurvivalEventType.Elite ? Settings.EliteAnnounced : Settings.SwarmAnnounced;
			CombatSfx.Play(announced.Type == SurvivalEventType.Elite ? CombatSfxEvent.Warning : CombatSfxEvent.SwarmWarning);
			Show(line, announced.LeadSeconds, announced.Monster, announced.Count);
		}

		private void OnEventStarted(SurvivalEventStartedEvent started)
		{
			// 적 수 상한에 막혀 한 마리도 못 나온 사건
			if (started.Count <= 0)
				return;
			SurvivalAnnounceLine line = started.Type == SurvivalEventType.Elite ? Settings.EliteStarted : Settings.SwarmStarted;
			Show(line, 0f, started.Monster, started.Count);
		}

		private void OnBossAnnounced(BossAnnouncedEvent announced)
		{
			CombatSfx.Play(CombatSfxEvent.BossWarning);
			Show(Settings.BossAnnounced, announced.LeadSeconds, announced.Monster, 1);
		}

		private void OnBossSpawned(BossSpawnedEvent spawned)
		{
			CombatSfx.Play(CombatSfxEvent.BossAppear);
			AudioManager.RequestMusic(MusicState.Boss);
			Show(Settings.BossSpawned, 0f, spawned.Monster, 1);
		}

		private void OnDifficultyRaised(DifficultyRaisedEvent raised)
		{
			// 경고음은 내지 않음. 정예 경고음과 같아 위험처럼 들림. 소리는 알림 띠 에셋의 playSound
			Show(Settings.DifficultyRaised, 0f, null, 0, DungeonDifficultyText.Name(raised.Difficulty));
		}

		private void OnEliteKilled(EliteKilledEvent killed) => Show(Settings.EliteKilled, 0f, killed.Monster, 1);

		// 처치 사이 간격이 창 안이면 이어 셈. 문턱을 넘을 때마다 한 번씩 띠 (게임 시간 기준, 일시정지 중엔 안 끊김)
		// 꺼져 있으면 세지도 않음
		private void OnMonsterKilled(MonsterKilledEvent killed)
		{
			if (Settings.KillStreakEnabled == false)
				return;
			float now = Time.time;
			if (now - lastKillTime > Settings.StreakWindowSeconds)
			{
				streak = 0;
				nextThresholdIndex = 0;
			}
			lastKillTime = now;
			streak++;
			int[] thresholds = Settings.StreakThresholds;
			if (nextThresholdIndex < thresholds.Length && streak >= thresholds[nextThresholdIndex])
			{
				nextThresholdIndex++;
				Show(Settings.KillStreak, 0f, null, streak);
			}
		}

		private void Show(SurvivalAnnounceLine line, float leadSeconds, Monster monster, int count, string difficultyName = "")
		{
			if (line.Banner == null)
				return;

			int seconds = Mathf.CeilToInt(leadSeconds);
			string monsterName = monster == null ? string.Empty : monster.DisplayName;
			stops[line.Banner] = line.Banner.Play(new CombatFxContext
			{
				Title = FillPlaceholders(line.Title, seconds, monsterName, count, difficultyName),
				Subtitle = FillPlaceholders(line.Subtitle, seconds, monsterName, count, difficultyName),
				Seconds = line.HoldSeconds,
			});
		}

		// 에셋 문장의 {0} 초, {1} 이름, {2} 수, {3} 난이도만 바꿈. 다른 중괄호가 섞여도 예외 없이 그대로 둠
		private static string FillPlaceholders(string text, int seconds, string monsterName, int count, string difficultyName)
		{
			if (string.IsNullOrEmpty(text))
				return text;
			return text
				.Replace("{0}", seconds.ToString())
				.Replace("{1}", monsterName)
				.Replace("{2}", count.ToString())
				.Replace("{3}", difficultyName);
		}
	}
}

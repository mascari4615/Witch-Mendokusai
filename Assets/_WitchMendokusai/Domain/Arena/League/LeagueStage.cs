using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>경기 기록 하나를 무대에서 재생. 승패와 수치는 모두 기록에서 읽고 여기서 계산하지 않음</summary>
	public sealed class LeagueStage : MonoBehaviour
	{
		// 홈은 왼쪽에서 오른쪽을 봄
		private const float HOME_YAW = 90f;

		private readonly List<LeagueActor> actors = new();
		private ObjectPoolManager objectPoolManager;
		private LeagueStageSettings settings;
		private LeagueMatchRecord record;
		// 아직 시작 전이면 -1
		private int eventIndex;
		private float elapsed;
		private bool hasLanded;
		private float speed = 1f;
		private bool isPaused;

		public bool IsRunning { get; private set; }
		public IReadOnlyList<LeagueActor> Actors => actors;

		public float Speed
		{
			get => speed;
			set
			{
				speed = value;
				ApplyPlaybackSpeed();
			}
		}

		public bool IsPaused
		{
			get => isPaused;
			set
			{
				isPaused = value;
				ApplyPlaybackSpeed();
			}
		}

		/// <summary>행동이 시작됨 (몸이 움직이기 시작)</summary>
		public event Action<LeagueMatchEvent> EventStarted = delegate { };
		/// <summary>행동의 결과가 나타남 (맞음, 회복). 체력 표시는 이때 바꿈</summary>
		public event Action<LeagueMatchEvent> EventLanded = delegate { };
		public event Action Finished = delegate { };

		public void Construct(ObjectPoolManager pool) => objectPoolManager = pool;

		public void Begin(LeagueMatchRecord matchRecord, IReadOnlyList<LeagueFighterSO> sources, LeagueStageSettings stageSettings)
		{
			Clear();
			record = matchRecord;
			settings = stageSettings;
			Instantiate(settings.FloorPrefab, transform);
			for (int i = 0; i < sources.Count; i++)
			{
				bool isHome = record.IsHome(i);
				float yaw = isHome ? HOME_YAW + settings.IdleTurnToCamera : -HOME_YAW - settings.IdleTurnToCamera;
				GameObject marker = isHome ? settings.HomeMarker : settings.AwayMarker;
				actors.Add(LeagueActor.Create(transform, sources[i], PositionOf(record.EntryOf(i).Slot, isHome), yaw, marker, settings));
			}

			eventIndex = -1;
			elapsed = 0f;
			hasLanded = true;
			isPaused = false;
			IsRunning = true;
			ApplyPlaybackSpeed();
		}

		public void Clear()
		{
			IsRunning = false;
			actors.Clear();
			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				Destroy(transform.GetChild(i).gameObject);
			}
		}

		/// <summary>남은 사건을 건너뛰고 마지막 장면으로</summary>
		public void SkipToEnd()
		{
			int lastIndex = record.Events.Count - 1;
			if (IsRunning == false || eventIndex == lastIndex)
			{
				return;
			}
			IsPaused = false;
			foreach (LeagueActor actor in actors)
			{
				actor.ReturnHome();
			}
			eventIndex = lastIndex - 1;
			StartNextEvent();
		}

		private Vector3 PositionOf(LeagueSlot slot, bool isHome)
		{
			float side = isHome ? -1f : 1f;
			float middleColumn = (LeagueSlot.COLUMN_COUNT - 1) / 2f;
			float depth = slot.Column - middleColumn;
			float distance = (slot.IsFront ? settings.FrontRowDistance : settings.BackRowDistance) + depth * settings.ColumnStagger;
			return new Vector3(side * distance, 0f, depth * settings.ColumnSpacing);
		}

		private void Update()
		{
			if (actors.Count == 0 || isPaused)
			{
				return;
			}

			float deltaTime = Time.deltaTime * speed;
			foreach (LeagueActor actor in actors)
			{
				actor.Tick(deltaTime);
			}
			if (IsRunning)
			{
				Advance(deltaTime);
			}
		}

		private void Advance(float deltaTime)
		{
			elapsed += deltaTime;
			if (eventIndex < 0)
			{
				if (elapsed >= settings.OpeningSeconds)
				{
					StartNextEvent();
				}
				return;
			}

			LeagueMatchEvent current = record.Events[eventIndex];
			if (hasLanded == false && elapsed >= settings.LandingSeconds)
			{
				Land(current);
			}
			if (elapsed < DurationOf(current))
			{
				return;
			}
			if (current.Kind == LeagueEventKind.End)
			{
				IsRunning = false;
				Finished();
				return;
			}
			StartNextEvent();
		}

		private float DurationOf(LeagueMatchEvent matchEvent) => matchEvent.Kind switch
		{
			LeagueEventKind.StatusDamage => settings.StatusSeconds,
			LeagueEventKind.End => settings.EndingSeconds,
			_ => settings.ActionSeconds,
		};

		private void StartNextEvent()
		{
			eventIndex++;
			elapsed = 0f;
			hasLanded = false;
			LeagueMatchEvent current = record.Events[eventIndex];
			switch (current.Kind)
			{
				case LeagueEventKind.Attack:
					actors[current.ActorId].StartAttack(actors[current.TargetId]);
					break;
				case LeagueEventKind.Support:
					actors[current.ActorId].StartSupport();
					break;
			}
			EventStarted(current);
			// 상태 피해와 종료는 몸짓이 없어 바로 나타남
			if (current.Kind is LeagueEventKind.StatusDamage or LeagueEventKind.End)
			{
				Land(current);
			}
		}

		private void Land(LeagueMatchEvent current)
		{
			hasLanded = true;
			switch (current.Kind)
			{
				case LeagueEventKind.Attack:
					actors[current.ActorId].Strike();
					actors[current.TargetId].ReactToHit(settings.ActionSeconds);
					PlayEffect(settings.HitEffect, actors[current.TargetId]);
					CombatSfx.Play(current.HasAdvantage ? CombatSfxEvent.CriticalHit : CombatSfxEvent.MonsterHit);
					break;
				case LeagueEventKind.StatusDamage:
					actors[current.TargetId].ReactToHit(settings.StatusSeconds);
					break;
				case LeagueEventKind.Support:
					PlayEffect(settings.SupportEffect, actors[current.TargetId]);
					CombatSfx.Play(CombatSfxEvent.Heal);
					break;
				case LeagueEventKind.End:
					CelebrateWinners(current);
					CombatSfx.Play(record.Outcome == LeagueOutcome.HomeWin ? CombatSfxEvent.Victory : CombatSfxEvent.Defeat);
					break;
			}
			for (int i = 0; i < actors.Count; i++)
			{
				bool isDown = current.Fighters[i].Health <= 0;
				if (isDown && actors[i].IsDown == false)
				{
					CombatSfx.Play(CombatSfxEvent.MonsterDie);
				}
				actors[i].SetDown(isDown);
			}
			EventLanded(current);
		}

		private void CelebrateWinners(LeagueMatchEvent end)
		{
			for (int i = 0; i < actors.Count; i++)
			{
				LeagueOutcome winning = record.IsHome(i) ? LeagueOutcome.HomeWin : LeagueOutcome.AwayWin;
				if (record.Outcome == winning && end.Fighters[i].Health > 0)
				{
					actors[i].Celebrate(settings.EndingSeconds);
				}
			}
		}

		private void PlayEffect(GameObject prefab, LeagueActor target)
		{
			// 효과 프리팹은 끝나면 스스로 풀로 돌아감
			objectPoolManager.Spawn(prefab, target.Position + Vector3.up * settings.EffectHeight, Quaternion.identity).SetActive(true);
		}

		private void ApplyPlaybackSpeed()
		{
			foreach (LeagueActor actor in actors)
			{
				actor.SetPlaybackSpeed(isPaused ? 0f : speed);
			}
		}
	}
}

using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>무대 위 선수 한 명. 3D 모델을 세우고 행동을 몸으로 보임. 판정은 모름</summary>
	public sealed class LeagueActor : MonoBehaviour
	{
		private static readonly int RUN = Animator.StringToHash("RUN");
		private static readonly int MOVE = Animator.StringToHash("MOVE");
		private static readonly int SLASH = Animator.StringToHash("SLASH");
		private static readonly int HIT = Animator.StringToHash("HIT");
		private static readonly int DEAD = Animator.StringToHash("DEAD");
		private static readonly int WIN = Animator.StringToHash("WIN");

		private LeagueStageSettings settings;
		private Transform model;
		private Animator animator;
		private AvatarFace face;
		private Vector3 home;
		private Quaternion idleRotation;

		// 돌진 중인 행동. 대상이 없으면 제자리
		private LeagueActor dashTarget;
		private float dashElapsed;
		private bool isDashing;

		public bool IsDown { get; private set; }
		public Vector3 Position => model.position;

		public static LeagueActor Create(Transform parent, LeagueFighterSO source, Vector3 localPosition, float idleYaw, LeagueStageSettings settings)
		{
			PlayerAvatarModels.Entry entry = FindModel(source);
			GameObject holder = new($"Fighter_{source.Key}");
			holder.transform.SetParent(parent, false);
			holder.transform.localPosition = localPosition;
			holder.SetActive(false);

			Transform model = Instantiate(entry.Prefab, holder.transform).transform;
			// 플레이어 체력을 따라가는 반응은 떼고 경기 기록이 직접 움직임. 꺼진 자리에서 만들어 켜지기 전에 뗌
			if (model.TryGetComponent(out AvatarReactionDriver reactionDriver))
			{
				DestroyImmediate(reactionDriver);
			}
			model.localPosition = entry.Offset;
			model.localScale = Vector3.one * entry.Scale;

			LeagueActor actor = holder.AddComponent<LeagueActor>();
			actor.Initialize(model, idleYaw, settings);
			holder.SetActive(true);
			return actor;
		}

		private static PlayerAvatarModels.Entry FindModel(LeagueFighterSO source)
		{
			foreach (PlayerAvatarModels.Entry entry in PlayerAvatarModels.Load().Entries)
			{
				if (entry.Id == source.AvatarModelId && entry.Prefab != null)
				{
					return entry;
				}
			}
			throw new InvalidOperationException($"선수 '{source.Key}' 의 3D 모델 '{source.AvatarModelId}' 이 목록에 없음");
		}

		private void Initialize(Transform avatar, float idleYaw, LeagueStageSettings stageSettings)
		{
			settings = stageSettings;
			model = avatar;
			animator = avatar.GetComponent<Animator>();
			// 얼굴 부품이 없는 모델도 있음
			face = avatar.GetComponentInChildren<AvatarFace>(true);
			home = avatar.position;
			idleRotation = Quaternion.Euler(0f, idleYaw, 0f);
			model.rotation = idleRotation;
		}

		public void SetPlaybackSpeed(float speed) => animator.speed = speed;

		public void StartAttack(LeagueActor target)
		{
			dashTarget = target;
			dashElapsed = 0f;
			isDashing = true;
		}

		public void Strike() => animator.SetTrigger(SLASH);

		public void StartSupport() => animator.SetTrigger(SLASH);

		public void ReactToHit(float seconds)
		{
			animator.SetTrigger(HIT);
			if (face != null)
			{
				face.Flash(AvatarExpression.Hurt, seconds);
			}
		}

		public void SetDown(bool isDown)
		{
			if (IsDown == isDown)
			{
				return;
			}
			IsDown = isDown;
			animator.SetBool(DEAD, isDown);
			if (face != null)
			{
				face.CancelFlash();
				face.SetBaseExpression(isDown ? AvatarExpression.Sad : AvatarExpression.Neutral);
			}
		}

		public void Celebrate(float seconds)
		{
			animator.SetTrigger(WIN);
			if (face != null)
			{
				face.Flash(AvatarExpression.Joy, seconds);
			}
		}

		/// <summary>하던 행동을 끊고 제자리로</summary>
		public void ReturnHome()
		{
			isDashing = false;
			dashTarget = null;
			model.position = home;
			SetRunning(false);
		}

		/// <summary>무대 시계로 한 걸음. 멈춤과 배속은 무대가 deltaTime 에 반영해 줌</summary>
		public void Tick(float deltaTime)
		{
			Quaternion facing = idleRotation;
			float smoothTime = settings.TurnSmoothTime;
			if (isDashing)
			{
				facing = TickDash(deltaTime);
			}
			else if (IsDown)
			{
				// 쓰러짐 동작은 고개만 숙여 서 있는 것처럼 보임. 몸을 뒤로 눕힘
				facing = idleRotation * Quaternion.Euler(-settings.DownAngle, 0f, 0f);
				smoothTime = settings.DownSmoothTime;
			}
			float blend = 1f - Mathf.Exp(-deltaTime / smoothTime);
			model.rotation = Quaternion.Slerp(model.rotation, facing, blend);
		}

		private Quaternion TickDash(float deltaTime)
		{
			dashElapsed += deltaTime;
			Vector3 direction = (dashTarget.home - home).normalized;
			Vector3 strikePoint = dashTarget.home - direction * settings.AttackReach;
			float returnStart = settings.ActionSeconds - settings.ReturnSeconds;

			bool isReturning = dashElapsed > returnStart;
			float progress = isReturning
				? 1f - (dashElapsed - returnStart) / settings.ReturnSeconds
				: dashElapsed / settings.ApproachSeconds;
			model.position = Vector3.Lerp(home, strikePoint, Mathf.SmoothStep(0f, 1f, progress));
			SetRunning(progress < 1f);

			if (dashElapsed >= settings.ActionSeconds)
			{
				ReturnHome();
				return idleRotation;
			}
			return Quaternion.LookRotation(isReturning ? -direction : direction, Vector3.up);
		}

		private void SetRunning(bool isRunning)
		{
			animator.SetBool(MOVE, isRunning);
			animator.SetBool(RUN, isRunning);
		}
	}
}

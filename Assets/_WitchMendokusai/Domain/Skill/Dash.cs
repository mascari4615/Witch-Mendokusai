using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	[CreateAssetMenu(fileName = nameof(Dash), menuName = "WM/Skill/" + nameof(Dash))]
	public class Dash : SkillData
	{
		[Header("Dash Tuning")]
		[SerializeField] private float dashSpeed = 15f;
		[SerializeField] private float dashDuration = 0.1f;

		[Header("잔상")]
		[SerializeField, Tooltip("잔상 겉모습 (사망 잔상 에셋 형식). 비우면 잔상 없음")] private MonsterDeathStyle afterimageStyle;
		[SerializeField, Min(1), Tooltip("남기는 잔상 수")] private int afterimageCount = 3;
		[SerializeField, Min(.01f), Tooltip("잔상 사이 간격 초")] private float afterimageInterval = .035f;
		[SerializeField, Tooltip("잔상 색 곱. 알파가 진하기")] private Color afterimageTint = new(.75f, .85f, 1f, .55f);

		[Header("저스트 대시 (극한 회피)")]
		[SerializeField, Min(0f), Tooltip("대시 직후 적 공격을 회피하면 저스트 대시가 발동하는 창 (초)")] private float justDashWindowSeconds = 0.18f;
		[SerializeField, Min(0f), Tooltip("저스트 대시 성공 시 슬로우 지속 시간 (초)")] private float justDashSlowDuration = 0.22f;
		[SerializeField, Range(0.05f, 1f), Tooltip("저스트 대시 슬로우 시간 배율")] private float justDashSlowScale = 0.25f;
		[SerializeField, Min(0f), Tooltip("저스트 대시 성공 시 부여하는 무적 시간 (초)")] private float justDashInvincibleSeconds = 0.45f;
		[SerializeField, Min(0), Tooltip("저스트 대시 성공 시 치명타 확률 증가 (+)")] private int justDashCritBonus = 50;
		[SerializeField, Min(0f), Tooltip("저스트 대시 치명타 버프 지속 시간 (초)")] private float justDashCritBuffSeconds = 2.5f;

		[Header("빈사 정예 대시 처형")]
		[SerializeField, Range(0f, 0.5f), Tooltip("정예 몬스터 체력이 이 비율 이하면 대시로 즉시 처형")] private float executeThresholdRatio = 0.15f;
		[SerializeField, Min(0.5f), Tooltip("대시 처형 탐색 반경 (m)")] private float executeRadius = 2.8f;
		[SerializeField, Min(0.5f), Tooltip("처형 충격파 기절 반경 (m)")] private float executeShockwaveRadius = 4.5f;
		[SerializeField, Min(0f), Tooltip("처형 충격파 주변 일반 몬스터 기절 시간 (초)")] private float executeStunSeconds = 1.2f;

		public static bool CanExecuteElite(bool isElite, bool isBoss, int currentHp, int maxHp, float thresholdRatio)
			=> isElite && isBoss == false && maxHp > 0 && currentHp > 0 && thresholdRatio > 0f && currentHp <= maxHp * thresholdRatio;

		public override void ActualUse(SkillContext context)
		{
			UnitObject unitObject = context.User;
			Vector3 direction = unitObject.UnitMovement.MoveDirectionWorld;
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.0001f)
			{
				// 입력 방향이 없으면 캐릭터가 바라보는 쪽 기준 — IsLookingRight으로 X축 부호 결정.
				direction = unitObject.UnitMovement.IsLookingRight ? Vector3.right : Vector3.left;
			}
			else
			{
				direction.Normalize();
			}

			unitObject.UnitMovement.ApplyImpulse(direction * dashSpeed, dashDuration);
			if (unitObject is PlayerObject playerObject && justDashWindowSeconds > 0f)
			{
				playerObject.BeginJustDash(justDashWindowSeconds, justDashSlowDuration, justDashSlowScale, justDashInvincibleSeconds, justDashCritBonus, justDashCritBuffSeconds);
				TryExecuteNearbyElite(playerObject, direction);
			}
			if (afterimageStyle != null)
				DashAfterimage.Play(unitObject, afterimageStyle, afterimageCount, afterimageInterval, afterimageTint);
		}

		private void TryExecuteNearbyElite(PlayerObject player, Vector3 direction)
		{
			if (DungeonManagerBridge.IsDungeon == false || executeThresholdRatio <= 0f)
				return;
			Vector3 probeCenter = player.transform.position + direction * (dashSpeed * dashDuration * 0.5f);
			float radiusSqr = executeRadius * executeRadius;
			List<GameObject> monsters = ObjectBufferManager.GetObjects(ObjectType.Monster);
			MonsterObject victim = null;
			for (int i = 0; i < monsters.Count; i++)
			{
				GameObject go = monsters[i];
				if (go == null || go.activeInHierarchy == false || go.TryGetComponent(out MonsterObject monster) == false || monster.UnitData == null || BossParts.IsPart(monster))
					continue;
				if (CanExecuteElite(monster.IsElite, monster.UnitData.Type == MonsterType.Boss, monster.UnitStat[UnitStatType.HP_CUR], monster.UnitStat[UnitStatType.HP_MAX], executeThresholdRatio) == false)
					continue;
				Vector3 delta = monster.transform.position - probeCenter;
				delta.y = 0f;
				if (delta.sqrMagnitude <= radiusSqr)
				{
					victim = monster;
					break;
				}
			}
			if (victim == null)
				return;

			Vector3 victimPos = victim.transform.position;
			victim.ReceiveDamage(new DamageInfo
			{
				type = DamageType.Critical,
				damage = victim.UnitStat[UnitStatType.HP_CUR],
				damageSource = player,
				equipmentDataId = DamageInfo.NO_DATA_ID,
				skillDataId = ID,
				ignoreInvincible = true,
			});
			CombatSfx.Play(CombatSfxEvent.ClearBlast, victimPos);
			GamepadRumbleProfile.Play(RumblePreset.Execute);
			player.GrantInvincibility(0.25f);
			if (executeStunSeconds <= 0f)
				return;
			float shockSqr = executeShockwaveRadius * executeShockwaveRadius;
			for (int i = 0; i < monsters.Count; i++)
			{
				GameObject go = monsters[i];
				if (go == null || go.activeInHierarchy == false || go.TryGetComponent(out MonsterObject other) == false || other == victim || other.IsAlive == false || other.UnitData == null)
					continue;
				if (other.UnitData.Type == MonsterType.Boss)
					continue;
				Vector3 delta = other.transform.position - victimPos;
				delta.y = 0f;
				if (delta.sqrMagnitude <= shockSqr)
					UnitStatus.Apply(other, UnitStatusType.Stun, player, executeStunSeconds);
			}
		}
	}
}

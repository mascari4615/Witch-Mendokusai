using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 플레이어 3D 아바타가 몸으로 보이는 반응. PlayerObject.ReactAvatar 로 밖에서 알림 </summary>
	public enum AvatarReaction
	{
		Win = 0,
	}

	/// <summary>
	/// 3D 아바타가 피격, 사망, 부활, 승리에 반응하게 이음. 애니메이터 파라미터 (HIT 트리거, DEAD 불, WIN 트리거) 와 얼굴 표정
	/// - 프리팹 뿌리에 붙음. 소유한 플레이어의 체력 이벤트와 PlayerObject.OnAvatarReaction 을 켜질 때 구독하고 꺼질 때 해제
	/// - 컨트롤러에 파라미터가 없으면 Awake 에서 바로 오류 (이 컴포넌트를 단 프리팹은 그 파라미터를 가진 컨트롤러여야 함)
	/// - 지속 피해 (StatusTick) 는 반응하지 않음. 몸이 계속 움찔거리지 않게
	/// </summary>
	public sealed class AvatarReactionDriver : MonoBehaviour
	{
		[SerializeField] private Animator animator;
		[SerializeField] private AvatarFace face;
		[SerializeField] private string hitTrigger = "HIT";
		[SerializeField] private string deadBool = "DEAD";
		[SerializeField] private string winTrigger = "WIN";
		[SerializeField] private AvatarExpression hitExpression = AvatarExpression.Hurt;
		[SerializeField, Min(0.05f)] private float hitExpressionSeconds = 0.6f;
		[SerializeField] private AvatarExpression deadExpression = AvatarExpression.Sad;
		[SerializeField] private AvatarExpression winExpression = AvatarExpression.Joy;
		[SerializeField, Min(0.05f)] private float winExpressionSeconds = 4f;

		private UnitHealth health;
		private PlayerObject player;
		private bool isDead;

		private void Awake()
		{
			foreach (string parameterName in new[] { hitTrigger, deadBool, winTrigger })
			{
				if (HasParameter(parameterName) == false)
					throw new InvalidOperationException($"{name}: 애니메이터 컨트롤러에 파라미터 '{parameterName}' 가 없음");
			}
			// 맞은 쪽으로 기우는 몸 반응은 모든 아바타 프리팹이 같이 가져 프리팹마다 달지 않고 여기서 보장
			if (TryGetComponent(out HitLeanBody _) == false)
				gameObject.AddComponent<HitLeanBody>();
		}

		private bool HasParameter(string parameterName)
		{
			foreach (AnimatorControllerParameter parameter in animator.parameters)
			{
				if (parameter.name == parameterName)
					return true;
			}
			return false;
		}

		private void OnEnable()
		{
			health = GetComponentInParent<UnitHealth>();
			player = GetComponentInParent<PlayerObject>();
			if (health == null || player == null)
				throw new InvalidOperationException($"{name}: 플레이어 (UnitHealth, PlayerObject) 아래에 붙어야 함");
			health.OnTakeDamage += HandleDamage;
			health.OnDied += HandleDied;
			health.OnHealthChanged += HandleHealthChanged;
			player.OnAvatarReaction += HandleReaction;
		}

		private void OnDisable()
		{
			if (health != null)
			{
				health.OnTakeDamage -= HandleDamage;
				health.OnDied -= HandleDied;
				health.OnHealthChanged -= HandleHealthChanged;
			}
			if (player != null)
				player.OnAvatarReaction -= HandleReaction;
		}

		private void HandleDamage(DamageInfo damageInfo)
		{
			if (isDead || damageInfo.type == DamageType.StatusTick)
				return;
			animator.SetTrigger(hitTrigger);
			face.Flash(hitExpression, hitExpressionSeconds);
		}

		private void HandleDied()
		{
			isDead = true;
			animator.SetBool(deadBool, true);
			// 승리나 피격 표정이 덮고 있으면 남은 시간 동안 죽은 얼굴이 웃어 보임. 죽는 순간 끊음
			face.CancelFlash();
			face.SetBaseExpression(deadExpression);
		}

		// 부활, 판을 마치고 돌아옴, 다시 도전: 체력이 다시 차면 사망 자세를 풀고 평소 표정으로
		private void HandleHealthChanged(int current, int max)
		{
			if (isDead == false || current <= 0)
				return;
			isDead = false;
			// 죽기 직전에 쌓인 피격 트리거가 남아 있으면 일어나자마자 움찔함
			animator.ResetTrigger(hitTrigger);
			animator.SetBool(deadBool, false);
			face.CancelFlash();
			face.SetBaseExpression(AvatarExpression.Neutral);
		}

		private void HandleReaction(AvatarReaction reaction)
		{
			if (reaction == AvatarReaction.Win && isDead == false)
			{
				animator.SetTrigger(winTrigger);
				face.Flash(winExpression, winExpressionSeconds);
			}
		}
	}
}

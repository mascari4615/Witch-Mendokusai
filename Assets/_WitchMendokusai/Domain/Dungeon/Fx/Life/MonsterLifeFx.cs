using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 몬스터의 등장과 사망 연출을 잇는 컴포넌트. 켜질 때 등장 스타일, 죽을 때 사망 스타일
	/// - 스타일 칸을 비우면 그 연출만 없음
	/// - 등장 튕김은 popTarget 의 크기만 건드림. 피격 부풀림과 정예 배율은 UnitObject.MeshParent 를 쓰므로 그 아래 트랜스폼을 지정
	/// - 풀 재사용: 꺼질 때 popTarget 크기를 원래대로 돌림
	/// - 사망 모습은 체력이 0 이 되는 순간에 잡아 둠. OnDeath 는 본체가 꺼지고 정예 색과 크기가 풀린 뒤에 불리기 때문
	/// </summary>
	[RequireComponent(typeof(DamageReaction))]
	public class MonsterLifeFx : MonoBehaviour, IDeathReaction
	{
		[SerializeField, Tooltip("등장 연출. 비우면 없음")] private MonsterSpawnStyle spawnStyle;
		[SerializeField, Tooltip("사망 연출. 비우면 없음")] private MonsterDeathStyle deathStyle;
		[SerializeField, Tooltip("사망 때 잔상으로 복사할 몸 그림")] private SpriteRenderer body;
		[SerializeField, Tooltip("등장 때 크기를 튕길 트랜스폼. UnitObject.MeshParent 의 자식 (다른 코드가 크기를 안 건드리는 것)")] private Transform popTarget;
		[SerializeField, Min(0f), Tooltip("발밑 고리 크기 배율 (등장 고리, 처치 고리). 큰 몸은 키움")] private float puffSizeMultiplier = 1f;

		private UnitHealth health;
		private Vector3 popBaseScale;
		private MonsterDeathGhostPose deathPose;
		private bool hasDeathPose;

		private void Awake()
		{
			health = GetComponent<UnitHealth>();
			popBaseScale = popTarget.localScale;
		}

		private void OnEnable()
		{
			hasDeathPose = false;
			health.OnHealthChanged += CaptureDeathPose;

			if (spawnStyle == null)
				return;
			spawnStyle.PlayPuff(transform.position, puffSizeMultiplier);
			spawnStyle.PlayBeam(transform.position, puffSizeMultiplier);
			spawnStyle.PlayBursts(transform.position, puffSizeMultiplier);
			if (spawnStyle.PopSeconds > 0f)
				MonsterLifeFxDriver.Instance.AddPop(popTarget, popBaseScale, spawnStyle);
		}

		private void OnDisable()
		{
			health.OnHealthChanged -= CaptureDeathPose;
			// 도중에 꺼졌어도 다음 사용 때 제 크기
			if (spawnStyle != null && MonsterLifeFxDriver.HasInstance)
				MonsterLifeFxDriver.Instance.StopPop(popTarget);
			popTarget.localScale = popBaseScale;
		}

		// 체력 변화는 사망 통지보다 먼저 옴. 0 이 된 순간의 모습이 죽는 모습
		private void CaptureDeathPose(int currentHealth, int maxHealth)
		{
			if (currentHealth > 0 || deathStyle == null)
				return;
			deathPose = MonsterDeathGhost.Capture(body);
			hasDeathPose = true;
		}

		/// <summary> 사망 때 공용 사망음 (MonsterPop) 을 이쪽이 내는지. 참이면 DamageAudioFeedback 의 옛 사망음은 생략 </summary>
		public bool PlaysDeathSfx => deathStyle != null;

		/// <summary> 사망 연출. 3D 몸 (MonsterMeshBody) 이 잔상 시간과 상한을 여기서 읽음. 비면 null </summary>
		public MonsterDeathStyle DeathStyle => deathStyle;

		public void OnDeath()
		{
			if (deathStyle == null)
				return;
			// 던전 밖 (아레나 등) 은 연쇄 음높이 없이 원래 음
			SurvivalFeel feel = SurvivalFeel.Instance;
			float pitch = feel != null ? feel.PeekKillChainPitch() : CombatSfx.DEFAULT_PITCH;
			if (CombatSfx.Play(CombatSfxEvent.MonsterPop, transform.position, pitch, CombatSfx.DEFAULT_VOLUME) && feel != null)
				feel.CommitKillChain();
			if (hasDeathPose == false)
				deathPose = MonsterDeathGhost.Capture(body);
			hasDeathPose = false;
			// 몸 그림이 그리기 꺼져 있으면 3D 몸이 대신 그리던 몬스터. 그 몸이 MonsterBodyGhost3D 로 잔상이 되므로 2D 잔상은 생략 (파편과 고리는 그대로)
			if (body.forceRenderingOff == false)
				MonsterDeathGhost.Play(deathPose, deathStyle);
			deathStyle.PlayBurst(deathPose, transform.position, puffSizeMultiplier);
		}
	}
}

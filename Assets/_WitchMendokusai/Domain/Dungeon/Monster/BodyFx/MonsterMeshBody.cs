using UnityEngine;

namespace WitchMendokusai
{
	// 3D 몬스터 몸. 몸 그림 (UnitObject.SpriteRenderer) 은 안 보이는 더미로 남고, 이 몸이 더미의 켜짐, 색, 피격 점멸, 상태이상 물들임, 몸동작 크기를 한 방향으로 따라감
	// - 더미가 정본. 피격 색, 숨기, 자세를 쓰는 코드는 그대로 더미에 씀. 이 몸은 읽기만 하고, 더미에 쓰는 것은 그리기 끄기 (forceRenderingOff) 하나
	// - 눌림과 늘어남은 트랜스폼 크기 (피벗 바닥, 부피 보존). 애니메이터에 컨트롤러가 있으면 클립이 몸을 움직이고 여기선 매개변수만 넣음
	// - MonsterObject 가 나올 때 Apply 로 붙이고 뗌. 자료 (Monster.BodyPrefab3D) 가 비면 2D 몸 그대로
	// - 죽으면 (사망 연출이 있는 몬스터) 몸을 MonsterBodyGhost3D 에 떼어 줌. 잔상이 끝난 몸은 그 풀에서 다음 Apply 가 다시 꺼내 씀
	public sealed class MonsterMeshBody : MonoBehaviour
	{
		private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");
		private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
		// 0 나누기 막이. 조정값이 아님
		private const float MIN_STRETCH = 0.01f;

		[Header("Idle squash")]
		[SerializeField, Min(0f), Tooltip("가만히 있을 때 출렁임 폭. 높이 배율의 위아래 폭")] private float idleSquashAmount = 0.05f;
		[SerializeField, Min(0f), Tooltip("가만히 있을 때 초당 출렁임 횟수")] private float idleSquashFrequency = 1.4f;
		[Header("Move squash")]
		[SerializeField, Min(0f), Tooltip("움직일 때 출렁임 폭")] private float moveSquashAmount = 0.12f;
		[SerializeField, Min(0f), Tooltip("움직일 때 초당 출렁임 횟수")] private float moveSquashFrequency = 3.2f;
		[SerializeField, Min(0f), Tooltip("이 속도 (초당 미터) 를 넘으면 움직이는 것으로 봄")] private float moveSpeedThreshold = 0.2f;
		[Header("Hit squash")]
		[SerializeField, Min(0f), Tooltip("맞은 순간 눌리는 정도. 높이 배율에서 빼는 값")] private float hitSquashAmount = 0.25f;
		[SerializeField, Min(0.01f), Tooltip("맞은 눌림이 풀리는 초")] private float hitRecoverSeconds = 0.25f;
		[Header("Hit lean")]
		[SerializeField, Min(0f), Tooltip("맞은 방향으로 몸이 밀리는 기울기 속도. 0 이면 기울지 않음")] private float hitLeanImpulse = 6f;
		[SerializeField, Range(0f, 60f), Tooltip("가장 크게 기울 수 있는 각도")] private float hitLeanMaxDegrees = 25f;
		[SerializeField, Min(0f), Tooltip("바로 서려는 세기. 클수록 빨리 돌아오고 잘게 떪")] private float hitLeanStiffness = 120f;
		[SerializeField, Min(0f), Tooltip("기울어 흔들림이 잦아드는 속도")] private float hitLeanDamping = 9f;
		[Header("Facing")]
		[SerializeField, Min(0f), Tooltip("이동 방향으로 도는 초당 각도")] private float turnDegreesPerSecond = 540f;
		[SerializeField, Tooltip("모델 앞쪽이 +Z 가 아닐 때 더하는 각도")] private float modelYawOffset;
		[Header("Ground fit")]
		[SerializeField, Tooltip("지형에 붙는 정도. 경사에서 몸 아래쪽이 뜨지 않게 기울이고 높이를 맞춤")] private GroundFitTuning groundFit = new();
		[Header("Animator (optional)")]
		[SerializeField, Tooltip("리깅 모델의 애니메이터. 비거나 컨트롤러가 없으면 코드 출렁임")] private Animator animator;
		[SerializeField] private string speedParameter = "Speed";
		[SerializeField, Tooltip("움직이는지 (bool). 기준 속도는 moveSpeedThreshold 하나")] private string movingParameter = "Moving";
		[SerializeField] private string hitTrigger = "Hit";
		[SerializeField] private string deadParameter = "Dead";
		[Header("Death ghost")]
		[SerializeField, Min(0f), Tooltip("죽은 뒤 몸이 사망 동작을 틀며 투명해지는 초. 0 이면 몬스터 사망 스타일의 Seconds")] private float deathSeconds;
		[SerializeField, Tooltip("죽은 뒤 투명도 배율. 가로축 진행도 0 ~ 1, 1 이면 재질 값 그대로")] private AnimationCurve deathOpacityCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
		[SerializeField, Tooltip("죽은 뒤 투명도 배율과 같은 비율로 재질 값에서 0 까지 내릴 프로퍼티 이름. 몸의 셰이더가 투명도로 읽는 값을 적음 (기본값은 WM/Jelly Toon, 위습 셰이더 둘은 _Fade)")] private string[] deathFadeProperties =
		{
			"_OpacityCenter",
			"_OpacityEdge",
			"_HighlightStrength",
			"_PaintedFaceStrength",
			"_OutlineWidth",
		};

		// 이 몸을 만든 프리팹. 풀 몸을 여러 종이 나눠 쓸 때 종이 바뀌었는지 가림
		public GameObject Source { get; private set; }
		public SpriteRenderer Dummy { get; private set; }
		// 모델 앞쪽이 +Z 가 아닐 때 더하는 각도. 도감 3D 보기가 몸을 카메라 쪽으로 세울 때 읽음
		public float ModelYawOffset => modelYawOffset;

		private Renderer[] renderers;
		private int[] deathFadePropertyIds;
		private MaterialPropertyBlock dummyProperties;
		private MaterialPropertyBlock bodyProperties;
		private UnitObject owner;
		private UnitHealth health;
		// 이 몸을 가진 몬스터의 더미. 꺼 둔 동안 (Release) 에도 남고, 사망 잔상으로 떼어 내면 비움. 몬스터가 쥔 옛 참조가 아직 제 몸인지 가림
		private SpriteRenderer home;
		private MonsterLifeFx deathFx;
		private Vector3 lastPosition;
		private float yaw;
		private float phase;
		private float hitElapsed = float.MaxValue;
		private HitLeanState hitLean;
		private readonly MonsterGroundFit groundFitter = new();
		private GroundFit currentFit = GroundFit.Identity;
		// 몸 렌더러 가로 반폭 / 몸 가로 배율. 크기가 바뀌어도 발 둘레를 다시 잼 (0 이면 아직 못 쟀음)
		private float localFootRadius;
		private int speedHash;
		private int movingHash;
		private int hitHash;
		private int deadHash;

		private bool ClipsDrive => animator != null && animator.runtimeAnimatorController != null;
		// 몸이 서 있는 자리. 더미 자리는 몸동작 (예고 흔들림) 이 바꾸므로 그 부모로 잼
		private Vector3 MovePosition => Dummy.transform.parent.position;
		// 얼음, 기절이면 몸도 멈춤 (UnitStatus 는 2D 애니메이터만 멈춤)
		private bool Suspended => owner != null && owner.IsActionSuspended;

		// 붙이기, 바꾸기, 떼기를 한 곳에서. 부르는 쪽은 반환값을 보관해 다음 호출에 넘김
		public static MonsterMeshBody Apply(MonsterMeshBody current, GameObject bodyPrefab, SpriteRenderer dummy)
		{
			// 사망 잔상으로 떼어 준 몸은 이제 남의 것 (잔상 중이거나 다른 몬스터가 다시 씀). 놓기만 하고 손대지 않음
			if (current != null && current.home != dummy)
				current = null;
			if (bodyPrefab == null)
			{
				if (current != null)
					current.Release();
				return current;
			}
			if (current != null && current.Source != bodyPrefab)
			{
				current.Release();
				DestroyBody(current.gameObject);
				current = null;
			}
			if (current == null && MonsterBodyGhost3D.HasInstance)
				current = MonsterBodyGhost3D.Instance.RentFree(bodyPrefab, dummy.transform.parent);
			if (current == null)
			{
				GameObject instance = Instantiate(bodyPrefab, dummy.transform.parent, false);
				current = instance.GetComponent<MonsterMeshBody>();
				current.Source = bodyPrefab;
			}
			current.Bind(dummy);
			return current;
		}

		private static void DestroyBody(GameObject body)
		{
			if (Application.isPlaying)
				Destroy(body);
			else
				DestroyImmediate(body);
		}

		public void Bind(SpriteRenderer dummy)
		{
			Dummy = dummy;
			home = dummy;
			Dummy.forceRenderingOff = true;
			gameObject.SetActive(true);
			EnsureCache();
			owner = dummy.GetComponentInParent<UnitObject>();
			deathFx = owner != null ? owner.GetComponent<MonsterLifeFx>() : null;
			SubscribeHealth(owner != null ? owner.Health : null);
			lastPosition = MovePosition;
			hitLean = default;
			groundFitter.Reset();
			currentFit = GroundFit.Identity;
			localFootRadius = 0f;
			yaw = FlatYaw();
			phase = Random.value;
			hitElapsed = float.MaxValue;
			if (ClipsDrive)
			{
				animator.SetBool(deadHash, false);
				animator.SetFloat(speedHash, 0f);
				animator.SetBool(movingHash, false);
			}
			SyncFromDummy();
		}

		// 2D 몸으로 돌아감. 더미를 다시 그리고 이 몸은 꺼서 둠 (같은 종이 다시 오면 재사용)
		public void Release()
		{
			SubscribeHealth(null);
			if (Dummy != null)
				Dummy.forceRenderingOff = false;
			Dummy = null;
			gameObject.SetActive(false);
		}

		private void EnsureCache()
		{
			if (renderers != null)
				return;
			renderers = GetComponentsInChildren<Renderer>(true);
			deathFadePropertyIds = System.Array.ConvertAll(deathFadeProperties, Shader.PropertyToID);
			dummyProperties = new MaterialPropertyBlock();
			bodyProperties = new MaterialPropertyBlock();
			speedHash = Animator.StringToHash(speedParameter);
			movingHash = Animator.StringToHash(movingParameter);
			hitHash = Animator.StringToHash(hitTrigger);
			deadHash = Animator.StringToHash(deadParameter);
		}

		private void SubscribeHealth(UnitHealth newHealth)
		{
			if (health != null)
			{
				health.OnTakeDamage -= HandleDamage;
				health.OnDied -= HandleDied;
			}
			health = newHealth;
			if (health != null)
			{
				health.OnTakeDamage += HandleDamage;
				health.OnDied += HandleDied;
			}
		}

		private void OnDestroy() => SubscribeHealth(null);

		private void HandleDamage(DamageInfo damageInfo)
		{
			// 죽인 타격은 OnDied 가 몸을 끈 뒤에 옴
			if (damageInfo.type == DamageType.StatusTick || isActiveAndEnabled == false)
				return;
			hitElapsed = 0f;
			hitLean.Impulse(DamageDirection.Resolve(damageInfo, MovePosition), hitLeanImpulse);
			if (ClipsDrive)
				animator.SetTrigger(hitHash);
		}

		// 몬스터가 꺼지기 전에 옴 (구독이 MonsterObject 의 사망 처리보다 먼저). 사망 연출이 있으면 몸을 잔상으로 떼어 줌
		private void HandleDied()
		{
			if (ClipsDrive)
				animator.SetBool(deadHash, true);
			if (Application.isPlaying == false || deathFx == null || deathFx.DeathStyle == null)
				return;
			MonsterBodyGhost3D.Instance.TryTake(this, deathFx.DeathStyle);
		}

		// 몬스터에서 떼어 holder 아래로. 더미는 그리기 꺼진 채로 둠 (몬스터는 곧 꺼지고, 다시 나올 때 Apply 가 새 몸을 붙임)
		public void Detach(Transform holder)
		{
			SubscribeHealth(null);
			Dummy = null;
			home = null;
			owner = null;
			deathFx = null;
			transform.SetParent(holder, true);
			// 얼음, 기절로 멈춘 채 죽어도 사망 동작은 끝까지
			if (ClipsDrive)
				animator.speed = 1f;
		}

		// 몸을 바로 이 방향 (월드 y 도) 으로 돌림. 이동으로 도는 몸을 시험 무대에서 카메라 쪽으로 세울 때 씀
		public void SnapYaw(float degrees) => yaw = degrees;

		public float DeathSeconds(MonsterDeathStyle style) => deathSeconds > 0f ? deathSeconds : style.Seconds;

		public float DeathOpacity(float progress) => deathOpacityCurve.Evaluate(progress);

		// 죽은 뒤 투명도 배율에 맞춰 내릴 재질 프로퍼티 번호 (사망 잔상이 읽음)
		public int[] DeathFadePropertyIds
		{
			get
			{
				EnsureCache();
				return deathFadePropertyIds;
			}
		}

		public Renderer[] BodyRenderers
		{
			get
			{
				EnsureCache();
				return renderers;
			}
		}

		private void LateUpdate()
		{
			if (Dummy == null)
				return;
			float deltaTime = Suspended ? 0f : Time.deltaTime;
			float speed = UpdateFacing(deltaTime);
			if (ClipsDrive)
			{
				animator.speed = Suspended ? 0f : 1f;
				animator.SetFloat(speedHash, speed);
				animator.SetBool(movingHash, speed > moveSpeedThreshold);
			}
			SyncFromDummy();
			ApplyShape(speed, deltaTime);
		}

		// 더미의 켜짐과 색 (점멸, 물들임 포함) 을 몸 렌더러에 옮김
		public void SyncFromDummy()
		{
			bool shown = Dummy.enabled && Dummy.gameObject.activeInHierarchy;
			Color color = DummyColor();
			// 흰 몸 색 (보통 상태) 에 곱하는 셰이더는 흰색으로의 점멸이 안 보여서 점멸 세기도 그대로 넘김 (WM/Jelly Toon 이 읽음)
			float flash = Mathf.Clamp01(dummyProperties.GetFloat(UnitBodyProperties.EMISSION_ID));
			for (int i = 0; i < renderers.Length; i++)
			{
				Renderer bodyRenderer = renderers[i];
				bodyRenderer.enabled = shown;
				bodyRenderer.GetPropertyBlock(bodyProperties);
				bodyProperties.SetColor(BASE_COLOR_ID, color);
				bodyProperties.SetColor(COLOR_ID, color);
				bodyProperties.SetFloat(UnitBodyProperties.EMISSION_ID, flash);
				bodyRenderer.SetPropertyBlock(bodyProperties);
			}
		}

		// 더미 색 위에 상태이상 물들임 (알파가 세기) 과 피격 점멸 (흰색으로) 을 얹음. 알파는 늘 1. 반투명 몸의 투명도는 재질 쪽 프로퍼티 (_OpacityCenter 등) 가 정본이라 여기서 덮지 않음
		public Color DummyColor()
		{
			Color color = Dummy.color;
			Dummy.GetPropertyBlock(dummyProperties);
			Color statusTint = dummyProperties.GetColor(UnitBodyProperties.STATUS_TINT_ID);
			color = Color.Lerp(color, new Color(statusTint.r, statusTint.g, statusTint.b, 1f), Mathf.Clamp01(statusTint.a));
			color = Color.Lerp(color, Color.white, Mathf.Clamp01(dummyProperties.GetFloat(UnitBodyProperties.EMISSION_ID)));
			color.a = 1f;
			return color;
		}

		// 기울기를 뺀 현재 방향 (y 회전). 기울어 있어도 오일러 y 가 틀어지지 않게 앞쪽 벡터로 잼
		private float FlatYaw()
		{
			Vector3 forward = transform.rotation * Vector3.forward;
			forward.y = 0f;
			return forward.sqrMagnitude < 0.000001f ? transform.eulerAngles.y : Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
		}

		// 바라볼 방향. 자기가 가려는 방향 (AI 이동 명령) 이 정본이라 넉백, 폭발, 중력에 밀려도 돌지 않음.
		// 이동 명령 길이 없는 몸 (UnitMovement 없음) 만 실제 자리 변화로 대신함
		private Vector3 FacingDirection(Vector3 displacement, float speed)
		{
			UnitMovement movement = owner != null ? owner.UnitMovement : null;
			if (movement == null)
				return speed > moveSpeedThreshold ? displacement : Vector3.zero;
			Vector3 intent = movement.MoveDirectionWorld;
			intent.y = 0f;
			return intent;
		}

		// 발 둘레 반지름. 렌더러 가로 반폭을 몸 가로 배율로 나눠 한 번 기억하고, 지금 배율을 곱함
		private float FootRadius()
		{
			float scale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
			if (scale <= MIN_STRETCH)
				return 0f;
			if (localFootRadius <= 0f)
			{
				float halfWidth = 0f;
				for (int i = 0; i < renderers.Length; i++)
				{
					Vector3 extents = renderers[i].bounds.extents;
					halfWidth = Mathf.Max(halfWidth, extents.x, extents.z);
				}
				localFootRadius = halfWidth / scale;
			}
			return localFootRadius * scale * groundFit.FootRadiusScale;
		}

		// 이동 방향을 보고 평면 속도를 돌려줌. 이동은 여러 길 (힘, 직접 옮김) 이라 자리 변화로 잼
		private float UpdateFacing(float deltaTime)
		{
			Vector3 position = MovePosition;
			Vector3 delta = position - lastPosition;
			lastPosition = position;
			delta.y = 0f;
			if (deltaTime <= 0f)
				return 0f;
			float speed = delta.magnitude / deltaTime;
			Vector3 facingDirection = FacingDirection(delta, speed);
			if (facingDirection.sqrMagnitude > 0.000001f)
			{
				float targetYaw = Mathf.Atan2(facingDirection.x, facingDirection.z) * Mathf.Rad2Deg;
				yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, turnDegreesPerSecond * deltaTime);
			}
			hitLean.Step(deltaTime, hitLeanStiffness, hitLeanDamping);
			currentFit = groundFitter.Step(groundFit, position, FootRadius(), Time.time, deltaTime);
			// 기울기는 발 (피벗) 을 축으로 한 월드 회전이라 방향 회전의 왼쪽에 곱함. 지형 기울기가 맨 왼쪽
			transform.rotation = currentFit.Tilt * hitLean.Rotation(hitLeanMaxDegrees) * Quaternion.Euler(0f, yaw + modelYawOffset, 0f);
			return speed;
		}

		// 더미 몸동작 (MonsterPoseDriver 가 더미 크기와 자리를 바꿈) 을 바탕으로, 클립이 없으면 출렁임과 피격 눌림을 곱함
		private void ApplyShape(float speed, float deltaTime)
		{
			Transform dummyTransform = Dummy.transform;
			transform.localPosition = dummyTransform.localPosition;
			if (currentFit.YOffset != 0f)
				transform.position += Vector3.up * currentFit.YOffset;
			// 땅이 휜 만큼 발도 내림 (몸 셰이더는 안 휘므로)
			float bendDrop = DungeonWorldBend.Drop(transform.position);
			if (bendDrop > 0f)
				transform.position -= Vector3.up * bendDrop;
			Vector3 dummyScale = dummyTransform.localScale;
			Vector3 baseScale = new Vector3(dummyScale.x, dummyScale.y, dummyScale.x);
			if (ClipsDrive)
			{
				transform.localScale = baseScale;
				return;
			}
			bool moving = speed > moveSpeedThreshold;
			float frequency = moving ? moveSquashFrequency : idleSquashFrequency;
			float amount = moving ? moveSquashAmount : idleSquashAmount;
			phase += frequency * deltaTime;
			float stretch = 1f + Mathf.Sin(phase * Mathf.PI * 2f) * amount;
			if (hitElapsed < hitRecoverSeconds)
			{
				hitElapsed += deltaTime;
				stretch -= hitSquashAmount * (1f - Mathf.Clamp01(hitElapsed / hitRecoverSeconds));
			}
			transform.localScale = Vector3.Scale(baseScale, SquashScale(stretch));
		}

		// 높이 배율 stretch 에 부피를 지키는 가로 배율. 피벗이 바닥이라 바닥은 그대로
		public static Vector3 SquashScale(float stretch)
		{
			float safeStretch = Mathf.Max(stretch, MIN_STRETCH);
			float side = 1f / Mathf.Sqrt(safeStretch);
			return new Vector3(side, safeStretch, side);
		}
	}
}

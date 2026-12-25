using UnityEngine;
// ★ 조준 셈(ProjectileAim)은 판정이다 (TASK-WM-214) — 엔진 값은 캐스트로 들여 넘긴다.
using VContainer;

namespace WitchMendokusai
{
	public class BulletMovement : SkillComponent, IFlyingShot
	{
		private Vector3 moveDirection;
		private SkillObject ownerSkill;
		[SerializeField] private float moveSpeed;
		[SerializeField] private bool useAutoAim;
		[SerializeField, Tooltip("늘 수평으로 나아감. 거의 제자리인 베기, 주먹 판정용. 끄면 조준한 위아래 각도로 날아감")] private bool staysLevel;

		[Header("Center aim")]
		[SerializeField, Tooltip("플레이어가 쓸 때 화면 중앙 조준점 (크로스헤어) 으로 날아감. 위아래 포함. 끄면 몸이 바라보는 쪽 수평. 조준점이 중앙 조준 (마우스 잠금 자유 시점) 이 아니면 켜 둬도 수평")]
		private bool aimAtCenterPoint;

		[SerializeField, Min(0f), Tooltip("중앙 조준 탄이 나가는 높이 (발 기준, 탄 중심 기준, 월드 단위). 어깨 높이")]
		private float centerMuzzleHeight = 1.5f;

		[SerializeField, Min(0f), Tooltip("중앙 조준 탄이 몸에서 조준점 쪽 수평으로 떨어진 거리 (월드 단위)")]
		private float centerMuzzleForward = 0.4f;

		[SerializeField, Tooltip("탄 원점에서 탄 중심 (충돌체와 그림) 까지 위로 떨어진 높이. 프리팹이 중심을 원점 위로 띄웠으면 그 값. 탄 중심이 어깨 높이에 오게 원점을 내리는 데 씀")]
		private float bodyCenterOffsetY = 1f;

		[Header("Aim guide")]
		[SerializeField, Range(0f, 45f), Tooltip("조준한 적이 처음 나가는 방향에서 이 각도 안이면 탄이 그 적을 따라 휨. 부채꼴로 벌린 옆 탄은 벗어나서 곧게 감. 0 이면 끔")]
		private float guideConeDegrees = 10f;

		[SerializeField, Min(0f), Tooltip("적을 따라 휘는 빠르기 (초당 각도)")]
		private float guideTurnDegrees = 240f;

		[SerializeField, Range(0f, 180f), Tooltip("휘다가 적이 이 각도보다 옆으로 벗어나면 지나친 것으로 보고, 되돌아가지 않고 곧게 감")]
		private float guideLostDegrees = 70f;

		private MonsterObject guideTarget;
		private bool isGuideChecked;

		private PlayerProvider playerProvider;

		public bool IsFlying => staysLevel == false;
		public float MoveSpeed => moveSpeed;
		public float BodyCenterOffsetY => bodyCenterOffsetY;
		public Vector3 MoveDirection => moveDirection;

		/// <summary> 탄 중심 (충돌체 중심). 원점은 이보다 아래라 원점으로 땅에 막혔는지 재면 조준이 맞아도 땅에 닿은 것이 됨 </summary>
		public Vector3 BodyCenter => transform.TransformPoint(bodyCenterLocal);

		private Vector3 bodyCenterLocal;

		[Inject]
		public void Construct(PlayerProvider playerProvider)
		{
			this.playerProvider = playerProvider;
		}

		// 탄은 transform 으로 매 프레임 움직이는 trigger. Rigidbody 가 없으면 움직이는 정적 collider 라
		// 움직일 때마다 PhysX 가 정적 구조를 갱신함. kinematic Rigidbody 가 붙으면 움직이는 물체로 다뤄짐
		// 프리팹은 그대로 두고 런타임에 보장. 이미 Rigidbody 가 있으면 설정 포함 그대로 둠
		private void Awake()
		{
			bodyCenterLocal = LocalCenter(GetComponent<Collider>());
			if (TryGetComponent(out Rigidbody _))
				return;
			Rigidbody body = gameObject.AddComponent<Rigidbody>();
			body.isKinematic = true;
			body.useGravity = false;
		}

		internal static Vector3 LocalCenter(Collider body) => body switch
		{
			SphereCollider sphere => sphere.center,
			CapsuleCollider capsule => capsule.center,
			BoxCollider box => box.center,
			_ => Vector3.zero,
		};

		public void SetMoveDirection(Vector3 newDirection)
		{
			moveDirection = newDirection;
		}

		private void Update()
		{
			Guide();
			Vector3 step = moveSpeed * Time.deltaTime * moveDirection;
			Vector3 center = BodyCenter;
			if (ownerSkill != null && LayeredDungeonTerrain.BlocksSegment(center, center + step))
			{
				ownerSkill.gameObject.SetActive(false);
				return;
			}
			transform.position += step;
		}

		// 조준한 적이 움직여도 맞게 따라감. 처음 방향은 발사한 쪽이 정한 뒤 (SetMoveDirection) 라 첫 프레임에 잼
		private void Guide()
		{
			if (guideTarget == null)
				return;
			if (guideTarget.isActiveAndEnabled == false || guideTarget.IsAlive == false || guideTarget.IsHidden)
			{
				guideTarget = null;
				return;
			}
			Vector3 toTarget = guideTarget.VisibleShape.Center - BodyCenter;
			float angle = Vector3.Angle(moveDirection, toTarget);
			if (angle > (isGuideChecked ? guideLostDegrees : guideConeDegrees))
			{
				guideTarget = null;
				return;
			}
			if (isGuideChecked == false)
				toTarget = RiseOverGround(toTarget);
			isGuideChecked = true;
			moveDirection = Vector3.RotateTowards(moveDirection, toTarget.normalized, guideTurnDegrees * Mathf.Deg2Rad * Time.deltaTime, 0f);
		}

		// 십자선은 적을 보는데 낮게 나가는 탄이 중간 언덕에 막히면 어깨 높이에서 나가게 올림. 거기서도 막히면 그대로
		private Vector3 RiseOverGround(Vector3 toTarget)
		{
			Vector3 center = BodyCenter;
			Vector3 targetCenter = center + toTarget;
			Vector3 shoulder = center;
			shoulder.y = playerProvider.CurrentObject.transform.position.y + centerMuzzleHeight;
			if (shoulder.y <= center.y || LayeredDungeonTerrain.BlocksSegment(center, targetCenter) == false || LayeredDungeonTerrain.BlocksSegment(shoulder, targetCenter))
				return toTarget;
			transform.position += shoulder - center;
			toTarget = targetCenter - shoulder;
			moveDirection = toTarget.normalized;
			return toTarget;
		}

		private void ResolveGuideTarget(SkillObject skillObject)
		{
			guideTarget = null;
			isGuideChecked = false;
			if (skillObject.UsedByPlayer == false || staysLevel || guideConeDegrees <= 0f)
				return;
			Transform aimed = useAutoAim ? playerProvider.Current.NearestTarget : playerProvider.Current.AimTarget;
			if (aimed != null)
				aimed.TryGetComponent(out guideTarget);
		}

		// 중앙 조준점이 정해진 상태 (AimSource.Center) 면 어깨 높이 발사 위치에서 조준점으로 (위아래 포함). 아니면 거짓이고 기존 수평 조준
		// 발사 위치는 이 시점 transform.position (SummonSkill 이 시전자 자리에 놓음) 기준. 탄 중심이 어깨 높이에 오게 원점을 bodyCenterOffsetY 만큼 내림
		private bool TryAimAtCenterPoint()
		{
			Player player = playerProvider.Current;
			if (player.AimSource != AimSource.Center)
				return false;

			Vector3 feet = transform.position;
			Vector3 muzzle = CenterAim.MuzzlePosition(feet, player.AimPos, centerMuzzleHeight, centerMuzzleForward, player.transform.forward);
			moveDirection = CenterAim.ShotDirection(muzzle, player.AimPos, player.AimDirection);
			transform.position = muzzle - Vector3.up * bodyCenterOffsetY;
			return true;
		}

		public override void InitContext(SkillObject skillObject)
		{
			ResolveDirection(skillObject);
			ResolveGuideTarget(skillObject);
			// 플레이어 탄만 가시성 층을 얹음. 방향과 시작 자리가 정해진 뒤에
			if (skillObject.UsedByPlayer)
			{
				if (TryGetComponent(out BulletGlow glow) == false)
					glow = gameObject.AddComponent<BulletGlow>();
				glow.Begin(this, skillObject);
			}
		}

		private void ResolveDirection(SkillObject skillObject)
		{
			ownerSkill = skillObject;
			if (skillObject.UsedByPlayer)
			{
				if (useAutoAim == false && aimAtCenterPoint && TryAimAtCenterPoint())
					return;

				if (useAutoAim == false)
				{
					moveDirection = playerProvider.Current.AimDirection;
					if (staysLevel && LayeredDungeonTerrain.Active == null)
						moveDirection.y = 0;
				}
				else
				{
					moveDirection = playerProvider.Current.NearestTarget != null
						? (LayeredDungeonTerrain.BodyTarget(playerProvider.Current.NearestTarget.position) - BodyCenter).normalized
						: playerProvider.Current.AimDirection;
					if (staysLevel && LayeredDungeonTerrain.Active == null)
						moveDirection.y = 0;
				}
			}
			else
			{
				// WM-165: 비-플레이어(아레나 AI 등) 발사 — 전술 타겟 우선 호밍, 없으면 레거시(플레이어 위치). Current null 가드.
				// 조준 셈(ProjectileAim)은 판정 쪽이라 엔진 좌표를 캐스트로 들인다 (TASK-WM-214).
				UnitObject target = skillObject.Context.Target;
				if (LayeredDungeonTerrain.Active != null)
				{
					Transform targetTransform = target != null ? target.transform : playerProvider.Current?.transform;
					moveDirection = targetTransform != null
						? (LayeredDungeonTerrain.BodyTarget(targetTransform.position) - transform.position).normalized
						: transform.forward;
					return;
				}

				Numerics.Vector3 origin = skillObject.Context.User.transform.position.ToSim();
				Numerics.Vector3? targetPosition = skillObject.Context.Target != null
					? skillObject.Context.Target.transform.position.ToSim()
					: (Numerics.Vector3?)null;
				Numerics.Vector3? fallbackAim = playerProvider.Current != null
					? playerProvider.Current.transform.position.ToSim() - origin
					: (Numerics.Vector3?)null;
				SetMoveDirection(ProjectileAim.Resolve(origin, targetPosition, fallbackAim, transform.forward.ToSim()).ToUnity());
			}
		}
	}
}

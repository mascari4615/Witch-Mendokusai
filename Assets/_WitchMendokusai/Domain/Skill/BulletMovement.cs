using UnityEngine;
// ★ 조준 셈(ProjectileAim)은 판정이다 (TASK-WM-214) — 엔진 값은 캐스트로 들여 넘긴다.
using VContainer;

namespace WitchMendokusai
{
	public class BulletMovement : SkillComponent
	{
		private Vector3 moveDirection;
		private SkillObject ownerSkill;
		[SerializeField] private float moveSpeed;
		[SerializeField] private bool useAutoAim;

		private PlayerProvider playerProvider;

		public float MoveSpeed => moveSpeed;
		public Vector3 MoveDirection => moveDirection;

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
			if (TryGetComponent(out Rigidbody _))
				return;
			Rigidbody body = gameObject.AddComponent<Rigidbody>();
			body.isKinematic = true;
			body.useGravity = false;
		}

		public void SetMoveDirection(Vector3 newDirection)
		{
			moveDirection = newDirection;
		}

		private void Update()
		{
			Vector3 next = transform.position + moveSpeed * Time.deltaTime * moveDirection;
			if (ownerSkill != null && LayeredDungeonTerrain.BlocksSegment(transform.position, next))
			{
				ownerSkill.gameObject.SetActive(false);
				return;
			}
			transform.position = next;
		}

		public override void InitContext(SkillObject skillObject)
		{
			ownerSkill = skillObject;
			if (skillObject.UsedByPlayer)
			{
				if (useAutoAim == false)
				{
					moveDirection = playerProvider.Current.AimDirection;
					if (LayeredDungeonTerrain.Active == null)
						moveDirection.y = 0;
				}
				else
				{
					moveDirection = playerProvider.Current.NearestTarget != null
						? (LayeredDungeonTerrain.BodyTarget(playerProvider.Current.NearestTarget.position) - transform.position).normalized
						: playerProvider.Current.AimDirection;
					if (LayeredDungeonTerrain.Active == null)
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

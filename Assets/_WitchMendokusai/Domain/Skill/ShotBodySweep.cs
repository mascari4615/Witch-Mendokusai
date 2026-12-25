using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 날아가는 플레이어 탄의 움직임. 제자리 판정 (베기, 주먹) 은 거짓 </summary>
	public interface IFlyingShot
	{
		bool IsFlying { get; }
	}

	/// <summary>
	/// 날아가는 플레이어 탄이 지난 프레임부터 지나온 길을 보이는 몸 (MonsterObject.VisibleShape) 에 대고 맞힘. DamagingObject 가 붙임
	/// - 몬스터 충돌체는 몸끼리 밀 때 쓰는 크기라 보이는 몸보다 작음. 그걸 키우면 길막기와 몸 접촉 피해까지 넓어져 탄만 따로 잼
	/// - 빠른 탄이 한 프레임에 몸을 건너뛰는 일도 없음
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class ShotBodySweep : MonoBehaviour
	{
		private DamagingObject damaging;
		private Collider shot;
		private Vector3 localCenter;
		private Vector3 lastCenter;
		private bool hasLast;

		public void Begin(DamagingObject owner)
		{
			damaging = owner;
			if (shot == null)
			{
				shot = GetComponent<Collider>();
				localCenter = BulletMovement.LocalCenter(shot);
			}
			hasLast = false;
			enabled = true;
		}

		private void OnDisable() => hasLast = false;

		private void LateUpdate()
		{
			Vector3 center = transform.TransformPoint(localCenter);
			Vector3 from = hasLast ? lastCenter : center;
			lastCenter = center;
			hasLast = true;
			damaging.SweepBodies(from, center, Radius());
		}

		private float Radius()
		{
			Vector3 scale = transform.lossyScale;
			float widest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
			return shot switch
			{
				SphereCollider sphere => sphere.radius * widest,
				CapsuleCollider capsule => capsule.radius * widest,
				BoxCollider box => Mathf.Min(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.z * scale.z)) * 0.5f,
				_ => 0f,
			};
		}
	}
}

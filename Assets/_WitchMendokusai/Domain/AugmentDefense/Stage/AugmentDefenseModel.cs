using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 본편 캐릭터나 몬스터 한 몸을 세워 둔 것. 몬스터의 출렁임과 도는 몸짓은 본편 몸 (MonsterMeshBody) 이 스스로 함.
	/// 몸마다 원본 키가 달라 세울 때 재서 정한 키에 맞춤
	/// </summary>
	public sealed class AugmentDefenseModel
	{
		private static readonly int SLASH = Animator.StringToHash("SLASH");

		private readonly Transform holder;
		// 캐릭터면 모델을 담은 칸, 몬스터면 몸이 따라가는 안 보이는 그림
		private readonly Transform anchor;
		private readonly Animator animator;
		private readonly MonsterMeshBody monster;
		private readonly SpriteRenderer dummy;
		private readonly float fitScale;

		public AugmentDefenseModel(Transform parent, Vector3 position, AugmentDefenseModelArt art, float maxWidth)
		{
			holder = new GameObject($"Actor_{art.Name}").transform;
			holder.SetParent(parent, false);
			holder.localPosition = position;
			holder.gameObject.SetActive(false);
			anchor = new GameObject("Anchor").transform;
			anchor.SetParent(holder, false);
			if (art.MonsterBody == null)
			{
				animator = LeagueFighterModel.Create(anchor, art.AvatarModelId).GetComponent<Animator>();
				holder.gameObject.SetActive(true);
			}
			else
			{
				dummy = anchor.gameObject.AddComponent<SpriteRenderer>();
				holder.gameObject.SetActive(true);
				monster = MonsterMeshBody.Apply(null, art.MonsterBody, dummy);
			}

			Bounds bounds = Measure();
			float top = bounds.max.y - holder.position.y;
			fitScale = Mathf.Min(art.Height / top, maxWidth / Mathf.Max(bounds.size.x, bounds.size.z));
			anchor.localScale = Vector3.one * fitScale;
			Height = top * fitScale;
			Width = Mathf.Max(bounds.size.x, bounds.size.z) * fitScale;
		}

		public float Height { get; }
		public float Width { get; }
		public bool IsShown => holder.gameObject.activeSelf;
		public Vector3 Feet => holder.position;
		public Transform Holder => holder;

		public void Place(Vector3 localPosition) => holder.localPosition = localPosition;

		public void Show(bool isShown)
		{
			if (holder.gameObject.activeSelf != isShown)
				holder.gameObject.SetActive(isShown);
		}

		/// <summary>바라볼 방향 (월드 y 도). 움직이는 몬스터는 안 불러도 가는 쪽으로 돎</summary>
		public void Face(float yaw)
		{
			if (monster != null)
				monster.SnapYaw(yaw);
			else
				anchor.rotation = Quaternion.Euler(0f, yaw, 0f);
		}

		public void Punch(float ratio) => anchor.localScale = Vector3.one * (fitScale * ratio);

		/// <summary>몬스터 몸에만 물듦. 캐릭터는 유닛으로만 서서 상태 이상이 없음</summary>
		public void Tint(Color color) => dummy.color = color;

		public void Attack()
		{
			if (animator != null)
				animator.SetTrigger(SLASH);
		}

		public void Destroy() => Object.Destroy(holder.gameObject);

		/// <summary>보이는 몸의 크기. 꼬리 자국이나 알갱이는 몸이 아님</summary>
		public Bounds Measure()
		{
			Bounds bounds = default;
			bool isFirst = true;
			foreach (Renderer part in holder.GetComponentsInChildren<Renderer>())
			{
				if (part is not MeshRenderer && part is not SkinnedMeshRenderer)
					continue;
				if (isFirst)
					bounds = part.bounds;
				else
					bounds.Encapsulate(part.bounds);
				isFirst = false;
			}
			return bounds;
		}
	}
}

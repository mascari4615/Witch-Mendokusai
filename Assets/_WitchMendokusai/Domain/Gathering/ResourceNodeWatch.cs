using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 놓아 둔 채집 노드 하나의 감시. 죽음을 한 번만 알리고, 바닥을 잃고 떨어졌는지 답함
	// 노드 몸은 풀에서 다시 쓰이므로, 끝난 감시의 구독이 몸에 남으면 다음 생의 죽음까지 세게 됨
	public sealed class ResourceNodeWatch
	{
		private readonly UnitHealth health;
		private readonly float spawnHeight;
		private Action onDied;

		public GameObject Node { get; }

		public ResourceNodeWatch(UnitHealth health, Action<ResourceNodeWatch> onDied)
		{
			this.health = health;
			Node = health.gameObject;
			spawnHeight = Node.transform.position.y;
			this.onDied = () =>
			{
				Release();
				onDied(this);
			};
			health.OnDied += this.onDied;
		}

		public bool HasFallen(float depth) => Node != null && Node.transform.position.y < spawnHeight - depth;

		public void Release()
		{
			if (onDied == null)
				return;
			health.OnDied -= onDied;
			onDied = null;
		}
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>모형의 마디를 찾고 돌리는 도구</summary>
	public static class NoWorkRig
	{
		public static Transform Node(this RoomModel model, string name)
		{
			if (model.TryGetNode(name, out Transform node) == false)
				throw new KeyNotFoundException($"{model.Root.name} 모형에 없는 마디, {name}");
			return node;
		}

		/// <summary>원본 각도 (라디안, x 다음 y 다음 z) 를 그대로 받아 Unity 회전으로. z 축이 뒤집혀 x 와 y 만 부호 반대</summary>
		public static Quaternion Turn(float x, float y, float z = 0f) =>
			Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right)
			* Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up)
			* Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);

		public static T Pick<T>(IReadOnlyList<T> items) => items[UnityEngine.Random.Range(0, items.Count)];

		public static Transform Group(Transform parent, string name)
		{
			Transform group = new GameObject(name).transform;
			group.SetParent(parent, false);
			return group;
		}

		/// <summary>그 아래 메시 전부를 담는 상자. 방 기준 좌표라 방이 돌아 있어도 딱 맞음</summary>
		public static Bounds BoundsIn(Transform room, Transform root)
		{
			Bounds whole = default;
			bool isEmpty = true;
			foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
			{
				Bounds part = filter.sharedMesh.bounds;
				Matrix4x4 toRoom = room.worldToLocalMatrix * filter.transform.localToWorldMatrix;
				for (int i = 0; i < 8; i++)
				{
					Vector3 side = new((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
					Vector3 corner = toRoom.MultiplyPoint3x4(part.center + Vector3.Scale(part.extents, side));
					if (isEmpty)
						whole = new Bounds(corner, Vector3.zero);
					isEmpty = false;
					whole.Encapsulate(corner);
				}
			}
			return whole;
		}

		public static void Show(this RoomModel model, bool isShown) => model.Root.gameObject.SetActive(isShown);
	}
}

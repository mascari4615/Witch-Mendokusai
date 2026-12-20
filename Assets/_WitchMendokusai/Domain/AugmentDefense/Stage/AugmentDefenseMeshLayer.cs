using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	/// <summary>펜 하나와 그 그림이 걸리는 오브젝트. 무대가 사라질 때 메시도 같이 버림</summary>
	public sealed class AugmentDefenseMeshLayer
	{
		private readonly Mesh mesh;

		public AugmentDefenseMeshLayer(Transform root, string name, Material material, int sortingOrder)
		{
			GameObject holder = new(name);
			holder.transform.SetParent(root, false);
			mesh = new Mesh { name = name };
			mesh.MarkDynamic();
			holder.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = holder.AddComponent<MeshRenderer>();
			renderer.sharedMaterials = new[] { material, material };
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.sortingOrder = sortingOrder;
		}

		public AugmentDefenseMeshPen Pen { get; } = new();

		public void Apply() => Pen.Apply(mesh);

		public void Dispose() => Object.Destroy(mesh);
	}
}

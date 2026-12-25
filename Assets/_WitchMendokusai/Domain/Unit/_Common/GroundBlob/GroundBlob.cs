using UnityEngine;

namespace WitchMendokusai
{
	// 납작한 바닥 그림 (그림자, 줍는 범위) 을 지형에 투영해 그림
	// - 그림, 색, 크기, 켜짐의 정본은 같은 오브젝트의 SpriteRenderer 와 Transform. 바꾸는 코드, 애니메이션, 프리팹 변형은 그대로 거기에 씀
	// - 켜져 있는 동안 SpriteRenderer 는 그리지 않고 (forceRenderingOff) GroundBlobBatch 가 같은 것끼리 묶어 한 번에 그림
	// - 자리를 옮기는 LateUpdate 들이 끝난 뒤에 그리도록 늦게 돎
	[DefaultExecutionOrder(30000)]
	[DisallowMultipleComponent]
	[RequireComponent(typeof(SpriteRenderer))]
	public sealed class GroundBlob : MonoBehaviour
	{
		[SerializeField, Tooltip("WM/GroundBlob 재질. 높이에 따른 옅어짐과 경사 범위를 가짐")] private Material material;

		private SpriteRenderer source;
		private GroundBlobBatch batch;
		private Vector2 spriteSize;

		private void Awake() => source = GetComponent<SpriteRenderer>();

		private void OnEnable()
		{
			Sprite sprite = source.sprite;
			spriteSize = sprite.rect.size / sprite.pixelsPerUnit;
			source.forceRenderingOff = true;
			batch = GroundBlobBatch.Join(this, new GroundBlobBatch.Key(material, sprite.texture, source.sortingLayerID, source.sortingOrder, gameObject.layer));
		}

		private void OnDisable()
		{
			batch.Leave(this);
			batch = null;
			source.forceRenderingOff = false;
		}

		// 프레임마다 처음 온 하나가 전부 그림
		private void LateUpdate() => GroundBlobBatch.DrawAll();

		// 지금 자리와 색. 안 보이면 거짓
		public bool TryRead(out Vector3 anchor, out Vector3 right, out Vector3 forward, out Color color)
		{
			Matrix4x4 pose = transform.localToWorldMatrix;
			anchor = pose.GetColumn(3);
			// 눕힌 그림의 x 와 y 축이 바닥의 두 축
			right = (Vector3)pose.GetColumn(0) * spriteSize.x;
			forward = (Vector3)pose.GetColumn(1) * spriteSize.y;
			color = source.color;
			return source.enabled && color.a > 0f;
		}
	}
}

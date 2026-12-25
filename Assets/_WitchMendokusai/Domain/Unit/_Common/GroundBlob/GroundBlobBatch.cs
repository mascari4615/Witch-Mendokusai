using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 재질, 그림, 순서가 같은 GroundBlob 묶음. 프레임마다 한 번, 인스턴싱으로 그림 (렌더러와 오브젝트를 안 만듦)
	public sealed class GroundBlobBatch
	{
		public readonly struct Key : IEquatable<Key>
		{
			public readonly Material Material;
			public readonly Texture Texture;
			public readonly int SortingLayer;
			public readonly int SortingOrder;
			public readonly int Layer;

			public Key(Material material, Texture texture, int sortingLayer, int sortingOrder, int layer)
			{
				Material = material;
				Texture = texture;
				SortingLayer = sortingLayer;
				SortingOrder = sortingOrder;
				Layer = layer;
			}

			public bool Equals(Key other) =>
				ReferenceEquals(Material, other.Material) && ReferenceEquals(Texture, other.Texture) &&
				SortingLayer == other.SortingLayer && SortingOrder == other.SortingOrder && Layer == other.Layer;

			public override bool Equals(object other) => other is Key key && Equals(key);

			public override int GetHashCode() => HashCode.Combine(Material, Texture, SortingLayer, SortingOrder, Layer);
		}

		private static readonly int MAIN_TEX_ID = Shader.PropertyToID("_MainTex");
		private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
		private static readonly int BLOB_ID = Shader.PropertyToID("_Blob");
		// 한 번에 그리는 수. 작은 상수 버퍼 (16KB) 기기의 인스턴싱 한도 안
		private const int CAPACITY = 100;
		// 크기 0 (등장 애니메이션 첫 프레임) 이면 역행렬이 없어 건너뜀
		private const float MIN_AREA = 1e-6f;

		private static readonly List<GroundBlobBatch> batches = new();
		private static int drawnFrame = -1;

		private readonly Key key;
		private readonly List<GroundBlob> blobs = new();
		private readonly Matrix4x4[] matrices = new Matrix4x4[CAPACITY];
		private readonly Vector4[] colors = new Vector4[CAPACITY];
		private readonly Vector4[] shapes = new Vector4[CAPACITY];
		private readonly MaterialPropertyBlock properties = new();
		private Bounds bounds;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics()
		{
			batches.Clear();
			drawnFrame = -1;
		}

		private GroundBlobBatch(Key key)
		{
			this.key = key;
			properties.SetTexture(MAIN_TEX_ID, key.Texture);
		}

		public static GroundBlobBatch Join(GroundBlob blob, Key key)
		{
			GroundBlobBatch joined = null;
			foreach (GroundBlobBatch batch in batches)
			{
				if (batch.key.Equals(key))
					joined = batch;
			}
			if (joined == null)
			{
				joined = new GroundBlobBatch(key);
				batches.Add(joined);
			}
			joined.blobs.Add(blob);
			return joined;
		}

		public void Leave(GroundBlob blob) => blobs.Remove(blob);

		public static void DrawAll()
		{
			if (drawnFrame == Time.frameCount)
				return;
			drawnFrame = Time.frameCount;
			foreach (GroundBlobBatch batch in batches)
				batch.Draw();
		}

		private void Draw()
		{
			if (blobs.Count == 0)
				return;
			GroundBlobBox box = new(key.Material);
			int count = 0;
			foreach (GroundBlob blob in blobs)
			{
				if (blob.TryRead(out Vector3 anchor, out Vector3 right, out Vector3 forward, out Color color) == false)
					continue;
				right.y = 0f;
				forward.y = 0f;
				float area = right.x * forward.z - right.z * forward.x;
				if (Mathf.Abs(area) < MIN_AREA)
					continue;
				// 뒤집힌 배율이면 상자의 안팎이 바뀌므로 한 축을 되돌림
				if (area < 0f)
					right = -right;

				float width = right.magnitude;
				float depth = forward.magnitude;
				(float height, float drop) = box.Fit(Mathf.Max(width, depth) * 0.5f);
				Vector3 center = anchor + Vector3.down * drop;
				matrices[count] = new Matrix4x4(right, Vector3.up * height, forward, new Vector4(center.x, center.y, center.z, 1f));
				colors[count] = color.linear;
				shapes[count] = new Vector4(anchor.y, 0f, 0f, 0f);

				float span = width + depth;
				Bounds blobBounds = new(center, new Vector3(span, height, span));
				if (count == 0)
					bounds = blobBounds;
				else
					bounds.Encapsulate(blobBounds);
				count++;
				if (count == CAPACITY)
				{
					Submit(count);
					count = 0;
				}
			}
			if (count > 0)
				Submit(count);
		}

		private void Submit(int count)
		{
			properties.SetVectorArray(COLOR_ID, colors);
			properties.SetVectorArray(BLOB_ID, shapes);
			RenderParams renderParams = new(key.Material)
			{
				matProps = properties,
				layer = key.Layer,
				sortingLayerID = key.SortingLayer,
				sortingOrder = key.SortingOrder,
				worldBounds = bounds,
				shadowCastingMode = ShadowCastingMode.Off,
				receiveShadows = false,
			};
			Graphics.RenderMeshInstanced(renderParams, GroundProjectionMesh.Box, 0, matrices, count);
		}
	}
}

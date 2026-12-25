using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 공개 연출의 마름모 불꽃. 시간은 부르는 쪽이 넘김
	public class RewardSparkLayer : VisualElement
	{
		private const float MIN_LIFE_RATIO = 0.55f;

		private static readonly CustomStyleProperty<float> SpeedProperty = new("--wm-spark-speed");
		private static readonly CustomStyleProperty<float> LifeProperty = new("--wm-spark-life");
		private static readonly CustomStyleProperty<float> SizeProperty = new("--wm-spark-size");
		private static readonly CustomStyleProperty<float> GravityProperty = new("--wm-spark-gravity");
		private static readonly CustomStyleProperty<float> DragProperty = new("--wm-spark-drag");
		private static readonly CustomStyleProperty<float> MinSpeedProperty = new("--wm-spark-min-speed");
		private static readonly CustomStyleProperty<float> StretchProperty = new("--wm-spark-stretch");

		private struct Spark
		{
			public Vector2 Position;
			public Vector2 Velocity;
			public float Age;
			public float Life;
			public float Size;
			public Color Tint;
		}

		private readonly List<Spark> sparks = new();
		private float speed;
		private float life;
		private float size;
		private float gravity;
		private float drag;
		private float minSpeedRatio;
		private float lengthPerSpeed;

		public bool IsEmpty => sparks.Count == 0;

		public RewardSparkLayer()
		{
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
			RegisterCallback<CustomStyleResolvedEvent>(evt =>
			{
				evt.customStyle.TryGetValue(SpeedProperty, out speed);
				evt.customStyle.TryGetValue(LifeProperty, out life);
				evt.customStyle.TryGetValue(SizeProperty, out size);
				evt.customStyle.TryGetValue(GravityProperty, out gravity);
				evt.customStyle.TryGetValue(DragProperty, out drag);
				evt.customStyle.TryGetValue(MinSpeedProperty, out minSpeedRatio);
				evt.customStyle.TryGetValue(StretchProperty, out lengthPerSpeed);
			});
		}

		public void Burst(Vector2 center, int count, Color tint)
		{
			for (int i = 0; i < count; i++)
			{
				float angle = Random.value * Mathf.PI * 2f;
				sparks.Add(new Spark
				{
					Position = center,
					Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * Random.Range(minSpeedRatio, 1f)),
					Life = life * Random.Range(MIN_LIFE_RATIO, 1f),
					Size = size * Random.Range(0.5f, 1f),
					Tint = tint,
				});
			}
			MarkDirtyRepaint();
		}

		public void Advance(float seconds)
		{
			if (IsEmpty)
				return;
			for (int i = sparks.Count - 1; i >= 0; i--)
			{
				Spark spark = sparks[i];
				spark.Age += seconds;
				if (spark.Age >= spark.Life)
				{
					sparks.RemoveAt(i);
					continue;
				}
				spark.Velocity *= Mathf.Exp(-drag * seconds);
				spark.Velocity.y += gravity * seconds;
				spark.Position += spark.Velocity * seconds;
				sparks[i] = spark;
			}
			MarkDirtyRepaint();
		}

		public void RemoveAll()
		{
			sparks.Clear();
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			if (IsEmpty)
				return;
			MeshWriteData mesh = context.Allocate(sparks.Count * 4, sparks.Count * 6);
			for (int i = 0; i < sparks.Count; i++)
			{
				Spark spark = sparks[i];
				Color tint = spark.Tint;
				tint.a *= 1f - spark.Age / spark.Life;
				Vector2 forward = spark.Velocity.sqrMagnitude > 0f ? spark.Velocity.normalized : Vector2.up;
				Vector2 side = new Vector2(-forward.y, forward.x) * (spark.Size * 0.5f);
				Vector2 reach = forward * (spark.Size + spark.Velocity.magnitude * lengthPerSpeed);
				// 진행 방향으로 긴 마름모. 꼭짓점은 화면에서 시계 방향
				AddVertex(mesh, spark.Position + reach, tint);
				AddVertex(mesh, spark.Position + side, tint);
				AddVertex(mesh, spark.Position - reach, tint);
				AddVertex(mesh, spark.Position - side, tint);
				foreach (int index in new[] { 0, 1, 2, 0, 2, 3 })
					mesh.SetNextIndex((ushort)(i * 4 + index));
			}
		}

		private static void AddVertex(MeshWriteData mesh, Vector2 point, Color tint)
			=> mesh.SetNextVertex(new Vertex { position = new Vector3(point.x, point.y, Vertex.nearZ), tint = tint });
	}
}

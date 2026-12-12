using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	// 베인 자국. 맞은 자리에 날카로운 빛줄이 그어지고 (엇갈려 여러 줄), 섬광과 불티가 튐. 판정 없음
	// - Position 이 맞은 자리, Direction 이 벤 방향 (빛줄이 그 방향으로 그어짐), Radius 가 줄 반 길이, Seconds 가 전체 길이
	// - 그림은 흰색으로 구운 그림 벌 (PFX_White) 의 줄기와 빛 번짐에 정점색
	// 쓰는 곳: 스킬 재료 회전 베기의 적중, 강화 일격 (memo changes/wm-skill-materials.md)
	[CreateAssetMenu(fileName = "SlashMark_0", menuName = "WM/CombatFx/" + nameof(SlashMarkFx))]
	public class SlashMarkFx : CombatFx
	{
		private const int FLASH_QUEUE = 3016;
		private const int LINE_QUEUE = 3018;
		private const int SPARK_QUEUE = 3020;

		private struct Spark
		{
			public Vector3 Position;
			public Vector3 Velocity;
			public float Life;
			public float Size;
		}

		[SerializeField] private PaintedFxSet art;
		[SerializeField, ColorUsage(true, true)] private Color lineColor = new(1.1f, 1.1f, 1.05f, 1f);
		[SerializeField, ColorUsage(true, true)] private Color edgeColor = new(1.2f, 0.85f, 0.35f, 0.8f);
		[SerializeField, ColorUsage(true, true)] private Color flashColor = new(1.0f, 0.95f, 0.8f, 0.6f);
		[SerializeField, Min(1)] private int lines = 2;
		[SerializeField, Tooltip("줄끼리 벌어진 각도")] private float lineSpread = 55f;
		[SerializeField, Range(0f, 1f), Tooltip("그어지는 데 쓰는 시간 비율")] private float drawRatio = 0.3f;
		[SerializeField, Min(0.01f), Tooltip("줄 굵기 (반 길이의 배)")] private float lineWidthRatio = 0.18f;
		[SerializeField, Min(0f)] private float height = 0.6f;
		[SerializeField, Min(0f), Tooltip("섬광 크기 (반 길이의 배)")] private float flashRatio = 0.9f;
		[SerializeField, Min(0)] private int sparkCount = 10;
		[SerializeField] private Vector2 sparkSpeed = new(3f, 9f);
		[SerializeField] private Vector2 sparkSize = new(0.04f, 0.1f);
		[SerializeField, Min(0f)] private float gravity = 9f;
		[SerializeField, Range(0f, 10f)] private float drag = 2.5f;

		protected override Action Play(CombatFxRunner runner, CombatFxContext context)
		{
			if (art == null)
				throw new InvalidOperationException($"{name}: 그림 벌 미연결");
			GameObject root = new(name);
			root.transform.SetParent(runner.transform, false);
			FxQuadBatch flash = new(name + "Flash", root.transform, art.Shader, art.Soft, art.Noise, FLASH_QUEUE, true);
			FxQuadBatch line = new(name + "Line", root.transform, art.Shader, art.Streaks, art.Noise, LINE_QUEUE, true);
			FxQuadBatch spark = new(name + "Spark", root.transform, art.Shader, art.Spark, art.Noise, SPARK_QUEUE, true);
			return runner.Run(Routine(context, flash, line, spark), () =>
			{
				flash.Destroy();
				line.Destroy();
				spark.Destroy();
				if (root != null)
					Destroy(root);
			});
		}

		private IEnumerator Routine(CombatFxContext context, FxQuadBatch flash, FxQuadBatch line, FxQuadBatch spark)
		{
			float seconds = Mathf.Max(0.05f, context.Seconds);
			float half = Mathf.Max(0.05f, context.Radius);
			Vector3 center = context.Position + Vector3.up * height;
			Vector3 direction = context.Direction.sqrMagnitude > 0.001f ? context.Direction.normalized : Vector3.right;
			float baseTilt = Random.Range(-20f, 20f);
			List<Spark> sparks = new();
			for (int i = 0; i < sparkCount; i++)
			{
				Vector3 velocity = (direction + Random.insideUnitSphere * 0.9f + Vector3.up * 0.4f).normalized * Random.Range(sparkSpeed.x, sparkSpeed.y);
				sparks.Add(new Spark { Position = center, Velocity = velocity, Life = Random.Range(0.5f, 1f) * seconds, Size = Random.Range(sparkSize.x, sparkSize.y) });
			}
			for (float time = 0f; time < seconds; time += Time.deltaTime)
			{
				Camera viewCamera = ViewCameraResolver.Current;
				if (viewCamera == null)
				{
					yield return null;
					continue;
				}
				float progress = time / seconds;
				float drawn = Mathf.Clamp01(progress / drawRatio);
				float fade = 1f - Mathf.Clamp01((progress - drawRatio) / (1f - drawRatio));
				Vector3 viewRight = viewCamera.transform.right;
				Vector3 viewUp = viewCamera.transform.up;
				Vector3 viewForward = viewCamera.transform.forward;
				flash.Begin();
				line.Begin();
				spark.Begin();
				float flashHalf = half * flashRatio * (1f - progress * 0.5f);
				flash.Add(center, viewRight * flashHalf, viewUp * flashHalf, FxQuadLook.Of(Alpha(flashColor, flashColor.a * fade * fade)));
				// 화면에서 벤 방향으로 그어지는 빛줄. 줄마다 기울기를 엇갈림
				Vector3 screenDirection = Vector3.ProjectOnPlane(direction, viewForward).normalized;
				for (int i = 0; i < lines; i++)
				{
					float tilt = baseTilt + (lines <= 1 ? 0f : (i / (lines - 1f) - 0.5f) * lineSpread);
					Vector3 along = Quaternion.AngleAxis(tilt, viewForward) * screenDirection;
					Vector3 from = center - along * half;
					Vector3 to = from + along * (half * 2f * drawn);
					float width = half * lineWidthRatio * fade;
					line.AddStrip(from, to, width * 2.2f, viewForward, PaintedFxSet.StreakRow(0), FxQuadLook.Of(Alpha(edgeColor, edgeColor.a * fade), 0f, 1f - fade, i * 0.3f));
					line.AddStrip(from, to, width, viewForward, PaintedFxSet.StreakRow(0), FxQuadLook.Of(Alpha(lineColor, lineColor.a * fade), 0.4f, 0f, i * 0.3f + 0.1f));
				}
				for (int i = sparks.Count - 1; i >= 0; i--)
				{
					Spark current = sparks[i];
					if (time >= current.Life)
						continue;
					current.Velocity += Vector3.down * gravity * Time.deltaTime;
					current.Velocity *= 1f - drag * Time.deltaTime;
					current.Position += current.Velocity * Time.deltaTime;
					sparks[i] = current;
					float life = 1f - time / current.Life;
					Vector3 along = current.Velocity.sqrMagnitude > 0.01f ? current.Velocity.normalized : viewRight;
					spark.Add(current.Position, along * current.Size * 3f, FxQuadBatch.Side(along, viewForward) * current.Size, FxQuadLook.Of(Color.Lerp(edgeColor, lineColor, life) * life));
				}
				flash.Commit();
				line.Commit();
				spark.Commit();
				yield return null;
			}
		}

		private static Color Alpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
	}
}

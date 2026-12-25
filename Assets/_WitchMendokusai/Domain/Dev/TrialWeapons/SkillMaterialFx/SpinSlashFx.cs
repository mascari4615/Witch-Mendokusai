using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	// 몸을 축으로 칼을 휘두르며 도는 회전 베기. 스킬 재료 회전 범위 (Aura) 의 그림. 판정 없음
	// 겹 (아래부터): 바닥 그림자, 바닥 소용돌이 고리, 안쪽 바람 줄기, 검기 초승달과 잔상, 칼날, 칼끝 빛, 불티. 시작에 울림 고리, 끝에 큰 마무리 검기와 고리
	// - Follow 를 축으로, Turn (흐른 초 -> 도) 만큼 돎. Radius 가 검기 반지름, Seconds 가 전체 길이
	// - 그림은 흰색으로 구운 그림 벌 (PFX_White) 에 정점색. 색은 아래 칸
	// 쓰는 곳: 스킬 재료 회전 베기 (memo changes/wm-skill-materials.md)
	[CreateAssetMenu(fileName = "SpinSlash_0", menuName = "WM/CombatFx/" + nameof(SpinSlashFx))]
	public class SpinSlashFx : CombatFx
	{
		// 인물 그림 (3000) 보다 바닥 겹은 먼저, 검기와 칼날은 나중
		private const int SHADE_QUEUE = 2990;
		private const int RING_QUEUE = 2991;
		private const int WIND_QUEUE = 3004;
		private const int ECHO_QUEUE = 3006;
		private const int WAVE_QUEUE = 3008;
		private const int BLADE_QUEUE = 3010;
		private const int GLOW_QUEUE = 3012;
		private const int SPARK_QUEUE = 3014;

		private struct Spark
		{
			public Vector3 Position;
			public Vector3 Velocity;
			public float Born;
			public float Life;
			public float Size;
		}

		[SerializeField, Tooltip("흰색으로 구운 그림 벌")] private PaintedFxSet art;

		[Header("색")]
		[SerializeField, ColorUsage(true, true)] private Color hotColor = new(1.05f, 1.05f, 1.0f, 0.85f);
		[SerializeField, ColorUsage(true, true)] private Color steelColor = new(0.7f, 0.8f, 1.0f, 0.6f);
		[SerializeField, ColorUsage(true, true)] private Color goldColor = new(1.2f, 0.9f, 0.4f, 0.7f);
		[SerializeField] private Color shadeColor = new(0.02f, 0.02f, 0.04f, 0.38f);
		[SerializeField, ColorUsage(true, true)] private Color windColor = new(0.9f, 0.95f, 1.0f, 0.35f);

		[Header("검기")]
		[SerializeField, Min(1)] private int blades = 2;
		[SerializeField, Min(0)] private int echoes = 5;
		[SerializeField, Min(1f), Tooltip("잔상 사이 각도")] private float echoStep = 20f;
		[SerializeField, Range(0.3f, 1.2f), Tooltip("검기 중심 자리 (반지름의 배)")] private float waveRadiusRatio = 0.8f;
		[SerializeField, Min(0.1f), Tooltip("검기 반 길이 (반지름의 배)")] private float waveSizeRatio = 0.5f;
		[SerializeField, Range(0f, 1f), Tooltip("판을 카메라 쪽으로 세우는 정도")] private float waveStand = 0.18f;
		[SerializeField, Range(0f, 1f), Tooltip("검기 덮기 비율. 0 이면 더하기라 풀밭 위에서 하얗게 날아감")] private float waveCover = 0.55f;
		[SerializeField, Min(0f)] private float waveHeight = 0.55f;

		[Header("검기 띠")]
		[SerializeField, Min(10f), Tooltip("칼끝 뒤로 띠가 남는 각도")] private float ribbonArc = 140f;
		[SerializeField, Min(4)] private int ribbonSegments = 48;
		[SerializeField, Range(0f, 1f), Tooltip("띠 안쪽 가장자리 (반지름의 배)")] private float ribbonInner = 0.35f;
		[SerializeField, Range(0.5f, 1.5f)] private float ribbonOuter = 1.05f;
		[SerializeField, Range(0f, 1f), Tooltip("띠 덮기 비율")] private float ribbonCover = 0.25f;
		[SerializeField, Min(8)] private int ribbonTextureWidth = 128;
		[SerializeField, Min(8)] private int ribbonTextureHeight = 32;
		[SerializeField, Min(0.1f), Tooltip("꼬리 흐려짐 굽기. 클수록 앞에 몰림")] private float ribbonTailPower = 1.6f;
		[SerializeField, Range(0f, 1f), Tooltip("바깥 날 줄의 자리 (띠 폭에서)")] private float ribbonEdge = 0.88f;

		[Header("칼날")]
		[SerializeField, Min(0f)] private float bladeWidth = 0.8f;
		[SerializeField, Min(0f), Tooltip("칼자루가 몸에서 떨어진 거리")] private float bladeStart = 0.35f;
		[SerializeField, Range(0f, 1f)] private float bladeStand = 0.7f;

		[Header("바람")]
		[SerializeField, Min(0)] private int windCount = 7;
		[SerializeField, Min(0.1f), Tooltip("바람이 검기보다 빨리 도는 배")] private float windSpeedRatio = 1.5f;
		[SerializeField, Min(1f)] private float windArc = 55f;

		[Header("불티")]
		[SerializeField, Min(0f), Tooltip("초당 수")] private float sparkRate = 70f;
		[SerializeField] private Vector2 sparkSpeed = new(3f, 8f);
		[SerializeField] private Vector2 sparkLife = new(0.18f, 0.4f);
		[SerializeField] private Vector2 sparkSize = new(0.05f, 0.12f);

		[Header("시작과 끝")]
		[SerializeField, Min(0.01f)] private float growSeconds = 0.12f;
		[SerializeField, Min(0.01f)] private float foldSeconds = 0.2f;
		[SerializeField, Min(0.01f)] private float openRingSeconds = 0.3f;
		[SerializeField, Min(0.01f)] private float finaleSeconds = 0.35f;
		[SerializeField, Min(0.1f), Tooltip("마무리 검기 크기 배")] private float finaleScale = 1.5f;

		protected override Action Play(CombatFxRunner runner, CombatFxContext context)
		{
			if (art == null)
				throw new InvalidOperationException($"{name}: 그림 벌 미연결");
			GameObject root = new(name);
			root.transform.SetParent(runner.transform, false);
			Texture2D ribbon = BuildRibbonTexture();
			List<FxQuadBatch> batches = new();
			FxQuadBatch Layer(string layerName, Texture texture, int queue, bool onTop)
			{
				FxQuadBatch batch = new(name + layerName, root.transform, art.Shader, texture, art.Noise, queue, onTop);
				batches.Add(batch);
				return batch;
			}
			FxQuadBatch GroundLayer(string layerName, Texture texture, int queue)
			{
				FxQuadBatch batch = FxQuadBatch.Ground(name + layerName, root.transform, art.Shader, texture, art.Noise, queue);
				batches.Add(batch);
				return batch;
			}
			Layers layers = new()
			{
				Shade = GroundLayer("Shade", art.Soft, SHADE_QUEUE),
				Ring = GroundLayer("Ring", art.Shock, RING_QUEUE),
				Wind = Layer("Wind", art.Streaks, WIND_QUEUE, true),
				Echo = Layer("Echo", art.CrescentThin, ECHO_QUEUE, true),
				Wave = Layer("Wave", art.Crescent, WAVE_QUEUE, true),
				Ribbon = Layer("Ribbon", ribbon, WAVE_QUEUE - 1, true),
				Blade = Layer("Blade", art.Blade, BLADE_QUEUE, true),
				Glow = Layer("Glow", art.Soft, GLOW_QUEUE, true),
				Spark = Layer("Spark", art.Spark, SPARK_QUEUE, true),
			};
			return runner.Run(Routine(context, layers, batches), () =>
			{
				foreach (FxQuadBatch batch in batches)
					batch.Destroy();
				Destroy(ribbon);
				if (root != null)
					Destroy(root);
			});
		}

		// 띠 그림. 가로 (U) 가 꼬리 0 에서 칼끝 1, 세로 (V) 가 안쪽 0 에서 바깥 1. 바깥 날에 밝은 줄, 안쪽으로 옅어지는 몸
		private Texture2D BuildRibbonTexture()
		{
			Texture2D texture = new(ribbonTextureWidth, ribbonTextureHeight, TextureFormat.RGBA32, false) { name = name + "Ribbon", wrapMode = TextureWrapMode.Clamp };
			Color[] pixels = new Color[ribbonTextureWidth * ribbonTextureHeight];
			for (int y = 0; y < ribbonTextureHeight; y++)
			{
				float across = y / (ribbonTextureHeight - 1f);
				float edgeLine = Mathf.Exp(-Mathf.Pow((across - ribbonEdge) / 0.05f, 2f));
				float body = Mathf.SmoothStep(0f, 1f, across / ribbonEdge) * (across <= ribbonEdge ? 1f : Mathf.Clamp01(1f - (across - ribbonEdge) / (1f - ribbonEdge)));
				for (int x = 0; x < ribbonTextureWidth; x++)
				{
					float along = x / (ribbonTextureWidth - 1f);
					float tail = Mathf.Pow(along, ribbonTailPower);
					float alpha = Mathf.Clamp01((edgeLine * 0.95f + body * 0.45f) * tail);
					// 셰이더 WM/Fx/Painted 는 미리 곱한 그림을 받음
					pixels[y * ribbonTextureWidth + x] = new Color(alpha, alpha, alpha, alpha);
				}
			}
			texture.SetPixels(pixels);
			texture.Apply(false, true);
			return texture;
		}

		private sealed class Layers
		{
			public FxQuadBatch Shade;
			public FxQuadBatch Ring;
			public FxQuadBatch Wind;
			public FxQuadBatch Echo;
			public FxQuadBatch Wave;
			public FxQuadBatch Ribbon;
			public FxQuadBatch Blade;
			public FxQuadBatch Glow;
			public FxQuadBatch Spark;
		}

		private IEnumerator Routine(CombatFxContext context, Layers layers, List<FxQuadBatch> batches)
		{
			// 몸 없이 미리보기로는 돌 수 없음
			if (context.Follow == null || context.Turn == null)
				yield break;
			List<Spark> sparks = new();
			float sparkDebt = 0f;
			float seconds = context.Seconds;
			for (float time = 0f; time < seconds + finaleSeconds; time += Time.deltaTime)
			{
				if (context.Follow == null || context.Follow.gameObject.activeInHierarchy == false)
					yield break;
				Camera viewCamera = ViewCameraResolver.Current;
				if (viewCamera == null)
				{
					yield return null;
					continue;
				}
				Vector3 center = context.Follow.position;
				float radius = context.Radius;
				bool spinning = time < seconds;
				float grown = spinning ? Mathf.Min(Ease(time / growSeconds), Ease((seconds - time) / foldSeconds)) : 0f;
				float angle = context.Turn(Mathf.Min(time, seconds));
				foreach (FxQuadBatch batch in batches)
					batch.Begin();

				DrawGround(layers, context, center, radius, time, grown);
				if (spinning)
				{
					DrawWind(layers, context, center, radius, time, grown, viewCamera);
					DrawWaves(layers, context, center, radius, angle, grown, viewCamera, 1f);
					Vector3 tip = DrawBlade(layers, context, center, radius, angle, grown, viewCamera);
					for (int blade = 1; blade < blades; blade++)
						DrawBlade(layers, context, center, radius, angle + blade * (360f / blades), grown, viewCamera);
					sparkDebt += sparkRate * grown * Time.deltaTime;
					while (sparkDebt >= 1f)
					{
						sparkDebt -= 1f;
						EmitSpark(sparks, context, tip, angle, time);
					}
				}
				else
				{
					DrawFinale(layers, context, center, radius, angle, (time - seconds) / finaleSeconds, viewCamera);
				}
				DrawSparks(layers.Spark, sparks, time, viewCamera);
				foreach (FxQuadBatch batch in batches)
					batch.Commit();
				yield return null;
			}
		}

		private void DrawGround(Layers layers, CombatFxContext context, Vector3 center, float radius, float time, float grown)
		{
			Vector3 floor = center + Vector3.up * 0.03f;
			float shade = time < context.Seconds ? grown : 1f - Mathf.Clamp01((time - context.Seconds) / finaleSeconds);
			layers.Shade.Add(floor, Vector3.right * radius * 1.15f, Vector3.forward * radius * 1.15f, FxQuadLook.Of(Alpha(shadeColor, shadeColor.a * shade), 1f));
			// 바닥 소용돌이: 느리게 도는 붓결 고리
			Quaternion spin = Quaternion.Euler(0f, time * 90f, 0f);
			Color ringColor = goldColor;
			ringColor.a *= 0.45f * shade;
			layers.Ring.Add(floor + Vector3.up * 0.01f, spin * Vector3.right * radius * 1.05f, spin * Vector3.forward * radius * 1.05f, FxQuadLook.Of(ringColor, 0f, 0f, 0.3f));
			// 시작 울림: 안에서 밖으로 퍼지는 고리
			if (time < openRingSeconds)
			{
				float progress = time / openRingSeconds;
				float half = radius * Mathf.Lerp(0.3f, 1.35f, Ease(progress));
				layers.Ring.Add(floor + Vector3.up * 0.02f, Vector3.right * half, Vector3.forward * half, FxQuadLook.Of(Alpha(hotColor, 1f - progress), 0f, progress * 0.6f, 0.7f));
			}
		}

		private void DrawWind(Layers layers, CombatFxContext context, Vector3 center, float radius, float time, float grown, Camera viewCamera)
		{
			float windAngle = context.Turn(time) * windSpeedRatio;
			for (int i = 0; i < windCount; i++)
			{
				float ring = Mathf.Lerp(0.35f, 0.95f, (i + 0.5f) / windCount) * radius;
				float start = windAngle + i * (360f / windCount) + Mathf.Sin(time * 3f + i) * 12f;
				Vector3 from = center + Direction(context, start - windArc) * ring + Vector3.up * (0.25f + 0.1f * (i % 3));
				Vector3 to = center + Direction(context, start) * ring + Vector3.up * (0.25f + 0.1f * (i % 3));
				Color color = windColor;
				color.a *= grown;
				layers.Wind.AddStrip(from, to, 0.35f * radius / 2f, viewCamera.transform.forward, PaintedFxSet.StreakRow(i % 2 == 0 ? 1 : 3), FxQuadLook.Of(color, 0f, 0.15f, i * 0.37f));
			}
		}

		private void DrawWaves(Layers layers, CombatFxContext context, Vector3 center, float radius, float angle, float grown, Camera viewCamera, float scale)
		{
			for (int blade = 0; blade < blades; blade++)
			{
				float baseAngle = angle + blade * (360f / blades);
				for (int echo = echoes; echo >= 0; echo--)
				{
					float at = baseAngle - echo * echoStep;
					float fade = 1f - (float)echo / (echoes + 1);
					float size = radius * waveSizeRatio * scale * Mathf.Lerp(0.75f, 1f, fade) * Mathf.Lerp(0.5f, 1f, grown);
					Vector3 radial = Direction(context, at);
					Vector3 tangent = Vector3.Cross(Vector3.up, radial);
					// 오른쪽으로 돌면 접선이 진행 방향. 날 (그림 오른쪽) 이 앞에 오게
					if (context.Turn(1f) < context.Turn(0f))
						tangent = -tangent;
					Vector3 up = Vector3.Slerp(radial, Vector3.up, waveStand).normalized;
					Vector3 position = center + radial * radius * waveRadiusRatio * scale + Vector3.up * waveHeight;
					if (echo == 0)
						DrawRibbon(layers.Ribbon, context, center, radius * scale, baseAngle, grown);
					else
						layers.Echo.Add(position, tangent * size, up * size * 0.55f, FxQuadLook.Of(Alpha(echo % 2 == 0 ? goldColor : steelColor, 0.5f * fade * grown), waveCover * 0.5f, 0.25f + 0.5f * (1f - fade), at * 0.013f));
				}
			}
		}

		// 칼끝이 지나간 자리를 따라 남는 띠. 조각마다 그림의 가로 한 토막
		private void DrawRibbon(FxQuadBatch batch, CombatFxContext context, Vector3 center, float radius, float headAngle, float grown)
		{
			float sign = context.Turn(1f) < context.Turn(0f) ? -1f : 1f;
			float inner = radius * ribbonInner;
			float outer = radius * ribbonOuter;
			float arc = ribbonArc * Mathf.Lerp(0.3f, 1f, grown);
			Color color = Alpha(Color.Lerp(steelColor, hotColor, 0.6f), hotColor.a * grown);
			for (int i = 0; i < ribbonSegments; i++)
			{
				float u0 = (float)i / ribbonSegments;
				float u1 = (float)(i + 1) / ribbonSegments;
				float a0 = headAngle - sign * (1f - u0) * arc;
				float a1 = headAngle - sign * (1f - u1) * arc;
				float mid = (a0 + a1) * 0.5f;
				Vector3 radial = Direction(context, mid);
				Vector3 from = Direction(context, a0) * ((inner + outer) * 0.5f);
				Vector3 to = Direction(context, a1) * ((inner + outer) * 0.5f);
				Vector3 up = Vector3.Slerp(radial, Vector3.up, waveStand).normalized;
				Vector3 position = center + (from + to) * 0.5f + Vector3.up * waveHeight;
				// 이음매가 비지 않게 조금 겹침
				batch.Add(position, (to - from) * 0.5f, up * ((outer - inner) * 0.5f), new Rect(u0, 0f, u1 - u0, 1f), FxQuadLook.Of(color, ribbonCover, 0f, 0f));
			}
		}

		// 칼끝 자리
		private Vector3 DrawBlade(Layers layers, CombatFxContext context, Vector3 center, float radius, float angle, float grown, Camera viewCamera)
		{
			Vector3 radial = Direction(context, angle);
			Vector3 side = Vector3.Cross(Vector3.up, radial);
			Vector3 up = Vector3.Slerp(side, Vector3.up, bladeStand).normalized;
			float length = (radius - bladeStart) * grown;
			Vector3 handle = center + radial * bladeStart + Vector3.up * waveHeight;
			Vector3 tip = handle + radial * length;
			layers.Blade.Add((handle + tip) * 0.5f, radial * (length * 0.5f), up * bladeWidth * 0.5f, FxQuadLook.Of(Color.Lerp(steelColor, hotColor, 0.5f), 1f));
			float glow = radius * 0.28f * grown;
			layers.Glow.Add(tip, viewCamera.transform.right * glow, viewCamera.transform.up * glow, FxQuadLook.Of(Alpha(goldColor, 0.8f * grown)));
			return tip;
		}

		private void DrawFinale(Layers layers, CombatFxContext context, Vector3 center, float radius, float angle, float progress, Camera viewCamera)
		{
			float fade = 1f - progress;
			// 마무리: 띠 두 줄이 크게 펼쳐지며 흐려지고 바깥으로 퍼지는 고리
			float spread = Mathf.Lerp(1f, finaleScale, Ease(progress));
			for (int blade = 0; blade < blades; blade++)
				DrawRibbon(layers.Ribbon, context, center, radius * spread, angle + blade * (360f / blades) + progress * 120f, fade);
			float half = radius * Mathf.Lerp(1f, 1.9f, Ease(progress));
			layers.Ring.Add(center + Vector3.up * 0.05f, Vector3.right * half, Vector3.forward * half, FxQuadLook.Of(Alpha(goldColor, fade), 0f, progress * 0.7f, 0.5f));
		}

		private void EmitSpark(List<Spark> sparks, CombatFxContext context, Vector3 tip, float angle, float time)
		{
			Vector3 radial = Direction(context, angle);
			Vector3 tangent = Vector3.Cross(Vector3.up, radial);
			if (context.Turn(1f) < context.Turn(0f))
				tangent = -tangent;
			Vector3 velocity = (tangent * 1.2f + radial * 0.6f + Vector3.up * Random.Range(0.1f, 0.8f)).normalized * Random.Range(sparkSpeed.x, sparkSpeed.y);
			sparks.Add(new Spark { Position = tip, Velocity = velocity, Born = time, Life = Random.Range(sparkLife.x, sparkLife.y), Size = Random.Range(sparkSize.x, sparkSize.y) });
		}

		private void DrawSparks(FxQuadBatch batch, List<Spark> sparks, float time, Camera viewCamera)
		{
			for (int i = sparks.Count - 1; i >= 0; i--)
			{
				Spark spark = sparks[i];
				float age = time - spark.Born;
				if (age >= spark.Life)
				{
					sparks.RemoveAt(i);
					continue;
				}
				spark.Velocity += Vector3.down * 9f * Time.deltaTime;
				spark.Velocity *= 1f - 2.5f * Time.deltaTime;
				spark.Position += spark.Velocity * Time.deltaTime;
				sparks[i] = spark;
				float life = 1f - age / spark.Life;
				// 진행 방향으로 늘인 불티
				Vector3 along = spark.Velocity.sqrMagnitude > 0.01f ? spark.Velocity.normalized : viewCamera.transform.right;
				batch.Add(spark.Position, along * spark.Size * 3f, FxQuadBatch.Side(along, viewCamera.transform.forward) * spark.Size, FxQuadLook.Of(Color.Lerp(goldColor, hotColor, life) * life));
			}
		}

		private static Vector3 Direction(CombatFxContext context, float degrees) => Quaternion.Euler(0f, degrees, 0f) * context.Direction;

		private static float Ease(float progress)
		{
			float clamped = Mathf.Clamp01(progress);
			return 1f - (1f - clamped) * (1f - clamped);
		}

		private static Color Alpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
	}
}

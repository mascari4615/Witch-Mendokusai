using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	// 몸을 감싸는 빛 껍질 (보호막, 지속 재생). 판정 없음
	// 겹: 발밑 빛 고리, 서 있는 껍질 (빛 번짐 테두리 + 도는 붓결 고리 두 장), 껍질을 따라 도는 빛 알갱이, 위로 오르는 빛줄. 켤 때 섬광과 울림, 끝에 껍질이 깨지며 조각이 흩어짐
	// - Follow 를 감쌈. Radius 가 껍질 반지름, Seconds 가 전체 길이
	// - 짧게 (Seconds 0.6 안팎) 쓰면 한 번 맥동하는 회복 빛, 길게 쓰면 지속 보호막. 색은 칸에서
	// 쓰는 곳: 스킬 재료 보호막과 회복 (memo changes/wm-skill-materials.md)
	[CreateAssetMenu(fileName = "AuraShell_0", menuName = "WM/CombatFx/" + nameof(AuraShellFx))]
	public class AuraShellFx : CombatFx
	{
		private const int GROUND_QUEUE = 2991;
		private const int BACK_QUEUE = 2995;
		private const int FRONT_QUEUE = 3006;
		private const int MOTE_QUEUE = 3008;

		private struct Mote
		{
			public Vector3 Offset;
			public Vector3 Velocity;
			public float Born;
			public float Life;
			public float Size;
		}

		[SerializeField] private PaintedFxSet art;
		[SerializeField, ColorUsage(true, true)] private Color shellColor = new(1.15f, 0.95f, 0.5f, 0.45f);
		[SerializeField, ColorUsage(true, true)] private Color rimColor = new(1.3f, 1.15f, 0.7f, 0.7f);
		[SerializeField, ColorUsage(true, true)] private Color moteColor = new(1.3f, 1.2f, 0.85f, 1f);
		[SerializeField, ColorUsage(true, true)] private Color groundColor = new(1.2f, 0.95f, 0.45f, 0.5f);
		[SerializeField, Min(0f), Tooltip("껍질 중심 높이")] private float height = 0.7f;
		[SerializeField, Min(0.1f), Tooltip("껍질 세로 배 (가로 대비)")] private float shellAspect = 1.15f;
		[SerializeField, Min(0f), Tooltip("붓결 고리 도는 빠르기 (도/초)")] private float swirlSpeed = 120f;
		[SerializeField, Range(0f, 0.5f), Tooltip("숨쉬듯 커졌다 작아지는 폭")] private float breathe = 0.05f;
		[SerializeField, Min(0f)] private float breatheSpeed = 6f;
		[SerializeField, Min(0.01f)] private float openSeconds = 0.18f;
		[SerializeField, Min(0.01f)] private float breakSeconds = 0.3f;
		[SerializeField, Min(0f), Tooltip("초당 빛 알갱이")] private float moteRate = 24f;
		[SerializeField] private Vector2 moteLife = new(0.5f, 0.9f);
		[SerializeField] private Vector2 moteSize = new(0.04f, 0.09f);
		[SerializeField, Min(0f), Tooltip("빛 알갱이가 오르는 빠르기")] private float moteRise = 1.6f;
		[SerializeField, Min(0)] private int shardCount = 18;

		protected override Action Play(CombatFxRunner runner, CombatFxContext context)
		{
			if (art == null)
				throw new InvalidOperationException($"{name}: 그림 벌 미연결");
			GameObject root = new(name);
			root.transform.SetParent(runner.transform, false);
			FxQuadBatch ground = FxQuadBatch.Ground(name + "Ground", root.transform, art.Shader, art.Shock, art.Noise, GROUND_QUEUE);
			FxQuadBatch back = new(name + "Back", root.transform, art.Shader, art.Soft, art.Noise, BACK_QUEUE, true);
			FxQuadBatch front = new(name + "Front", root.transform, art.Shader, art.Shock, art.Noise, FRONT_QUEUE, true);
			FxQuadBatch motes = new(name + "Mote", root.transform, art.Shader, art.Spark, art.Noise, MOTE_QUEUE, true);
			FxQuadBatch[] batches = { ground, back, front, motes };
			return runner.Run(Routine(context, ground, back, front, motes, batches), () =>
			{
				foreach (FxQuadBatch batch in batches)
					batch.Destroy();
				if (root != null)
					Destroy(root);
			});
		}

		private IEnumerator Routine(CombatFxContext context, FxQuadBatch ground, FxQuadBatch back, FxQuadBatch front, FxQuadBatch motes, FxQuadBatch[] batches)
		{
			if (context.Follow == null)
				yield break;
			float seconds = Mathf.Max(0.1f, context.Seconds);
			float radius = Mathf.Max(0.1f, context.Radius);
			List<Mote> list = new();
			float debt = 0f;
			bool broke = false;
			float breakStart = 0f;
			Vector3 lastCenter = context.Follow.position;
			for (float time = 0f; time < seconds + breakSeconds; time += Time.deltaTime)
			{
				if (context.Follow != null && context.Follow.gameObject.activeInHierarchy)
					lastCenter = context.Follow.position;
				Camera viewCamera = ViewCameraResolver.Current;
				if (viewCamera == null)
				{
					yield return null;
					continue;
				}
				Vector3 right = viewCamera.transform.right;
				Vector3 up = viewCamera.transform.up;
				Vector3 forward = viewCamera.transform.forward;
				bool alive = time < seconds;
				float open = Ease(time / openSeconds);
				float close = alive ? 1f : 1f - Mathf.Clamp01((time - seconds) / breakSeconds);
				float strength = open * close;
				float pulse = 1f + Mathf.Sin(time * breatheSpeed) * breathe;
				Vector3 center = lastCenter + Vector3.up * height;
				foreach (FxQuadBatch batch in batches)
					batch.Begin();

				// 발밑 고리. 켤 때는 밖으로 퍼지는 울림
				float groundHalf = radius * (time < openSeconds * 2f ? Mathf.Lerp(0.4f, 1.2f, Ease(time / (openSeconds * 2f))) : 1.05f);
				Quaternion groundSpin = Quaternion.Euler(0f, -time * swirlSpeed * 0.5f, 0f);
				ground.Add(lastCenter + Vector3.up * 0.04f, groundSpin * Vector3.right * groundHalf, groundSpin * Vector3.forward * groundHalf, FxQuadLook.Of(Alpha(groundColor, groundColor.a * strength), 0f, 0f, 0.4f));
				if (alive)
				{
					// 껍질: 빛 번짐 몸통 (뒤) 과 도는 붓결 고리 두 장 (앞). 화면을 향해 섬
					float half = radius * pulse * Mathf.Lerp(0.6f, 1f, open);
					back.Add(center, right * half, up * half * shellAspect, FxQuadLook.Of(Alpha(shellColor, shellColor.a * strength), 0.3f));
					for (int i = 0; i < 2; i++)
					{
						float turn = time * swirlSpeed * (i == 0 ? 1f : -0.7f) + i * 45f;
						Quaternion spin = Quaternion.AngleAxis(turn, forward);
						front.Add(center, spin * right * half * (1f - 0.08f * i), spin * up * half * shellAspect * (1f - 0.08f * i), FxQuadLook.Of(Alpha(rimColor, rimColor.a * strength * (i == 0 ? 1f : 0.6f)), 0f, 0.1f + 0.2f * i, i * 0.5f));
					}
					// 켤 때 섬광
					if (time < openSeconds)
					{
						float flash = radius * 1.4f * Ease(time / openSeconds);
						back.Add(center, right * flash, up * flash, FxQuadLook.Of(Alpha(rimColor, 1f - time / openSeconds)));
					}
					debt += moteRate * Time.deltaTime;
					while (debt >= 1f)
					{
						debt -= 1f;
						float angle = Random.value * Mathf.PI * 2f;
						Vector3 around = new(Mathf.Cos(angle), Random.Range(-0.6f, 0.4f), Mathf.Sin(angle));
						list.Add(new Mote { Offset = around * radius, Velocity = Vector3.up * moteRise + new Vector3(-around.z, 0f, around.x) * 0.8f, Born = time, Life = Random.Range(moteLife.x, moteLife.y), Size = Random.Range(moteSize.x, moteSize.y) });
					}
				}
				else if (broke == false)
				{
					// 끝: 껍질이 깨지며 조각이 바깥으로
					broke = true;
					breakStart = time;
					for (int i = 0; i < shardCount; i++)
					{
						Vector3 outward = Random.onUnitSphere;
						outward.y = Mathf.Abs(outward.y) * 0.6f;
						list.Add(new Mote { Offset = outward * radius, Velocity = outward * Random.Range(3f, 7f), Born = time, Life = breakSeconds * 1.4f, Size = moteSize.y * 2.4f });
					}
				}
				if (broke && shardCount > 0)
				{
					// 깨지는 순간: 섬광과 바깥으로 퍼지는 고리
					float shatter = Mathf.Clamp01((time - breakStart) / breakSeconds);
					float flashHalf = radius * Mathf.Lerp(1.1f, 1.6f, shatter);
					back.Add(center, right * flashHalf, up * flashHalf * shellAspect, FxQuadLook.Of(Alpha(rimColor, (1f - shatter) * (1f - shatter))));
					float ringHalf = radius * Mathf.Lerp(1f, 2.2f, Ease(shatter));
					front.Add(center, right * ringHalf, up * ringHalf * shellAspect, FxQuadLook.Of(Alpha(rimColor, rimColor.a * (1f - shatter)), 0f, shatter * 0.7f, 0.9f));
				}
				for (int i = list.Count - 1; i >= 0; i--)
				{
					Mote mote = list[i];
					float age = time - mote.Born;
					if (age >= mote.Life)
					{
						list.RemoveAt(i);
						continue;
					}
					mote.Offset += mote.Velocity * Time.deltaTime;
					list[i] = mote;
					float life = 1f - age / mote.Life;
					Vector3 along = mote.Velocity.sqrMagnitude > 0.01f ? mote.Velocity.normalized : up;
					motes.Add(center + mote.Offset, along * mote.Size * 2.5f, FxQuadBatch.Side(along, forward) * mote.Size, FxQuadLook.Of(moteColor * life));
				}
				foreach (FxQuadBatch batch in batches)
					batch.Commit();
				yield return null;
			}
		}

		private static float Ease(float progress)
		{
			float clamped = Mathf.Clamp01(progress);
			return 1f - (1f - clamped) * (1f - clamped);
		}

		private static Color Alpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
	}
}

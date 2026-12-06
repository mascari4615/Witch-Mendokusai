using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	/// <summary>
	/// 등장 입자 (흙, 풀잎, 안개, 반짝임). 입자 묶음 설정마다 ParticleSystem 하나를 만들어 돌려 씀
	/// - 몬스터마다 시스템을 만들지 않음. 터뜨릴 때 Emit 으로 입자 몇 개만 추가
	/// - 시스템 하나의 동시 입자 상한은 MAX_PARTICLES. 넘으면 새 입자는 생략 (몰려 나올 때 화면이 가려지지 않게)
	/// - Delay 가 있는 묶음은 대기 목록에 두었다가 같은 Update 에서 터뜨림
	/// - 게임 시간으로 흐름 (파티클 시스템 기본 시간). 일시정지와 히트스톱에 같이 멈춤
	/// </summary>
	public partial class MonsterLifeFxDriver
	{
		private const int MAX_PARTICLES = 256;

		private struct PendingBurst
		{
			public float Wait;
			public SpawnParticleBurst Burst;
			public Vector3 Position;
			public float SizeMultiplier;
		}

		private readonly List<PendingBurst> pendingBursts = new();
		private readonly Dictionary<SpawnParticleBurst, ParticleSystem> burstSystems = new();

		/// <summary> 스타일의 입자 묶음 전부를 등록. Delay 가 0 이면 바로 터뜨림 </summary>
		public void AddBursts(Vector3 groundPosition, MonsterSpawnStyle style, float sizeMultiplier)
		{
			SpawnParticleBurst[] bursts = style.Bursts;
			for (int i = 0; i < bursts.Length; i++)
			{
				SpawnParticleBurst burst = bursts[i];
				if (burst == null || burst.Material == null || burst.Count <= 0)
					continue;
				if (burst.Delay <= 0f)
					EmitBurst(burst, groundPosition, sizeMultiplier);
				else
					pendingBursts.Add(new PendingBurst { Wait = burst.Delay, Burst = burst, Position = groundPosition, SizeMultiplier = sizeMultiplier });
			}
		}

		private void UpdateBursts(float deltaTime)
		{
			for (int i = pendingBursts.Count - 1; i >= 0; i--)
			{
				PendingBurst pending = pendingBursts[i];
				pending.Wait -= deltaTime;
				if (pending.Wait > 0f)
				{
					pendingBursts[i] = pending;
					continue;
				}
				EmitBurst(pending.Burst, pending.Position, pending.SizeMultiplier);
				int last = pendingBursts.Count - 1;
				pendingBursts[i] = pendingBursts[last];
				pendingBursts.RemoveAt(last);
			}
		}

		private void EmitBurst(SpawnParticleBurst burst, Vector3 groundPosition, float sizeMultiplier)
		{
			ParticleSystem system = GetBurstSystem(burst);
			ParticleSystem.EmitParams emit = new();
			for (int i = 0; i < burst.Count; i++)
			{
				Vector2 disc = Random.insideUnitCircle * burst.Radius * sizeMultiplier;
				emit.position = groundPosition + new Vector3(disc.x, 0.05f, disc.y);
				emit.velocity = BurstVelocity(burst) * sizeMultiplier;
				emit.startLifetime = Random.Range(burst.Lifetime.x, burst.Lifetime.y);
				emit.startSize = Random.Range(burst.Size.x, burst.Size.y) * sizeMultiplier;
				emit.startColor = burst.Color;
				emit.rotation = Random.Range(0f, 360f);
				emit.angularVelocity = burst.Spin * (Random.value < 0.5f ? -1f : 1f);
				system.Emit(emit, 1);
			}
		}

		private static Vector3 BurstVelocity(SpawnParticleBurst burst)
		{
			float speed = Random.Range(burst.Speed.x, burst.Speed.y);
			if (burst.Shape == SpawnParticleShape.Disc)
				return Vector3.up * speed;
			float tilt = Random.Range(0f, burst.ConeAngle);
			float around = Random.Range(0f, 360f);
			Vector3 direction = Quaternion.AngleAxis(around, Vector3.up) * Quaternion.AngleAxis(tilt, Vector3.right) * Vector3.up;
			return direction * speed;
		}

		private ParticleSystem GetBurstSystem(SpawnParticleBurst burst)
		{
			if (burstSystems.TryGetValue(burst, out ParticleSystem existing) && existing != null)
				return existing;

			GameObject holder = new("SpawnParticles");
			holder.transform.SetParent(transform, false);
			ParticleSystem system = holder.AddComponent<ParticleSystem>();
			system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

			ParticleSystem.MainModule main = system.main;
			main.loop = false;
			main.playOnAwake = false;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = MAX_PARTICLES;
			main.gravityModifier = burst.Gravity;

			ParticleSystem.EmissionModule emission = system.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = system.shape;
			shape.enabled = false;

			ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
			color.enabled = true;
			Gradient fade = new();
			fade.SetKeys(
				new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
				new[]
				{
					new GradientAlphaKey(0f, 0f),
					new GradientAlphaKey(1f, Mathf.Max(0.001f, burst.FadeIn)),
					new GradientAlphaKey(1f, Mathf.Min(0.999f, 1f - burst.FadeOut)),
					new GradientAlphaKey(0f, 1f),
				});
			color.color = fade;

			ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
			size.enabled = true;
			size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, burst.EndSize));

			ParticleSystemRenderer particleRenderer = holder.GetComponent<ParticleSystemRenderer>();
			particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
			particleRenderer.sharedMaterial = burst.Material;
			particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
			particleRenderer.receiveShadows = false;

			system.Play();
			burstSystems[burst] = system;
			return system;
		}
	}
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai.EditorTools
{
	// 하늘, 안개, 빛, 입자를 스테이지 프리팹에 붙임. 굽기가 지형 뒤에 호출
	// - 하늘 재질과 입자 재질은 스테이지 Art 폴더에 저장, 다시 굽기는 값만 덮어씀
	// - 입자는 ParticleSystem. VFX Graph 는 코드로 그래프를 짓는 API 가 내부 전용이고 기존 .vfx 에 띠, 수, 색을 받는 노출 값이 없음
	public static class RorAtmosphere
	{
		private const string STAGE_ROOT = "Assets/_WitchMendokusai/Domain/World/Stage";
		private const string SKYBOX_SHADER = "WM/StageSky";
		private const string CLOUD_SEA_SHADER = "WM/CloudSea";
		private const string PARTICLE_TEMPLATE = "Assets/_WitchMendokusai/Domain/Doll/_Common/Dust.mat";
		private const float NOISE_FREQUENCY = 0.25f;

		public static void Apply(Transform root, IRorStageField field, RorStageRecipe recipe)
		{
			RorAtmosphereRecipe atmosphere = recipe.Atmosphere;
			string art = STAGE_ROOT + "/" + recipe.FolderName + "/Art";
			Transform group = AddChild(root, recipe.StageName + " atmosphere");

			Material sky = BuildSkybox(atmosphere, art + "/Sky.mat", recipe.StageName + " sky");
			if (atmosphere.CloudSea.Enabled)
				AddCloudSea(group, atmosphere, art + "/CloudSea.mat", recipe.StageName + " cloud sea");

			float top = HighestGround(recipe);
			List<Transform> followers = new();
			foreach (RorParticleLayer layer in atmosphere.Particles)
			{
				Transform emitter = AddParticles(group, field, layer, top, art + "/Particle_" + layer.Name + ".mat");
				if (layer.FollowCamera)
					followers.Add(emitter);
			}

			group.gameObject.AddComponent<StageAtmosphere>().Configure(BuildLook(atmosphere, sky), followers.ToArray());
		}

		private static StageAtmosphereLook BuildLook(RorAtmosphereRecipe atmosphere, Material sky) => new()
		{
			Skybox = sky,
			FogColor = atmosphere.FogColor,
			FogStart = atmosphere.FogStart,
			FogEnd = atmosphere.FogEnd,
			CameraFarClip = atmosphere.CameraFarClip,
			AmbientSky = atmosphere.AmbientSky,
			AmbientEquator = atmosphere.AmbientEquator,
			AmbientGround = atmosphere.AmbientGround,
			SunAngles = new Vector2(atmosphere.SunPitch, atmosphere.SunYaw),
			SunColor = atmosphere.SunColor,
			SunIntensity = atmosphere.SunIntensity,
			SunShadowStrength = atmosphere.SunShadowStrength,
		};

		// 해 원반은 빛 방향의 반대 하늘. StageAtmosphere 가 씬 해를 같은 각도로 돌림
		private static Vector4 SunDirection(RorAtmosphereRecipe atmosphere)
		{
			Vector3 direction = -(Quaternion.Euler(atmosphere.SunPitch, atmosphere.SunYaw, 0f) * Vector3.forward);
			return new Vector4(direction.x, direction.y, direction.z, 0f);
		}

		// 하늘과 구름바다 먼 끝이 같은 값을 받음. 지평선 아래 색이 이어짐
		private static void SetHorizonAndHalo(Material material, RorAtmosphereRecipe atmosphere)
		{
			material.SetColor("_HorizonColor", atmosphere.HorizonColor);
			material.SetVector("_SunDirection", SunDirection(atmosphere));
			material.SetColor("_SunHaloColor", atmosphere.SunHaloColor);
			material.SetFloat("_SunHaloExponent", atmosphere.SunHaloExponent);
			material.SetFloat("_SunHaloStrength", atmosphere.SunHaloStrength);
		}

		private static Material BuildSkybox(RorAtmosphereRecipe atmosphere, string path, string name)
		{
			Material material = LoadOrCreate(path, () => new Material(FindShader(SKYBOX_SHADER)));
			material.shader = FindShader(SKYBOX_SHADER);
			material.name = name;
			SetHorizonAndHalo(material, atmosphere);
			material.SetColor("_ZenithColor", atmosphere.ZenithColor);
			material.SetFloat("_HorizonExponent", atmosphere.HorizonExponent);
			material.SetColor("_SunDiscColor", atmosphere.SunDiscColor);
			material.SetFloat("_SunRadius", atmosphere.SunRadius);
			material.SetFloat("_SunEdge", atmosphere.SunEdge);
			material.SetColor("_CloudColor", atmosphere.CloudColor);
			material.SetFloat("_CloudCoverage", atmosphere.CloudCoverage);
			material.SetFloat("_CloudHeight", atmosphere.CloudHeight);
			material.SetFloat("_CloudScale", atmosphere.CloudScale);
			material.SetFloat("_CloudSpeed", atmosphere.CloudSpeed);
			EditorUtility.SetDirty(material);
			return material;
		}

		private static void AddCloudSea(Transform group, RorAtmosphereRecipe atmosphere, string path, string name)
		{
			RorCloudSea cloudSea = atmosphere.CloudSea;
			if (cloudSea.HorizonFadeEnd > cloudSea.Size * 0.5f)
				throw new InvalidOperationException(name + " HorizonFadeEnd " + cloudSea.HorizonFadeEnd + " m is past the plane edge " + cloudSea.Size * 0.5f + " m");
			Material material = LoadOrCreate(path, () => new Material(FindShader(CLOUD_SEA_SHADER)));
			material.shader = FindShader(CLOUD_SEA_SHADER);
			material.name = name;
			SetHorizonAndHalo(material, atmosphere);
			material.SetFloat("_HorizonFadeStart", cloudSea.HorizonFadeStart);
			material.SetFloat("_HorizonFadeEnd", cloudSea.HorizonFadeEnd);
			material.SetColor("_TopColor", cloudSea.TopColor);
			material.SetColor("_ShadowColor", cloudSea.ShadowColor);
			material.SetFloat("_Scale", cloudSea.Scale);
			material.SetVector("_FlowA", new Vector4(cloudSea.FlowA.x, cloudSea.FlowA.y, 0f, 0f));
			material.SetVector("_FlowB", new Vector4(cloudSea.FlowB.x, cloudSea.FlowB.y, 0f, 0f));
			material.SetFloat("_Threshold", cloudSea.Threshold);
			material.SetFloat("_Softness", cloudSea.Softness);
			EditorUtility.SetDirty(material);

			Transform plane = AddChild(group, "Cloud sea");
			plane.localPosition = new Vector3(0f, cloudSea.Height, 0f);
			plane.localRotation = Quaternion.Euler(90f, 0f, 0f);
			plane.localScale = new Vector3(cloudSea.Size, cloudSea.Size, 1f);
			plane.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
			MeshRenderer renderer = plane.gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.lightProbeUsage = LightProbeUsage.Off;
			renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		}

		private static Transform AddParticles(Transform group, IRorStageField field, RorParticleLayer layer, float top, string materialPath)
		{
			float bottom = layer.HeightBand.x;
			float ceiling = layer.HeightBand.y + (layer.AboveTiers ? top : 0f);
			Vector3 center;
			Vector3 size;
			if (layer.FollowCamera)
			{
				center = new Vector3(0f, (bottom + ceiling) * 0.5f, 0f);
				size = new Vector3(layer.FollowSize, ceiling - bottom, layer.FollowSize);
			}
			else
			{
				Rect rect = field.WorldRect(layer.Margin);
				center = new Vector3(rect.center.x, (bottom + ceiling) * 0.5f, rect.center.y);
				size = new Vector3(rect.width, ceiling - bottom, rect.height);
			}

			Transform emitter = AddChild(group, layer.Name);
			emitter.localPosition = center;
			ParticleSystem particles = emitter.gameObject.AddComponent<ParticleSystem>();
			particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

			float meanLifetime = (layer.Lifetime.x + layer.Lifetime.y) * 0.5f;
			ParticleSystem.MainModule main = particles.main;
			main.loop = true;
			main.prewarm = true;
			main.playOnAwake = true;
			main.duration = meanLifetime;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.startLifetime = new ParticleSystem.MinMaxCurve(layer.Lifetime.x, layer.Lifetime.y);
			main.startSpeed = 0f;
			main.startSize = new ParticleSystem.MinMaxCurve(layer.Size.x, layer.Size.y);
			main.startColor = new ParticleSystem.MinMaxGradient(layer.Color, layer.ColorAlternate);
			main.maxParticles = layer.MaxParticles;
			main.gravityModifier = 0f;

			ParticleSystem.EmissionModule emission = particles.emission;
			emission.enabled = true;
			emission.rateOverTime = layer.MaxParticles / Mathf.Max(0.1f, meanLifetime);

			ParticleSystem.ShapeModule shape = particles.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Box;
			shape.scale = size;

			ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
			velocity.enabled = true;
			velocity.space = ParticleSystemSimulationSpace.World;
			velocity.x = new ParticleSystem.MinMaxCurve(layer.Velocity.x);
			velocity.y = new ParticleSystem.MinMaxCurve(layer.Velocity.y);
			velocity.z = new ParticleSystem.MinMaxCurve(layer.Velocity.z);

			ParticleSystem.NoiseModule noise = particles.noise;
			noise.enabled = layer.Wander > 0f;
			noise.strength = layer.Wander;
			noise.frequency = NOISE_FREQUENCY;
			noise.scrollSpeed = NOISE_FREQUENCY;
			noise.quality = ParticleSystemNoiseQuality.Medium;

			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = new ParticleSystem.MinMaxGradient(LifetimeAlpha(layer.Flicker));

			ParticleSystemRenderer renderer = emitter.GetComponent<ParticleSystemRenderer>();
			renderer.renderMode = ParticleSystemRenderMode.Billboard;
			renderer.sharedMaterial = BuildParticleMaterial(materialPath, layer);
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.maxParticleSize = 4f;
			return emitter;
		}

		// 처음과 끝은 투명. 깜박임은 중간에 세 번 어두워짐
		private static Gradient LifetimeAlpha(bool flicker)
		{
			GradientAlphaKey[] alphas = flicker
				? new[]
				{
					new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.25f, 0.3f), new GradientAlphaKey(1f, 0.45f),
					new GradientAlphaKey(0.3f, 0.62f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f),
				}
				: new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) };
			Gradient gradient = new();
			gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphas);
			return gradient;
		}

		// 바깥 먼지 재질 (Particles/Unlit, 둥근 번짐) 복사. 가산은 혼합만 바꿈
		private static Material BuildParticleMaterial(string path, RorParticleLayer layer)
		{
			Material template = AssetDatabase.LoadAssetAtPath<Material>(PARTICLE_TEMPLATE)
				?? throw new InvalidOperationException("Missing particle template material " + PARTICLE_TEMPLATE);
			Material material = LoadOrCreate(path, () => new Material(template));
			material.shader = template.shader;
			material.CopyPropertiesFromMaterial(template);
			material.shaderKeywords = template.shaderKeywords;
			material.renderQueue = template.renderQueue;
			material.name = FileName(path);
			material.SetColor("_BaseColor", Color.white);
			if (layer.Additive)
			{
				material.SetFloat("_Blend", 2f);
				material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
				material.SetFloat("_DstBlend", (float)BlendMode.One);
				material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
				material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
			}
			EditorUtility.SetDirty(material);
			return material;
		}

		private static string FileName(string assetPath) => System.IO.Path.GetFileNameWithoutExtension(assetPath);

		// 입자 띠 위 끝 기준. 밟는 단 중 가장 높은 단. 떠 있는 작은 섬은 배경이라 뺌
		private static float HighestGround(RorStageRecipe recipe)
		{
			float highest = 0f;
			foreach (RorTier tier in recipe.Tiers)
				highest = Mathf.Max(highest, tier.Height);
			return highest;
		}

		private static Material LoadOrCreate(string path, Func<Material> create)
		{
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (existing != null)
				return existing;
			Material material = create();
			AssetDatabase.CreateAsset(material, path);
			return material;
		}

		private static Shader FindShader(string shaderName) => Shader.Find(shaderName)
			?? throw new InvalidOperationException("Missing shader " + shaderName);

		private static Transform AddChild(Transform parent, string name)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			return child;
		}
	}
}

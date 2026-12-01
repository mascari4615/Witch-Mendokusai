Shader "WM/Preview/Lab Forest Surface"
{
	Properties
	{
		_BaseMap("Texture", 2D) = "white" {}
		_PigmentMix("Vertex pigment", Range(0,1)) = 1
		_Wash("Texture strength", Range(0,1)) = .5
		_SurfaceType("Surface type", Float) = 0
		_ReferenceLook("Original WM reference shading", Float) = 1
		_Fill("Shade fill", Range(0,1)) = .34
		_FillTint("Shade fill tint", Vector) = (.78,1.02,1.21,1)
	}
	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
		Pass
		{
			Name "UniversalForward"
			Tags { "LightMode"="UniversalForward" }
			Cull Off
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Vert
			#pragma fragment Frag
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
			#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
			#pragma multi_compile_fog
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
			#include "LabForestAtmosphere.hlsl"
			#define FOREST_GROUND 0
			#define FOREST_GRASS 1
			#define FOREST_WATER 2
			#define FOREST_SOIL 3
			#define FOREST_SLATE 4
			#define FOREST_CANOPY 5
			#define FOREST_BARK 6
			#define FOREST_TURF 7

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);
			CBUFFER_START(UnityPerMaterial)
				float4 _BaseMap_ST;
				half _Wash;
				half _PigmentMix;
				half _SurfaceType;
				half _Fill;
				half _ReferenceLook;
				half4 _FillTint;
			CBUFFER_END

			struct Attributes
			{
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float2 uv : TEXCOORD0;
				half4 color : COLOR;
			};
			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float3 positionWS : TEXCOORD0;
				float3 normalWS : TEXCOORD1;
				float2 uv : TEXCOORD2;
				half fog : TEXCOORD3;
				half4 color : COLOR;
			};

			Varyings Vert(Attributes input)
			{
				Varyings output;
				VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
				output.positionCS = position.positionCS;
				output.positionWS = position.positionWS;
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
				output.fog = ComputeFogFactor(position.positionCS.z);
				output.color = input.color;
				return output;
			}

			half ForestShaft(float3 eye, float3 positionWS, float3 toSun)
			{

			        if (!MainLightShadowsAvailable())
			        return 0;
			    float3 ray = positionWS - eye;
			        float distanceToPoint = length(ray);
			        ray /= max(distanceToPoint, .01);
			        float phase = pow(saturate(dot(ray, toSun) * .58 + .42), 4);
			        float range = min(distanceToPoint, 22);
			        half lit = 0;
			        [unroll]
			        for (int step = 0; step < 4; ++step)
			        {
			            float3 samplePoint = eye + ray * (range * (step + .5) * .25);
			            float4 uv = TransformWorldToShadowCoord(samplePoint, true, float3(0, 0, 0));
			        lit += BEYOND_SHADOW_FAR(uv) ? 1 : SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, uv.xyz);
			        }
			        return lit * (.25 * .066) * phase * smoothstep(1, 18, range);

			}

			// Reconstruct a small, world-space normal perturbation from the material's height.
			float3 ForestHeightNormal(float3 normal, float3 positionWS, float height, float strength)
			{
			    float3 dx = ddx(positionWS);
			    float3 dy = ddy(positionWS);
			    float3 u = cross(dy, normal);
			    float3 v = cross(normal, dx);
			    float area = dot(dx, u);
			    float3 gradient = (u * ddx(height) + v * ddy(height)) * (sign(area) / max(abs(area), 1e-6));
			    return normalize(normal - clamp(gradient * strength, -.64, .64));
			}

			half ForestSpecular(float3 n, float3 v, float3 l, half roughness)
			{
			    float3 h = normalize(v + l);
			    half nh = saturate(dot(n, h));
			    half nl = saturate(dot(n, l));
			    half nv = max(.035, saturate(dot(n, v)));
			    half alpha = roughness * roughness;
			    half a2 = alpha * alpha;
			    half denom = nh * nh * (a2 - 1) + 1;
			    half d = a2 / max(.0001, PI * denom * denom);
			    half k = (roughness + 1) * (roughness + 1) * .125;
			    half visibility = rcp((nv * (1 - k) + k) * (nl * (1 - k) + k) * 4);
			    half fresnel = .045 + .955 * PositivePow(1 - saturate(dot(h, v)), 5.0);
			    return d * visibility * fresnel * nl;
			}

			half3 ForestRiver(float3 positionWS, float3 eye, float3 v, float2 screen, half3 pigment, Light sun)
			{
			    float2 p = positionWS.xz;
			    float clock = _Time.y;
			    float low = p.x * .72 + p.y * 1.87 - clock * 1.24 + .75 * sin(p.x * .35 + clock * .41);
			    float crossWave = p.x * -1.78 + p.y * 3.02 + clock * 1.46;
			    float capillary = p.x * 2.94 + p.y * 5.08 - clock * 2.12;
			    float detail = 1 - smoothstep(15, 120, distance(eye, positionWS));
			    float3 n = normalize(float3(-(.049 * cos(low) - .031 * cos(crossWave) + detail * .021 * cos(capillary)),
			        1, -(.083 * cos(low) + .047 * cos(crossWave) + detail * .029 * cos(capillary))));
			    float3 reflected = reflect(-v, n);
			    half3 reflection = ForestSky(reflected, sun.direction, half3(.38, .58, .74), half3(.065, .25, .48), 0);
			    float eyeDepth = -TransformWorldToView(positionWS).z;
			    float2 rippleOffset = n.xz * .008 * detail;
			    float2 refractedUV = saturate(screen + rippleOffset);
			    float under = LinearEyeDepth(SampleSceneDepth(refractedUV), _ZBufferParams) - eyeDepth;
			    if (under < 0)
			    {
			        refractedUV = screen;
			        under = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eyeDepth;
			    }
			    float thickness = clamp(under, 0, 32);
			    half3 absorption = exp(-thickness * float3(.43, .16, .115));
			    half3 body = lerp(half3(.009, .125, .153), pigment * half3(.16, .65, .77), .32);
			    half3 submerged = SampleSceneColor(refractedUV) * absorption + body * (1 - absorption);

			    // Screen-space terrain and tree reflection, fading into the shared sky near the screen edge.
			    if (reflected.y > .012)
			    {
			        float previousGap = -.2;
			        [loop]
			        for (int step = 1; step <= 14; ++step)
			        {
			            float travel = .50 + step * step * .32;
			            float3 samplePoint = positionWS + reflected * travel;
			            float4 clip = TransformWorldToHClip(samplePoint);
			            if (clip.w <= 0)
			                break;
			            float4 projected = ComputeScreenPos(clip);
			            float2 uv = projected.xy / projected.w;
			            float margin = min(min(uv.x, uv.y), min(1 - uv.x, 1 - uv.y));
			            if (margin <= 0)
			                break;
			            float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
			            float gap = -TransformWorldToView(samplePoint).z - sceneDepth;
			            if (previousGap < 0 && gap >= 0 && gap < 1.6 + travel * .18)
			            {
			                half weight = smoothstep(0, .095, margin) * (1 - smoothstep(26, 56, travel)) * .83;
			                reflection = lerp(reflection, SampleSceneColor(uv) * .92, weight);
			                break;
			            }
			            if (gap >= 1.6 + travel * .18)
			                break;
			            previousGap = gap;
			        }
			    }

			    half fresnel = .09 + .91 * PositivePow(1 - saturate(dot(n, v)), 4.0);
			    half glint = ForestSpecular(n, v, sun.direction, .24) * sun.shadowAttenuation;
			    float shore = (1 - smoothstep(.09, .58, thickness)) * smoothstep(.018, .16, thickness);
			    half foam = shore * smoothstep(.57, .83, ForestNoise(p * 1.9 - clock * .18) * .73 + .27 * cos(low)) * .48;
			    return lerp(submerged, reflection, fresnel) + glint * sun.color * .63 + foam * half3(.35, .57, .55);
			}

			half4 Frag(Varyings input) : SV_Target
			{
			    float3 positionWS = input.positionWS;
			    float3 eye = GetCameraPositionWS();
			    float3 n = normalize(input.normalWS);
			    float3 v = normalize(eye - positionWS);
			    bool turf = _SurfaceType == FOREST_TURF;
			    bool foliage = turf || _SurfaceType == FOREST_GRASS || _SurfaceType == FOREST_CANOPY;
			    bool water = _SurfaceType == FOREST_WATER;
			    float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
			    bool afterOpaque = water && _ReferenceLook < .5;
			    float4 shadowCoord = TransformWorldToShadowCoord(positionWS, afterOpaque, n);
			    Light sun = GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1), true, afterOpaque);
			    half3 grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
			    half3 pigment = lerp(.32, SRGBToLinear(input.color.rgb), _PigmentMix);
			    pigment *= lerp(1, .57 + grain * .79, _Wash);

			    [branch] if (_ReferenceLook > .5)
			    {
			        half solar = dot(n, sun.direction);
			        half facing = foliage ? .39 + .36 * abs(solar) : saturate(solar * .65 + .35);
			        half3 skyFill = lerp(_FillTint.rgb, lerp(half3(1, 1, 1), _FillTint.rgb, .54),
			            (foliage ? abs(n.y) : saturate(n.y)));
			        half transmission = foliage ? .16 + (1 - abs(solar)) * .14 : 0;
			        if (water)
			    {
			        float2 p = positionWS.xz;
			        float waves = sin(p.x * .65 + p.y * 4.4 + sin(p.x * .41) * 2 + _Time.y * 1.1);
			        float broken = sin(p.x * 1.25 - p.y * 1.1 + _Time.y * .8);
			        half gleam = PositivePow(saturate(waves * broken), 12);
			        half fresnel = PositivePow(1 - saturate(dot(n, v)), 4);
			        pigment = lerp(pigment, half3(.19, .39, .47), fresnel * .72) + gleam * half3(.15, .23, .21);
			    }
			    half3 reference = pigment * (_Fill * skyFill + (facing + transmission) * sun.color * sun.shadowAttenuation);
			        return half4(MixFog(reference, input.fog), 1);
			    }

			    half shaft = ForestShaft(eye, positionWS, sun.direction);
			    [branch] if (water)
			        return half4(ForestAerial(ForestRiver(positionWS, eye, v, screen, pigment, sun), eye, positionWS, sun.direction, shaft), 1);

			    half roughness = .88;
			    float relief = .032;
			    float mineral = dot(grain, float3(.30, .55, .15));
			    float detail = ForestNoise(positionWS.xz * 1.43 + positionWS.y * .63);
			    if (_SurfaceType == FOREST_GROUND)
			    {
			        half grassBed = 1 - input.color.a;
			        float2 grassUV = positionWS.xz;
			        float mottling = ForestNoise(grassUV * 2.65);
			        float smallClumps = ForestNoise(float2(grassUV.x * 11.2 + grassUV.y * 3.2, grassUV.y * 8.6));
			        float patches = smoothstep(.26, .75, mottling * .88 + smallClumps * .12);
			        half3 bed = lerp(half3(.65, .83, .80), half3(.96, 1.12, .99), patches);
			        half3 original = lerp(half3(.83, .78, .76), half3(1.17, 1.18, .96), detail);
			        pigment *= lerp(original, bed * lerp(.84, 1.12, smallClumps), grassBed);
			        roughness = .92;
			    }
			    else if (_SurfaceType == FOREST_SOIL) // Packed earth
			    {
			        detail = ForestNoise(positionWS.xz * 4.3) * .66 + detail * .34;
			        pigment *= lerp(half3(.82, .76, .70), half3(1.14, 1.07, 1.00), detail);
			        roughness = .91;
			        relief = .046;
			    }
			    else if (_SurfaceType == FOREST_SLATE) // Slate and moss
			    {
			        float seam = ForestNoise(float2(input.uv.x * 2.7, input.uv.y * 11.6));
			        mineral = mineral * .53 + seam * .47;
			        half moss = smoothstep(.02, .17, pigment.g - pigment.b);
			        pigment *= lerp(lerp(half3(.70, .82, .96), half3(1.24, 1.15, 1.01), detail),
			            half3(.87, 1.05, .72), moss * .52);
			        roughness = lerp(.63, .91, moss);
			        relief = .082;
			    }
			    else if (_SurfaceType == FOREST_BARK) // Bark
			    {
			        mineral = ForestNoise(float2(input.uv.x * 36, input.uv.y * 1.45)) * .77 + mineral * .23;
			        pigment *= lerp(.66, 1.22, mineral);
			        roughness = .85;
			        relief = .064;
			    }
			    else if (foliage)
			    {
			        half edge = 1 - abs(input.uv.x * 2 - 1);
			        half tip = saturate(input.uv.y);
			        if (turf)
			            pigment *= lerp(half3(.73, .79, .74), half3(1.12, 1.11, 1.13), tip) * lerp(.95, 1.05, edge);
			        else
			            pigment *= _SurfaceType == FOREST_GRASS ? lerp(.62, 1.19, tip) : lerp(.88, 1.09, edge);
			        pigment *= turf ? lerp(.91, 1.08, detail) : lerp(.85, 1.19, detail);
			        roughness = _SurfaceType == FOREST_CANOPY ? .54 : .69;
			        relief = 0;
			    }
			    else
			    {
			        pigment *= lerp(half3(.83, .78, .76), half3(1.17, 1.18, .96), detail);
			        roughness = .92;
			    }

			    if (!foliage)
			        n = ForestHeightNormal(n, positionWS, mineral, relief * (1 - smoothstep(18, 72, distance(eye, positionWS))));
			    float3 facingNormal = foliage && dot(n, v) < 0 ? -n : n;
			    if (turf)
			        facingNormal = normalize(lerp(facingNormal, float3(0, 1, 0), .51));
			    float solar = dot(facingNormal, sun.direction);
			    half direct = foliage ? saturate((solar + .23) / 1.23) : saturate(solar);
			    half skyWeight = foliage ? .47 + .44 * abs(n.y) : saturate(n.y * .58 + .42);
			    half3 skyAmbient = lerp(half3(.18, .15, .105), half3(.24, .37, .52), skyWeight);
			    half3 bounce = lerp(half3(.12, .20, .115), half3(.07, .115, .067), skyWeight);
			    if (_SurfaceType == FOREST_SOIL)
			    {
			        half warmSoil = smoothstep(.01, .14, pigment.r - pigment.g);
			        skyAmbient = lerp(skyAmbient, half3(.38, .35, .29), warmSoil * .68);
			        bounce += half3(.08, .035, .012) * warmSoil;
			    }
			    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screen, false);
			    half microOcclusion = foliage ? lerp(.75, 1, saturate(input.uv.y * 1.6)) : lerp(.78, 1, saturate(mineral * 1.7));
			    half3 indirect = pigment * (skyAmbient + bounce) * ao.indirectAmbientOcclusion * microOcclusion;
			    if (turf)
			        indirect += pigment * half3(.06, .075, .065) * saturate(input.uv.y) * ao.indirectAmbientOcclusion;
			    half3 diffuse = pigment * (direct * 1.13) * sun.color;
			    half3 specular = ForestSpecular(facingNormal, v, sun.direction, roughness) * sun.color;
			    half transmission = foliage ? saturate(.15 - solar) * lerp(.23, .58, pow(saturate(dot(-v, sun.direction)), 2)) : 0;
			    half3 throughLeaf = pigment * half3(1.42, 1.16, .52) * transmission * sun.color;
			    if (turf)
			        throughLeaf += pigment * sun.color * half3(.13, .18, .12) * saturate(input.uv.y) * saturate(dot(-v, sun.direction));
			    half3 lit = indirect + (diffuse + specular + throughLeaf) * sun.shadowAttenuation * ao.directAmbientOcclusion;
			    return half4(ForestAerial(lit, eye, positionWS, sun.direction, shaft), 1);
			}
			ENDHLSL
		}
		UsePass "Universal Render Pipeline/Lit/ShadowCaster"
		UsePass "Universal Render Pipeline/Lit/DepthOnly"
		UsePass "Universal Render Pipeline/Lit/DepthNormals"
	}
}

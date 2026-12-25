// 인물 툰 명암 한 벌. 몸 (WM/Toon Surface) 과 얼굴 부품 (WM/Avatar Face Part) 이 같은 식을 써야 살색 경계가 안 보임
// URP Lighting.hlsl 을 먼저 include 할 것
#ifndef WM_TOON_LIGHT_INCLUDED
#define WM_TOON_LIGHT_INCLUDED

/* 장면 빛이 인물 밝기를 정하는 범위. enabled 가 0 이면 장면 빛을 그대로 곱함 (몬스터, 제작 콘텐츠) */
struct WMToneRange
{
    half enabled;
    half toneFloor;
    half toneCeiling;
    half reference;
    half stageTint;
};

/* 바탕색에 곱할 빛. 범위를 켜면 세기는 바닥과 천장 사이에 묶이고 장면 빛의 색은 stageTint 만큼만 섞임. 1 을 넘지 않아 바탕색보다 밝아지지 않음 */
half3 WMToneLight(float3 normal, Light light, half lightStrength, half ambientStrength, WMToneRange range)
{
    half3 sceneLight = light.color * lightStrength + SampleSH(normal) * ambientStrength;
    if (range.enabled < 0.5h)
        return sceneLight;
    half level = max(dot(sceneLight, half3(0.299h, 0.587h, 0.114h)), 0.001h);
    half3 tint = lerp(half3(1, 1, 1), sceneLight / level, range.stageTint);
    half tone = lerp(range.toneFloor, range.toneCeiling, saturate(level / range.reference));
    return min(tint * tone, 1.0h);
}

/* 해가 인물 뒤에 있을 때 윤곽에 걸리는 빛의 양 (0 ~ 1). view 는 표면에서 카메라 쪽 */
half WMBackRim(float3 normal, half3 view, half3 lightDirection, half rimPower)
{
    half behind = saturate(-dot(view, lightDirection));
    half towardLight = saturate(dot(normal, lightDirection) + 0.5h);
    return pow(1.0h - saturate(dot(normal, view)), rimPower) * behind * towardLight;
}

// 인물이 받는 그림자를 고르는 점 수와 퍼짐 (m). 점을 해 쪽으로 띄워서 자기 머리카락이 자기 얼굴에 드리우지 않음
#define WM_BODY_SHADOW_TAPS 16
#define WM_BODY_SHADOW_RADIUS 0.45
#define WM_BODY_SHADOW_LIFT 0.7
// 그늘에 들어간 인물이 받는 해의 몫. 0 이면 주변광만 남아 급히 어두워짐
#define WM_BODY_SHADOW_SUN 0.55h

/* 인물이 그늘에 든 정도 (1 이 양지). 창틀이나 가지 그림자가 얼굴을 가르지 않게 넓게 평균 냄. 천천히 변하는 값이라 정점에서 셈 */
half WMBodyShadow(float3 positionWS)
{
    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        float3 toLight = _MainLightPosition.xyz;
        float3 side = normalize(cross(toLight, abs(toLight.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0)));
        float3 up = cross(side, toLight);
        float3 center = positionWS + toLight * WM_BODY_SHADOW_LIFT;
        half sum = 0;
        for (int tap = 0; tap < WM_BODY_SHADOW_TAPS; tap++)
        {
            float angle = tap * 2.399963;
            float radius = sqrt((tap + 0.5) / WM_BODY_SHADOW_TAPS) * WM_BODY_SHADOW_RADIUS;
            float4 coord = TransformWorldToShadowCoord(center + (side * cos(angle) + up * sin(angle)) * radius);
            sum += BEYOND_SHADOW_FAR(coord) ? 1.0h : SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, coord.xyz);
        }
        half shadow = lerp(1.0h, sum / WM_BODY_SHADOW_TAPS, _MainLightShadowParams.x);
        return lerp(shadow, 1.0h, GetMainLightShadowFade(positionWS));
    #else
        return 1.0h;
    #endif
}

/* 얼굴 부품의 노멀. 좌우로만 휘고 살짝 위를 봄. 몸의 얼굴 살은 임포트 때 같은 식으로 구움 (AvatarFaceNormals.cs). 수치를 바꾸면 거기도 같이 */
float3 WMFaceNormal(float3 positionOS)
{
    return normalize(float3(clamp(positionOS.x / 0.15, -1.0, 1.0) * 0.55, -1.0, 0.3));
}

/* 인물용 빛. 그늘은 몸 전체의 해 세기로 옮기고 면의 명암에서는 뺌. 범위를 끈 것은 화소마다 그림자를 받는 옛 식 그대로 */
Light WMToonMainLight(float3 positionWS, half bodyShadow, half bound)
{
    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
    if (bound > 0.5h)
    {
        light.color *= lerp(WM_BODY_SHADOW_SUN, 1.0h, bodyShadow);
        light.shadowAttenuation = 1.0h;
    }
    return light;
}

half3 WMToonLight(half3 baseColor, float3 normal, Light light, half3 shadeTint, half shadeExtent, half shadeSoftness,
    half shadeRichness, half3 toneLight, out half lit)
{
    half facing = dot(normal, light.direction) * 0.5h + 0.5h;
    // A larger extent moves the boundary up so more of the surface falls into the shade side.
    half boundary = lerp(0.3h, 0.7h, shadeExtent);
    lit = smoothstep(boundary - shadeSoftness, boundary + shadeSoftness, facing) * light.shadowAttenuation;
    half3 shade = baseColor * shadeTint;
    // Richness pushes the shade side away from grey so it keeps a colour of its own.
    half shadeLuma = dot(shade, half3(0.299h, 0.587h, 0.114h));
    shade = max(0, lerp(shadeLuma.xxx, shade, 1.0h + shadeRichness));
    return lerp(shade, baseColor, lit) * toneLight;
}

#endif

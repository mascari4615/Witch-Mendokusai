// 인물 툰 명암 한 벌. 몸 (WM/Toon Surface) 과 얼굴 부품 (WM/Avatar Face Part) 이 같은 식을 써야 살색 경계가 안 보임
// URP Lighting.hlsl 을 먼저 include 할 것
#ifndef WM_TOON_LIGHT_INCLUDED
#define WM_TOON_LIGHT_INCLUDED

half3 WMToonLight(half3 baseColor, float3 normal, Light light, half3 shadeTint, half shadeExtent, half shadeSoftness,
    half shadeRichness, half lightStrength, half ambientStrength, out half lit)
{
    half facing = dot(normal, light.direction) * 0.5h + 0.5h;
    // A larger extent moves the boundary up so more of the surface falls into the shade side.
    half boundary = lerp(0.3h, 0.7h, shadeExtent);
    lit = smoothstep(boundary - shadeSoftness, boundary + shadeSoftness, facing) * light.shadowAttenuation;
    half3 shade = baseColor * shadeTint;
    // Richness pushes the shade side away from grey so it keeps a colour of its own.
    half shadeLuma = dot(shade, half3(0.299h, 0.587h, 0.114h));
    shade = max(0, lerp(shadeLuma.xxx, shade, 1.0h + shadeRichness));
    half3 color = lerp(shade, baseColor, lit);
    return color * (light.color * lightStrength + SampleSH(normal) * ambientStrength);
}

#endif

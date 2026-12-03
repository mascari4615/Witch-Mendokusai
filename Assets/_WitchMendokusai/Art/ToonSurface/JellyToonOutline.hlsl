// Inverted hull outline for WM/Jelly Toon. Shared by the inline pass (UniversalForwardOnly) and the batched pass (LightMode JellyOutline).
// Included inside the shader's HLSLPROGRAM blocks, after its HLSLINCLUDE (Attributes, the material buffer and DetailColor).
#ifndef WM_JELLY_TOON_OUTLINE_INCLUDED
#define WM_JELLY_TOON_OUTLINE_INCLUDED

struct OutlineVaryings
{
    float4 positionCS : SV_POSITION;
    half faceMask : TEXCOORD0;
};

OutlineVaryings vertOutline(Attributes input)
{
    OutlineVaryings output;
    half faceMask = DetailColor(input.color).a;
    float4 clip = TransformObjectToHClip(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    float2 direction = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
    direction = normalize(direction + 1e-5);
    float aspect = _ScreenParams.y / _ScreenParams.x;
    // Face vertices get no hull: eyes and mouth are flat decals on the body, an outline would thicken them.
    clip.xy += direction * float2(aspect, 1.0) * _OutlineWidth * (1.0 - faceMask) * clip.w;
    output.positionCS = clip;
    output.faceMask = faceMask;
    return output;
}

half4 fragOutline(OutlineVaryings input) : SV_Target
{
    clip(_OutlineWidth - 1e-5);
    // No hull on the face at all (its zero-width back faces would only z-fight with the face itself).
    clip(0.5h - input.faceMask);
    half3 color = lerp(_OutlineColor.rgb * _BaseColor.rgb, half3(1, 1, 1), saturate(_Emission) * _FlashResponse);
    return half4(color, 1);
}

#endif

Shader "WM/Preview/Lab Forest Sky"
{
    Properties
    {
        _Zenith("Zenith", Color) = (.26,.56,.81,1)
        _Horizon("Horizon", Color) = (.74,.83,.88,1)
        _SunDirection("Direction to sun", Vector) = (-.5,.7,-.5,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LabForestAtmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
                half4 _Horizon;
                float4 _SunDirection;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(position.xyz);
#if UNITY_REVERSED_Z
                output.positionCS.z = 0;
#else
                output.positionCS.z = output.positionCS.w * UNITY_RAW_FAR_CLIP_VALUE;
#endif
                output.direction = position.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(ForestSky(normalize(input.direction), normalize(_SunDirection.xyz),
                    _Horizon.rgb, _Zenith.rgb, 1), 1);
            }
            ENDHLSL
        }
    }
}

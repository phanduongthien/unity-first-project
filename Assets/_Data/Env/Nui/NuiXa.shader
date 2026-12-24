// Nui o xa: chi an nang + anh sang nen, khong bi Fog cua scene che mat.
// Tu tinh suong rieng (_Haze), mau suong lay dung mau Fog cua scene nen troi toi thi nui toi theo.
Shader "Game/NuiXa"
{
    Properties
    {
        _BaseMap ("Anh mau", 2D) = "white" {}
        _BaseColor ("Mau nhuom", Color) = (1, 1, 1, 1)
        _LowColor ("Mau co thay cho tuyet o duoi thap", Color) = (0.27, 0.31, 0.14, 1)
        _SnowLine ("Do cao bat dau co tuyet", Float) = 48
        _Haze ("Suong theo khoang cach", Range(0, 0.01)) = 0.0022
        _HazeMax ("Suong toi da", Range(0, 1)) = 0.8
        _MistBottom ("Chan nui chim trong suong tu do cao", Float) = 0
        _MistTop ("Het suong chan nui o do cao", Float) = 28
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "NuiXa"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _LowColor;
                float _SnowLine;
                float _Haze;
                float _HazeMax;
                float _MistBottom;
                float _MistTop;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;

                // Anh goc co tuyet ca o chan nui: duoi _SnowLine thi cho nao trang doi thanh co
                half snow = smoothstep(0.25, 0.45, min(color.r, color.b));
                half low = 1.0 - smoothstep(_SnowLine - 12.0, _SnowLine + 8.0, input.positionWS.y);
                color = lerp(color, _LowColor.rgb, snow * low) * _BaseColor.rgb;

                Light sun = GetMainLight();
                half3 light = sun.color * saturate(dot(normal, sun.direction)) + SampleSH(normal);
                color *= light;

                float dist = distance(input.positionWS, GetCameraPositionWS());
                float haze = (1.0 - exp(-dist * _Haze)) * _HazeMax;
                float mist = 1.0 - smoothstep(_MistBottom, _MistTop, input.positionWS.y);
                haze = max(haze, mist * 0.9);
                color = lerp(color, unity_FogColor.rgb, haze);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}

// Ban viet lai cho URP (shader goc la Surface Shader cua Built-in nen vao URP bi hong/tim).
// Giu nguyen ten shader va ten bien, nen 6 material Explosion01-06 dung tiep duoc luon.
Shader "Explosion"
{
	Properties
	{
		_Explosion_Tex("Explosion_Tex", 2D) = "white" {}
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

		Pass
		{
			Name "Explosion"
			Tags { "LightMode" = "UniversalForward" }

			Cull Back
			ZWrite Off
			Blend SrcAlpha OneMinusSrcAlpha

			HLSLPROGRAM
			#pragma target 3.0
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_fog

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_Explosion_Tex);
			SAMPLER(sampler_Explosion_Tex);

			CBUFFER_START(UnityPerMaterial)
				float4 _Explosion_Tex_ST;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
				float4 color : COLOR;
				float4 texcoord : TEXCOORD0; // xy = uv, z = tuoi cua hat (0..1), Particle System gui vao
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
				float fogFactor : TEXCOORD1;
			};

			// Anh gom 8x8 = 64 hinh. Hat cang gia thi chieu hinh cang ve sau
			float2 FlipbookUV(float2 uv, float age)
			{
				float index = round(fmod(age * 63.0, 64.0));
				float column = round(fmod(index, 8.0));
				float row = 7.0 - round((index - column) / 8.0); // hinh dau tien nam o hang tren cung
				return (uv + float2(column, row)) / 8.0;
			}

			Varyings vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.color = input.color;
				output.uv = FlipbookUV(input.texcoord.xy, input.texcoord.z);
				output.fogFactor = ComputeFogFactor(output.positionCS.z);
				return output;
			}

			half4 frag(Varyings input) : SV_Target
			{
				half4 tex = SAMPLE_TEXTURE2D(_Explosion_Tex, sampler_Explosion_Tex, input.uv);
				half3 color = MixFog(tex.rgb, input.fogFactor);
				return half4(color, tex.a * input.color.a);
			}
			ENDHLSL
		}
	}
}

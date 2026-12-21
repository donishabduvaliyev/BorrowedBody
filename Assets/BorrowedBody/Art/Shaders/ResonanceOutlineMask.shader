Shader "BorrowedBody/ResonanceOutlineMask"
{
    Properties
    {
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ResonanceMaskR"
            ZWrite Off
            ZTest LEqual
            Cull Back
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 FragR(Varyings input) : SV_Target
            {
                return half4(1.0, 0.0, 0.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "TargetMaskG"
            ZWrite Off
            ZTest LEqual
            Cull Back
            ColorMask G

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragG
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 FragG(Varyings input) : SV_Target
            {
                return half4(0.0, 1.0, 0.0, 1.0);
            }
            ENDHLSL
        }
    }
}

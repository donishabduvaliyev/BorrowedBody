Shader "BorrowedBody/ResonanceOutlineComposite"
{
    Properties
    {
        _ResonanceColor ("Resonance Color", Color) = (0.35, 0.85, 1.0, 0.85)
        _TargetColor ("Target Color", Color) = (1.0, 0.84, 0.30, 1.0)
        _OutlineThickness ("Outline Thickness", Range(1.0, 5.0)) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "CompositeOutline"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half4 _ResonanceColor;
            half4 _TargetColor;
            float _OutlineThickness;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 texel = _BlitTexture_TexelSize.xy * _OutlineThickness;

                half2 center = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rg;
                half2 maxN = half2(0.0, 0.0);

                static const float2 kOffsets[8] =
                {
                    float2(-1,  0), float2( 1,  0),
                    float2( 0, -1), float2( 0,  1),
                    float2(-1, -1), float2( 1, -1),
                    float2(-1,  1), float2( 1,  1)
                };

                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    half2 s = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + kOffsets[i] * texel).rg;
                    maxN = max(maxN, s);
                }

                half edgeRes = saturate(maxN.r - center.r);
                half edgeTarget = saturate(maxN.g - center.g);

                if (edgeTarget > 0.05)
                    return half4(_TargetColor.rgb, _TargetColor.a * edgeTarget);

                if (edgeRes > 0.05)
                    return half4(_ResonanceColor.rgb, _ResonanceColor.a * edgeRes);

                return half4(0.0, 0.0, 0.0, 0.0);
            }
            ENDHLSL
        }
    }
}

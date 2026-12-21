Shader "BorrowedBody/UVRevealSurface"
{
    Properties
    {
        _UVColor ("UV Glow Color", Color) = (0.45, 0.72, 1.0, 1.0)
        _BaseAlpha ("Hidden Base Alpha", Range(0.0, 0.1)) = 0.02
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "UVReveal"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _UVLightPos;    // xyz = world position, w = range
            float4 _UVLightDir;    // xyz = normalized forward, w = cos(outerHalfAngle)
            float4 _UVLightParams; // x = active (0 or 1), y = cos(innerHalfAngle)

            CBUFFER_START(UnityPerMaterial)
                half4 _UVColor;
                float _BaseAlpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Procedural geometric lock/chevron glyph so no external texture is needed.
                float2 p = input.uv * 2.0 - 1.0;
                float ring = 1.0 - smoothstep(0.04, 0.09, abs(length(p) - 0.62));
                float crossX = (1.0 - smoothstep(0.03, 0.07, abs(p.y))) * step(abs(p.x), 0.72);
                float crossY = (1.0 - smoothstep(0.03, 0.07, abs(p.x))) * step(abs(p.y), 0.72);
                float border = step(0.84, max(abs(p.x), abs(p.y)));
                float glyph = saturate(max(max(ring, border), max(crossX, crossY)));

                float active = _UVLightParams.x;
                float range = max(0.01, _UVLightPos.w);
                float3 toFrag = input.positionWS - _UVLightPos.xyz;
                float dist = length(toFrag);
                float3 dir = toFrag / max(0.0001, dist);

                float dotCone = dot(dir, normalize(_UVLightDir.xyz));
                float outerCos = _UVLightDir.w;
                float innerCos = max(outerCos + 0.01, _UVLightParams.y);
                float coneMask = smoothstep(outerCos, innerCos, dotCone);
                float distAtten = saturate(1.0 - (dist / range));
                float reveal = saturate(active * coneMask * distAtten * 1.4);

                float alpha = lerp(_BaseAlpha, 1.0, reveal) * glyph;
                half3 rgb = _UVColor.rgb * (0.4 + 2.2 * reveal);
                return half4(rgb, alpha * _UVColor.a);
            }
            ENDHLSL
        }
    }
}

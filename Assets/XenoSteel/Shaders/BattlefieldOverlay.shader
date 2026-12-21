Shader "XenoSteel/Battlefield Overlay"
{
    Properties
    {
        [MainColor] _Tint ("Color (A = Opacity)", Color) = (1,1,1,1)
        _Thickness ("Line Width (UV)", Range(0,0.08)) = 0.02
        _CornerLength ("Corner Length (0 = Filled Cell)", Range(0,0.5)) = 0
        _BorderAlpha ("Cell Border Opacity", Range(0,1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Thickness;
                float _CornerLength;
                half _BorderAlpha;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 各辺までの距離で四隅とセル枠を描き、斜視での線のちらつきを抑える。
                float2 edge = min(input.uv, 1.0 - input.uv);
                float2 pixel = max(fwidth(input.uv), 0.00001);
                float2 lines = saturate((_Thickness - edge) / pixel + 0.5);
                half stroke = max(lines.x, lines.y);
                half alpha = lerp(_Tint.a, _BorderAlpha, stroke);
                if (_CornerLength > 0)
                {
                    float2 corner = saturate((_CornerLength - edge) / pixel + 0.5);
                    alpha = _Tint.a * stroke * min(corner.x, corner.y);
                }
                return half4(_Tint.rgb, alpha);
            }
            ENDHLSL
        }
    }
}

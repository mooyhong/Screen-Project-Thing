// A round pad: a faint disc, a rim, and a pie that closes clockwise as _Fill goes 0..1.
Shader "Games/HoldPad"
{
    Properties
    {
        [HDR] _Colour ("Colour", Color) = (1.3, .8, .25, 1)
        _Fill ("Fill", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Colour;
                float _Fill;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv * 2 - 1;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float turn = frac(atan2(i.uv.x, i.uv.y) / TWO_PI + 1);
                float disc = 1 - smoothstep(.96, 1, r);
                float rim = disc * smoothstep(.84, .88, r);
                float pie = (1 - smoothstep(.78, .8, r)) * step(turn, _Fill) * step(.0001, _Fill);
                float pulse = .16 + .08 * sin(_Time.y * 3);
                return half4(_Colour.rgb, max(max(rim, pie * .9), disc * pulse));
            }
            ENDHLSL
        }
    }
}

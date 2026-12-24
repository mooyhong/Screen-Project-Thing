// The wall of Hold Pad: a level that rises with _Fill, and a flash when a pad is full.
Shader "Games/HoldPadWall"
{
    Properties
    {
        _Back ("Background", Color) = (.05, .02, .10, 1)
        [HDR] _Level ("Level colour", Color) = (1.1, .6, .2, 1)
        _Fill ("Fill", Range(0, 1)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Back, _Level;
                float _Fill, _Flash;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float wave = .012 * sin(i.uv.x * 40 + _Time.y * 2) * saturate(_Fill * 20);
                float under = 1 - smoothstep(_Fill - .004, _Fill + .004, i.uv.y + wave);
                float3 colour = lerp(_Back.rgb * (1 + i.uv.y), _Level.rgb * (.35 + .65 * i.uv.y), under * step(.0001, _Fill));
                return half4(colour + _Level.rgb * _Flash * _Flash, 1);
            }
            ENDHLSL
        }
    }
}

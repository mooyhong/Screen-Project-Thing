// The wall picture of Step Ripples: a dusk gradient, and a column of light above every step on the floor.
Shader "Games/StepRipplesWall"
{
    Properties
    {
        _Low ("Bottom colour", Color) = (.02, .10, .22, 1)
        _High ("Top colour", Color) = (.01, .01, .05, 1)
        [HDR] _Column ("Column colour", Color) = (.35, 1.1, 1.3, 1)
        _Life ("Column life (s)", Float) = 1.8
        _Width ("Column width (0..1 of the wall)", Float) = .035
        [HideInInspector] _Clock ("Clock (s)", Float) = 0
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

            #define MOST_RIPPLES 32
            CBUFFER_START(UnityPerMaterial)
                float4 _Low, _High, _Column;
                float _Life, _Width, _Clock;
                float4 _Ripples[MOST_RIPPLES];   // xy = place on the floor 0..1, z = start on _Clock, w = 1 when used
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
                float3 colour = lerp(_Low.rgb, _High.rgb, smoothstep(0, 1, i.uv.y));
                for (int n = 0; n < MOST_RIPPLES; n++)
                {
                    float age = _Clock - _Ripples[n].z;
                    if (_Ripples[n].w <= 0 || age < 0 || age > _Life) continue;
                    float share = age / _Life;
                    float height = 1 - pow(1 - share, 3);
                    float beam = 1 - smoothstep(0, _Width, abs(i.uv.x - _Ripples[n].x));
                    beam *= 1 - smoothstep(height * .7, height, i.uv.y);
                    colour += _Column.rgb * beam * beam * (1 - share);
                }
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}

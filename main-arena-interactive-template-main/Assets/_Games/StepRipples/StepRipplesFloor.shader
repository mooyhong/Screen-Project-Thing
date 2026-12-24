// The floor picture of Step Ripples: a slow blue glow with a one-metre grid, and a ring running out from every step.
Shader "Games/StepRipplesFloor"
{
    Properties
    {
        _Low ("Dark colour", Color) = (.01, .03, .10, 1)
        _High ("Light colour", Color) = (.02, .16, .30, 1)
        [HDR] _Ring ("Ring colour", Color) = (.35, 1.1, 1.3, 1)
        _Speed ("Ring speed (m/s)", Float) = 2.2
        _Life ("Ring life (s)", Float) = 1.6
        _RingWidth ("Ring width (m)", Float) = .18
        [HideInInspector] _FloorSize ("Floor size (m)", Vector) = (11.5, 5.5, 0, 0)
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
                float4 _Low, _High, _Ring, _FloorSize;
                float _Speed, _Life, _RingWidth, _Clock;
                float4 _Ripples[MOST_RIPPLES];   // xy = place 0..1, z = start on _Clock, w = 1 when used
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
                float2 metres = i.uv * _FloorSize.xy;
                float glow = .5 + .25 * sin(metres.x * .9 + _Time.y * .5) + .25 * sin(metres.y * 1.3 - _Time.y * .4);
                float3 colour = lerp(_Low.rgb, _High.rgb, glow);
                float2 toLine = abs(frac(metres - .5) - .5);
                colour += _High.rgb * (1 - smoothstep(0, .03, min(toLine.x, toLine.y)));

                for (int n = 0; n < MOST_RIPPLES; n++)
                {
                    float age = _Clock - _Ripples[n].z;
                    if (_Ripples[n].w <= 0 || age < 0 || age > _Life) continue;
                    float away = distance(metres, _Ripples[n].xy * _FloorSize.xy);
                    float fade = 1 - age / _Life;
                    float ring = 1 - smoothstep(0, _RingWidth, abs(away - age * _Speed));
                    float spot = (1 - smoothstep(0, .35, away)) * saturate(1 - age * 3);
                    colour += _Ring.rgb * (ring * fade * fade + spot);
                }
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}

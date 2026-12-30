Shader "Tohannic/GUI/PlayerBlood"
{
    Properties
    {
        _Opacity ("Blood opacity", Range(0, 1)) = 0.86
        _Critical ("Critical injury", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 screen : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half _Opacity;
                half _Critical;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = float4(input.positionOS.xy, 0.5, 1);
                output.screen = input.positionOS.xy;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.11369));
                p += dot(p, p.yx + 19.19);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3 - 2 * t);
                float a = lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x);
                float b = lerp(
                    Hash(cell + float2(0, 1)),
                    Hash(cell + 1),
                    t.x
                );
                return lerp(a, b, t.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.screen;
                float2 edge = abs(p);
                float distance = 1 - max(edge.x, edge.y);
                // Keep larger streaks near the rim and splashes across the view.
                float tangent = edge.x > edge.y ? p.y : p.x;
                float border = Noise(float2(tangent * 8, sign(p.x * p.y)));
                float grain = Noise(p * 33);
                float smear = 1 - smoothstep(
                    0.15 + border * 0.15 + _Critical * 0.10,
                    0.28 + border * 0.25 + _Critical * 0.16,
                    distance + grain * 0.08
                );
                float2 drops = p * float2(22, 18);
                float2 cell = floor(drops);
                float seed = Hash(cell);
                float2 center = float2(seed, Hash(cell + 9.17));
                float droplet = 1 - smoothstep(
                    0.12 + _Critical * 0.04,
                    0.29 + _Critical * 0.08,
                    length(frac(drops) - lerp(0.2, 0.8, center))
                );
                droplet *= step(0.55 - _Critical * 0.12, seed)
                    * lerp(1, 0.62 + _Critical * 0.18, distance);
                float film = (0.055 + _Critical * 0.12)
                    * lerp(0.5, 1, Noise(p * 4));
                half alpha = saturate(max(smear, droplet) + film) * _Opacity;
                half3 red = lerp(
                    half3(0.10, 0.003, 0.004),
                    half3(0.54, 0.025, 0.021),
                    saturate(distance * 3 + grain * 0.65)
                );
                return half4(red, alpha);
            }
            ENDHLSL
        }
    }
}

Shader "Tohannic/Props/Alchemy Smoke"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent"
               "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .11369));
                p += dot(p, p.yx + 19.19);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3 - 2 * t);
                float a = lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x);
                float b = lerp(Hash(cell + float2(0, 1)),
                    Hash(cell + float2(1, 1)), t.x);
                return lerp(a, b, t.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.uv * 2 - 1;
                float2 swirl = float2(.11, -.22) * _Time.y;
                float billow = Noise(p * 2.8 + swirl) * .68
                    + Noise(p * 6.1 - swirl * 1.5) * .32;
                float inside = 1 - dot(p, p);
                float volume = saturate(inside + (billow - .65) * .53);
                half opticalDepth = sqrt(volume) * (.36 + .64 * billow);
                half opacity = saturate(1 - exp2(-opticalDepth * 2.6))
                    * smoothstep(0, .35, inside) * input.color.a;
                half lit = saturate(.48 + p.y * .28 + billow * .30);
                half3 soot = lerp(input.color.rgb * .55,
                    input.color.rgb + half3(.115, .085, .064), lit * lit);
                return half4(soot, opacity);
            }
            ENDHLSL
        }
    }
}

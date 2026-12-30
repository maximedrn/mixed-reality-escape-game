Shader "Tohannic/Room/Alchemy Mark"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent"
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
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings v) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                float2 p = (v.uv - .5) * 2;
                float2 brush = p + .026 * sin(p.yx * float2(13, 16));
                float a = atan2(brush.y, brush.x);
                float r = length(brush);
                float strokes = sin(a * 6 + .4) * .026 + sin(a * 19) * .009;
                float ring = 1 - smoothstep(.032, .069, abs(r - .82 + strokes));
                float middle = 1 - smoothstep(.022, .059,
                    abs(length(brush - float2(.023, -.02)) - .48 - strokes));
                float center = 1 - smoothstep(.105, .17, r);
                float grain = frac(sin(dot(floor(p * 155),
                    float2(127.1, 311.7))) * 41758.5);
                float streak = .65 + .35 * sin(r * 87 + sin(a * 21));
                float worn = lerp(.62, .94, grain) * lerp(.68, 1, streak);
                float mask = max(max(ring, middle), center) * worn;
                return half4(lerp(half3(.24, .018, .013),
                    half3(.39, .037, .017), grain), mask * .89);
            }
            ENDHLSL
        }
    }
}

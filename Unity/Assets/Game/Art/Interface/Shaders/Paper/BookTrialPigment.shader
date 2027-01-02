Shader "Tohannic/GUI/Book Trial Pigment"
{
    Properties
    {
        [PerRendererData] _MainTex("Book and painted marks", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent"
               "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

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

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 marked = SAMPLE_TEXTURE2D(
                    _MainTex, sampler_MainTex, input.uv);

                // Every row shares the same engraving. The unpainted copy in
                // the bottom row lets us tint the book and preserve the marks.
                const float rows = 4;
                float2 plainUv =
                    float2(input.uv.x, frac(input.uv.y * rows) / rows);
                half4 plain = SAMPLE_TEXTURE2D(
                    _MainTex, sampler_MainTex, plainUv);
                half3 difference = abs(marked.rgb - plain.rgb);
                half change = max(difference.r, max(difference.g, difference.b));
                half mark = max(1 - plain.a, smoothstep(.035, .14, change));
                const half3 luma = half3(.2126, .7152, .0722);
                half shade = saturate(dot(plain.rgb, luma) * 1.48);
                half3 book = shade * input.color.rgb;
                return half4(lerp(book, marked.rgb, mark),
                    marked.a * input.color.a);
            }
            ENDHLSL
        }
    }
}

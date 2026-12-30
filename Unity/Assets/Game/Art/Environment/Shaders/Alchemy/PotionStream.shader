Shader "Tohannic/Props/Potion Stream"
{
    Properties { _BaseColor ("Pigment", Color) = (.35,.18,.09,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent"
               "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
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
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float drift = sin(input.uv.x * 12 - _Time.y * 9) * .13;
                float y = input.uv.y * 2 - 1 + drift * input.uv.x;
                float edge = saturate(1 - y * y);
                half shine = exp2(-18.0h * abs(y + .28h))
                    * (.65h + .35h * sin(input.uv.x * 17 - _Time.y * 8));
                half3 wet = _BaseColor.rgb * (.62h + edge * .32h)
                    + shine * half3(.44h, .38h, .26h);
                float pinch = 1 - input.uv.x * .34;
                return half4(wet, smoothstep(0, .65h, edge) * .72h * pinch);
            }
            ENDHLSL
        }
    }
}

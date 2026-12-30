Shader "Tohannic/Room/Firelight Flame"
{
    Properties
    {
        _Radiance ("Visible intensity", Range(0, 1)) = 1
        [HDR] _BaseColor("Flame tint", Color) = (1, 0.38, 0.07, 1)
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque"
               "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Flame"
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Radiance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half height : TEXCOORD0;
                half breath : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float phase = dot(origin, float3(6.7, 9.5, 3.1));
                float time = _Time.y + phase;
                float3 position = input.positionOS.xyz;
                float height = saturate((position.y + 0.44) * 1.12);
                float tip = height * height;

                // Pin the base to the wick and move only the upper flame.
                position.x += tip * (0.10 * sin(time * 4.1)
                                       + 0.04 * sin(time * 7.3));
                position.z += tip * 0.09 * cos(time * 3.4);
                position.y += tip * 0.075 * sin(time * 5.2);
                output.positionCS = TransformObjectToHClip(position);
                output.height = height;
                output.breath = (half)(0.96 + 0.04 * sin(time * 3.3));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 coal = _BaseColor.rgb * half3(0.39h, 0.19h, 0.33h);
                half3 heart = lerp(_BaseColor.rgb, half3(1, .83h, .48h), .51h);
                half hot = smoothstep(0.02h, 0.38h, input.height);
                half tip = smoothstep(0.50h, 0.98h, input.height);
                half3 rgb = lerp(lerp(coal, heart, hot), _BaseColor.rgb, tip);
                return half4(rgb * input.breath * _Radiance, 1);
            }
            ENDHLSL
        }
    }
}

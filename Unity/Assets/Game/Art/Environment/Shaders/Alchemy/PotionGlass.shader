Shader "Tohannic/Props/Potion Glass"
{
    Properties { _BaseColor ("Tint", Color) = (.36,.49,.43,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent"
               "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back
            ZWrite Off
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
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normalOS);
                output.local = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                half3 normal = normalize(input.normal);
                half edge = pow(1 - saturate(dot(view, normal)), 3.2h);
                half highlight = pow(saturate(dot(normal, normalize(
                    view + half3(.44h, .70h, .32h)))), 18.0h);
                half grain = sin(input.local.y * 241.0 + input.local.x * 91.0)
                    * sin(input.local.z * 189.0 + input.local.y * 158.0);
                half3 reflected = lerp(_BaseColor.rgb * .34h,
                    half3(.74h, .69h, .57h), highlight * .56h + edge * .40h);
                return half4(reflected, .095h + edge * .62h
                    + highlight * .33h + abs(grain) * .045h);
            }
            ENDHLSL
        }
    }
}

Shader "Tohannic/GUI/Turning Vellum"
{
    Properties
    {
        _Paper ("Parchment fibers", 2D) = "white" {}
        _PaperColor ("Parchment tint", Color) = (.70,.56,.37,1)
        _Front ("Outgoing ink and relief", 2D) = "black" {}
        _Back ("Incoming ink and relief", 2D) = "black" {}
        _Reverse ("Reverse direction", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Paper); SAMPLER(sampler_Paper);
            TEXTURE2D(_Front); SAMPLER(sampler_Front);
            TEXTURE2D(_Back); SAMPLER(sampler_Back);
            CBUFFER_START(UnityPerMaterial)
            half4 _PaperColor;
            float _Reverse;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                bool frontFace = IS_FRONT_VFACE(facing, true, false);
                bool outgoing = frontFace != (_Reverse > .5);
                float2 inkUV = i.uv;
                if (outgoing == (_Reverse > .5)) inkUV.x = 1 - inkUV.x;
                half4 ink = outgoing ? SAMPLE_TEXTURE2D(_Front,sampler_Front,inkUV) : SAMPLE_TEXTURE2D(_Back,sampler_Back,inkUV);
                half3 normalWS = normalize(i.normalWS) * (frontFace ? 1 : -1);
                half3 illumination = max(SampleSH(normalWS), .19);
                Light main = GetMainLight();
                illumination += main.color * saturate(dot(normalWS,main.direction)) * main.distanceAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint j=0; j<count; j++)
                {
                    Light light = GetAdditionalLight(j,i.positionWS);
                    illumination += light.color * saturate(dot(normalWS,light.direction)) * light.distanceAttenuation;
                }
                #endif
                half3 paper = SAMPLE_TEXTURE2D(_Paper,sampler_Paper,i.uv).rgb * _PaperColor.rgb;
                paper *= max(illumination,.26);
                paper += half3(.06,.045,.025);
                half3 shade = clamp(.83 + illumination*.17,.83,1.14);
                return half4((paper * (1-ink.a) + ink.rgb) * shade, 1);
            }
            ENDHLSL
        }
    }
}

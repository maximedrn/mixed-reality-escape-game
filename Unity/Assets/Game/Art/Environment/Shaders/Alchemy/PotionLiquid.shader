Shader "Tohannic/Props/Potion Liquid"
{
    Properties
    {
        _BaseColor ("Pigment", Color) = (.31,.14,.065,1)
        _LiquidPlane ("Surface plane", Vector) = (0,1,0,0)
        _Style ("Part", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque"
               "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _LiquidPlane;
            half _Style;
            float4x4 _CavityFrame;
            float4 _CavityProfile[16];
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Shadow and color use the same boundary. An empty half bottle
        // does not cast the silhouette of a full one.
        void ClipLiquid(float3 positionWS)
        {
            if (_Style < .5h)
                clip(_LiquidPlane.w - dot(positionWS, _LiquidPlane.xyz));

            if (_Style > .5h && _Style < 1.5h)
            {
                float3 p = mul(_CavityFrame, float4(positionWS, 1)).xyz;
                clip(min(p.y - _CavityProfile[0].x,
                    _CavityProfile[15].x - p.y));
                float radius = _CavityProfile[15].y;
                [unroll]
                for (int i = 1; i < 16; ++i)
                {
                    float4 a = _CavityProfile[i - 1];
                    float4 b = _CavityProfile[i];
                    if (p.y >= a.x && p.y <= b.x)
                        radius = lerp(a.y, b.y, saturate((p.y-a.x)/(b.x-a.x)));
                }
                clip(radius * radius - dot(p.xz, p.xz));
            }
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 vertexLighting : TEXCOORD3;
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
                output.uv = input.uv;
                output.vertexLighting = half4(
                    VertexLighting(output.world, output.normal),
                    ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half3 WetLight(Light light, half3 n, half3 v, half3 pigment)
            {
                half diffuse = saturate(dot(n, light.direction));
                half3 halfway = SafeNormalize(light.direction + v);
                half gloss = pow(saturate(dot(n, halfway)), 68.0h);
                return light.color * light.distanceAttenuation
                    * light.shadowAttenuation
                    * (pigment * diffuse * .74h + gloss * .51h);
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC)
                : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipLiquid(input.world);
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                half3 normal = normalize(input.normal)
                    * IS_FRONT_VFACE(face, 1.0h, -1.0h);
                if (_Style > .5h)
                {
                    float2 ripple = float2(
                        sin(input.world.x * 91 + _Time.y * 1.7),
                        cos(input.world.z * 78 - _Time.y * 1.3));
                    normal = normalize(normal + half3(ripple.x, 0, ripple.y) * .034h);
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.world));
                #endif
                half depth = _Style > 1.5h ? .18h : saturate((_LiquidPlane.w
                    - dot(input.world, _LiquidPlane.xyz)) * 27.0h);
                half3 dye = max(.025h, _BaseColor.rgb);
                half3 pigment = lerp(sqrt(dye) * .82h, dye * .53h, depth);
                half fresnel = .035h + .48h * pow(
                    1 - saturate(dot(normal, view)), 4.0h);
                half3 env = GlossyEnvironmentReflection(
                    reflect(-view, normal), .16h, 1.0h);
                // The wet pool remains readable inside the dark iron bowl.
                half ambient = _Style > 2.5h ? .24h : .12h;
                half3 color = pigment * (SampleSH(normal) * .63h + ambient)
                    + env * fresnel + input.vertexLighting.xyz * pigment;
                color += WetLight(GetMainLight(shadowCoord), normal, view, pigment);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.world;
                inputData.normalizedScreenSpaceUV =
                    GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = min(GetAdditionalLightsCount(), 4u);
                LIGHT_LOOP_BEGIN(lightCount)
                    Light local = GetAdditionalLight(lightIndex, input.world,
                        half4(1, 1, 1, 1));
                    color += WetLight(local, normal, view, pigment);
                LIGHT_LOOP_END
                #endif

                return half4(MixFog(color, input.vertexLighting.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ShadowVaryings ShadowVert(Attributes input)
            {
                ShadowVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - output.world);
                #else
                float3 direction = _LightDirection;
                #endif
                float3 biased = ApplyShadowBias(output.world, normal, direction);
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(biased));
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipLiquid(input.world);
                return 0;
            }
            ENDHLSL
        }
    }
}

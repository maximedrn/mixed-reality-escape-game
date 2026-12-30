Shader "Hidden/Tohannic/RoomLightFog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Light-aware room fog"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"

            float4 _RoomFogColor;
            float4 _RoomFogParameters;
            int _RoomFogLightCount;
            float _RoomFogEyeLight;
            float4 _RoomFogLightPositions[4];
            float4 _RoomFogLightColors[4];
            float4 _RoomFogLightDirections[4];

            float LightInfluence(float3 offset, float distanceSquared, float inverseRadiusSquared, float4 direction)
            {
                float falloff = saturate(1.0 - distanceSquared * inverseRadiusSquared);
                // A light outside its influence radius contributes exactly zero.
                // Skip cone evaluation for the majority of distant fragments.
                UNITY_BRANCH if (falloff <= 0.0)
                    return 0.0;
                // Point lights illuminate in every direction; spotlights retain their actual cone.
                float cone = 1.0;
                if (direction.w >= 0.0)
                {
                    float alignment = dot(offset, direction.xyz) * rsqrt(max(distanceSquared, 0.0001));
                    cone = saturate((alignment - direction.w) / max(0.12, 1.0 - direction.w));
                }
                return falloff * falloff * cone;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Read exactly the depth texel belonging to the pixel being composited.
                // Blit's texcoord already includes RTHandle scaling and is unsuitable
                // for this calculation (it shifts the silhouettes when renderScale != 1).
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float rawDepth = LoadSceneDepth(uint2(input.positionCS.xy));
                #if defined(SUPPORTS_FOVEATED_RENDERING_NON_UNIFORM_RASTER)
                UNITY_BRANCH if (_FOVEATED_RENDERING_NON_UNIFORM_RASTER)
                    uv = RemapFoveatedRenderingNonUniformToLinear(uv);
                #endif
                #if UNITY_REVERSED_Z
                    if (rawDepth <= 0.00001)
                        return 0;
                    float depth = rawDepth;
                #else
                    if (rawDepth >= 0.99999)
                        return 0;
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                #endif

                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 cameraPosition = GetCameraPositionWS();
                float3 ray = world - cameraPosition;
                float distance = length(ray);
                float3 direction = ray / max(distance, 0.0001);

                float surfaceLight = 0.0;
                float3 scattering = 0.0;
                [loop]
                for (int i = 0; i < min(_RoomFogLightCount, 4); i++)
                {
                    float4 source = _RoomFogLightPositions[i];
                    float3 toLight = source.xyz - cameraPosition;
                    float closest = clamp(dot(toLight, direction), 0.0, distance);
                    float3 air = direction * closest - toLight;
                    float airDistanceSquared = dot(air, air);
                    // If the ray segment misses the light's sphere, neither its
                    // nearest point nor the visible surface can receive light.
                    UNITY_BRANCH if (airDistanceSquared * source.w >= 1.0)
                        continue;

                    float4 color = _RoomFogLightColors[i];
                    float4 cone = _RoomFogLightDirections[i];
                    float3 fromLight = ray - toLight;
                    float surfaceDistanceSquared = dot(fromLight, fromLight);
                    surfaceLight = max(surfaceLight, color.w * LightInfluence(fromLight, surfaceDistanceSquared, source.w, cone));

                    // Integrate an inexpensive local scattering halo at the ray's nearest approach.
                    float halo = LightInfluence(air, airDistanceSquared, source.w, cone) * color.w;
                    half falloff = rcp(1.0h + (half)closest * 0.85h);
                    scattering += color.rgb * halo * falloff * falloff;
                }

                float opticalDepth = _RoomFogParameters.x * max(0.0, distance - _RoomFogParameters.y);
                float darkTransmission = exp(-opticalDepth / (1.0 + 1.6 * _RoomFogEyeLight));
                // An illuminated wall or torch remains recognizable through otherwise dense mist.
                float lightTransmission = surfaceLight * exp(-distance * _RoomFogParameters.z) * 0.92;
                float transmission = saturate(max(darkTransmission, lightTransmission));
                float3 fogColor = _RoomFogColor.rgb + min(scattering * _RoomFogParameters.w, 0.065);
                return half4(fogColor, 1.0 - transmission);
            }
            ENDHLSL
        }
    }
}

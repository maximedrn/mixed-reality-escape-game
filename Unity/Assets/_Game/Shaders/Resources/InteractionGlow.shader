Shader "Tohannic/InteractionGlow"
{
    Properties
    {
        [HideInInspector] _GlowMaskId ("Mask ID", Float) = 0
        [HideInInspector] _GlowStyle ("Thickness, Intensity, Halo Radius, Halo Intensity", Vector) = (1.4, 0.78, 5.2, 0.9)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _GlowMaskId;
            float4 _GlowStyle;
            float4 _GlowPalette[8];
        CBUFFER_END

        struct MaskAttributes
        {
            float4 positionOS : POSITION;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct MaskVaryings
        {
            float4 positionCS : SV_POSITION;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        MaskVaryings MaskVertex(MaskAttributes input)
        {
            MaskVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            return output;
        }

        float EyeDepth(float depth)
        {
            return IsPerspectiveProjection() ? LinearEyeDepth(depth, _ZBufferParams) : LinearDepthToEyeDepth(depth);
        }

        float DepthTolerance(float depth)
        {
            return max(0.002, depth * 0.0005);
        }

        half EncodeSilhouette(MaskVaryings input, float id)
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float background = EyeDepth(LoadSceneDepth(uint2(input.positionCS.xy)));
            float surface = EyeDepth(input.positionCS.z);
            clip(background + DepthTolerance(background) - surface);
            return id / 255.0;
        }

        half GlobalMask(MaskVaryings input) : SV_Target { return EncodeSilhouette(input, _GlowMaskId); }
        half LocalMask(MaskVaryings input) : SV_Target { return EncodeSilhouette(input, _GlowMaskId + 8.0); }
        ENDHLSL

        Pass
        {
            Name "Global Silhouette"
            Tags { "LightMode" = "ItemSilhouette" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MaskVertex
            #pragma fragment GlobalMask
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "Local Silhouette"
            Tags { "LightMode" = "ItemLocalSilhouette" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MaskVertex
            #pragma fragment LocalMask
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "ItemOutline" }
            Blend One One
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Outline
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            static const int2 Directions[8] =
            {
                int2(1, 0), int2(-1, 0), int2(0, 1), int2(0, -1),
                int2(1, 1), int2(-1, 1), int2(1, -1), int2(-1, -1)
            };

            uint MaskId(int2 pixel)
            {
                return (uint)round(LOAD_TEXTURE2D_X(_BlitTexture, pixel).r * 255.0);
            }

            void Accumulate(
                int2 pixel, int2 offset, int2 limit, bool onItem,
                inout float depth, inout float strength, inout uint colorId
            )
            {
                int2 samplePixel = pixel + offset;
                if (any(samplePixel < 0) || any(samplePixel >= limit))
                    return;

                uint sampleId = MaskId(samplePixel);
                if (sampleId == 0 || (onItem && sampleId < 8))
                    return;

                float distance = length(float2(offset));
                float core = saturate(_GlowStyle.x + 0.5 - distance) * _GlowStyle.y;
                float halo = saturate(1.0 - distance / _GlowStyle.z);
                float weight = core + _GlowStyle.w * halo * halo;
                if (weight <= strength)
                    return;

                if (depth < 0.0)
                    depth = EyeDepth(LoadSceneDepth(uint2(pixel)));

                float surface = EyeDepth(LoadSceneDepth(uint2(samplePixel)));
                float tolerance = DepthTolerance(surface);
                // Only local outlines can border another highlighted surface, and only if in front of it.
                if (onItem ? depth <= surface + tolerance : depth + tolerance < surface)
                    return;

                strength = weight;
                colorId = sampleId & 7;
            }

            half4 Outline(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 pixel = int2(input.positionCS.xy);
                uint center = MaskId(pixel);
                if (center >= 8)
                    return 0;

                bool onItem = center != 0;
                float depth = -1.0;
                float strength = 0.0;
                uint colorId = 0;
                int2 limit = int2(GetScaledScreenParams().xy);
                int nearRadius = max(1, (int)round(_GlowStyle.x));
                int haloRadius = max(nearRadius + 1, (int)round((_GlowStyle.x + _GlowStyle.z) * 0.5));

                [unroll] for (int i = 0; i < 8; i++)
                    Accumulate(pixel, Directions[i] * nearRadius, limit, onItem, depth, strength, colorId);

                // A farther ring is only needed beyond the sharp stroke.
                if (strength == 0.0)
                {
                    [unroll] for (int j = 0; j < 8; j++)
                        Accumulate(pixel, Directions[j] * haloRadius, limit, onItem, depth, strength, colorId);
                }

                return half4(_GlowPalette[colorId].rgb * strength, 0.0);
            }
            ENDHLSL
        }
    }
}

Shader "Tohannic/Props/Leather Binding"
{
    Properties
    {
        _BaseMap ("Original leather atlas", 2D) = "white" {}
        _BumpMap ("Original leather grain", 2D) = "bump" {}
        _LeatherPores ("Shared leather pore height (alpha)", 2D) = "gray" {}
        _Pigment ("Leather pigment", Color) = (.35,.24,.14,1)
        _Dye ("Playable dye", Range(0,1)) = 0
        _BindingFrame ("Spine origin and inverse size", Vector) =
            (.14356,3.4828,.12056,4.6965)
        _Bounce ("Shelf bounce", Range(0,1)) = .55
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"
               "Queue"="Geometry" }

        Pass
        {
            Name "Leather"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_LeatherPores);
            SAMPLER(sampler_LeatherPores);
            CBUFFER_START(UnityPerMaterial)
                float4 _Pigment;
                float4 _BindingFrame;
                float _Dye;
                float _Bounce;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                half3 vertexLight : TEXCOORD3;
                half4 tangent : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normalOS);
                output.tangent = half4(
                    TransformObjectToWorldDir(input.tangentOS.xyz),
                    input.tangentOS.w * GetOddNegativeScale());
                float height = (_BindingFrame.x - input.positionOS.z)
                    * _BindingFrame.y;
                float fromSpine = (_BindingFrame.z - input.positionOS.x)
                    * _BindingFrame.w;
                output.uv = float4(input.uv, height, fromSpine);
                output.vertexLight = VertexLighting(output.world, output.normal);
                return output;
            }

            half3 LeatherLight(Light light, half3 normal, half3 view)
            {
                half facing = saturate(dot(normal, light.direction));
                half3 halfAngle = SafeNormalize(light.direction + view);
                half sheen = saturate(dot(normal, halfAngle));
                sheen *= sheen;
                sheen *= sheen;
                const half matteSheen = .16;
                return light.color * facing * (1 + matteSheen * sheen * sheen)
                    * light.distanceAttenuation * light.shadowAttenuation;
            }

            half3 PoreNormal(float3 world, half3 normal, half pores)
            {
                // A surface gradient gives the pore map a physical scale and
                // uses the same sample for normal relief and color variation.
                const float reliefMetres = .00055;
                float3 across = ddx(world);
                float3 up = ddy(world);
                float3 tangentX = cross(up, normal);
                float3 tangentY = cross(normal, across);
                float area = dot(across, tangentX);
                float3 slope = (ddx(pores) * tangentX + ddy(pores) * tangentY)
                    * (reliefMetres * sign(area) / max(abs(area), 1e-8));
                return normalize(normal - clamp(slope, -.8, .8));
            }

            half BindingBands(float height)
            {
                const float lowerBand = .23;
                const float upperBand = .77;
                const float halfWidth = .025;
                float edge = clamp(.75 * fwidth(height), .002, .018);
                float distanceToBand =
                    min(abs(height - lowerBand), abs(height - upperBand));
                return 1 - smoothstep(
                    halfWidth - edge, halfWidth + edge, distanceToBand);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normal);
                if (abs(input.tangent.w) > .5 &&
                    dot(input.tangent.xyz, input.tangent.xyz) > .01)
                {
                    half3 detail = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap,
                        input.uv.xy).xyz * 2 - 1;
                    half3 tangent = normalize(input.tangent.xyz);
                    half3 side = cross(normal, tangent) * input.tangent.w;
                    normal = normalize(normal + .68 *
                        (detail.x * tangent + detail.y * side));
                }
                const float poreRepeat = 10.4;
                float2 poreUv = input.uv.xy * poreRepeat
                    + (_Pigment.rg * float2(.45, .73));
                half pores = SAMPLE_TEXTURE2D(_LeatherPores,
                    sampler_LeatherPores, poreUv).a;
                normal = PoreNormal(input.world, normal, pores);
                half3 view = SafeNormalize(GetWorldSpaceViewDir(input.world));
                half3 lighting = max(SampleSH(normal), _Bounce)
                    + input.vertexLight
                    + LeatherLight(GetMainLight(), normal, view);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint index = 0u; index < count; index++)
                {
                    Light light = GetAdditionalLight(index, input.world);
                    lighting += LeatherLight(light, normal, view);
                }
                #endif

                half3 grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap,
                    input.uv.xy).rgb;
                half3 charcoal = grain * half3(.23, .20, .17) * lighting;
                // Use the grain as a value map so its brown pigment does not
                // muddy the dye. Preserve shading in warm candlelight.
                const half3 luma = half3(.2126, .7152, .0722);
                half wear = saturate(.55 + 1.35 * dot(grain, luma));
                half shade = .64 + .36 * saturate(dot(lighting, luma));
                half3 dyed = _Pigment.rgb * wear * shade;
                half apron = 1 - smoothstep(.34, .39, input.uv.w);
                const half dyeStrength = .66;
                const half wornEdge = .003;
                float height = input.uv.z + (pores - .5) * wornEdge;
                half band = BindingBands(height) * apron * _Dye * dyeStrength;
                half hide = .80 + .36 * smoothstep(.08, .74, pores);
                return half4(lerp(charcoal, dyed, band) * hide, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}

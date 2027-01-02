Shader "Tohannic/GUI/PlayerBlood"
{
    Properties
    {
        _BloodFilm ("Blood film RGBA", 2D) = "black" {}
        _BloodOpacity ("Blood opacity", Range(0, 1)) = .84
        _BloodCoverage ("Blood peripheral coverage", Range(0, 1)) = .66
        _BloodPulse ("Heartbeat opacity modulation", Range(0, 1)) = 0
        _SceneSaturation ("Critical saturation", Range(0, 2)) = 0
        _SceneExposure ("Critical exposure", Range(0, 1)) = .72
        _Vignette ("Critical vignette", Range(0, 1)) = .58
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D(_BloodFilm);

        CBUFFER_START(UnityPerMaterial)
            half _BloodOpacity;
            half _BloodCoverage;
            half _BloodPulse;
            half _SceneSaturation;
            half _SceneExposure;
            half _Vignette;
        CBUFFER_END

        struct InjuryVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 sourceUv : TEXCOORD0;
            float2 tangentView : TEXCOORD1;
            float2 centerAngle : TEXCOORD2;
            float4 eyeExtents : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        InjuryVaryings VertInjury(Attributes input)
        {
            InjuryVaryings output = (InjuryVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

            output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
            float2 uv = GetFullScreenTriangleTexCoord(input.vertexID);
            output.sourceUv = DYNAMIC_SCALING_APPLY_SCALEBIAS(uv);

            // Headset eyes have off-axis projections. Measure each side from
            // the center of that eye to its actual viewport limit.
            const float epsilon = .0001;
            float2 opticalOffset = float2(
                UNITY_MATRIX_P._m02, UNITY_MATRIX_P._m12);
            float2 halfTangent = rcp(max(abs(float2(
                UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11)), epsilon));
            output.centerAngle = atan(opticalOffset * halfTangent);
            output.eyeExtents = float4(
                output.centerAngle - atan((opticalOffset - 1) * halfTangent),
                atan((opticalOffset + 1) * halfTangent) - output.centerAngle);
            output.tangentView =
                (output.positionCS.xy + opticalOffset) * halfTangent;
            if (unity_OrthoParams.w > .5)
                output.tangentView = output.positionCS.xy;
            return output;
        }

        float2 AngularPosition(InjuryVaryings input)
        {
            if (unity_OrthoParams.w > .5)
                return input.tangentView;

            float2 angle = atan(input.tangentView) - input.centerAngle;
            float2 extent = lerp(input.eyeExtents.xy, input.eyeExtents.zw,
                step(0, angle));
            return clamp(angle / max(extent, .0001), -1, 1);
        }

        half4 BloodFilm(float2 angular)
        {
            // Pull in the outer pattern while keeping the center and rim fixed.
            float2 spread = angular * (1 - saturate(abs(angular)));
            float2 uv = (angular + _BloodCoverage * spread) * .5 + .5;
            half4 blood = SAMPLE_TEXTURE2D(_BloodFilm, sampler_LinearClamp, uv);
            blood.gb = min(blood.gb, blood.r);
            blood.a = saturate(blood.a * _BloodOpacity * (1 + _BloodPulse));
            return blood;
        }

        half4 FragBlood(InjuryVaryings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half4 scene = SAMPLE_TEXTURE2D_X(
                _BlitTexture, sampler_LinearClamp, input.sourceUv);
            half4 blood = BloodFilm(AngularPosition(input));
            return half4(lerp(scene.rgb, blood.rgb, blood.a),
                scene.a + (1 - scene.a) * blood.a);
        }

        half4 FragCritical(InjuryVaryings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half4 scene = SAMPLE_TEXTURE2D_X(
                _BlitTexture, sampler_LinearClamp, input.sourceUv);
            float2 angular = AngularPosition(input);
            half shade = 1 - _Vignette * smoothstep(.49, 1.32, length(angular));
            half luminance = Luminance(scene.rgb);
            half3 graded = lerp(luminance.xxx, scene.rgb,
                _SceneSaturation) * (_SceneExposure * shade);
            half4 blood = BloodFilm(angular);
            blood.rgb *= lerp(1, _SceneExposure, .45);
            half opacity = scene.a + (1 - scene.a) * blood.a;
            return half4(lerp(graded, blood.rgb, blood.a), opacity);
        }
        ENDHLSL

        Pass
        {
            Name "Peripheral blood"
            Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertInjury
            #pragma fragment FragBlood
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "Critical injury"
            Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertInjury
            #pragma fragment FragCritical
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}

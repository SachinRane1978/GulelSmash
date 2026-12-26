Shader "Custom/ShadowCatcher"
{
    Properties
    {
        _ShadowColor("Shadow Color", Color) = (0.08, 0.04, 0.02, 1)
        _ShadowStrength("Shadow Strength", Range(0,1)) = 0.5
        [Toggle] _DebugAttenuation("Debug: show raw shadow attenuation", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ShadowCatcher"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            ZTest LEqual
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Same shadow keyword groups URP's own Lit shader declares (Unity 6 / URP 17):
            // each line is a set of MUTUALLY EXCLUSIVE states, not independent toggles.
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile_fragment _ SHADOWS_SHADOWMASK

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadowColor;
                half _ShadowStrength;
                float _DebugAttenuation;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Per-pixel shadow coordinate from world position, exactly like Lit does
                // when it can't use a vertex-interpolated shadow coord.
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);

                // GetMainLight(shadowCoord) is the same call URP's Lit shader uses -
                // it folds in cascades, screen-space shadows, soft shadows and shadowmask
                // mixing correctly, instead of us hand-picking the pieces ourselves.
                Light mainLight = GetMainLight(shadowCoord);
                half shadowAttenuation = mainLight.shadowAttenuation;

                if (_DebugAttenuation > 0.5)
                {
                    // Red channel = raw shadow-space depth (shadowCoord.z), BEFORE any
                    // texture sampling. In range in and around the table/gulel it should
                    // sit somewhere inside (0,1) and visibly change across the ground.
                    // If red is a flat 0 or flat 1 everywhere, the shadow COORDINATE is
                    // wrong (positionWS/matrix problem). If red varies correctly but
                    // green (the real attenuation) stays white, the problem is in the
                    // texture SAMPLING step instead.
                    half rawDepth = saturate(shadowCoord.z);
                    return half4(rawDepth, shadowAttenuation, 0.0, 1.0);
                }

                half shadowAmount = saturate(1.0 - shadowAttenuation);
                half alpha = shadowAmount * _ShadowStrength;
                return half4(_ShadowColor.rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

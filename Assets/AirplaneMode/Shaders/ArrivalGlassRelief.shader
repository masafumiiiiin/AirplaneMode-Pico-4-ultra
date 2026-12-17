Shader "AirplaneMode/Arrival Glass Relief"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (Canvas)", 2D) = "white" {}
        [NoScaleOffset] _AlphaMap ("Alpha mask (red channel)", 2D) = "white" {}
        _AlphaMaskStrength ("Alpha mask strength / 遮罩强度", Range(0,2)) = 1
        [Normal][NoScaleOffset] _NormalMap ("Tangent-space normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Opacity ("Glass opacity / 整体透明度", Range(0,1)) = 0.72
        _NormalStrength ("Normal strength / 法线强度", Range(0,3)) = 1.15
        _ReliefOffset ("View-dependent image shift", Range(0,0.04)) = 0.014
        _HighlightColor ("Glass highlight", Color) = (0.72,0.9,1,1)
        _HighlightStrength ("Highlight strength", Range(0,2)) = 0.7
        _Smoothness ("Highlight sharpness", Range(0,1)) = 0.64
        _Fresnel ("Grazing reflection", Range(0,1)) = 0.28

        [HideInInspector] _StencilComp ("Stencil comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil write mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil read mask", Float) = 255
        [HideInInspector] _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use alpha clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline" "Queue"="Transparent"
            "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False"
        }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "GlassRelief"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_AlphaMap); SAMPLER(sampler_AlphaMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _HighlightColor;
                half _Opacity, _AlphaMaskStrength, _NormalStrength, _ReliefOffset, _HighlightStrength, _Smoothness, _Fresnel;
            CBUFFER_END
            float4 _ClipRect;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 rectPosition : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.rectPosition = input.positionOS.xy;
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Build the surface basis from positions and UVs so Canvas Images need no mesh tangents.
                float3 dx = ddx(input.positionWS);
                float3 dy = ddy(input.positionWS);
                float2 du = ddx(input.uv);
                float2 dv = ddy(input.uv);
                float orientation = du.x * dv.y >= du.y * dv.x ? 1 : -1;
                float3 tangent = SafeNormalize((dx * dv.y - dy * du.y) * orientation);
                float3 bitangent = SafeNormalize((dy * du.x - dx * dv.x) * orientation);
                float3 faceNormal = SafeNormalize(cross(tangent, bitangent));
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 view = float3(dot(viewWS, tangent), dot(viewWS, bitangent), abs(dot(viewWS, faceNormal)));

                half3 normal = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv), _NormalStrength);
                normal = normalize(normal);
                float bend = 1 - saturate(normal.z);
                float2 shift = clamp(view.xy / max(.35, view.z), -1, 1) * (_ReliefOffset * bend);
                if (_ReliefOffset > 0)
                    normal = normalize(UnpackNormalScale(
                        SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, saturate(input.uv + shift)), _NormalStrength));
                half alpha = saturate(SAMPLE_TEXTURE2D(_AlphaMap, sampler_AlphaMap, input.uv).r * _AlphaMaskStrength);
                alpha *= _Opacity * input.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                    float2 inside = step(_ClipRect.xy, input.rectPosition) * step(input.rectPosition, _ClipRect.zw);
                    alpha *= inside.x * inside.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(alpha - .001);
                #endif

                half3 light = normalize(half3(-.42,.56,.71));
                half surfaceLight = lerp(.62, 1.10, saturate(dot(normal, light)));
                half specular = pow(saturate(dot(normal, SafeNormalize(light + view))), lerp(12, 96, _Smoothness));
                half grazing = pow(1 - saturate(dot(normal, view)), 4) * _Fresnel;
                half3 tint = input.color.rgb * surfaceLight;
                half3 reflection = _HighlightColor.rgb * (specular * _HighlightStrength + grazing);
                return half4((tint + reflection) * alpha, alpha);
            }
            ENDHLSL
        }
    }
}

Shader "AirplaneMode/Ticket Stub Dissolve"
{
    Properties
    {
        _BaseMap("Ticket front", 2D) = "white" {}
        _BackMap("Ticket back", 2D) = "white" {}
        _HasBackMap("Has back", Float) = 0
        _AlphaMask("Coupon alpha mask", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Opacity("Opacity", Range(0,1)) = 1
        _DissolveAmount("Dissolve", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "TicketStub"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BackMap); SAMPLER(sampler_BackMap);
            TEXTURE2D(_AlphaMask); SAMPLER(sampler_AlphaMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Opacity;
                float _DissolveAmount;
                float _HasBackMap;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float2 couponUv:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float2 couponUv:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=TRANSFORM_TEX(input.uv,_BaseMap);
                output.couponUv=input.couponUv;
                return output;
            }
            half4 Frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float noise=frac(sin(dot(floor(input.uv*220.0),float2(12.9898,78.233)))*43758.5453);
                clip(noise-_DissolveAmount);
                bool back = IS_FRONT_VFACE(facing, false, true) && _HasBackMap > .5;
                half4 color = back
                    ? SAMPLE_TEXTURE2D(_BackMap, sampler_BackMap, float2(1 - input.uv.x, input.uv.y))
                    : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                color *= _BaseColor;
                color.a*=SAMPLE_TEXTURE2D(_AlphaMask,sampler_AlphaMask,input.couponUv).r*_Opacity;
                return color;
            }
            ENDHLSL
        }
    }
}

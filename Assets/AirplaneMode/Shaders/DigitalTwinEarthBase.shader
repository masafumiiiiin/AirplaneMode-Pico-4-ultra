Shader "AirplaneMode/DigitalTwinEarthBase"
{
    Properties
    {
        _EarthTex ("Original Blue Marble texture", 2D) = "white" {}
        _Brightness ("Texture brightness", Range(0,2)) = 0.65
        _Opacity ("Texture opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            TEXTURE2D(_EarthTex); SAMPLER(sampler_EarthTex);
            CBUFFER_START(UnityPerMaterial)
                float _Brightness, _Opacity;
            CBUFFER_END
            // Unity's built-in sphere maps geographic zero longitude to U=.25.
            // The Blue Marble map has Greenwich at U=.5.
            V vert(A i) { V o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.uv=frac(i.uv+float2(.25,0)); return o; }
            half4 frag(V i):SV_Target
            {
                half3 color=SAMPLE_TEXTURE2D(_EarthTex,sampler_EarthTex,i.uv).rgb;
                return half4(color*_Brightness,_Opacity);
            }
            ENDHLSL
        }
    }
}

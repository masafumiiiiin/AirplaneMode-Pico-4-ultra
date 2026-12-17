Shader "AirplaneMode/RoundedRouteMap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Earth", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _UvRect ("Texture crop", Vector) = (0,0,1,1)
        _Radius ("Corner radius", Range(0,0.5)) = 0.08
        _Aspect ("Width / height", Float) = 2.2
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _UvRect;
                float _Radius, _Aspect;
            CBUFFER_END
            V vert(A v) { V o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.color=v.color*_Color; o.uv=v.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float2 uv=(i.uv-_UvRect.xy)/max(_UvRect.zw,0.00001);
                float aspect=max(_Aspect,0.001);
                float2 p=(uv-.5)*float2(aspect,1);
                float2 halfSize=float2(aspect*.5,.5);
                float radius=min(saturate(_Radius),min(halfSize.x,halfSize.y));
                float2 q=abs(p)-halfSize+radius;
                float d=length(max(q,0))+min(max(q.x,q.y),0)-radius;
                float mask=1-smoothstep(-fwidth(d),fwidth(d),d);
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                return half4(tex.rgb*i.color.rgb,tex.a*i.color.a*mask);
            }
            ENDHLSL
        }
    }
}

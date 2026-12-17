Shader "AirplaneMode/FlightProgressRing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TrackColor ("Track", Color) = (0.20,0.35,0.50,0.52)
        _TrackOutlineColor ("Track outline / 底环描边颜色", Color) = (0.42,0.67,0.84,0.66)
        _TrackOutlineWidth ("Track outline width / 底环描边宽度", Range(0,0.03)) = 0.006
        _ProgressColor ("Flight cyan", Color) = (0.30,0.86,1.0,1)
        _GradientEndColor ("Progress gradient end / 进度渐变终点", Color) = (0.90,0.98,1.0,1)
        _GradientPower ("Progress gradient curve / 渐变曲线", Range(0.1,4)) = 1
        _GlowColor ("Outer glow", Color) = (0.12,0.64,1.0,0.34)
        _Progress ("Focus progress", Range(0,1)) = 0
        _Radius ("Ring radius", Range(0.2,0.5)) = 0.40
        _Thickness ("Ring thickness", Range(0.02,0.15)) = 0.055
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
            Name "FlightProgress"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _TrackColor, _TrackOutlineColor, _ProgressColor, _GradientEndColor, _GlowColor;
                float _Progress, _Radius, _Thickness, _TrackOutlineWidth, _GradientPower;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv; o.color=v.color*_Color;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.uv-.5;
                float r=length(p);
                float d=abs(r-_Radius);
                float aa=max(fwidth(r),.002);
                float ring=1-smoothstep(_Thickness*.5-aa,_Thickness*.5+aa,d);
                float outlineDistance=abs(d-_Thickness*.5);
                float outline=1-smoothstep(_TrackOutlineWidth*.5-aa,_TrackOutlineWidth*.5+aa,outlineDistance);
                float glow=(1-smoothstep(_Thickness*.5,_Thickness*2.7,d))*0.36;
                float angle=atan2(p.x,p.y);
                float phase=frac(angle/6.2831853+1.0);
                float active=1-smoothstep(_Progress-.008,_Progress+.008,phase);
                active*=step(.001,_Progress);
                float headAngle=_Progress*6.2831853;
                float2 headPoint=float2(sin(headAngle),cos(headAngle))*_Radius;
                float headDistance=length(p-headPoint);
                float headCap=(1-smoothstep(_Thickness*.5-aa,_Thickness*.5+aa,headDistance)) *
                    step(.001,_Progress)*(1-step(.999,_Progress));
                float progressShape=max(ring*active,headCap);
                float gradientT=pow(saturate(phase/max(_Progress,.001)),_GradientPower);
                half4 gradient=lerp(_ProgressColor,_GradientEndColor,gradientT);
                gradient=lerp(gradient,_GradientEndColor,headCap);
                half3 trackRgb=lerp(_TrackColor.rgb,_TrackOutlineColor.rgb,outline*_TrackOutlineColor.a);
                half trackAlpha=max(ring*_TrackColor.a,outline*_TrackOutlineColor.a);
                half alpha=(lerp(trackAlpha,gradient.a,progressShape)+glow*_GlowColor.a*active)*i.color.a;
                half3 rgb=lerp(trackRgb,gradient.rgb,progressShape);
                rgb=lerp(rgb,_GlowColor.rgb,glow*active*_GlowColor.a);
                return half4(rgb,alpha);
            }
            ENDHLSL
        }
    }
}

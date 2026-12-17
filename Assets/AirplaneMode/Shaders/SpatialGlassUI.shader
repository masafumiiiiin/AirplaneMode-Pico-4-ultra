Shader "AirplaneMode/SpatialGlassUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BaseColor ("Deep sea blue", Color) = (0.063,0.141,0.220,0.88)
        _EdgeColor ("Aviation cyan", Color) = (0.654,0.847,0.914,0.88)
        _AccentColor ("Route gold", Color) = (0.847,0.675,0.396,1)
        _Aspect ("Width / height", Float) = 1
        _RadiusTL ("Top left radius", Range(0,0.5)) = 0.15
        _RadiusTR ("Top right radius", Range(0,0.5)) = 0.15
        _RadiusBR ("Bottom right radius", Range(0,0.5)) = 0.15
        _RadiusBL ("Bottom left radius", Range(0,0.5)) = 0.15
        _EdgeWidth ("Edge width", Range(0,0.06)) = 0.008
        _Opacity ("Panel opacity", Range(0,1)) = 0.9
        _FrostNoise ("Frost grain", Range(0,0.08)) = 0
        _FlowStrength ("Border flow", Range(0,2)) = 0
        _FlowSpeed ("Border flow speed", Range(0,4)) = 0.5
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
            Name "SpatialGlass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _BaseColor, _EdgeColor, _AccentColor;
                float _Aspect, _RadiusTL, _RadiusTR, _RadiusBR, _RadiusBL, _EdgeWidth, _Opacity;
                float _FrostNoise, _FlowStrength, _FlowSpeed;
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
                float2 p=(i.uv-.5)*float2(max(_Aspect,.01),1);
                float r = p.y>=0 ? (p.x<0 ? _RadiusTL:_RadiusTR) : (p.x<0 ? _RadiusBL:_RadiusBR);
                r = min(r,.499);
                float2 b=float2(max(_Aspect,.01)*.5,.5)-r;
                float2 q=abs(p)-b;
                float d=length(max(q,0))+min(max(q.x,q.y),0)-r;
                float aa=max(fwidth(d),.0015);
                float body=1-smoothstep(-aa,aa,d);
                float border=body*smoothstep(-_EdgeWidth-aa,-_EdgeWidth+aa,d);
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                half3 baseRGB=_BaseColor.rgb + (i.uv.y-.5)*half3(.012,.031,.049);
                baseRGB=lerp(baseRGB,_AccentColor.rgb,0.035*(1-i.uv.y));
                float grain=frac(sin(dot(floor(i.uv*float2(580,420)),float2(12.9898,78.233)))*43758.5453)-.5;
                baseRGB+=grain*_FrostNoise;
                float phase=frac(i.uv.x*.48+i.uv.y*.52-_Time.y*_FlowSpeed*.12);
                float sweep=pow(saturate(1-abs(phase-.5)*5),3);
                half3 rgb=lerp(baseRGB,_EdgeColor.rgb,border*.78);
                rgb+=border*sweep*_FlowStrength*_EdgeColor.rgb;
                rgb*=i.color.rgb;
                return half4(rgb,body*_Opacity*_BaseColor.a*i.color.a*tex.a);
            }
            ENDHLSL
        }
    }
}

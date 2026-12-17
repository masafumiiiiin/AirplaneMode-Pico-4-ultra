Shader "AirplaneMode/DigitalTwinGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("整体染色 / UI tint", Color) = (1,1,1,1)
        [Header(01 Base Glass Panel)]
        _Body ("面板基色 / Panel base RGBA", Color) = (0.025,0.075,0.14,0.76)
        _Edge ("边框基色 / Border base RGBA", Color) = (0.33,0.78,1,0.9)
        _Glow ("选中光色 / Selected glow color", Color) = (0.08,0.6,1,1)
        _Aspect ("宽高比 / Width divided by height", Float) = 1
        _Radius ("圆角半径 / Corner radius", Range(0,0.5)) = 0.1
        [Toggle] _IndividualCorners ("四角独立控制 / Individual corners", Float) = 0
        _RadiusTL ("左上圆角 / Top left", Range(0,0.5)) = 0.1
        _RadiusTR ("右上圆角 / Top right", Range(0,0.5)) = 0.1
        _RadiusBR ("右下圆角 / Bottom right", Range(0,0.5)) = 0.1
        _RadiusBL ("左下圆角 / Bottom left", Range(0,0.5)) = 0.1
        _Border ("边框宽度 / Border width", Range(0.001,0.05)) = 0.008
        [Header(02 Border Gradient)]
        _EdgeGradientAngle ("渐变角度 / Gradient angle degrees", Range(0,360)) = 35
        _EdgeGradientStart ("渐变起色 / Gradient start multiplier", Color) = (0.62,0.85,1,1)
        _EdgeGradientEnd ("渐变终色 / Gradient end multiplier", Color) = (1.18,1.05,1,1)
        [HideInInspector] _EdgeGradientTex ("Extra gradient colors", 2D) = "white" {}
        [HideInInspector] _EdgeGradientTextureEnabled ("Use extra gradient colors", Float) = 0
        [Header(03 Border Flow)]
        _FlowColor ("走光颜色 / Flow color", Color) = (0.18,0.8,1,1)
        _FlowBrightness ("走光亮度 / Flow brightness", Range(0,8)) = 3
        _FlowSpeed ("走光速度 / Flow speed", Range(0,4)) = 0.8
        _FlowWidth ("走光宽度 / Flow width", Range(0.01,0.5)) = 0.12
        [Header(04 Top Bottom Blink)]
        _BlinkColor ("闪烁颜色 / Blink color", Color) = (0.22,0.8,1,1)
        _BlinkBrightness ("闪烁亮度 / Blink brightness", Range(0,8)) = 1.4
        _BlinkSpeed ("闪烁速度 / Blink speed", Range(0,5)) = 0.7
        [Header(05 Legacy Center Gradient)]
        _RadialColor ("原圆心颜色 / Original radial color", Color) = (0.08,0.24,0.43,0.7)
        _RadialBrightness ("原圆心亮度 / Original radial brightness", Range(0,5)) = 1
        _RadialCenter ("原圆心坐标 / Original radial center UV", Vector) = (0.5,0.5,0,0)
        _RadialSpreadX ("原横向扩散 / Original spread X", Range(0.01,2)) = 0.55
        _RadialSpreadY ("原纵向扩散 / Original spread Y", Range(0.01,2)) = 0.65
        [Header(06 Opacity Selection and Added Circles)]
        _BorderOpacity ("边框透明度 / Border opacity", Range(0,1)) = 0.7
        _Selected ("选中发光 / Selection glow", Range(0,1)) = 0
        [Header(07 Scene Frost Panels)]
        _FrostStrength ("背景模糊强度 / Background frost strength", Range(0,1)) = 0
        _FrostRadius ("最大模糊半径像素 / Max blur radius pixels", Range(0,16)) = 7
        _FrostDepthScale ("景深响应 / Depth response per metre", Range(0.01,4)) = 0.75
        _FrostBlend ("模糊背景混合 / Frosted background blend", Range(0,1)) = 0.6
        [HideInInspector] _ExtraCircles ("Material gradient circles", 2D) = "black" {}
        [HideInInspector] _ExtraCircleCount ("Material gradient circle count", Float) = 0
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
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct A { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float4 screenPos:TEXCOORD1; float eyeDepth:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_EdgeGradientTex); SAMPLER(sampler_EdgeGradientTex);
            TEXTURE2D(_ExtraCircles); SAMPLER(sampler_ExtraCircles);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Body, _Edge, _Glow, _FlowColor, _BlinkColor, _RadialColor, _EdgeGradientStart, _EdgeGradientEnd;
                float4 _RadialCenter;
                float _Aspect, _Radius, _Border, _FlowBrightness, _FlowSpeed, _FlowWidth, _BorderOpacity, _Selected;
                float _IndividualCorners, _RadiusTL, _RadiusTR, _RadiusBR, _RadiusBL;
                float _BlinkBrightness, _BlinkSpeed, _RadialBrightness, _RadialSpreadX, _RadialSpreadY;
                float _EdgeGradientAngle, _EdgeGradientTextureEnabled, _ExtraCircleCount;
                float _FrostStrength, _FrostRadius, _FrostDepthScale, _FrostBlend;
                float4 _ExtraCircles_TexelSize;
            CBUFFER_END
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.screenPos=ComputeScreenPos(o.positionCS); o.eyeDepth=-TransformWorldToView(TransformObjectToWorld(i.positionOS.xyz)).z; o.color=i.color*_Color; o.uv=i.uv; return o; }
            half3 FrostLevel(float2 uv, float radius)
            {
                float2 px=radius/_ScaledScreenParams.xy;
                half3 color=SampleSceneColor(uv)*.2;
                color+=SampleSceneColor(uv+float2(px.x,0))*.1;
                color+=SampleSceneColor(uv-float2(px.x,0))*.1;
                color+=SampleSceneColor(uv+float2(0,px.y))*.1;
                color+=SampleSceneColor(uv-float2(0,px.y))*.1;
                color+=SampleSceneColor(uv+px)*.1;
                color+=SampleSceneColor(uv-px)*.1;
                color+=SampleSceneColor(uv+float2(px.x,-px.y))*.1;
                color+=SampleSceneColor(uv+float2(-px.x,px.y))*.1;
                return color;
            }
            half4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=(i.uv-.5)*float2(max(.01,_Aspect),1);
                float halfX=max(.01,_Aspect)*.5;
                float maxRadius=min(halfX,.5);
                float cornerRadius=p.y>=0 ? (p.x<0 ? _RadiusTL : _RadiusTR) : (p.x<0 ? _RadiusBL : _RadiusBR);
                float selectedRadius=lerp(_Radius,cornerRadius,step(.5,_IndividualCorners));
                float r=clamp(selectedRadius,0,maxRadius-.0001);
                float2 q=abs(p)-(float2(halfX,.5)-r);
                float roundRect=length(max(q,0))+min(max(q.x,q.y),0)-r;
                float ellipse=(length(p/float2(halfX,.5))-1)*maxRadius;
                float d=lerp(roundRect,ellipse,smoothstep(maxRadius*.88,maxRadius,_Radius)*(1-step(.5,_IndividualCorners)));
                float aa=max(fwidth(d),.001);
                float body=1-smoothstep(-aa,aa,d);
                float edge=body*smoothstep(-_Border-aa,-_Border+aa,d);
                float phase=frac(atan2(p.y,p.x)/6.283185+_Time.y*_FlowSpeed*.18);
                float sweep=pow(saturate(1-abs(phase-.5)/max(_FlowWidth,.01)),2);
                float upper=pow(saturate(i.uv.y),4)*.12;
                half3 rgb=_Body.rgb + half3(.01,.025,.04)*i.uv.y + upper*_Edge.rgb;
                if(_FrostStrength>.001 && _FrostBlend>.001)
                {
                    float2 sceneUV=i.screenPos.xy/max(i.screenPos.w,.0001);
                    float rawDepth=SampleSceneDepth(sceneUV);
                    float gap=max(0,LinearEyeDepth(rawDepth,_ZBufferParams)-i.eyeDepth);
                    float frost=pow(saturate(gap*_FrostDepthScale),.72)*_FrostStrength;
                    float level=frost*4;
                    float nearLevel=floor(level);
                    float farLevel=min(4,nearLevel+1);
                    half3 nearColor=FrostLevel(sceneUV,nearLevel*_FrostRadius*.25);
                    half3 farColor=FrostLevel(sceneUV,farLevel*_FrostRadius*.25);
                    rgb=lerp(rgb,lerp(nearColor,farColor,frac(level)),_FrostBlend*frost);
                }
                float2 radialDelta=(i.uv-_RadialCenter.xy)/float2(max(.01,_RadialSpreadX),max(.01,_RadialSpreadY));
                float radial=1-smoothstep(0,1,length(radialDelta));
                half texAlpha=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
                rgb=lerp(rgb,_RadialColor.rgb*_RadialBrightness,radial*_RadialColor.a);
                float angle=radians(_EdgeGradientAngle);
                float gradient=saturate(dot(i.uv-.5,float2(cos(angle),sin(angle)))+.5);
                half3 multiplier=lerp(_EdgeGradientStart.rgb,_EdgeGradientEnd.rgb,gradient);
                if(_EdgeGradientTextureEnabled>.5)
                    multiplier=SAMPLE_TEXTURE2D(_EdgeGradientTex,sampler_EdgeGradientTex,float2(gradient,.5)).rgb;
                half3 edgeColor=_Edge.rgb*multiplier;
                [loop] for(int circleIndex=0;circleIndex<(int)_ExtraCircleCount;circleIndex++)
                {
                    float u=(circleIndex+.5)*_ExtraCircles_TexelSize.x;
                    half4 circleColor=SAMPLE_TEXTURE2D_LOD(_ExtraCircles,sampler_ExtraCircles,float2(u,1.0/6.0),0);
                    half4 geometry=SAMPLE_TEXTURE2D_LOD(_ExtraCircles,sampler_ExtraCircles,float2(u,.5),0);
                    half4 settings=SAMPLE_TEXTURE2D_LOD(_ExtraCircles,sampler_ExtraCircles,float2(u,5.0/6.0),0);
                    float2 delta=(i.uv-geometry.xy)/max(float2(.01,.01),geometry.zw*2);
                    float strength=(1-smoothstep(0,1,length(delta)))*circleColor.a;
                    half3 tint=circleColor.rgb*(settings.x*8);
                    if(settings.y>.5)edgeColor=lerp(edgeColor,tint,strength);
                    else rgb=lerp(rgb,tint,strength);
                }
                rgb=lerp(rgb,edgeColor,edge*.88);
                rgb+=edge*sweep*_FlowBrightness*_FlowColor.rgb;
                float alternating=sin(_Time.y*_BlinkSpeed*6.283185)*(i.uv.y>.5 ? 1 : -1);
                float blink=pow(saturate(alternating*.5+.5),2);
                float horizontalEdge=smoothstep(.35,.48,abs(i.uv.y-.5));
                rgb+=edge*horizontalEdge*blink*_BlinkBrightness*_BlinkColor.rgb;
                rgb+=edge*_Selected*_Glow.rgb*1.35;
                float alpha=body*_Body.a + edge*(1-_Body.a)*_Edge.a*_BorderOpacity;
                alpha=saturate(alpha+edge*sweep*_FlowColor.a*.65+edge*horizontalEdge*blink*_BlinkColor.a*.3);
                return half4(rgb*i.color.rgb,alpha*i.color.a*texAlpha);
            }
            ENDHLSL
        }
    }
    CustomEditor "DigitalTwinGlassGUI"
}

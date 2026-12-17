Shader "AirplaneMode/CabinWindowSky"
{
    Properties
    {
        _Progress ("Focus progress", Range(0,1)) = 0
        _Brightness ("Window brightness", Range(0,2)) = 1
        _WingSide ("Window side", Float) = 1
        _SeatRegion ("Seat region", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off ZWrite On
        Pass
        {
            Name "Cabin Sky"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float _Progress, _Brightness, _WingSide, _SeatRegion;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 q=(i.uv-.5)/float2(.49,.49);
                if (dot(q,q)>1) discard;
                float t=saturate(i.uv.y);
                half3 zenith=lerp(half3(.025,.12,.28),half3(.08,.26,.45),_Progress);
                half3 horizon=lerp(half3(.87,.43,.31),half3(.57,.73,.88),_Progress);
                half3 sky=lerp(horizon,zenith,smoothstep(.06,.88,t));
                float sunY=.36+.12*_Progress;
                float sun=1-smoothstep(.045,.105,distance(i.uv,float2(.67,sunY)));
                float glow=1-smoothstep(.06,.38,distance(i.uv,float2(.67,sunY)));
                sky+=half3(1,.69,.39)*glow*.25+half3(1,.87,.64)*sun*.7;
                float band=sin(i.uv.x*13.5+t*5.7+_Progress*1.3)*.5+.5;
                float band2=sin(i.uv.x*26.1-t*9.1)*.5+.5;
                float cloud=smoothstep(.65,.85,band*.7+band2*.3)*
                    (1-smoothstep(.50,.69,t))*smoothstep(.08,.27,t);
                sky=lerp(sky,half3(.91,.79,.78),cloud*.44);
                float wingShow=_SeatRegion<.5 ? .06 : (_SeatRegion<1.5 ? .75 : .36);
                float wingX=_WingSide>0 ? i.uv.x : 1-i.uv.x;
                float wingLine=.15+(wingX-.20)*.23;
                float wing=step(.16,wingX)*step(wingX,.90)*step(i.uv.y,wingLine)*
                    step(wingLine-.065,i.uv.y)*wingShow;
                sky=lerp(sky,half3(.47,.56,.65),wing);
                return half4(sky*_Brightness,1);
            }
            ENDHLSL
        }
    }
}

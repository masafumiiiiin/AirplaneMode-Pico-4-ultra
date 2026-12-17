Shader "AirplaneMode/DigitalTwinEarth"
{
    Properties
    {
        _EarthTex ("Geographic albedo source", 2D) = "white" {}
        _SeaBrightness ("Ocean brightness", Range(0,3)) = 1
        _LandBrightness ("Land brightness", Range(0,3)) = 1
        _OutlineIntensity ("Coastline intensity", Range(0,5)) = 1.2
        _OutlineWidth ("Coastline width", Range(0.5,12)) = 2.5
        _RimIntensity ("Atmosphere intensity", Range(0,5)) = .4
        _GridIntensity ("Grid intensity", Range(0,2)) = .06
        _ScanSpeed ("Scan speed", Range(0,3)) = .3
        _ScanColor ("Scan color", Color) = (0.04,0.55,1,1)
        _ScanWidth ("Scan width", Range(0.001,0.25)) = .025
        _ScanBrightness ("Scan brightness", Range(0,5)) = .4
        _Opacity ("Surface opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Back ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 normalWS:TEXCOORD1; float3 viewWS:TEXCOORD2; };
            TEXTURE2D(_EarthTex); SAMPLER(sampler_EarthTex);
            CBUFFER_START(UnityPerMaterial)
                float _SeaBrightness, _LandBrightness, _OutlineIntensity, _OutlineWidth;
                float _RimIntensity, _GridIntensity, _ScanSpeed, _ScanWidth, _ScanBrightness, _Opacity;
                half4 _ScanColor;
            CBUFFER_END
            V vert(A i)
            {
                V o; float3 world=TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(world);
                o.uv=frac(i.uv+float2(.25,0)); o.normalWS=normalize(world-TransformObjectToWorld(float3(0,0,0)));
                o.viewWS=GetWorldSpaceViewDir(world); return o;
            }
            float landAt(float2 uv)
            {
                half3 c=SAMPLE_TEXTURE2D(_EarthTex,sampler_EarthTex,uv).rgb;
                return step(.10,c.r+c.g-c.b*1.45);
            }
            half4 frag(V i):SV_Target
            {
                float land=landAt(i.uv);
                float2 texel=float2(1.0/2048.0,1.0/1024.0)*_OutlineWidth;
                float coast=abs(land-landAt(i.uv+float2(texel.x,0)))+
                            abs(land-landAt(i.uv-float2(texel.x,0)))+
                            abs(land-landAt(i.uv+float2(0,texel.y)))+
                            abs(land-landAt(i.uv-float2(0,texel.y)));
                coast=saturate(coast*1.5);
                float rim=pow(1-saturate(dot(normalize(i.normalWS),normalize(i.viewWS))),3);
                float gx=smoothstep(.475,.5,abs(frac(i.uv.x*24)-.5));
                float gy=smoothstep(.475,.5,abs(frac(i.uv.y*12)-.5));
                float scanDistance=abs(frac(i.uv.y-_Time.y*_ScanSpeed*.1)-.5);
                float scan=1-smoothstep(0,max(_ScanWidth,.001),scanDistance);
                half3 rgb=lerp(half3(.0003,.0015,.011)*_SeaBrightness,
                               half3(.001,.014,.052)*_LandBrightness,land);
                rgb+=half3(.035,.40,.95)*(coast*_OutlineIntensity+rim*_RimIntensity+
                    max(gx,gy)*_GridIntensity);
                rgb+=_ScanColor.rgb*scan*_ScanBrightness;
                return half4(rgb,_Opacity);
            }
            ENDHLSL
        }
    }
}

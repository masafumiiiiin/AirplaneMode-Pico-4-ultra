Shader "AirplaneMode/DigitalTwinGlobeGrid"
{
    Properties
    {
        _GridColor ("Digital grid", Color) = (.16,.65,1,.27)
        _RimColor ("Atmosphere rim", Color) = (.12,.55,1,.3)
        _Meridians ("Meridians", Range(4,48)) = 24
        _Parallels ("Parallels", Range(4,32)) = 12
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Back ZWrite Off ZTest LEqual Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 normalWS:TEXCOORD1; float3 viewWS:TEXCOORD2; };
            CBUFFER_START(UnityPerMaterial)
                half4 _GridColor, _RimColor;
                float _Meridians, _Parallels;
            CBUFFER_END
            V vert(A i)
            {
                V o; float3 world=TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(world);
                o.normalWS=TransformObjectToWorldNormal(i.normalOS);
                o.viewWS=GetWorldSpaceViewDir(world); o.uv=i.uv; return o;
            }
            half4 frag(V i):SV_Target
            {
                float mer=abs(frac(i.uv.x*_Meridians)-.5);
                float par=abs(frac(i.uv.y*_Parallels)-.5);
                float grid=max(smoothstep(.485,.5,mer),smoothstep(.485,.5,par));
                float rim=pow(1-saturate(dot(normalize(i.normalWS),normalize(i.viewWS))),3);
                half3 rgb=_GridColor.rgb*grid+_RimColor.rgb*rim;
                return half4(rgb,saturate(_GridColor.a*grid+_RimColor.a*rim));
            }
            ENDHLSL
        }
    }
}

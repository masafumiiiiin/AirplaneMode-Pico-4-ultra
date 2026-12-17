Shader "AirplaneMode/DigitalTwinRoute"
{
    Properties
    {
        _BaseColor ("Route cyan", Color) = (0.12,0.65,1,0.85)
        _PulseColor ("Travelling gold", Color) = (1,0.7,0.25,1)
        _Speed ("Pulse speed", Range(0,4)) = .65
        _PulseWidth ("Pulse width", Range(.01,.5)) = .12
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _PulseColor;
                float _Speed, _PulseWidth;
            CBUFFER_END
            V vert(A i) { V o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.uv=i.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float t=frac(_Time.y*_Speed);
                float dx=abs(frac(i.uv.x-t+.5)-.5);
                float pulse=1-smoothstep(0,_PulseWidth,dx);
                float core=1-smoothstep(.19,.5,abs(i.uv.y-.5));
                half3 color=lerp(_BaseColor.rgb,_PulseColor.rgb,pulse);
                return half4(color*(.6+core*.4),_BaseColor.a*(.45+core*.55)+pulse*.25);
            }
            ENDHLSL
        }
    }
}

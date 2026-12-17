Shader "AirplaneMode/ServicePreviewScan"
{
    Properties { _ScanColor("扫描颜色 / Scan color", Color)=(0.1,0.82,1,0.75) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float worldY:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            half4 _ScanColor;
            float _ScanProgress,_ScanMinY,_ScanHeight;
            CBUFFER_END
            V vert(A i) { V o; float3 p=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(p);o.worldY=p.y;return o; }
            half4 frag(V i):SV_Target
            {
                float height=saturate((i.worldY-_ScanMinY)/max(.001,_ScanHeight));
                clip(_ScanProgress-height);
                float scanLine=1-smoothstep(0,.09,abs(height-_ScanProgress));
                return half4(_ScanColor.rgb*(.6+scanLine*2),_ScanColor.a*(.35+scanLine*.65));
            }
            ENDHLSL
        }
    }
}

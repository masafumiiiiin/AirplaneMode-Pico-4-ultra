Shader "AirplaneMode/CabinRouteDisplay"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 vertex:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial) half4 _Color; CBUFFER_END
            V vert(A a) { V v; v.vertex=TransformObjectToHClip(a.vertex.xyz); v.color=a.color*_Color; v.uv=a.uv; return v; }
            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv;
                float2 p=(uv-float2(.5,-.29))*float2(1.15,1);
                float radius=length(p);
                float globe=1-smoothstep(.65,.68,radius);
                float latitude=1-smoothstep(.012,.025,abs(frac((uv.y+.1)*7)-.5));
                float longitude=1-smoothstep(.008,.018,abs(frac((atan2(p.x,p.y)/6.283+1)*13)-.5));
                float routeY=.45+.23*sin(uv.x*3.14159);
                float route=1-smoothstep(.005,.021,abs(uv.y-routeY));
                route*=smoothstep(.12,.17,uv.x)*(1-smoothstep(.83,.88,uv.x));
                float beaconA=1-smoothstep(.007,.032,length(uv-float2(.16,.563)));
                float beaconB=1-smoothstep(.007,.032,length(uv-float2(.84,.563)));
                float sweep=pow(saturate(sin(uv.x*15-_Time.y*1.4)*.5+.5),12);
                half3 color=half3(.055,.18,.34)*globe;
                color+=half3(.04,.22,.42)*(latitude+longitude)*globe*.35;
                color+=half3(.16,.67,1)*route*(.7+sweep*.6);
                color+=half3(1,.72,.33)*(beaconA+beaconB);
                float alpha=saturate(globe*.72+route*.95+beaconA+beaconB)*i.color.a;
                return half4(color,alpha);
            }
            ENDHLSL
        }
    }
}

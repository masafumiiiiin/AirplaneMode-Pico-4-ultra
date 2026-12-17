Shader "AirplaneMode/Passport Selection Outline"
{
 Properties { [HDR]_OutlineColor("Outline Color / 描边颜色",Color)=(.1,1.4,2,1) _OutlineWidth("Width metres / 宽度米",Range(0,.008))=.0012 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" "RenderType"="Opaque"}
 Pass { Cull Front ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _OutlineColor; float _OutlineWidth;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A v){V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);float3 p=TransformObjectToWorld(v.positionOS.xyz);p+=TransformObjectToWorldNormal(v.normalOS)*_OutlineWidth;o.positionCS=TransformWorldToHClip(p);return o;}
 half4 frag(V i):SV_Target{return _OutlineColor;}
 ENDHLSL
 } }
}

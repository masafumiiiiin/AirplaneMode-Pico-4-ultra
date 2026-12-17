Shader "AirplaneMode/Globe Geographic Lines"
{
 Properties { _BaseColor("Border color / 边界颜色",Color)=(.2,.72,.9,.55) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent"}
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 outward:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.outward=TransformObjectToWorldDir(normalize(a.positionOS.xyz));return o;}
 half4 frag(V i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);clip(dot(normalize(i.outward),GetWorldSpaceNormalizeViewDir(i.positionWS))-.015);return _BaseColor;}
 ENDHLSL
 } }
}

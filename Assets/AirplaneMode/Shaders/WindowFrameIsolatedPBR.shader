Shader "AirplaneMode/Window Frame Isolated PBR"
{
 Properties {
  _BaseColor("塑料颜色 / Plastic color",Color)=(.545,.506,.437,1)
  _Smoothness("光滑度 / Smoothness",Range(0,1))=.5
  _Metallic("金属度 / Metallic",Range(0,1))=0
  _LightDirection("固定光照方向 / Fixed light direction",Vector)=(.3,.7,-.8,0)
  [HDR]_KeyColor("固定主光 / Fixed key light",Color)=(1.3,1.22,1.12,1)
  _AmbientColor("固定环境光 / Fixed ambient light",Color)=(.2,.23,.28,1)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="UniversalForward"}
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor,_LightDirection,_KeyColor,_AmbientColor;float _Smoothness,_Metallic;
   CBUFFER_END
   struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
   Varyings vert(Attributes v){Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(v.normalOS);return o;}
   half4 frag(Varyings i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 N=normalize(i.normalWS)*IS_FRONT_VFACE(face,1,-1),V=GetWorldSpaceNormalizeViewDir(i.positionWS),L=normalize(_LightDirection.xyz),H=SafeNormalize(L+V);
    float nl=saturate(dot(N,L)),nv=max(.001,saturate(dot(N,V))),nh=saturate(dot(N,H)),vh=saturate(dot(V,H));
    float rough=max(.045,1-_Smoothness),a=rough*rough,a2=a*a;
    float d=nh*nh*(a2-1)+1;float D=a2/max(.0001,PI*d*d);
    float k=(rough+1)*(rough+1)/8;
    float G=(nl/max(.001,nl*(1-k)+k))*(nv/max(.001,nv*(1-k)+k));
    float3 f0=lerp(.04.xxx,_BaseColor.rgb,_Metallic);float3 F=f0+(1-f0)*pow(1-vh,5);
    float3 spec=D*G*F/max(.001,4*nl*nv);
    float3 diffuse=(1-F)*(1-_Metallic)*_BaseColor.rgb/PI;
    float3 color=(diffuse+spec)*_KeyColor.rgb*nl+_BaseColor.rgb*_AmbientColor.rgb;
    return half4(color,1);
   }
   ENDHLSL
  }
 }
}


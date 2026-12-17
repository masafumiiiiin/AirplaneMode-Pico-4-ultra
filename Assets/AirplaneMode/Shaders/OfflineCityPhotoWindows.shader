Shader "AirplaneMode/Offline City Photo Windows"
{
 Properties {
  _BaseMap("Original surface image",2D)="white"{} _BaseColor("Original tint",Color)=(1,1,1,1)
  _WindowEmissionMask("Window emission mask",2D)="black"{}
  _WindowSpacing("Window cell metres",Vector)=(3,3,0,0)
  [HideInInspector]_NightEmissionColor("Night emission",Color)=(0,0,0,0)
  [HideInInspector]_NightEmissionStrength("Night emission strength",Float)=0
  [HideInInspector]_BoundaryGroundColor("Boundary ground",Color)=(0,0,0,0)
  [HideInInspector]_CityBounds("Bounds",Vector)=(-4500,4500,-4500,4500)
  [HideInInspector]_EdgeFadeMetres("Edge fade",Float)=800
  [HideInInspector]_EdgeNoiseMetres("Edge noise",Float)=160
  [HideInInspector]_RegionVisibility("Visibility",Float)=1
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   TEXTURE2D(_WindowEmissionMask);SAMPLER(sampler_WindowEmissionMask);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST,_WindowSpacing,_CityBounds;
    half4 _BaseColor,_NightEmissionColor,_BoundaryGroundColor;
    float _NightEmissionStrength,_EdgeFadeMetres,_EdgeNoiseMetres,_RegionVisibility;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);return o;}
   half4 frag(V i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 edge=min(i.world.xz-_CityBounds.xz,_CityBounds.yw-i.world.xz);
    float coverage=smoothstep(0,max(1,_EdgeFadeMetres),min(edge.x,edge.y))*_RegionVisibility;
    clip(coverage-max(.0001,frac(sin(dot(floor(i.world.xz*3.5),float2(127.1,311.7)))*43758.5453)));
    float3 n=normalize(i.normal);Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half3 illumination=max(SampleSH(n),half3(.18,.18,.18))+light.color*saturate(dot(n,light.direction))*light.shadowAttenuation;
    half3 colour=albedo*illumination;
    colour=lerp(_BoundaryGroundColor.rgb*lerp(.65,1,light.shadowAttenuation),colour,lerp(1,saturate(coverage/max(_RegionVisibility,.0001)),_BoundaryGroundColor.a));
    float3 tangent=normalize(float3(-n.z,0,n.x)+float3(.0001,0,0));
    float2 windowUv=float2(dot(i.world,tangent),i.world.y)/max(_WindowSpacing.xy,float2(.1,.1));
    half mask=SAMPLE_TEXTURE2D(_WindowEmissionMask,sampler_WindowEmissionMask,windowUv).r;
    half wall=1-smoothstep(.15,.35,abs(n.y));
    colour+=_NightEmissionColor.rgb*_NightEmissionStrength*mask*wall*2.5;
    return half4(colour,1);
   }
   ENDHLSL
  }
  UsePass "AirplaneMode/Offline City Surface/DepthOnly"
  UsePass "AirplaneMode/Offline City Surface/ShadowCaster"
 }
}

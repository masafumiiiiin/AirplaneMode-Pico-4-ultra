Shader "AirplaneMode/Offline City Sampled Roof" {
 Properties { [HideInInspector]_SampledColourTint("Sample tint",Color)=(1,1,1,1) [HideInInspector]_NightEmissionColor("Night emission",Color)=(0,0,0,0) [HideInInspector]_NightEmissionStrength("Night emission strength",Float)=0 [HideInInspector]_BoundaryGroundColor("Boundary ground",Color)=(0,0,0,0)  _SampledColourStrength("Sampled colour strength / 影像配色强度",Range(0,1))=1 _SampledColourBrightness("Sampled colour brightness / 影像配色亮度",Range(.25,2))=1  _BaseMap("Surface image / 表面贴图",2D)="white"{} _BaseColor("Tint / 基色",Color)=(1,1,1,1) _Lighting("Lighting / 光照",Range(0,1))=0 [HideInInspector]_CityBounds("Bounds",Vector)=(-4500,4500,-4500,4500) [HideInInspector]_EdgeFadeMetres("Edge fade",Float)=800 [HideInInspector]_EdgeNoiseMetres("Edge dissolve",Float)=160 [HideInInspector]_RegionVisibility("Region visibility",Range(0,1))=1 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial) half4 _NightEmissionColor;float _NightEmissionStrength;half4 _BoundaryGroundColor,_SampledColourTint;half4 _BaseColor;float _SampledColourStrength,_SampledColourBrightness;float4 _CityBounds;float _Lighting,_EdgeFadeMetres,_EdgeNoiseMetres,_RegionVisibility;CBUFFER_END
 float Noise(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float SmoothNoise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Noise(i),Noise(i+float2(1,0)),f.x),lerp(Noise(i+float2(0,1)),Noise(i+1),f.x),f.y);}
 float Coverage(float3 world){float2 d=min(world.xz-_CityBounds.xz,_CityBounds.yw-world.xz);float edge=min(d.x,d.y)+(SmoothNoise(world.xz/180)-.5)*_EdgeNoiseMetres;return smoothstep(0,max(1,_EdgeFadeMetres),edge)*_RegionVisibility;}
 void Dissolve(float3 world){clip(Coverage(world)-max(.0001,Noise(floor(world.xz*3.5))));}
 ENDHLSL
 Pass {Name "Forward" Tags{"LightMode"="UniversalForward"} ZWrite On Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_instancing
 struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 colour:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half4 colour:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.uv=a.uv;o.colour=a.colour;return o;}
 half4 frag(V i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);Dissolve(i.positionWS);Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;albedo=lerp(albedo,SRGBToLinear(i.colour.rgb)*_SampledColourTint.rgb*_SampledColourBrightness,saturate(_SampledColourStrength*i.colour.a));half3 lit=max(SampleSH(normalize(i.normalWS)),half3(.18,.18,.18))+light.color*saturate(dot(normalize(i.normalWS),light.direction))*light.shadowAttenuation;half3 illumination=lerp(lerp(.65,1,light.shadowAttenuation).xxx,lit,_Lighting);half3 finalColour=lerp(_BoundaryGroundColor.rgb*lerp(.65,1,light.shadowAttenuation),albedo*illumination,lerp(1,saturate(Coverage(i.positionWS)/max(_RegionVisibility,.0001)),_BoundaryGroundColor.a));finalColour+=_NightEmissionColor.rgb*_NightEmissionStrength*0;return half4(finalColour,1);}
 ENDHLSL }
 Pass {Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ZWrite On ColorMask R Cull Off
 HLSLPROGRAM
 #pragma vertex depthVert
 #pragma fragment depthFrag
 #pragma multi_compile_instancing
 struct DA{float4 positionOS:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct DV{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 DV depthVert(DA a){DV o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);return o;}
 half4 depthFrag(DV i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);Dissolve(i.world);return i.positionCS.z;}
 ENDHLSL }
 Pass {Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual ColorMask 0 Cull Off
 HLSLPROGRAM
 #pragma vertex shadowVert
 #pragma fragment shadowFrag
 #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
 #pragma multi_compile_instancing
 float3 _LightDirection;float3 _LightPosition;
 struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;};
 V shadowVert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);o.world=TransformObjectToWorld(a.positionOS.xyz);float3 direction=_LightDirection;
 #if _CASTING_PUNCTUAL_LIGHT_SHADOW
 direction=normalize(_LightPosition-o.world);
 #endif
 o.positionCS=TransformWorldToHClip(ApplyShadowBias(o.world,TransformObjectToWorldNormal(a.normalOS),direction));
 #if UNITY_REVERSED_Z
 o.positionCS.z=min(o.positionCS.z,UNITY_NEAR_CLIP_VALUE*o.positionCS.w);
 #else
 o.positionCS.z=max(o.positionCS.z,UNITY_NEAR_CLIP_VALUE*o.positionCS.w);
 #endif
 return o;}
 half4 shadowFrag(V i):SV_Target{Dissolve(i.world);return 0;}
 ENDHLSL }
 }
}



Shader "AirplaneMode/WindowWeatherGlass"
{
 Properties
 {
  [HideInInspector] _SurfaceOffset("Glass depth offset / 玻璃层间距",Range(0,.02))=.002
  _GlassTint("Glass tint / 玻璃颜色与透明度",Color)=(.64,.82,1,.018)
  _ReflectionStrength("Reflection / 反光强度",Range(0,.4))=.045
  _FresnelPower("Fresnel power / 边缘反光",Range(1,8))=4
  _Roughness("Roughness / 粗糙度",Range(0,1))=.08
  _RainColor("Rain colour / 雨滴颜色",Color)=(.78,.88,1,1)
  _RainDensity("Rain density / 雨滴密度",Range(.1,2))=1
  _RainScale("Rain scale / 雨滴分布尺度",Range(.3,4))=1
  _RainSpeed("Rain speed / 滑落速度",Range(.05,2))=.4
  _RainOpacity("Rain opacity / 雨滴透明度",Range(0,.6))=.27
  _FogAmount("Edge condensation / 边缘凝露",Range(0,.1))=.012
  _WetFogOpacity("Wet fog / 湿雾透明度",Range(0,.12))=.025
  _TrailClearStrength("Trail clearing / 流痕清晰度",Range(0,1))=.8
  _SnowDensity("Snow density / 雪片密度",Range(.1,2))=.6
  _SnowSpeed("Snow speed / 雪片速度",Range(.05,2))=.25
  [HideInInspector] _ExteriorMap("Exterior reflection colour",2D)="gray"{}
  [HideInInspector] _RainAmount("Rain",Range(0,1))=0
  [HideInInspector] _SnowAmount("Snow",Range(0,1))=0
  [HideInInspector] _EffectTime("Active effect time",Float)=0
 }
 SubShader
 {
  Tags {"Queue"="Transparent+60" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Stencil {Ref 3 Comp Equal Pass Keep}
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_ExteriorMap);SAMPLER(sampler_ExteriorMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _GlassTint,_RainColor;
    float _ReflectionStrength,_FresnelPower,_Roughness,_RainDensity,_RainScale,_RainSpeed,_RainOpacity,_FogAmount,_SnowDensity,_SnowSpeed;
    float _RainAmount,_SnowAmount,_EffectTime,_SurfaceOffset,_WetFogOpacity,_TrailClearStrength;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 positionWS:TEXCOORD1;float3 normalWS:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionWS=TransformObjectToWorld(i.positionOS.xyz);o.positionWS+=normalize(_WorldSpaceCameraPos-o.positionWS)*_SurfaceOffset;o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(i.normalOS);o.uv=i.uv;return o;}
   // Adapted from user-provided Heartfelt by Martijn Steinrucken / BigWings (2017).
   // CC BY-NC-SA 3.0. Original and attribution: SourceAssets/References/WeatherGlass/Heartfelt.
   // Story, heart, zoom and lightning intentionally omitted from this focused rain module.
   float StableSmooth(float a,float b,float x){float d=b-a;float t=saturate((x-a)/(abs(d)<1e-5?1e-5:d));return t*t*(3-2*t);}
float3 Hash13(float p) {
    //  from DAVE HOSKINS
   float3 p3 = frac(float3(p,p,p) * float3(.1031,.11369,.13787));
   p3 += dot(p3, p3.yzx + 19.19);
   return frac(float3((p3.x + p3.y)*p3.z, (p3.x+p3.z)*p3.y, (p3.y+p3.z)*p3.x));
}

float4 Hash14(float t) {
	return frac(sin(t*float4(123., 1024., 1456., 264.))*float4(6547., 345., 8799., 1564.));
}
float Noise(float t) {
    return frac(sin(t*12345.564)*7658.76);
}

float Saw(float b, float t) {
	return StableSmooth(0., b, t)*StableSmooth(1., b, t);
}


float2 RainLayer(float2 uv, float t) {
    float2 UV = uv;
    
    uv.y += t*0.75;
    float2 a = float2(6., 1.);
    float2 grid = a*2.;
    float2 id = floor(uv*grid);
    
    float colShift = Noise(id.x); 
    uv.y += colShift;
    
    id = floor(uv*grid);
    float3 n = Hash13(id.x*35.2+id.y*2376.1);
    float2 st = frac(uv*grid)-float2(.5, 0);
    
    float x = n.x-.5;
    
    float y = UV.y*20.;
    float wiggle = sin(y+sin(y));
    x += wiggle*(.5-abs(x))*(n.z-.5);
    x *= .7;
    float ti = frac(t+n.z);
    y = (Saw(.85, ti)-.5)*.9+.5;
    float2 p = float2(x, y);
    
    float d = length((st-p)*a.yx);
    
    float mainDrop = StableSmooth(.4, .0, d);
    
    float r = sqrt(StableSmooth(1., y, st.y));
    float cd = abs(st.x-x);
    float trail = StableSmooth(.23*r, .15*r*r, cd);
    float trailFront = StableSmooth(-.02, .02, st.y-y);
    trail *= trailFront*r*r;
    
    y = UV.y;
    float trail2 = StableSmooth(.2*r, .0, cd);
    float droplets = max(0., (sin(y*(1.-y)*120.)-st.y))*trail2*trailFront*n.z;
    y = frac(y*10.)+(st.y-.5);
    float dd = length(st-float2(x, y));
    droplets = StableSmooth(.3, 0., dd);
    float m = mainDrop+droplets*r*trailFront;
    
    //m += st.x>a.y*.45 || st.y>a.x*.165 ? 1.2 : 0.;
    return float2(m, trail);
}

float StaticDrops(float2 uv, float t) {
	uv *= 40.;
    
    float2 id = floor(uv);
    uv = frac(uv)-.5;
    float3 n = Hash13(id.x*107.45+id.y*3543.654);
    float2 p = (n.xy-.5)*.7;
    float d = length(uv-p);
    
    float fade = Saw(.025, frac(t+n.z));
    float c = StableSmooth(.3, 0., d)*frac(n.z*10.)*fade;
    return c;
}

float2 Rain(float2 uv, float t, float l0, float l1, float l2) {
    float s = StaticDrops(uv, t)*l0; 
    float2 m1 = RainLayer(uv, t)*l1;
    float2 m2 = RainLayer(uv*1.85, t)*l2;
    
    float c = s+m1.x+m2.x;
    c = StableSmooth(.3, 1., c);
    
    return float2(c, max(m1.y*l0, m2.y*l1));
}

   half4 frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 view=normalize(_WorldSpaceCameraPos-i.positionWS);
    float fresnel=pow(1-saturate(abs(dot(normalize(i.normalWS),view))),_FresnelPower);
    float edge=pow(saturate(length((i.uv-.5)*2)),4);
    float reflectAmount=_ReflectionStrength*(.15+fresnel)*(1-.75*_Roughness);
    float3 reflection=SAMPLE_TEXTURE2D(_ExteriorMap,sampler_ExteriorMap,float2(1-i.uv.x,i.uv.y)).rgb;
    float rain=0,trail=0,glint=0;
    if(_RainAmount>.001)
    {
     float2 uv=i.uv*float2(.65,1)*_RainScale;
     float2 masks=Rain(uv,_EffectTime*_RainSpeed,.15*_RainDensity,.5*_RainDensity,.25*_RainDensity);
     rain=saturate(masks.x);trail=saturate(masks.y);
     float nx=Rain(uv+float2(.003,0),_EffectTime*_RainSpeed,.15*_RainDensity,.5*_RainDensity,.25*_RainDensity).x-rain;
     float ny=Rain(uv+float2(0,.003),_EffectTime*_RainSpeed,.15*_RainDensity,.5*_RainDensity,.25*_RainDensity).x-rain;
     glint=saturate((nx-ny)*8+.45);
    }
    float snow=0;
    if(_SnowAmount>.001)
    {
     float2 uv=i.uv*float2(15,23)*max(.1,_SnowDensity)+float2(_EffectTime*.06,_EffectTime*_SnowSpeed*2);
     float2 cell=floor(uv);float3 rnd=Hash13(cell.x*137+cell.y*41);
     float2 flake=frac(uv)-rnd.xy;
     snow=(1-smoothstep(.025,.08,length(flake)))*step(.65,rnd.z);
    }
    float rainAlpha=_RainAmount*min(.4,rain*_RainOpacity+trail*.014+edge*_FogAmount+_WetFogOpacity*(1-saturate(trail*_TrailClearStrength)));
    float snowAlpha=_SnowAmount*snow*.55;
    float alpha=saturate(_GlassTint.a+reflectAmount+rainAlpha+snowAlpha);
    float3 color=(_GlassTint.rgb*_GlassTint.a+reflection*reflectAmount+_RainColor.rgb*(.55+glint*.65)*rainAlpha+snowAlpha)/max(.0001,alpha);
    return half4(color,alpha);
   }
   ENDHLSL
  }
 }
}


Shader "AirplaneMode/Passport Ticket Surface" {
 Properties { _BaseMap("Ticket front",2D)="white"{} _BackMap("Ticket back",2D)="white"{} [HideInInspector]_HasBackMap("Has back",Float)=0 [Normal][NoScaleOffset]_BackReliefNormal("Back relief normal",2D)="bump"{} _BackReliefStrength("Back relief strength", Range(0,3))=0 _BackReliefRect("Back relief UV rect",Vector)=(0,0,1,1) [HideInInspector]_DissolveAmount("Dissolve",Range(0,1))=0 _AlphaMask("Coupon alpha mask",2D)="white"{}
 [NoScaleOffset]_BackReliefAlpha("City relief alpha mask",2D)="white"{}
 [Normal][NoScaleOffset]_BackOverlayNormal("Full back overlay normal",2D)="bump"{}
 [NoScaleOffset]_BackOverlayAlpha("Full back overlay alpha",2D)="black"{}
 _BackOverlayStrength("Full back overlay strength",Range(0,3))=0
 [HideInInspector]_BackOverlayUsesAlpha("Full back overlay reads alpha",Float)=0
 [NoScaleOffset]_TicketAlphaMask("Full-ticket alpha mask",2D)="white"{}
 [HideInInspector]_TicketAlphaUsesAlpha("Full mask reads alpha",Float)=0 _Opacity("Opacity",Range(0,1))=1 _AtlasStart("Atlas start",Float)=0 _AtlasWidth("Atlas width",Float)=1 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 TEXTURE2D(_BackMap);SAMPLER(sampler_BackMap);
 TEXTURE2D(_BackReliefNormal);SAMPLER(sampler_BackReliefNormal);
 TEXTURE2D(_AlphaMask);SAMPLER(sampler_AlphaMask);
 TEXTURE2D(_BackReliefAlpha);SAMPLER(sampler_BackReliefAlpha);
 TEXTURE2D(_BackOverlayNormal);SAMPLER(sampler_BackOverlayNormal);
 TEXTURE2D(_BackOverlayAlpha);SAMPLER(sampler_BackOverlayAlpha);
 TEXTURE2D(_TicketAlphaMask);SAMPLER(sampler_TicketAlphaMask);
 CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST;float _Opacity;float _AtlasStart;float _AtlasWidth;float _HasBackMap;float _BackReliefStrength;float4 _BackReliefRect;float _DissolveAmount;float _TicketAlphaUsesAlpha;float _BackOverlayStrength;float _BackOverlayUsesAlpha;CBUFFER_END
 struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;float2 couponUv:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float2 couponUv:TEXCOORD1;float3 positionWS:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.couponUv=a.couponUv;return o;}
 half4 frag(V i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target
 {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if (_DissolveAmount > 0)
    {
        float noise = frac(sin(dot(floor(i.uv * 220), float2(12.9898,78.233))) * 43758.5453);
        clip(noise - _DissolveAmount);
    }
    bool front = IS_FRONT_VFACE(facing, true, false);
    half4 colour;
    float2 maskUv = i.couponUv;
    if (!front && _HasBackMap > .5)
    {
        // The full reverse artwork reads small-left, large-right.
        float2 backUv = float2(1 - i.uv.x, i.uv.y);
        colour = SAMPLE_TEXTURE2D(_BackMap, sampler_BackMap, backUv);
        if (_BackReliefStrength > 0 || _BackOverlayStrength > 0)
        {
            // Screen derivatives reconstruct the paper's tangent frame as the surface turns.
            float3 dx = ddx(i.positionWS);
            float3 dy = ddy(i.positionWS);
            float2 du = ddx(backUv);
            float2 dv = ddy(backUv);
            float signUv = du.x * dv.y >= du.y * dv.x ? 1 : -1;
            float3 tangent = SafeNormalize((dx * dv.y - dy * du.y) * signUv);
            float3 bitangent = SafeNormalize((dy * du.x - dx * dv.x) * signUv);
            float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float2 viewSlope = float2(dot(view, tangent), dot(view, bitangent));
            half3 key = normalize(half3(float2(-.48, .62) + viewSlope * .55, .72));
            if (_BackReliefStrength > 0)
            {
                float2 patchUv = (backUv - _BackReliefRect.xy) / max(float2(.00001, .00001), _BackReliefRect.zw);
                half2 slope = UnpackNormal(SAMPLE_TEXTURE2D(_BackReliefNormal, sampler_BackReliefNormal, saturate(patchUv))).xy;
                half shade = clamp(dot(slope, key.xy) * _BackReliefStrength, -1, 1);
                float2 edgeDistance = min(patchUv, 1 - patchUv);
                half coverage = step(0, 1 - patchUv.x) * step(0, patchUv.y) * step(0, edgeDistance.y)
                              * smoothstep(0, max(fwidth(patchUv.x), .00001), patchUv.x);
                coverage *= SAMPLE_TEXTURE2D(_BackReliefAlpha, sampler_BackReliefAlpha, saturate(patchUv)).r;
                colour.rgb = max(0, colour.rgb * (1 + shade * coverage * .45)
                                 + max(0, shade) * coverage * .09);
            }
            if (_BackOverlayStrength > 0)
            {
                half4 mask = SAMPLE_TEXTURE2D(_BackOverlayAlpha, sampler_BackOverlayAlpha, backUv);
                half coverage = lerp(mask.r, mask.a, _BackOverlayUsesAlpha);
                half2 slope = UnpackNormal(SAMPLE_TEXTURE2D(_BackOverlayNormal, sampler_BackOverlayNormal, backUv)).xy;
                half shade = clamp(dot(slope, key.xy) * _BackOverlayStrength, -1, 1);
                colour.rgb = max(0, colour.rgb * (1 + shade * coverage * .45)
                                 + max(0, shade) * coverage * .09);
            }
        }
    }
    else
    {
        float2 uv = i.uv;
        if (!front)
        {
            maskUv.x = 1 - maskUv.x;
            uv.x = _AtlasStart + _AtlasWidth * maskUv.x;
        }
        colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
    }
    // Front-reading UVs preserve the same physical cutout when the ticket flips.
    half4 silhouette = SAMPLE_TEXTURE2D(_TicketAlphaMask, sampler_TicketAlphaMask, i.uv);
    colour.a *= _Opacity * SAMPLE_TEXTURE2D(_AlphaMask, sampler_AlphaMask, maskUv).r
             * lerp(silhouette.r, silhouette.a, _TicketAlphaUsesAlpha);
    return colour;
 }
 ENDHLSL }
 }
}

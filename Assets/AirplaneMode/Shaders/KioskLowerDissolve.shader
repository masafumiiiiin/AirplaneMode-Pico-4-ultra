Shader "AirplaneMode/Kiosk Lower Dissolve"
{
    Properties
    {
        _BaseMap("Albedo", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _MetallicGlossMap("Metallic (R) and smoothness (A)", 2D) = "white" {}
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        [Toggle] _UsePbrSurface("Use mapped PBR surface", Float) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = .5
        [HideInInspector] _DissolveWorldHeight("Dissolve world height", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Metallic;
                half _Smoothness;
                half _BumpScale;
                half _UsePbrSurface;
                float _DissolveWorldHeight;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; half fog:TEXCOORD3; half3 tangentWS:TEXCOORD4; half tangentSign:TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS=p.positionCS; o.positionWS=p.positionWS;
                o.normalWS=TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS=TransformObjectToWorldDir(i.tangentOS.xyz);
                o.tangentSign=i.tangentOS.w*GetOddNegativeScale();
                o.uv=TRANSFORM_TEX(i.uv,_BaseMap); o.fog=ComputeFogFactor(p.positionCS.z);
                return o;
            }
            void Dissolve(float3 p)
            {
                clip(p.y-_DissolveWorldHeight);
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Dissolve(i.positionWS);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                half3 tangent=normalize(i.tangentWS);
                half3 n=normalize(i.normalWS);
                half3 bitangent=normalize(cross(n,tangent))*i.tangentSign;
                half3 mapNormal=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
                n=normalize(tangent*mapNormal.x+bitangent*mapNormal.y+n*mapNormal.z);
                half4 packed = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, i.uv);
                if (_UsePbrSurface > .5)
                {
                    InputData input = (InputData)0;
                    input.positionWS = i.positionWS;
                    input.positionCS = i.positionCS;
                    input.normalWS = n;
                    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                    input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                    input.bakedGI = SampleSH(n);
                    input.shadowMask = half4(1,1,1,1);
                    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                    SurfaceData surface = (SurfaceData)0;
                    surface.albedo = albedo;
                    surface.metallic = packed.r * _Metallic;
                    surface.smoothness = packed.a * _Smoothness;
                    surface.occlusion = 1;
                    surface.alpha = 1;
                    half4 result = UniversalFragmentPBR(input, surface);
                    result.rgb = MixFog(result.rgb, i.fog);
                    return result;
                }

                Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl=saturate(dot(n,sun.direction));
                half3 ambient=SampleSH(n);
                half3 lighting=ambient+sun.color*ndl*sun.shadowAttenuation;
                half metallic=packed.r*_Metallic;
                half3 colour=albedo*lighting+sun.color*pow(saturate(dot(reflect(-sun.direction,n),normalize(GetWorldSpaceViewDir(i.positionWS)))),lerp(8,128,_Smoothness))*metallic*.25;
                return half4(MixFog(colour,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Metallic; half _Smoothness; half _BumpScale; half _UsePbrSurface;
                float _DissolveWorldHeight;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; };
            V vertShadow(A i) { V o; o.positionWS=TransformObjectToWorld(i.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.positionWS); return o; }
            half4 fragShadow(V i):SV_Target { clip(i.positionWS.y-_DissolveWorldHeight); return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

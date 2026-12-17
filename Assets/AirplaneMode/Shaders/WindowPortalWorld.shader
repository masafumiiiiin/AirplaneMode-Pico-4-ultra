Shader "AirplaneMode/WindowPortalWorld"
{
    Properties
    {
        _BaseMap ("Scene texture", 2D) = "white" {}
        _BaseColor ("Scene colour", Color) = (0.65,0.82,1,1)
        _SunColor ("Sun tint", Color) = (1,0.8,0.5,0)
        _SunDirection ("Sun direction", Vector) = (0,0.7,0.7,0)
        _Shading ("3D shading", Range(0,1)) = 0.5
        [HideInInspector] _FlightBankRadians ("Exterior bank radians", Float) = 0
        [HideInInspector] _FlightBankPivot ("Exterior bank pivot", Vector) = (0,0,0,0)
        [HideInInspector] _FlightBankAxis ("Exterior bank axis", Vector) = (0,0,1,0)
        [HideInInspector] _FlightExteriorRotation ("Exterior rotation", Vector) = (0,0,0,1)
        _SoftEdge ("Soft alpha edge", Range(0,1)) = 0
        [Enum(Off,0,On,1)] _ZWrite ("Depth writing", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite [_ZWrite] ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref 3 Comp Equal Pass Keep }
        Pass
        {
            Name "WindowWorld"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD0; float2 uv:TEXCOORD1; float3 positionWS:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _SunColor;
                float4 _SunDirection;
                float _Shading, _SoftEdge, _FlightBankRadians;
                float4 _FlightBankPivot, _FlightBankAxis, _FlightExteriorRotation;
            CBUFFER_END
            float3 BankVector(float3 value)
            {
                float4 q=_FlightExteriorRotation;
                return value+2*cross(q.xyz,cross(q.xyz,value)+q.w*value);
            }
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS=_FlightBankPivot.xyz+BankVector(TransformObjectToWorld(input.positionOS.xyz)-_FlightBankPivot.xyz);
                output.normalWS=BankVector(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS=TransformWorldToHClip(output.positionWS);
                output.uv=input.uv;
                return output;
            }
            half4 frag(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 textureColor=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv);
                half3 normal=normalize(input.normalWS);
                half diffuse=saturate(dot(normal,normalize(_SunDirection.xyz)))*.65h+.35h;
                half3 colour=textureColor.rgb*_BaseColor.rgb*lerp(1,diffuse,_Shading);
                colour+=_SunColor.rgb*_SunColor.a*pow(saturate(dot(normal,normalize(_SunDirection.xyz))),8);
                half alpha=textureColor.a*_BaseColor.a;
                if(_SoftEdge>0)
                {
                    half3 viewDir=normalize(_WorldSpaceCameraPos-input.positionWS);
                    alpha*=lerp(1,smoothstep(0,.75h,abs(dot(normal,viewDir))),_SoftEdge);
                }
                return half4(colour,alpha);
            }
            ENDHLSL
        }
    }
}

Shader "AirplaneMode/WindowPortalAperture"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest LEqual ColorMask 0
        Stencil { Ref 3 Comp Always Pass Replace }
        Pass
        {
            Name "WriteWindowStencil"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 frag(Varyings input):SV_Target { return 0; }
            ENDHLSL
        }
    }
}

Shader "Hidden/AirplaneMode/Ticket Edition Relief"
{
    Properties
    {
        _MainTex ("Composed ticket", 2D) = "white" {}
        _EditionMask ("Front main alpha mask", 2D) = "black" {}
        [Normal] _EditionNormal ("Front main normal", 2D) = "bump" {}
        _EditionMaskUsesAlpha ("Reads alpha channel", Float) = 0
        _EditionNormalStrength ("Relief strength", Float) = 1
        _EditionColor ("Edition color", Color) = (0.2,0.33,0.42,1)
        _EditionOpacity ("Edition color opacity", Float) = 0
        _MainCouponWidth ("Main coupon UV width", Float) = 0.7
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _EditionMask, _EditionNormal;
            half _EditionMaskUsesAlpha, _EditionNormalStrength;
            half4 _EditionColor;
            half _EditionOpacity;
            float _MainCouponWidth;

            half4 Frag(v2f_img input) : SV_Target
            {
                half4 ticket = tex2D(_MainTex, input.uv);
                if (input.uv.x >= _MainCouponWidth) return ticket;

                float2 couponUv = float2(input.uv.x / _MainCouponWidth, input.uv.y);
                half4 mask = tex2D(_EditionMask, couponUv);
                half coverage = lerp(mask.r, mask.a, _EditionMaskUsesAlpha);
                ticket.rgb = lerp(ticket.rgb, _EditionColor.rgb, coverage * _EditionOpacity);
                half2 slope = UnpackNormal(tex2D(_EditionNormal, couponUv)).xy;
                half shade = clamp(dot(slope, half2(-.48, .62)) * _EditionNormalStrength, -1, 1) * coverage;
                ticket.rgb = saturate(ticket.rgb * (1 + shade * .45) + max(0, shade) * .09);
                return ticket;
            }
            ENDCG
        }
    }
}

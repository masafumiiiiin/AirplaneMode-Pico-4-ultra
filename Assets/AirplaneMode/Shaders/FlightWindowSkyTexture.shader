Shader "AirplaneMode/FlightWindowSkyTexture"
{
    Properties
    {
        _CreditsMap("Native Cesium attribution / 数据署名", 2D)="black"{}
        _ShowCityCredits("City attribution visible / 城市署名", Float)=0
        _BaseMap("Sky camera / 天空相机", 2D)="black"{}
        _CloudTransmittance("Cloud transmittance / 云透射率", 2D)="white"{}
        _NightCloudColor("Night cloud fill / 夜间云海微光", Color)=(.012,.02,.035,1)
        _NightColor("Night color / 夜空底色", Color)=(.003,.006,.014,1)
        _StarColor("Star color / 星光颜色", Color)=(.65,.78,1,1)
        _StarBrightness("Star brightness / 星光亮度", Range(0,1))=.16
        _StarDensity("Star density / 星光密度", Range(.001,.12))=.025
        _StarSize("Star size / 星点大小", Range(.02,.3))=.1
        [HideInInspector] _SeatPreviewDaylight("Seat preview daylight", Float)=0
        _NightAmount("Night amount / 夜晚权重", Range(0,1))=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest LEqual
        Stencil { Ref 3 Comp Equal Pass Keep }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float4 screen:TEXCOORD0; float3 ray:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_CreditsMap); SAMPLER(sampler_CreditsMap);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_CloudTransmittance); SAMPLER(sampler_CloudTransmittance);
            CBUFFER_START(UnityPerMaterial)
                float4 _NightColor, _StarColor, _NightCloudColor;
                float4x4 _WindowWorldToLocal, _SkyInverseProjectionRotation;
                float4 _CreditsLocalRect;
                float _ShowCityCredits;
                float _StarBrightness, _StarDensity, _StarSize, _NightAmount;
                float _SeatPreviewDaylight;
            CBUFFER_END
            float hash(float3 p)
            {
                p=frac(p*.1031);p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float previewCloudNoise(float2 p)
            {
                float2 grid=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(float3(grid,0)),hash(float3(grid+float2(1,0),0)),f.x),
                            lerp(hash(float3(grid+float2(0,1),0)),hash(float3(grid+1,0)),f.x),f.y);
            }
            float stars(float3 ray)
            {
                float3 cellPosition=ray*420;
                float3 cell=floor(cellPosition);
                float3 offset=float3(hash(cell+3),hash(cell+7),hash(cell+13))*.6+.2;
                float distanceToStar=length(frac(cellPosition)-offset);
                float aa=max(length(fwidth(cellPosition)),.03);
                float spot=1-smoothstep(_StarSize,_StarSize+aa,distanceToStar);
                return spot*step(1-_StarDensity,hash(cell))*lerp(.3,1,hash(cell+21));
            }
            V vert(A input) { V o; UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.screen=ComputeScreenPos(o.positionCS);o.ray=TransformObjectToWorld(input.positionOS.xyz)-_WorldSpaceCameraPos;return o; }
            half4 frag(V i):SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.screen.xy/i.screen.w;
                half3 sky=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                half transmission=saturate(SAMPLE_TEXTURE2D(_CloudTransmittance,sampler_CloudTransmittance,uv).a);
                float4 skyRay=mul(_SkyInverseProjectionRotation,float4(uv*2-1,1,1));
                float3 ray=normalize(skyRay.xyz);
                float horizonFade=smoothstep(-.04,.15,ray.y);
                half3 night=_NightColor.rgb+_StarColor.rgb*stars(ray)*_StarBrightness*horizonFade;
                half3 result=sky+night*_NightAmount*transmission+_NightCloudColor.rgb*(1-transmission)*_NightAmount;
                if (_SeatPreviewDaylight > .5)
                {
                    // A stable, sunlit cloud deck for the seat demo, independent of the current route.
                    float down = .63 - uv.y;
                    float2 cloudPoint = float2(uv.x, down * .62) * 28;
                    float shape = previewCloudNoise(cloudPoint)*.52 + previewCloudNoise(cloudPoint*2.03)*.28
                        + previewCloudNoise(cloudPoint*4.1)*.14 + previewCloudNoise(cloudPoint*8.3)*.06;
                    float coverage = smoothstep(.24,.55,shape)*smoothstep(0,.20,down);
                    half3 daytimeSky = lerp(half3(.57,.75,.92),half3(.17,.42,.75),smoothstep(-.13,.36,ray.y));
                    half3 daytimeCloud = lerp(half3(.54,.65,.80),half3(.97,.99,1),smoothstep(.22,.64,shape));
                    result = lerp(daytimeSky,daytimeCloud,coverage);
                }
                float3 eyeLocal=mul(_WindowWorldToLocal,float4(_WorldSpaceCameraPos,1)).xyz;
                float3 dirLocal=mul((float3x3)_WindowWorldToLocal,normalize(i.ray));
                float hit=(-.02-eyeLocal.z)/(abs(dirLocal.z)>.0001?dirLocal.z:.0001);
                float2 localPoint=(eyeLocal+dirLocal*hit).xy;
                float2 creditUv=(localPoint-_CreditsLocalRect.xy)/max(_CreditsLocalRect.zw,.001);
                half4 credit=SAMPLE_TEXTURE2D(_CreditsMap,sampler_CreditsMap,saturate(creditUv));
                float inside=step(0,creditUv.x)*step(creditUv.x,1)*step(0,creditUv.y)*step(creditUv.y,1);
                result=lerp(result,credit.rgb/max(credit.a,.001),credit.a*inside*_ShowCityCredits);
                return half4(result,1); }
            ENDHLSL
        }
    }
}




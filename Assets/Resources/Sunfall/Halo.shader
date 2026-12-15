Shader "Starfall/Firelight"
{
    Properties
    {
        _Color("Light", Color) = (1,1,1,1)
        _Radius("Radius", Float) = 1
        _Flame("Embers", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Radius;
                float _Flame;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                half2 uv : TEXCOORD0;
                float phase : TEXCOORD1;
            };
            Varyings Vert(float4 p : POSITION)
            {
                Varyings o;
                float3 center=TransformObjectToWorld(float3(0,0,0));
                float3 view=TransformWorldToView(center);
                o.uv=p.xy*2;
                view.xy+=o.uv*_Radius;
                view.z+=_Radius*.35;
                o.position=mul(UNITY_MATRIX_P,float4(view,1));
                o.phase=_Time.y + dot(center.xz,float2(1.51,.796));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.uv;
                float d=dot(p,p);
                float t=i.phase;
                float wave=.93+.05*sin(5*t)+.08*sin(11.1*t);
                float light=exp2(-d*8)*.28+exp2(-d*80)*.94;
                if (_Flame>.5)
                {
                    light*=wave;
                    for(int j=0;j<5;j++)
                    {
                        float k=frac(t*.75+j*.191);
                        float2 drift=float2(.15*sin(t*2+j*17)+.16*k,.74*k);
                        float2 q=(p-drift)*float2(68,43);
                        light+=saturate(1-dot(q,q))*(1-k);
                    }
                }
                return half4(_Color.rgb*light*wave*saturate(1-d),0);
            }
            ENDHLSL
        }
    }
}

Shader "Starfall/Spring"
{
    Properties { _Phase("Time", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Offset -1,-1
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Phase;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 pool : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p.xyz);
                o.pool=p.xz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.pool;
                float r=length(p);
                float t=_Phase;
                float swell=sin(p.x*15+t*3.7)*sin(p.y*18-t*2.1);
                float wave=r+.017*swell;
                float ripple=cos(wave*30-t*6);
                float filaments=cos(18*wave-t*3+sin(17*p.x+t))+sin(23*p.y-1.4*t);
                float light=pow(saturate(.5+.5*ripple),18)*(.52+.35*swell);
                light+=pow(saturate(.5*filaments),6)*.46;
                float falloff=1-smoothstep(.56,.86,r);
                return half4((float3(.016,.20,.26)+float3(.38,1,.89)*light)*falloff,0);
            }
            ENDHLSL
        }
    }
}

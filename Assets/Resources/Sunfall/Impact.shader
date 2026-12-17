Shader "Starfall/Impact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;
            };

            Varyings Vert(float3 p : POSITION, float2 corner : TEXCOORD0, float4 axis : TEXCOORD1, half4 color : COLOR)
            {
                Varyings o;
                float3 center=TransformWorldToView(TransformObjectToWorld(p));
                center.xy+=axis.xy*corner.x+float2(-axis.y,axis.x)*axis.z*corner.y;
                center.z+=.32;
                o.position=mul(UNITY_MATRIX_P,float4(center,1));
                o.color=color;
                o.uv=float3(corner,axis.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.uv.xy;
                float2 q=abs(p);
                float kind=i.uv.z;
                float radius=dot(p,p);
                float glow=exp2(-5*radius)*saturate(1-radius);
                float d, core;
                if (kind>2.5)
                {
                    // Four pointed rays surround a white-hot contact star.
                    d=min(q.x,q.y)+.19*max(q.x,q.y);
                    core=exp2(-24*d*d);
                    d*=5.5;
                }
                else if (kind>1.5)
                {
                    // A curled blade with a fine vein for the archer.
                    float vein=abs(p.y+.28*p.x*p.x);
                    d=vein*1.34+q.x*1.08;
                    core=.43*exp2(-120*vein*vein);
                }
                else if (kind>.5)
                {
                    // Opposite faces of a tapered shard catch the moonlight.
                    d=q.x+q.y*1.45;
                    core=p.y>.26*p.x ? .61 : .06;
                }
                else
                {
                    d=q.x+q.y*1.6;
                    core=exp2(-12*radius);
                }
                float width=max(.02,.52*fwidth(d));
                float mask=1-smoothstep(.84-width,.84+width,d);
                half3 light=i.color.rgb*(mask+.29*glow)+mask*core;
                return half4(light,mask*.83)*i.color.a;
            }
            ENDHLSL
        }
    }
}

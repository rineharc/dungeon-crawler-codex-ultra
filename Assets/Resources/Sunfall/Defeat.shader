Shader "Starfall/Defeat"
{
    Properties
    {
        _SurfaceMap("Guardian", 2D) = "white" {}
        _BaseColor("Fill", Color) = (1,1,1,1)
        _HitLight("Impact", Vector) = (1,1,1,0)
        _Burn("Dissolve", Range(0,1)) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SurfaceMap);
            SAMPLER(sampler_SurfaceMap);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _Body;
                half4 _BaseColor, _HitLight;
                float _Burn;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 body : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 view : TEXCOORD3;
            };

            Varyings Vert(float3 p : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                o.position=TransformWorldToHClip(world);
                o.body=mul(_Body,float4(world,1)).xyz;
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceNormalizeViewDir(world);
                o.uv=uv;
                return o;
            }

            float Ash(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                float4 x=frac((cell.x+float4(0,1,0,1))*.1031);
                float4 y=frac((cell.y+float4(0,0,1,1))*.0973);
                float4 h=frac((x+19.19)*(y+23.71)*(x+y+.77));
                float2 row=lerp(h.xz,h.yw,f.x);
                return lerp(row.x,row.y,f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 albedo=SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,i.uv).rgb*_BaseColor.rgb;
                half3 normal=normalize(i.normal);
                half rim=1-saturate(dot(normal,i.view));
                Light sun=GetMainLight();
                half3 key=sun.color*saturate(dot(normal,sun.direction));
                half3 shade=half3(.52,.54,.61)+normal.y*.20;
                half3 color=albedo*(shade+key);
                half3 tint=_HitLight.rgb;
                color+=_HitLight.a*(.23+tint*(.45+rim*rim*1.9));
                if (_Burn>0)
                {
                    // Different planes cut through a single actor-space field.
                    // Warden wings, separate meshes and UV seams burn together.
                    float3 p=i.body;
                    float cloud=Ash((p.xy+p.z*float2(.68,-.45))*7.5);
                    float grain=Ash((p.zy+p.x*float2(-.77,.35))*33.0);
                    float edge=p.y+.42*(cloud-.5)+.22*(grain-.5)+.25-1.56*_Burn;
                    clip(edge);
                    float heat=1-smoothstep(.01,.155,edge);
                    float gold=1-smoothstep(0,.045,edge);
                    color*=1-.69*smoothstep(.02,.46,_Burn);
                    color+=tint*(1.25*heat+.25*rim);
                    color+=half3(1.7,.77,.18)*gold;
                }
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}

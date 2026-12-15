Shader "Starfall/Eclipse cloth"
{
    Properties
    {
        _BaseMap("Palette", 2D) = "white" {}
        _EmissionMap("Starlight", 2D) = "black" {}
        _Grain("Fiber variation", 2D) = "gray" {}
        _BaseColor("Dye",Color) = (1,1,1,1)
        _EmissionColor("Light",Color) = (1,1,1,1)
        _Smoothness("Thread polish",Range(0,1)) = 0.36
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _EmissionColor;
                half _Smoothness;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 thread : TEXCOORD3;
            };
            Varyings Vert(float4 pos : POSITION,float3 normal : NORMAL,float2 uv : TEXCOORD0,float2 thread : TEXCOORD1)
            {
                Varyings o;
                o.world=TransformObjectToWorld(pos.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.uv=uv;
                o.thread=thread;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                half4 finish=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv);
                half3 glow=finish.rgb*_EmissionColor.rgb;
                half grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.thread).g-.51h;
                half3 normal=normalize(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half beam=saturate(dot(normal,sun.direction));
                half up=saturate(.45h+.55h*normal.y);
                half3 sky=lerp(half3(.13h,.105h,.1h),half3(.52h,.63h,.78h),up);
                // Low warm bounce from the flagstones reveals the folds even
                // with the sun behind the player. The gilded seams catch the rim.
                half side=saturate(dot(normal,half3(.775h,.22h,-.59h)));
                half3 bounce=half3(.69h,.51h,.32h)*side;
                half3 key=sun.color*beam*sun.shadowAttenuation;
                half rim=1-saturate(dot(normal,view));
                half teal=saturate((albedo.g-albedo.r)*15);
                half glint=pow(saturate(dot(normal,normalize(sun.direction+view))),24);
                half3 color=albedo*(sky+bounce+key)*clamp(1.04h+grain*1.7h,.64h,1.39h);
                // Reflections of cool sky and warm paving meet at a darker
                // horizon on the curved bronze. The cloth has zero polish.
                half elevation=reflect(-view,normal).y;
                half3 reflection=lerp(half3(1.22h,.79h,.48h),half3(.92h,1.25h,1.65h),
                                      smoothstep(-.07h,.12h,elevation));
                half3 metal=albedo*(reflection*(.28h+.74h*abs(elevation))+.54h*key);
                metal+=half3(1,.87h,.63h)*(1.6h*glint*sun.shadowAttenuation+.17h*rim*rim);
                color=lerp(color,metal*clamp(1+grain*1.25h,.69h,1.29h),finish.a);
                color+=half3(.44h,.72h,.85h)*teal*(.012h+.09h*side)*side;
                color+=half3(1,.72h,.36h)*(rim*rim*.11h+glint*_Smoothness)*(.15h+beam);
                color+=glow*(.89h+side*.65h);
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

Shader "Starfall/Sunlit ashlar"
{
    Properties
    {
        _BaseMap("Limestone", 2D) = "white" {}
        _Swatches("Inlay", 2D) = "white" {}
        _Glow("Emission", 2D) = "black" {}
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Sunfall"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _ORNAMENT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Swatches);
            SAMPLER(sampler_Swatches);
            TEXTURE2D(_Glow);
            SAMPLER(sampler_Glow);
            float3 _StarfallFocus;

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tint : COLOR;
                float2 slab : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings Vert(float4 pos : POSITION, float3 normal : NORMAL, half4 tint : COLOR,
                          float2 slab : TEXCOORD0, float2 uv : TEXCOORD1)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.tint = tint;
                o.slab = slab;
                o.uv = uv;
                #if defined(_ORNAMENT)
                    o.uv = (o.world.xz + float2(.38,.86) * o.world.y) * .33;
                    o.tint = half4(SAMPLE_TEXTURE2D_LOD(_Swatches, sampler_Swatches, slab, 0).rgb, 1);
                #endif
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Feather a window into high foreground stonework around the
                // hero. The full mesh still casts its shadow and blocks travel.
                float3 delta = i.world - _StarfallFocus;
                if (delta.z < -.16 && i.world.y > .18)
                {
                    float2 q = mul((float3x3)UNITY_MATRIX_V, delta).xy / float2(1.18, 1.52);
                    float weight = smoothstep(.5,1.2,dot(q,q));
                    clip(weight - InterleavedGradientNoise(i.clip.xy,0));
                }
                // The local stone grain breaks at the joints. A much coarser wash
                // continues across blocks, unifying them under the same weathering.
                float2 p = i.world.xz + float2(.31, .7) * i.world.y;
                half grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).g - .51h;
                half wash = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p * .036).g - .51h;
                half3 stone = i.tint.rgb * clamp(1.08h + grain * 2.15h + wash * 1.18h, .46h, 1.55h);
                #if !defined(_ORNAMENT)
                    half edge = 1 - max(abs(i.slab.x),abs(i.slab.y));
                    half wear = saturate(1 - edge * 8 + grain * 3);
                    stone *= 1 - .08h * wear;
                #endif
                half occlusion = i.tint.a;
                if (i.world.y<.08)
                    occlusion *= 1 - .48h * exp2(-dot(delta.xz,delta.xz)*3.28);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    occlusion *= GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
                #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half incidence = saturate(dot(sun.direction, i.normal));
                half3 diffuse = sun.color * sun.shadowAttenuation * incidence;
                half3 sky = half3(.32h,.395h,.55h) * (.68h + .32h * saturate(i.normal.y));
                // Warm indirect light on the stone faces near the paving.
                half bounce = .115h * saturate(1 - i.normal.y) * saturate(1.3h - i.world.y * .42h);
                half3 result = stone * (sky + bounce * half3(1,.68h,.39h) + diffuse) * occlusion;
                #if defined(_ORNAMENT)
                    half3 glow = SAMPLE_TEXTURE2D(_Glow,sampler_Glow,i.slab).rgb;
                    half glint = saturate(.6h * i.normal.x - .48h*i.normal.z + .23h * i.normal.y);
                    result += glint * half3(.52h,.29h,.13h) * stone + glow * 1.3h;
                #endif
                return half4(result,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

Shader "Starfall/Portal Veil"
{
    Properties
    {
        [HideInInspector] _Corruption("Corrupted portal",Float) = 0
        [HideInInspector] _Phase("Trial time",Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Name "Vortex"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Phase, _Corruption;
            CBUFFER_END
            float3 _StarfallFocus;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 disk : TEXCOORD0;
                float3 hero : TEXCOORD1;
            };

            Varyings Vert(float3 pointOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(pointOS);
                o.position = TransformWorldToHClip(world);
                o.disk = pointOS.xy;
                o.hero = mul((float3x3)UNITY_MATRIX_V,world-_StarfallFocus);
                return o;
            }

            float2 Turn(float2 p, float angle)
            {
                float c = cos(angle), s = sin(angle);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }

            // Evaluate all four lattice corners together. Independent scales
            // in the rotating coordinates give the clouds soft, broken edges.
            float Mist(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                float4 x = frac((cell.x + float4(0,1,0,1))*.1031);
                float4 y = frac((cell.y + float4(0,0,1,1))*.0973);
                float4 h = (x + 19.19)*(y + 23.71);
                h = frac(h*(x+y+.77));
                f = f*f*(3-2*f);
                float2 row = lerp(h.xz,h.yw,f.x);
                return lerp(row.x,row.y,f.y);
            }

            // A narrow thread keeps its energy as the portal recedes or the
            // camera looks down on it. Filter in screen space along the normal.
            float Thread(float d, float width)
            {
                float pixel = .52*fwidth(d);
                float variance = width*width + pixel*pixel;
                return width*rsqrt(variance)*exp2(-d*d/variance);
            }

            float Stars(float2 p, float time, float flare)
            {
                float3 seed = frac(floor(p).xyx*float3(.1031,.1030,.0973));
                seed += dot(seed,seed.yzx+33.33);
                seed = frac((seed.xxy+seed.yzz)*seed.zyx);
                float2 d = frac(p)-(.19+.62*seed.xy);
                float px = .43*length(fwidth(p));
                float r = .014+.028*seed.z*seed.z;
                float width = r*r+px*px;
                float glint = exp2(-dot(d,d)/width)*r*rsqrt(width);
                float2 ray = d*d;
                float2 beams = exp2(-ray/width*3-ray.yx*77);
                glint += flare*(beams.x+beams.y)*smoothstep(.79,1.,seed.z);
                float pulse = .65+.35*sin(time*(1.1+2.6*seed.y)+seed.x*41);
                return glint*seed.z*pulse;
            }

            float3 Sky(float2 p, float t)
            {
                float radius = length(p);
                float edge = 1-radius;
                // Twist Cartesian coordinates instead of sampling across an
                // angular seam. The tightest coils disappear into the throat.
                float depth = log2(radius+.14);
                float2 veilUV = Turn(p,.26*t);
                float shimmer = Mist(veilUV*4.7+float2(.12,-.18)*t);
                float vapor = Mist(veilUV*14.1+float2(-.14,-.26)*t+29.0);
                float2 q = Turn(p,3.36*depth+.52*t+.34*(shimmer-.5)+.074*(vapor-.5));
                float2 drift = float2(.14,-.08)*t;
                float haze = Mist(q*3.1+drift+3.2);
                float cloud = Mist(q*7.7-drift+9.8);
                float dust = Mist(q*16.3+2*drift+5.1);
                float grain = Mist(q*34.1-3*drift+17.2);
                float billow = .56*haze+.27*cloud+.12*dust+.05*grain;
                float2 flow = Turn(q,1.18*(billow-.5));
                float d = flow.y+.07*(cloud-.5);
                float path = flow.x+.22*flow.y-.12*(haze-.5);
                float tunnel = smoothstep(.04,.42,radius);
                float fog = smoothstep(.22,.80,billow+.25*(shimmer-.5)+.20*(vapor-.5));
                float plume = exp2(-d*d*31);
                float wisp = exp2(-path*path*69);

                // Indigo shadows behind an azure nebula, lit from the outside.
                float3 sky = float3(.002,.004,.018);
                sky += float3(.008,.035,.199)*tunnel*(.33+fog);
                sky += float3(.011,.21,.46)*fog*(.25+plume+.42*wisp);
                sky += float3(.008,.44,.39)*plume*fog*tunnel;
                sky += float3(.045,.04,.22)*wisp*(1-fog);
                float ribbon = Thread(d,.024)*(.07+1.19*fog);
                ribbon += .49*Thread(d+.065+.03*dust,.009)*cloud;
                ribbon += .38*Thread(path-.018*grain,.013)*smoothstep(.28,.75,dust);
                sky += float3(.14,1.09,.94)*ribbon*smoothstep(.05,.25,radius);
                sky *= (.13+.87*smoothstep(.05,.26,radius))*(.53+.58*shimmer+.39*vapor);

                // Two depths of starlight move more slowly than the gas.
                float flecks = Stars(Turn(p,.085*t+.53*radius)*15.4+2.6,t,0);
                float sparks = Stars(Turn(p,.19*t+.23*radius)*5.9+1.1,t,1);
                sky += float3(.59,.92,1)*flecks*.63;
                sky += float3(1,.91,.68)*sparks*1.65;

                float surf = exp2(-14*abs(edge));
                sky += float3(.04,.74,.84)*surf*(.56+billow);
                sky += float3(.51,1,.98)*Thread(edge-.013,.012);
                sky += float3(.09,.75,1)*Thread(edge-.057-.021*dust,.005)*fog;
                return sky;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.disk);
                float aa = max(.0001,.55*fwidth(r));
                float alpha = 1-smoothstep(1-aa,1+aa,r);
                // Opaque characters in front already pass the depth test.
                // Reveal the part just through the threshold with a soft window.
                float2 q = i.hero.xy/float2(.82,1.22);
                float behind = smoothstep(-.38,.18,i.hero.z)*(1-smoothstep(.85,2.6,i.hero.z));
                alpha *= 1-.60*behind*(1-smoothstep(.28,1.46,dot(q,q)));
                float3 sky=Sky(i.disk,_Phase*(1-2*_Corruption));
                float3 eclipse=float3(sky.b*.95,sky.g*.21,sky.b*.62+sky.g*.42);
                return half4(lerp(sky,eclipse,_Corruption)*alpha,alpha);
            }
            ENDHLSL
        }
    }
}

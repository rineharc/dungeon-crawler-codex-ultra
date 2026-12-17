Shader "Starfall/Ability"
{
    Properties
    {
        [HideInInspector] _Pulse("Model, clock, warning, progress", Vector) = (0,0,0,0)
        [HideInInspector] _Footprint("Radius, half width, reach, active", Vector) = (1,0,0,0)
        [HideInInspector] _Accent("Element and afterglow", Vector) = (1,.5,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Pulse, _Footprint, _Accent;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 ground : TEXCOORD0;
                half4 light : TEXCOORD1;
            };

            Varyings Vert(float3 p : POSITION, half4 light : TEXCOORD0)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.ground=p.xz;
                o.light=light;
                return o;
            }

            // Keep line weights in court units as the footprint changes.
            float Line(float d, float width, float aa)
            {
                return 1-smoothstep(width-aa,width+aa,abs(d));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 accent=_Accent.rgb, ivory=float3(1.48,1.14,.69);
                if (i.light.w>.5)
                {
                    float3 color=lerp(accent,ivory,i.light.x)*i.light.y;
                    return half4(color*i.light.z,i.light.z);
                }

                float2 p=i.ground;
                float kind=_Pulse.x, t=_Pulse.y, warn=_Pulse.z, age=_Pulse.w;
                float radius=_Footprint.x, width=_Footprint.y, reach=_Footprint.z;
                float active=_Footprint.w;
                float aa=max(.009,.48*length(fwidth(p)));
                float d, motif, advance, border=0, sheen=0;
                if (kind==1 || kind==8 || kind==9)
                {
                    // The pounce and ray have round caps. The moving wave
                    // stops at two square corners and leaves safe ground behind it.
                    float along=p.y/max(.01,reach);
                    if (kind==8)
                    {
                        float2 q=abs(p-float2(0,.5*reach))-float2(width,.5*reach);
                        d=-length(max(q,0))-min(0,max(q.x,q.y));
                    }
                    else d=width-length(float2(p.x,p.y-clamp(p.y,0,reach)));

                    float v=abs(p.x)/max(width,.01);
                    float tip=p.y+.66*abs(p.x)-1.14*t;
                    float chevron=frac(tip*.78)-.5;
                    float arrow=Line(chevron,.069,aa)*(1-smoothstep(.51,.76,v));
                    float rails=Line(d-.21,.022,aa);
                    if (kind==1)
                    {
                        motif=arrow+.46*rails;
                        border=Line(chevron,.112,aa)*(1-smoothstep(.53,.82,v));
                    }
                    else if (kind==8)
                    {
                        float swell=sin(3*p.x+2*t)+.45*sin(6*p.x-t);
                        float wave=frac(.65*p.y-.85*t+.066*swell)-.5;
                        motif=Line(wave,.046,aa)+.43*arrow;
                        border=Line(wave,.083,aa);
                    }
                    else
                    {
                        float diamonds=abs(frac(p.y*.78-t)-.5)+abs(p.x)*.54;
                        motif=Line(diamonds-.18,.034,aa)+.48*Line(p.x,.026,aa);
                    }
                    advance=Line((along-warn)*reach,.055,aa);
                }
                else
                {
                    float r=length(p);
                    float u=r/max(.01,radius);
                    float a=atan2(p.y,p.x+.00001);
                    d=radius-r;
                    advance=Line(r-warn*radius,.039,aa);
                    // The perimeter stays fixed during warning. Only the
                    // shock front can hurt the player once the fist lands.
                    if (kind==3) d=active>.5 ? width-abs(r-age*radius) : radius+width-r;
                    float ticks=kind==10 ? 12 : (kind==5 ? 6 : 16);
                    float tooth=abs(frac(a*(ticks/6.2831853)+.5)-.5);
                    float marks=(1-smoothstep(.045,.10,tooth))*smoothstep(.7,.85,u);
                    motif=marks;
                    if (kind==2)
                        motif+=Line(sin(3*a-5*t+5*u),.088,.04)*smoothstep(.26,.81,u);
                    else if (kind==3)
                        motif+=Line(frac(r*.94-.66*t)-.5,.043,aa);
                    else if (kind==4)
                    {
                        float venom=sin(4*p.x+t)*sin(4*p.y-2*t)+.65*sin(3*r-3*t);
                        motif+=.79*Line(venom,.09,.07);
                        sheen=active*.17*smoothstep(-.8,.2,venom);
                    }
                    else if (kind==5)
                        motif+=Line(u-.57-.08*cos(6*a-3*t),.036,aa);
                    else if (kind==6)
                        motif+=Line(u-.70+.17*abs(sin(4*a+t)),.025,aa);
                    else if (kind==7)
                        motif+=Line(u-.71-.083*sin(8*a+2*t),.029,aa)
                              +.6*Line(u-.71+.083*sin(8*a+2*t),.016,aa);
                    else
                    {
                        float hand=a+6.2831853*lerp(warn,age,active);
                        motif+=Line(r*sin(hand),.034,aa)*step(0,cos(hand))*(1-smoothstep(.70,.82,u))
                              +Line(u-.71,.009,aa*.38)+.7*Line(r-.23,.045,aa);
                    }
                }

                // A dark keyline survives sunlit marble. The red hot edge
                // always indicates danger, even for water and plant magic.
                float inside=smoothstep(-aa,aa,d);
                float key=Line(d-.064,.126,aa);
                float rim=Line(d-.060,.047,aa);
                float heat=saturate(warn*(1-active)+active*(1-age)*.78);
                float pulse=.84+.16*sin(t*7+heat*2);
                float ink=saturate(motif)*smoothstep(.10,.22,d);
                float sweep=advance*(1-active)*inside;
                float lane=(kind==1 || kind==8) ? 1 : 0;
                border*=smoothstep(.10,.22,d);
                float wash=inside*lerp(.24+.17*heat+.10*lane,.58+.07*heat,active);
                float opacity=max(max(wash,.89*key),max(.72*max(ink,border),.86*sweep));
                float3 danger=float3(1.35,.082,.024);
                float3 base=lerp(float3(.42,.008,.008),accent*.22,.08+.84*active);
                float3 light=(base+accent*sheen)*wash*(1-key)*(1-.88*border)+float3(.096,.008,.015)*key;
                light+=rim*lerp(danger,float3(1.59,.34,.067),heat*pulse);
                light+=accent*(ink*(.58+.35*active+.34*lane)*pulse+.24*Line(d-.2,.018,aa));
                light+=ivory*(.74*sweep+.30*rim*smoothstep(.83,1,heat));
                light+=danger*.20*exp2(-12*abs(d-.05));
                if (_Accent.w>0)
                {
                    float fade=1-_Accent.w;
                    float flare=Line(length(p)-radius*(1-fade*fade*fade),.19,aa);
                    return half4((ivory*flare+accent*.52*inside*fade)*fade,.42*inside*fade);
                }
                return half4(light,opacity);
            }
            ENDHLSL
        }
    }
}

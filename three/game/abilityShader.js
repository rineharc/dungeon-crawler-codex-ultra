// Local coordinates stay in court units, so borders and countdown strokes
// keep their weights as hazards expand. A single draw covers the footprint
// and the air above it. The latter is tagged by the fourth spark component.
export const vertexShader = `
  attribute vec4 spark;
  varying vec4 vSpark;
  varying vec2 ground;
  void main() {
    ground=position.xz;
    vSpark=spark;
    gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
  }
`;

export const fragmentShader = `
  uniform vec4 pulse, footprint, accent;
  varying vec2 ground;
  varying vec4 vSpark;
  const vec3 ivory=vec3(1.48,1.14,.69);
  const vec3 danger=vec3(1.35,.082,.024);
  const float tau=6.283185307;
  float line(float d,float width,float aa) {
    return 1.-smoothstep(width-aa,width+aa,abs(d));
  }

  vec4 classic(vec2 p,float kind,float warn,float aa) {
    // Original Sentinel ring, Warden arrowheads and the trap dial.
    float frame,glow;
    if (kind==12.) {
      float t=fract((p.y-.305)/.55);
      float arrow=abs(p.x)-(.078+.234*warn)*max(0.,1.-1.41*t);
      float clipped=max(.22-p.y,p.y-13.345);
      float d=max(clipped,max(arrow,max(-t,t-.71)*.55));
      frame=1.-smoothstep(.02-aa,.02+aa,d);
      glow=1.-smoothstep(-aa,aa,d+.004);
    } else {
      float r=length(p);
      float a=atan(p.y,p.x+.00001);
      float radius=footprint.x;
      float teeth=kind==11. ? 24. : 12.;
      float tooth=abs(fract(a*teeth/tau+.5)-.5)*tau*radius/teeth;
      float inward=radius-r;
      float len=.38+.18*(1.-step(.5,abs(fract(a*(teeth/3.)/tau+.5)-.5)*6.));
      float stroke=min(abs(inward-.099)-.074,
        max(max(.16-inward,inward-len),tooth-.09*(1.-inward/len)));
      frame=1.-smoothstep(.032-aa,.032+aa,stroke);
      glow=1.-smoothstep(-aa,aa,stroke);
    }
    return vec4(mix(vec3(.17,.01,.024),mix(danger,vec3(1.58,.35,.075),warn),glow),frame);
  }

  vec4 telegraph(vec2 p,float aa) {
    float kind=pulse.x,t=pulse.y,warn=pulse.z,age=pulse.w;
    float radius=footprint.x,width=footprint.y,reach=footprint.z,live=footprint.w;
    if (kind>=11. && kind<=12.) return classic(p,kind,warn,aa);
    float d,motif,advance,border=0.,sheen=0.;
    if (kind==1. || kind==8. || kind==9.) {
      // The Lion and Prism beam have round endcaps. The Tidecaller
      // sweeps a rectangle with square corners.
      if (kind==8.) {
        vec2 q=abs(p-vec2(0.,.5*reach))-vec2(width,.5*reach);
        d=-length(max(q,vec2(0.)))-min(0.,max(q.x,q.y));
      } else {
        d=width-length(vec2(p.x,p.y-clamp(p.y,0.,reach)));
      }
      float v=abs(p.x)/max(width,.01);
      float chevron=fract((p.y+.66*abs(p.x)-1.14*t)*.78)-.5;
      float arrow=line(chevron,.069,aa)*(1.-smoothstep(.51,.76,v));
      if (kind==1.) {
        motif=arrow+.46*line(d-.21,.022,aa);
        border=line(chevron,.112,aa)*(1.-smoothstep(.53,.82,v));
      } else if (kind==8.) {
        float swell=sin(3.*p.x+2.*t)+.45*sin(6.*p.x-t);
        float wave=fract(.65*p.y-.85*t+.066*swell)-.5;
        motif=line(wave,.046,aa)+.43*arrow;
        border=line(wave,.083,aa);
      } else {
        float diamonds=abs(fract(p.y*.78-t)-.5)+abs(p.x)*.54;
        motif=line(diamonds-.18,.034,aa)+.48*line(p.x,.026,aa);
      }
      advance=line(p.y-warn*reach,.055,aa);
    } else {
      float r=length(p),u=r/max(.01,radius);
      float a=atan(p.y,p.x+.00001);
      d=radius-r;
      advance=line(r-warn*radius,.039,aa);
      if (kind==3.) d=live>.5 ? width-abs(r-age*radius) : radius+width-r;
      float ticks=kind==10. ? 12. : (kind==5. ? 6. : 16.);
      float tooth=abs(fract(a*(ticks/tau)+.5)-.5);
      motif=(1.-smoothstep(.045,.10,tooth))*smoothstep(.7,.85,u);
      if (kind==2.) {
        motif+=line(sin(3.*a-5.*t+5.*u),.088,.04)*smoothstep(.26,.81,u);
      } else if (kind==3.) {
        motif+=line(fract(r*.94-.66*t)-.5,.043,aa);
      } else if (kind==4.) {
        float venom=sin(4.*p.x+t)*sin(4.*p.y-2.*t)+.65*sin(3.*r-3.*t);
        motif+=.79*line(venom,.09,.07);
        sheen=live*.17*smoothstep(-.8,.2,venom);
      } else if (kind==5.) {
        motif+=line(u-.57-.08*cos(6.*a-3.*t),.036,aa);
      } else if (kind==6.) {
        motif+=line(u-.70+.17*abs(sin(4.*a+t)),.025,aa);
      } else if (kind==7.) {
        motif+=line(u-.71-.083*sin(8.*a+2.*t),.029,aa)
              +.6*line(u-.71+.083*sin(8.*a+2.*t),.016,aa);
      } else if (kind==13.) {
        motif+=line(sin(4.*a-5.*t),.075,.04)*smoothstep(.5,.95,u);
        sheen=.3*warn*(1.+sin(t*24.));
      } else {
        float hand=a+tau*mix(warn,age,live);
        motif+=line(r*sin(hand),.034,aa)*step(0.,cos(hand))*(1.-smoothstep(.70,.82,u))
              +line(u-.71,.009,aa*.38)+.7*line(r-.23,.045,aa);
      }
    }

    // Dark surround for contrast on sunlit paving. Red always marks danger.
    float inside=smoothstep(-aa,aa,d);
    float key=line(d-.064,.126,aa);
    float rim=line(d-.060,.047,aa);
    float heat=clamp(warn*(1.-live)+live*(1.-age)*.78,0.,1.);
    float beat=.84+.16*sin(t*7.+heat*2.);
    float ink=clamp(motif,0.,1.)*smoothstep(.10,.22,d);
    float sweep=advance*(1.-live)*inside;
    float lane=(kind==1. || kind==8.) ? 1. : 0.;
    border*=smoothstep(.10,.22,d);
    float wash=inside*mix(.24+.17*heat+.10*lane,.58+.07*heat,live);
    float opacity=max(max(wash,.89*key),max(.72*max(ink,border),.86*sweep));
    vec3 base=mix(vec3(.34,.039,.025),accent.rgb*.22,.08+.84*live);
    vec3 light=(base+accent.rgb*sheen)*wash*(1.-key)*(1.-.88*border)+vec3(.13,.034,.025)*key;
    light+=rim*mix(danger,vec3(1.59,.34,.067),heat*beat);
    light+=accent.rgb*(ink*(.58+.35*live+.11*lane)*beat+.24*line(d-.2,.018,aa));
    light+=ivory*(.74*sweep+.30*rim*smoothstep(.83,1.,heat));
    light+=danger*.20*exp2(-12.*abs(d-.05));
    if (accent.w>0.) {
      float fade=1.-accent.w;
      float flare=line(length(p)-radius*(1.-fade*fade*fade),.19,aa);
      light=(ivory*flare+accent.rgb*.52*inside*fade)*fade;
      opacity=max(.42*inside*fade,flare*fade);
    }
    return vec4(light/max(.01,opacity),opacity);
  }

  void main() {
    float aa=max(.009,.48*length(fwidth(ground)));
    if (vSpark.w>.5) {
      gl_FragColor=vec4(mix(accent.rgb,ivory,vSpark.x)*vSpark.y,vSpark.z);
    } else gl_FragColor=telegraph(ground,aa);
    #include <colorspace_fragment>
  }`;

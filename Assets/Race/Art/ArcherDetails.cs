using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        static void ArcherPortrait(Carving m,Carving hair)
        {
            // The jaw tapers into a lifted chin. Ears and stray locks frame the
            // profile where the hair is swept back into its high brass clasp.
            Section[] face = {
                S(2.159f,.037f,.052f,.118f), S(2.188f,.081f,.094f,.092f),
                S(2.237f,.113f,.126f,.062f), S(2.307f,.139f,.14f,.05f),
                S(2.356f,.134f,.147f,.035f), S(2.399f,.135f,.15f,.035f),
                S(2.457f,.132f,.139f,.025f), S(2.508f,.092f,.111f,.017f)
            };
            m.Panel(Sienna,28,7,(u,v)=>face[RoundToInt(v*7)].At(u*2*PI));
            Bead(m,Hair,V(0,2.363f,-.05f),.162f,.192f,.148f,0,18);
            Bead(m,Hair,V(0,2.476f,.005f),.151f,.092f,.17f,0,16);
            Bead(m,Hair,HairTie,.087f,.081f,.103f,0,14);
            m.Rod(Gilt,HairTie+V(0,-.035f,.024f),HairTie+V(0,.033f,-.039f),.09f,.096f,12,.1f);
            m.Rod(Gleam,HairTie+V(0,.023f,-.031f),HairTie+V(0,.036f,-.042f),.098f,.099f,12,.12f);
            m.Rod(Clay,V(0,2.342f,.18f),V(0,2.271f,.223f),.011f,.021f,7);
            m.Kite("853F3A",V(-.039f,2.229f,.191f),V(.039f,2.229f,.191f),
                V(0,.009f,0),.013f,.5f);
            m.Kite("C27260",V(-.027f,2.22f,.192f),V(.027f,2.22f,.192f),
                V(0,.006f,0),.009f,.5f);
            for (int s=-1;s<=1;s+=2)
            {
                Bead(m,Clay,V(.136f*s,2.305f,.01f),.025f,.056f,.037f);
                Loop(m,V(.15f*s,2.222f,.026f),V(.019f,0,-s*.013f),Vector3.up*.036f,.005f);
                // High outer lid, dark iris, an angled brow and a pinpoint catchlight.
                Seam(m,Hair,t=>V(s*(.024f+.07f*t),2.318f+.008f*Sin(PI*t)+.009f*t,
                    .19f-.041f*t*t),.008f,7,0,.68f);
                Bead(m,Hair,V(s*.055f,2.318f,.18f),.014f,.012f,.009f,0,8);
                Bead(m,Ivory,V(s*.053f,2.32f,.19f),.003f,.003f,.002f,.38f,6);
                Seam(m,Hair,t=>V(s*(.025f+.076f*t),2.354f+.018f*Sin(2.39f*t),
                    .182f-.044f*t*t),.01f,8,0,.52f);
                for(int i=0;i<4;i++)
                {
                    float lift=i*.017f;
                    Seam(m,i==2 ? Tress : Hair,t=>V(s*(.014f+.141f*Sin(t*2.27f)),
                        2.446f+.066f*Sin(5*t)-lift-.086f*t,
                        .15f-.255f*t+.068f*Sin(t*4)-lift*.4f),.045f,13,0,.59f);
                }
                Seam(m,Tress,t=>V(s*(.049f+.107f*Sin(2.61f*t)+.02f*Sin(t*11)),
                    2.477f-.298f*t,.133f+.02f*Cos(t*7)),.018f,15,0,.091f);
                Seam(m,Hair,t=>V(s*(.142f+.028f*Sin(7*t)),2.374f-.257f*t,
                    .077f+.05f*Sin(t*6.12f)),.013f,13,0,.08f);
            }

            // Individual sweeping locks have different tips and small flyaways.
            for(int i=0;i<12;i++)
            {
                float a=i*2.4f;
                Vector3 Sweep(float t) => HairTie+V(
                    -.199f*t + (.036f+.083f*t)*Cos(a+1.7f*t)+.042f*Sin(t*8),
                    .035f+.152f*Sin(PI*t)-t*t*(.267f+.112f*Cos(a))+.058f*Sin(a+5*t),
                    -.025f-t*(.46f+.12f*Sin(a))-.075f*Sin(t*PI*1.71f));
                Seam(hair,i%4==0 ? Tress : Hair,Sweep,.06f+.009f*Sin(a),19,0,.13f);
                if (i%2==0)
                    Seam(hair,"49302B",t=>Sweep(t)+V(.019f*Cos(a),.047f*(1-t),.02f*Sin(a)),
                        .009f,16,0,.14f);
            }
        }

        static void LaurelBow(Carving m)
        {
            // Fine ivory and gilt ornament pick out the double curve in silhouette.
            m.Rod(Walnut,BowHand-Vector3.up*.22f,BowHand+Vector3.up*.22f,.042f,.042f,10);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 Arc(float t) => BowHand+V(.02f*s*t,s*(.151f+1.077f*t),
                    .115f*Sin(t*PI*1.897f)-.235f*t+.031f*Sin(9*t));
                Seam(m,Buckskin,Arc,.041f,32,0,.37f);
                Seam(m,Gilt,t=>Arc(t)+Vector3.forward*(.034f-.021f*t),.009f,24,.25f,.46f);
                for(int j=0;j<6;j++)
                {
                    float t=.029f+j*.019f;
                    m.Rod(j==0 || j==5 ? Gilt : Ivory,Arc(t),Arc(t+.019f),.046f,.046f,8,.06f);
                }
                Seam(m,Gilt,t=>Arc(.887f+.113f*t),.025f,6,.12f,.59f);
                Bead(m,Gleam,Arc(.91f),.026f,.039f,.03f,.16f,8);
                m.Kite(Gilt,Arc(.971f),Arc(1)+V(0,s*.037f,.03f),V(.032f,0,0),.028f,.56f,.18f);
                m.Rod(Linen,Arc(.907f),BowHand-V(0,0,.349f),.005f,.005f,5);
            }
        }

        static void ArcherQuiver(Carving m)
        {
            Vector3 a=V(.048f,1.335f,-.393f), b=V(.386f,2.018f,-.287f);
            Vector3 Body(float t) => Vector3.LerpUnclamped(a,b,t);
            m.Rod(Walnut,a,b,.103f,.144f,12);
            m.Rod(Buckskin,Body(.09f),Body(.874f),.118f,.146f,12);
            m.Rod(Sole,Body(.917f),Body(1.024f),.16f,.16f,14);
            foreach (float y in new[]{.047f,.196f,.881f,.99f})
            {
                float r=.117f+.046f*y;
                m.Rod(Gilt,Body(y),Body(y+.032f),r,r,12,.18f);
            }
            for (int i=0;i<7;i++)
            {
                float angle=i*2.4f;
                var radial=V(Cos(angle),-.32f*Cos(angle),Sin(angle));
                Vector3 end=Body(1.39f+.047f*Sin(angle))+radial*.147f;
                Vector3 foot=b+radial*.085f;
                m.Rod(Walnut,foot,end,.013f,.011f,6);
                Vector3 d=Vector3.Lerp(foot,end,.391f);
                m.Kite(i%3==0 ? Linen : Ivory,d,end,V(.039f,-.015f,0),.015f,.771f);
                m.Kite(Linen,d,end,V(0,0,.04f),.013f,.749f);
            }
        }

        static Piece ArcherBoot(int s)
        {
            var m = new Carving(true);
            float x=.176f*s, z=s*.064f;
            Vector3 hip=V(.139f*s,1.216f,0);
            Boot(m,x,z);
            Section[] trouser = {
                S(.555f,.096f,.097f,z,x), S(.608f,.124f,.127f,z+.012f,x),
                S(.652f,.115f,.112f,z+.024f,x), S(.716f,.13f,.133f,z+.021f,x),
                S(.926f,.147f,.153f,z*.57f,.152f*s), S(1.205f,.151f,.173f,0,hip.x),
                S(1.334f,.132f,.14f,0,hip.x)
            };
            m.Panel(Loam,24,6,(u,v)=> {
                float a=2*PI*u;
                var p=trouser[RoundToInt(v*6)].At(a);
                return p+V(.007f*Cos(8*a+v),.015f*Sin(a*4+v),.008f*Sin(8*a+v));
            });
            m.Turn(Walnut,12,S(.42f,.108f,.109f,z,x),S(.574f,.119f,.11f,z,x));
            m.Turn(Linen,12,S(.516f,.123f,.117f,z,x),S(.587f,.126f,.119f,z,x));
            for(int i=0;i<3;i++)
            {
                float y=.221f+i*.084f;
                m.Panel(i==1 ? Buckskin : Linen,17,1,(u,v)=>
                    V(x+.112f*Sin(u*2*PI),y+.044f*v+.037f*Sin(u*2*PI+i*PI),z+.124f*Cos(u*2*PI)));
            }
            m.Kite(Gilt,V(x,.445f,z+.116f),V(x,.524f,z+.12f),V(.029f,0,0),.019f);
            return new Piece(m,s<0 ? "Left puttee" : "Right puttee",hip);
        }
    }
}

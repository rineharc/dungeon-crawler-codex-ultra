using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        static void ArcherTunic(Carving coat)
        {
            coat.Turn(Clay,14,S(1.939f,.121f,.094f,.017f),S(2.254f,.088f,.083f,.028f));
            coat.Turn(Loam,18,S(1.174f,.257f,.171f),S(1.423f,.223f,.154f));
            // A padded, diamond-quilted coat. Both diagonals carry a narrow
            // darker stitch in the valley between raised panels.
            Vector3 Pad(float u,float v,float relief)
            {
                float a=u*2*PI;
                float y=Lerp(1.119f+.047f*Cos(a*3)+.018f*Sin(a*5),2.039f,v);
                float p=Sin((12*u-7*v)*PI)*Sin((12*u+7*v)*PI);
                float high=Exp(-Pow((y-1.864f)/.133f,2));
                float hip=Clamp01((1.516f-y)*2.9f);
                float fold=.017f*p*p+.009f*Sin(11*a)*hip+relief;
                float w=.206f+.079f*high+.088f*hip+.061f*v*v*v*v+fold;
                return V(w*Sin(a),y,Cos(a)*(.161f+.059f*high+.053f*hip+fold)+.018f*high);
            }
            coat.Panel(Honey,72,35,(u,v)=>Pad(u,v,0),.085f);
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<12;i++)
                coat.Panel(Quilt,1,35,(u,v)=>Pad((i+s*7*v+.063f*(u-.5f))/12f,v,.004f));
            Seam(coat,Gilt,t=>Pad(t,.015f,.003f),.013f,48,.16f);

            // Intersecting belts and a side pouch rest over the lower panels.
            coat.Turn(Walnut,24,S(1.433f,.252f,.193f),S(1.563f,.242f,.192f));
            coat.Turn(Buckskin,24,S(1.464f,.254f,.196f),S(1.53f,.248f,.199f));
            Loop(coat,V(-.016f,1.499f,.211f),V(.081f,0,0),V(0,.052f,0),.012f);
            Vector3 Strap(float u,float v) =>
                V(.28f*Sin(u*2*PI),1.351f-.104f*Sin(u*2*PI)+.062f*v,.223f*Cos(u*2*PI));
            coat.Panel(Leather,32,1,Strap);
            Seam(coat,Sole,t=>Strap(t,.032f),.009f,29);
            for (int i=0;i<6;i++)
                Bead(coat,Gilt,Strap(i*.04f-.096f,.5f),.009f,.011f,.009f,.15f,6);
            Vector3 Cross(float t) => V(.214f-.447f*t,1.513f+.49f*t,
                .113f+.147f*Sin(PI*t)+.024f*t);
            coat.Panel(Walnut,2,17,(u,v)=>Cross(v)+V(.063f,.051f,0)*(u-.5f),0,true);
            Seam(coat,Buckskin,t=>Cross(t)+V(.025f,.021f,.003f),.008f,18);
            for(int i=1;i<8;i++)
                Bead(coat,Gilt,Cross(i*.105f)+V(0,0,.005f),.011f,.011f,.011f,.06f,6);
            coat.Turn(Walnut,6,S(1.14f,.113f,.081f,.101f,.264f),
                S(1.368f,.121f,.094f,.098f,.259f));
            coat.Turn(Leather,6,S(1.244f,.128f,.104f,.111f,.261f),
                S(1.368f,.125f,.095f,.098f,.259f));
            Bead(coat,Gilt,V(.264f,1.285f,.217f),.021f,.021f,.015f,.22f,8);

            Vector3 Sash(float u,float v) =>
                V(.137f+.073f*u+.047f*v,1.393f-v*(.441f+.072f*u),.218f+.056f*v+.014f*Sin(7*u+v));
            coat.Panel(Ivory,8,6,Sash,0,true);
            Seam(coat,Gilt,t=>Sash(t,.933f),.008f,8,.24f);
        }

        static void ArcherCloak(Carving coat,Carving cloak)
        {
            // Front folds gather into an off-centre brass clasp. The crescent
            // shaped divide frees the extended sleeve during the volley.
            Vector3 Yoke(float u,float v)
            {
                float a=Lerp(.19f,2*PI-.209f,u)-.716f;
                float ripple=.019f*Sin(13*v+3*a)+.011f*Sin(15*a+5*v);
                float open=v*(2-v);
                float front=Max(0,Cos(a)), back=Max(0,-Cos(a));
                float hem=.334f+.079f*Sin(a)+.106f*back-.237f*Pow(front,3);
                return V(Sin(a)*(.175f+.272f*open+ripple),2.098f+.023f*Sin(3*a+v)-v*hem,
                    Cos(a)*(.173f+.176f*open+ripple)-.061f*open*back);
            }
            coat.Panel(OliveCloth,48,13,Yoke,0,true);
            Seam(coat,Laurel,t=>Yoke(t,.231f),.029f,45);
            Seam(coat,Gilt,t=>Yoke(t,.97f),.011f,43,.16f);
            Seam(coat,"C4AA62",t=>Yoke(t,.859f),.006f,43);
            for(int i=1;i<23;i++)
                Seam(coat,Linen,t=>Yoke(i/24f,.902f+t*.177f),.005f,3,.04f,.49f);
            var badge=V(-.164f,1.99f,.24f);
            Bead(coat,Bronze,badge,.071f,.068f,.035f);
            Loop(coat,badge+V(0,0,.029f),V(.057f,0,0),V(0,.059f,0),.009f);
            Compass(coat,badge+V(0,0,.039f),.041f);
            Compass(coat,V(.358f,1.854f,.209f),.085f);

            Vector3 Back(float u,float v)
            {
                float q=u*2-1;
                float flare=v*v;
                float fold=Sin(23*u+v*2)+.6f*Cos(41*u-2*v);
                float drop=1.143f+.186f*q+.034f*Sin(21*u)+.037f*Cos(13*u);
                return V(q*(.349f+flare*.149f)+.114f*flare+.028f*Sin(v*6),
                    2.033f-.043f*q*q-v*drop,-.246f-.148f*v-.293f*flare+
                    q*q*(.227f+.051f*v)+fold*(.019f+.014f*v));
            }
            cloak.Panel(Laurel,38,13,Back,0,true);
            Vector3 Overlay(float u,float v) =>
                Back(u,v*(.524f+.213f*u))+V(.042f*v*v,.014f,-.049f-.019f*Cos(8*u+v));
            cloak.Panel(OliveCloth,34,10,Overlay,0,true);
            Seam(cloak,"C0AA66",t=>Overlay(t,.975f),.012f,35,.18f);
            Seam(cloak,Gilt,t=>Back(t,.956f),.014f,41,.19f);
            Seam(cloak,Linen,t=>Back(t,.989f),.009f,41,.04f);
            Seam(cloak,Gilt,t=>Back(1,t),.009f,20,.17f);
            Seam(cloak,Gilt,t=>Back(0,t),.009f,20,.17f);
            for(int i=0;i<13;i++)
            {
                float baseU=.032f+.071f*i;
                Seam(cloak,Thread,t=>Back(baseU+.066f*t,.903f-.038f*Sin(t*PI))-
                    V(0,0,.012f),.006f,6,.17f);
                if (i%3==1)
                    Compass(cloak,Back(baseU+.033f,.84f)-V(0,0,.019f),.026f);
            }
            // A four-pointed sun repeated large enough for the overhead camera.
            var star=Overlay(.308f,.715f)-V(0,0,.043f);
            Compass(cloak,star,.119f);
            Bead(cloak,Gleam,star,.029f,.029f,.029f,.38f,8);
        }
    }
}

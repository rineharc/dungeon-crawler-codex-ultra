using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        const string OliveCloth = "6A7037", Laurel = "464B29";

        static void ArcherCloak(Carving cloak)
        {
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

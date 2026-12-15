using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        static class Vigil
        {
            const string Plate="454751", Edge="96918B", Temper="646574", Mail="2E2B30",
                         Buckle="C79761", Pewter="DEC18C", Belt="593826", Cuff="362325",
                         Wine="741F20", WineLight="9B3223", WineDark="4D151F";

            static void NorthStar(Carving m,Vector3 c,Vector3 across,Vector3 up,float depth)
            {
                m.Kite(Pewter,c-across,c+across,up*.154f,depth,.5f,.22f);
                m.Kite("FFE5A5",c-up,c+up,across*.225f,depth*1.22f,.5f,.29f);
            }

            public static void KiteShield(Carving m)
            {
                // The face bows out from its centre rib. The outer frame has a
                // bevel on each face and follows the continuous taper to the toe.
                Vector3 across=V(.67f,0,.742f), normal=V(-.742f,0,.67f);
                Vector3 c=V(-.616f,1.397f,.294f);
                Vector3 Point(float u,float v,float depth=0)
                {
                    float q=2*u-1, w=.092f+.97f*Pow(v,.72f);
                    float x=.397f*q*w;
                    float h=1.205f*v-.687f-Abs(q)*.151f*Pow(v,4);
                    float bow=.086f*(1-Abs(q))*w+.028f*h;
                    return c+across*x+Vector3.up*h+normal*(bow+depth);
                }
                m.Panel(Mail,14,16,(u,v)=>Point(u,v),0,true);
                m.Panel(Cuff,14,16,(u,v)=>Point(u,v,-.065f),0,true);
                for(int s=0;s<=1;s++)
                {
                    m.Panel(Edge,2,14,(u,v)=>Point(s,v,-.065f*u),0,true);
                    m.Panel(Edge,14,2,(u,v)=>Point(u,s,-.065f*v),0,true);
                    Seam(m,Buckle,t=>Point(s,t),.019f,15);
                    Seam(m,Buckle,t=>Point(t,s),.019f,14);
                    Seam(m,Gilt,t=>Point(.058f+.884f*s,t,.006f),.008f,13);
                    Seam(m,Pewter,t=>Point(t,s,-.062f),.014f,14);
                    Seam(m,Pewter,t=>Point(s,t,-.062f),.014f,14);
                    for(int i=1;i<=7;i++)
                        Bead(m,Pewter,Point(.026f+.948f*s,i*.118f,.014f),.013f,.013f,.013f,.1f,6);
                }
                // Worn commemorative red enamel over the dark field.
                m.Panel(Wine,12,13,(u,v)=>Point(.09f+.82f*u,.075f+v*.854f,.003f));
                m.Panel(Mail,7,12,(u,v)=>Point(.101f+u*.149f+.38f*v,.087f+v*.812f,.006f));
                Seam(m,Buckle,t=>Point(.5f+.31f*Cos(t*PI*2),.603f+.196f*Sin(t*PI*2),.011f),.008f,24);
                Vector3 boss=Point(.5f,.607f,.026f);
                NorthStar(m,boss,across*.237f,V(0,.368f,0),.034f);
                m.Rod(Pewter,boss,boss+normal*.061f,.054f,.019f,8,.31f);
                m.Rod(Plate,Point(.21f,.58f,-.077f),Point(.79f,.58f,-.077f),.041f,.041f,8);
                m.Rod(Belt,Point(.49f,.45f,-.075f),Point(.49f,.72f,-.075f),.036f,.04f,7);
                Seam(m,Buckle,t=>Point(.51f+.31f*Cos(t*PI*2),.616f+.187f*Sin(t*PI*2),-.099f),.009f,23);
                NorthStar(m,Point(.5f,.61f,-.158f),across*.226f,V(0,.30f,0),.027f);
            }

            public static void Sword(Carving m, float gripScale=1)
            {
                var hand=V(.575f,1.326f,.169f);
                var start=V(.604f,1.175f,.207f);
                var tip=V(.807f,.102f,.529f);
                Vector3 Axis(float t) => Vector3.Lerp(start,tip,t);
                Vector3 w=V(.976f,.192f,.117f);
                Vector3 n=Vector3.Cross(tip-start,w).normalized;
                m.Rod(Belt,start,hand+V(-.026f,.16f,-.046f),.039f*gripScale,.035f*gripScale,8);
                Bead(m,Buckle,hand+V(-.026f,.158f,-.046f),.048f,.048f,.048f,0,8);
                m.Rod(Buckle,start-w*.158f,start+w*.158f,.026f,.026f,7);
                for(int s=-1;s<=1;s+=2)
                {
                    Bead(m,Pewter,start+w*(.158f*s),.026f,.026f,.026f,0,6);
                    m.Panel(Edge,2,4,(u,v)=>Axis(v)+w*(s*(1-v*.75f)*.059f*u)+n*(.018f*(1-u)),0,true);
                    m.Panel(Temper,2,4,(u,v)=>Axis(v)+w*(s*(1-v*.75f)*.059f*u)-n*(.018f*(1-u)),0,true);
                    Seam(m,"E7DBBA",t=>Axis(t)+w*(s*(1-t*.75f)*.059f),.008f,6,.35f,.45f);
                }
                m.Kite(Pewter,Axis(.12f),hand,w*.053f,.036f,.53f,.17f);
                m.Kite(Edge,tip-V(0,.065f,0),Axis(.966f),w*.02f,.016f);
            }
        }
    }
}

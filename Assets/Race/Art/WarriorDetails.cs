using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        static partial class Vigil
        {
            static void NorthStar(Carving m,Vector3 c,Vector3 across,Vector3 up,float depth)
            {
                m.Kite(Pewter,c-across,c+across,up*.154f,depth,.5f,.22f);
                m.Kite("FFE5A5",c-up,c+up,across*.225f,depth*1.22f,.5f,.29f);
            }

            public static void Harness(Carving m)
            {
                // Steel cuirass, a diagonal baldric, and the overlapping skirt
                // of dark chainmail underneath. Small bronze details catch light.
                m.Turn(Mail,16,S(.975f,.339f,.245f),S(1.864f,.299f,.242f));
                m.Turn(Brown,14,S(2.054f,.143f,.128f),S(2.35f,.121f,.126f,.023f));
                m.Turn(Plate,16,S(2.04f,.251f,.192f),S(2.202f,.175f,.163f,.015f));
                m.Turn(Edge,16,S(2.194f,.187f,.173f,.015f),S(2.212f,.184f,.171f,.015f));
                Vector3 Breast(float u,float v)
                {
                    float a=u*2*PI;
                    float r=.246f+.124f*Sin(v*1.93f);
                    float keel=Pow(Max(0,Cos(a)),12)*.045f;
                    return V(r*Sin(a),1.503f+.562f*v+Abs(Sin(a))*.041f,
                            (.231f+.058f*Sin(v*3.5f)+keel)*Cos(a));
                }
                m.Panel(Plate,32,9,Breast);
                Seam(m,Edge,t=>Breast(0,t),.008f,10);
                for(int i=-1;i<=1;i+=2)
                {
                    Seam(m,Temper,t=>Breast(i*(.039f+.2f*t),.284f+.313f*t),.008f,10);
                    Seam(m,Mail,t=>Breast(i*(.036f+.2f*t),.257f+.313f*t),.008f,10);
                }
                Vector3 Strap(float u,float v) => Breast(.195f-.37f*v+(u-.5f)*.053f,v)+V(0,0,.018f);
                m.Panel(Cuff,4,19,Strap,0,true);
                Seam(m,Belt,t=>Strap(.018f,t),.006f,17);
                Seam(m,Belt,t=>Strap(.978f,t),.006f,17);
                for(int i=1;i<9;i++) Bead(m,Buckle,Strap(.5f,i*.1f),.012f,.012f,.011f,0,6);
                for(int i=0;i<3;i++)
                {
                    float y=1.376f-i*.112f, r=.296f+i*.028f;
                    m.Turn(i==0?Belt:Plate,16,S(y,r+.026f,.252f),S(y+.123f,r,.236f));
                    m.Turn(i==0?Buckle:Edge,16,S(y,r+.028f,.256f),S(y+.018f,r+.026f,.256f));
                }
                m.Turn(Cuff,16,S(1.452f,.294f,.247f),S(1.535f,.288f,.25f));
                m.Turn(Belt,16,S(1.491f,.297f,.252f),S(1.515f,.298f,.254f));
                m.Rod(Buckle,V(-.12f,1.494f,.255f),V(.046f,1.494f,.255f),.068f,.068f,4);
                m.Rod(Cuff,V(-.098f,1.494f,.271f),V(.025f,1.494f,.271f),.046f,.046f,4);
                for(int i=0;i<3;i++)
                {
                    float x=.098f+i*.062f;
                    m.Rod(Belt,V(x,1.457f,.228f),V(x+.067f,.817f+i*.084f,.208f),.038f,.039f,5);
                    m.Rod(Buckle,V(x+.067f,.817f+i*.084f,.208f),V(x+.071f,.777f+i*.084f,.205f),.042f,.036f,5);
                }
                for(int i=0;i<6;i++)
                {
                    float y=.883f+i*.043f;
                    for(int j=-3;j<=3;j++)
                    {
                        float x=.057f*j+.027f*(i%2);
                        float z=.242f-x*x*.69f;
                        m.Kite(i%2==0?Temper:Iron,V(x,y,z),V(x,y+.062f,z),V(.026f,0,0),.019f);
                    }
                }
                // Burgundy short tabard with a scalloped hem behind the mail.
                m.Panel(WineDark,24,7,(u,v)=> {
                    float a=(u-.5f)*2.5f;
                    return V(.312f*Sin(a),.655f+.453f*v+.048f*Sin(13*u),
                             (.152f+.038f*Sin(35*u)+.066f*v)*Cos(a));
                },0,true);

                Vector3 Scarf(float u,float v)
                {
                    float a = u*2*PI;
                    float w = .251f+.143f*v;
                    return V(Sin(a)*w,2.195f-v*(.209f-.158f*Sin(a))-.044f*Cos(a),
                             Cos(a)*(.226f+.112f*v+.021f*Sin(14*v))+.022f);
                }
                m.Panel(Wine,34,13,Scarf,0,true);
                Seam(m,WineLight,t=>Scarf(t,.03f),.024f,34);
                Seam(m,WineDark,t=>Scarf(t,.36f),.016f,34);
                Seam(m,WineLight,t=>Scarf(t,.81f),.015f,34);
                var clasp=V(.225f,2.064f,.286f);
                m.Rod(Buckle,clasp,clasp+V(0,0,.032f),.094f,.088f,16);
                m.Rod(Mail,clasp+V(0,0,.032f),clasp+V(0,0,.043f),.075f,.074f,16);
                NorthStar(m,clasp+V(0,0,.048f),V(.079f,0,0),V(0,.097f,0),.014f);
            }

            public static void Limbs(Carving arm,Carving leg,int s)
            {
                float x=.419f*s;
                var elbow=V(.484f*s,1.646f,-.031f);
                var hand=s>0?V(.575f,1.326f,.133f):V(-.514f,1.439f,.192f);
                arm.Rod(Mail,V(.362f*s,2.06f,0),elbow,.127f,.126f,10);
                arm.Rod(Iron,elbow,hand,.122f,.08f,10);
                for(int i=0;i<3;i++)
                {
                    float r=.146f+i*.023f;
                    float h=1.783f+.098f*i;
                    float dx=x+s*(.042f-.018f*i);
                    arm.Turn(Plate,12,S(h,r,r+.013f,0,dx),S(h+.123f,r*.8f,r*.847f,0,dx));
                    arm.Turn(Edge,12,S(h,r+.007f,r+.02f,0,dx),S(h+.016f,r+.009f,r+.019f,0,dx));
                    for(int j=-1;j<=1;j++)
                        Bead(arm,Buckle,V(dx+j*.071f,h+.037f,r+.003f-.017f*Abs(j)),.012f,.012f,.012f,0,6);
                }
                Bead(arm,Plate,V(x,2.009f,0),.199f,.146f,.205f,0,16);
                Seam(arm,Temper,t=>V(x+s*.204f*Cos(t*PI),2.015f+.146f*Sin(t*PI),0),.009f,14);
                Seam(arm,Buckle,t=>V(x+.184f*Cos(t*PI*2),2.058f,.199f*Sin(t*PI*2)),.006f,16);

                Vector3 Fore(float t) => Vector3.Lerp(elbow,hand,t);
                arm.Rod(Plate,Fore(.08f),Fore(.818f),.152f,.083f,12);
                arm.Rod(Edge,Fore(.08f),Fore(.137f),.151f,.15f,12);
                arm.Rod(Temper,Fore(.088f),Fore(.19f),.159f,.127f,12);
                arm.Rod(Cuff,Fore(.711f),Fore(.838f),.101f,.097f,10);
                arm.Rod(Buckle,Fore(.811f),Fore(.848f),.102f,.102f,10);
                Bead(arm,Sepia,hand,.091f,.105f,.079f);
                for(int i=0;i<4;i++)
                {
                    float j=.05f-i*.037f;
                    arm.Rod(i==0?SkinLight:Brown,hand+V(.046f*s,j,.029f),hand+V(-.061f*s,j,.075f),.025f,.021f,6);
                }
                arm.Rod(Sepia,hand+V(-.05f*s,.051f,.014f),hand+V(-.058f*s,.006f,.096f),.031f,.023f,6);

                float hip=.163f*s, boot=.222f*s;
                leg.Rod(Cuff,V(hip,1.277f,0),V(boot,.729f,.023f),.159f,.122f,12);
                leg.Turn(Plate,12,S(.802f,.142f,.161f,.023f,boot),S(1.196f,.177f,.183f,0,hip));
                leg.Turn(Temper,12,S(.793f,.148f,.168f,.022f,boot),S(.819f,.153f,.17f,.02f,boot));
                leg.Turn(Cuff,12,S(.138f,.116f,.133f,0,boot),S(.781f,.118f,.15f,.026f,boot));
                leg.Turn(Plate,12,S(.27f,.115f,.143f,.012f,boot),S(.627f,.128f,.154f,.023f,boot));
                for(int i=-1;i<=1;i+=2)
                {
                    leg.Kite(Temper,V(boot-.086f*i,.42f,.126f),V(boot+.116f*i,.668f,.156f),
                             V(.052f,0,0),.026f);
                }
                Bead(leg,Plate,V(boot,.718f,.111f),.142f,.131f,.113f,0,10);
                leg.Kite(Temper,V(boot,.604f,.186f),V(boot,.824f,.201f),V(.137f,0,0),.061f,.55f);
                leg.Kite(Edge,V(boot,.64f,.222f),V(boot,.801f,.212f),V(.018f,0,0),.033f);
                float z=.073f*s;
                leg.Turn(Sole,12,S(.01f,.119f,.221f,z+.067f,boot),S(.061f,.128f,.227f,z+.067f,boot));
                leg.Turn(Mail,12,S(.061f,.128f,.227f,z+.067f,boot),S(.226f,.106f,.137f,z+.012f,boot));
                for(int i=0;i<3;i++)
                {
                    float h=.089f+i*.046f;
                    float r=.204f-i*.031f;
                    leg.Turn(Plate,12,S(h,.131f,r,z+.062f,boot),S(h+.047f,.127f,r-.022f,z+.057f,boot));
                    leg.Turn(Edge,12,S(h,.132f,r+.008f,z+.062f,boot),S(h+.009f,.132f,r+.008f,z+.062f,boot));
                }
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

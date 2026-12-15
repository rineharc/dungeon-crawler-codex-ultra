using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        static Piece[] Warrior()
        {
            var body = new Carving(true);
            var head = new Carving(true);
            var mantle = new Carving(true);
            var left = new Carving(true);
            var right = new Carving(true);
            var legL = new Carving(true);
            var legR = new Carving(true);
            Vigil.Face(head);
            Vigil.Harness(body);
            Vigil.Cloak(mantle);
            Vigil.Limbs(left,legL,-1);
            Vigil.Limbs(right,legR,1);
            Vigil.KiteShield(left);
            Vigil.Sword(right);
            return new[] {
                new Piece(body,"Night steel",V(0,1.34f,0)),
                new Piece(head,"Veteran",V(0,2.205f,.019f)),
                new Piece(mantle,"Cinder mantle",V(0,2.071f,-.184f),true),
                new Piece(left,"Vigil star",V(-.349f,2.035f,0)),
                new Piece(right,"Silver arc",V(.349f,2.035f,0)),
                new Piece(legL,"Left sabaton",V(-.163f,1.262f,0)),
                new Piece(legR,"Right sabaton",V(.163f,1.262f,0))
            };
        }

        // The cape bones use delayed gait phases, so a footfall ripples from
        // the shoulder to the hem. On a swing the cloth trails the torso turn.
        static void AnimateWarrior(ArtRig r,float time,float run,float cast,float hurt,float power)
        {
            float dt = Clamp(time-r.lastPhase,0,.1f);
            r.lastPhase = time;
            r.running = MoveTowards(r.running,run,dt*8);
            run = r.running;
            r.gait += dt*12.4f*run;
            float stride = Sin(r.gait)*run, lift = Cos(r.gait)*run;
            float air = Sin(2.86f*time), sway = Sin(4.3f*time+.3f);
            float beat = 1-Clamp01(cast);
            float raise = SmoothStep(0,1,beat/.22f);
            float follow = SmoothStep(0,1,(beat-.17f)/.37f);
            float settle = SmoothStep(0,1,(beat-.56f)/.44f);
            float action = raise-settle;
            float arc = (raise-2*follow+settle);
            float ward = SmoothStep(0,1,(1-power)*13)*SmoothStep(0,1,power*8);
            float strong = Sin(PI*follow);
            float lean = run*8 + strong*9 + ward*4 - hurt*11;
            float turn = 7*stride+22*arc+ward*16;
            r.chest.localPosition = r.chestHome+V(.025f*stride,.014f*air+.064f*Abs(lift)-.058f*strong,
                                                   .093f*strong-.08f*hurt);
            r.chest.localRotation = Quaternion.Euler(lean,turn,-3*stride+3*ward-5*arc);
            r.head.localRotation = Quaternion.Euler(-.65f*lean-3+1.7f*air,-.77f*turn,1.2f*sway);
            // Keep the shield upright during the ward and let the striking
            // shoulder lead across the body, then ease into the lowered pose.
            r.left.localRotation = Quaternion.Euler(14*stride*(1-ward)-14*ward-6*strong,
                                                      37*ward-15*arc,-3-9*action+7*ward);
            r.right.localRotation = Quaternion.Euler(-15*stride*(1-action)-70*action-6*run-9*ward-air,
                                                       43*arc-9*action-5*ward,5+7*action+4*ward);
            r.mantle.localRotation = Quaternion.Euler(3+2*air-.47f*lean,-turn*.3f,1.3f*sway);
            r.mid.localRotation = Quaternion.Euler(8*run+3*sway+4*strong,-turn*.43f,
                                                    3*air+5*run*Sin(r.gait-.61f));
            r.hem.localRotation = Quaternion.Euler(4+14*run+3*air+8*action+2*Abs(lift),-turn*.65f+5*sway,
                                                    4*air+7*run*Sin(r.gait-1.15f)-4*arc);
            Leg(r.footL,r.leftHome,stride,lift);
            Leg(r.footR,r.rightHome,-stride,-lift);
        }

        static partial class Vigil
        {
            const string Plate = "454751", Edge = "96918B", Temper = "646574", Mail = "2E2B30",
                         Buckle = "C79761", Pewter = "DEC18C", Belt = "593826", Cuff = "362325",
                         Wine = "741F20", WineLight = "9B3223", WineDark = "4D151F",
                         Sepia = "8F5035", SkinLight = "A96443", Brown = "603625", Shade = "42231C",
                         Crop = "231E20", Salt = "ABA095", Pepper = "595351";

            public static void Face(Carving m)
            {
                // Broad jaw, full cheekbones, high temples and a slight upward
                // gaze. The beard has a darker upper edge and silver sideburns.
                Section[] face = {
                    S(2.247f,.067f,.088f,.087f), S(2.286f,.123f,.124f,.066f),
                    S(2.34f,.143f,.153f,.042f), S(2.405f,.151f,.163f,.038f),
                    S(2.455f,.149f,.152f,.041f), S(2.489f,.149f,.163f,.037f),
                    S(2.551f,.135f,.153f,.019f), S(2.601f,.094f,.102f,.015f),
                    S(2.637f,.054f,.062f,.021f)
                };
                m.Panel(Sepia,24,8,(u,v)=>face[RoundToInt(v*8)].At(u*2*PI));
                for (int s=-1; s<=1; s+=2)
                {
                    Bead(m,Sepia,V(.152f*s,2.401f,.021f),.028f,.052f,.033f);
                    Bead(m,Brown,V(.164f*s,2.405f,.043f),.015f,.03f,.019f,0,6);
                    Bead(m,Brown,V(.054f*s,2.439f,.182f),.046f,.021f,.012f);
                    Bead(m,"D6AE8A",V(.057f*s,2.442f,.187f),.034f,.01f,.009f);
                    Bead(m,Crop,V(.056f*s,2.443f,.196f),.013f,.013f,.006f,0,8);
                    Seam(m,Crop,t=>V(s*(.013f+.094f*t),2.461f+.018f*Sin(t*2.91f),
                         .202f-.046f*t*t),.012f,7,0,.54f);
                    Seam(m,Brown,t=>V(s*(.057f+.04f*t),2.423f-.009f*Sin(t*PI),
                         .193f-.034f*t),.004f,4);
                    Bead(m,Shade,V(.022f*s,2.379f,.225f),.015f,.009f,.01f,0,8);
                }
                m.Rod(SkinLight,V(0,2.466f,.177f),V(0,2.387f,.23f),.019f,.028f,9);
                Bead(m,Brown,V(0,2.327f,.199f),.055f,.022f,.015f);
                Bead(m,"A55842",V(0,2.321f,.207f),.043f,.01f,.011f,0,8);
                Seam(m,Shade,t=>V(.1f*(t-.5f),2.334f-.005f*Cos(t*2*PI),.217f),.004f,9);

                Vector3 Hairline(float u,float v)
                {
                    float a=u*2*PI;
                    float edge = .132f+.492f*Cos(a)-.042f*Cos(2*a)+.021f*Sin(8*a);
                    float b = Lerp(edge,1.561f,v);
                    float curl = .003f*Sin(29*a+v*16);
                    return V((.17f+curl)*Sin(a)*Cos(b),2.447f+(.219f+curl)*Sin(b),
                             .014f+(.222f+curl)*Cos(a)*Cos(b));
                }
                Bead(m,Brown,V(0,2.429f,-.05f),.142f,.14f,.144f,0,16);
                m.Panel(Crop,38,11,Hairline);
                Vector3 Whisker(float u,float v)
                {
                    float a = (u-.5f)*3.63f;
                    float angle = Abs(Sin(a));
                    float edge = 2.299f + .17f*angle*angle;
                    float h = Lerp(2.238f+.049f*angle,edge,v);
                    float width = .139f+.022f*v - .028f*(1-v)*(1-v);
                    return V(width*Sin(a),h,.042f+(.149f+.022f*Cos(a))*Cos(a));
                }
                m.Panel(Crop,32,6,Whisker);
                Bead(m,Crop,V(0,2.265f,.129f),.11f,.053f,.084f);
                for(int s=-1;s<=1;s+=2)
                {
                    Bead(m,Crop,V(.134f*s,2.463f,-.005f),.031f,.086f,.065f);
                    Seam(m,Crop,t=>V(s*(.004f+.058f*t),2.357f-.04f*t*t,.213f-.016f*t),
                         .013f,7,0,.81f);
                    for(int i=0;i<6;i++)
                    {
                        float x = .118f+.025f*i;
                        Seam(m,i%2==0?Salt:Pepper,t=>Whisker(.5f+s*(x+.01f*t),.9f-.65f*t),
                             .004f,6,0,.35f);
                    }
                    for (int i=0;i<4;i++)
                    {
                        float a = .228f+.013f*i;
                        Seam(m,Pepper,t=>Hairline(.5f+s*(a-.008f*t),t*.176f),.006f,4,0,.41f);
                    }
                    Seam(m,Pepper,t=>Whisker(.5f+s*(.02f+.032f*t),1-t),.009f,6,0,.68f);
                }
            }

            public static void Cloak(Carving m)
            {
                // The upper edge is gathered at the clasps. The asymmetric hem
                // breaks into separate tails, cut from the same folded surface.
                Vector3 Cut(float u,float v)
                {
                    float q=u*2-1;
                    float pleat = .059f*Sin(28*u-2*v)+.033f*Cos(47*u+v)+.019f*Sin(57*u);
                    float wind = v*v;
                    float rip = .061f*Sin(36*u)+.044f*Sin(73*u)+.031f*Cos(127*u);
                    float drop = 1.749f-.39f*u*u+.129f*Sin(PI*u)+rip;
                    return V(q*(.322f+.249f*wind)+.37f*wind,
                             2.111f - v*drop + .045f*q,
                             -.226f-.086f*v-.435f*wind+.108f*q*q+(.47f+v)*pleat);
                }
                for(int i=0;i<5;i++)
                {
                    float low = .2f*i;
                    Vector3 Gore(float u,float v)
                    {
                        float tail = Pow(v,9);
                        float notch = (i%2==0 ? .027f : .018f)*tail;
                        float x = Lerp(low+(i==0?0:notch),low+.2f-(i==4?0:notch),u);
                        return Cut(x,v) + V(.067f*tail,tail*(.08f*Sin(11*u+i*2.62f)),0);
                    }
                    m.Panel(Wine,10,16,Gore,0,true);
                    Seam(m,WineLight,t=>Gore(t,.978f),.007f,11);
                    Seam(m,WineDark,t=>Gore(1,t),.01f,12,0,.33f);
                }
                // Layered cowl seen at the high gameplay camera.
                Vector3 Cowl(float u,float v)
                {
                    float q = u*2-1;
                    float y = 2.194f-v*(.35f-.19f*q*q)+.075f*q*q*v-.095f*q*q;
                    return V(q*(.286f+.097f*v), y, -.216f-.147f*v-.018f*Sin(v*24)+.108f*q*q);
                }
                m.Panel(WineLight,22,14,Cowl,0,true);
                Seam(m, WineDark,t=>Cowl(t,.243f),.026f,21);
                Seam(m,Wine,t=>Cowl(t,.54f),.019f,21);
                Seam(m,WineDark,t=>Cowl(t,.818f),.016f,21);
                Seam(m,Buckle,t=>Cowl(t,.96f),.008f,21);
                Seam(m,WineLight,t=>Cut(.018f,t),.012f,22);
                Seam(m,WineLight,t=>Cut(.98f,t),.012f,22);
                for(int i=0;i<13;i++)
                {
                    float u=.105f+i*.067f;
                    Vector3 p=Cut(u,.905f)-V(0,0,.018f);
                    m.Kite(Buckle,p-V(0,.018f,0),p+V(0,.017f,0),V(.009f,0,0),.005f);
                }
            }
        }
    }
}

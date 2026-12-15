using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        // The silhouette is broad at the shoulders and tapers to a dark waist.
        // The two plated fists are separate from the cloak even in the idle pose.
        static Piece[] Sentinel()
        {
            var chest = new Carving(true);
            var helm = new Carving(true);
            var cape = new Carving(true);
            var left = new Carving(true);
            var right = new Carving(true);
            var legL = new Carving(true);
            var legR = new Carving(true);
            Cuirass(chest);
            SunMask(helm);
            VotiveCape(cape);
            Panoply(left,legL,-1);
            Panoply(right,legR,1);
            return new[] {
                new Piece(chest,"Fluted cuirass",V(0,1.15f,0)),
                new Piece(helm,"Mask of the noon sun",V(0,1.945f,.045f)),
                new Piece(cape,"Garnet mantle",V(0,1.866f,-.175f)),
                new Piece(left,"Left gauntlet",V(-.383f,1.84f,0)),
                new Piece(right,"Right gauntlet",V(.383f,1.84f,0)),
                new Piece(legL,"Left greave",V(-.167f,1.13f,0)),
                new Piece(legR,"Right greave",V(.167f,1.13f,0))
            };
        }

        static void SunBoss(Carving m, Vector3 p, float r, int face, bool alight)
        {
            var n = V(0,0,face*r);
            for (int i=0; i<12; ++i)
            {
                float a = PI*i/6;
                var d = V(Cos(a),Sin(a),0)*r;
                var t = V(-d.y,d.x,0);
                m.Kite(i%3==0 ? Gleam : Gilt, p+d*.29f, p+d*(i%2==0?1:.74f),
                       t*.096f, r*.092f,.35f,.17f);
            }
            m.Rod(Bronze,p-n*.12f,p+n*.09f,r*.46f,r*.45f,12);
            m.Rod(Gleam,p+n*.09f,p+n*.16f,r*.45f,r*.382f,12,.18f);
            m.Rod(alight ? Fire : Garnet,p+n*.16f,p+n*.23f,r*.373f,r*.323f,12,alight?.93f:0);
            m.Rod(alight ? Sunfire : Gilt,p+n*.23f,p+n*.29f,r*.204f,r*.149f,8,alight?1:.19f);
        }

        static void SunMask(Carving m)
        {
            // The faceplate is cut away in one continuous raised V. The coals
            // and their bright core sit proud of the recess for high camera angles.
            m.Turn(Obsidian,16,S(1.921f,.127f,.136f,.074f),S(2.155f,.193f,.197f,.067f));
            m.Turn(Iron,16,S(2.155f,.193f,.197f,.067f),S(2.283f,.185f,.19f,.045f));
            m.Turn(Gilt,16,S(1.978f,.199f,.205f,.04f),S(2.035f,.18f,.184f,.04f));
            Bead(m,Bronze,V(0,2.23f,.037f),.211f,.18f,.232f,0,16);
            Vector3 Plate(float u,float v)
            {
                float q = u*2-1;
                float y = 2.155f + .061f*Abs(q) + v;
                float z = .322f - .111f*q*q - .041f*Abs(q) - Abs(v)*.427f;
                return V(q*.192f,y,z);
            }
            m.Panel(Obsidian,16,2,(u,v)=>Plate(u,(v-.5f)*.123f));
            m.Panel(Fire,16,2,(u,v)=>Plate(u,(v-.5f)*.058f)+V(0,0,.011f),1);
            m.Panel(Sunfire,16,1,(u,v)=>Plate(u,(v-.5f)*.023f)+V(0,0,.018f),1);
            m.Panel(Gilt,16,3,(u,v)=> {
                float q = u*2-1;
                return Vector3.Lerp(V(q*.14f,1.917f+.106f*Abs(q),.235f-q*q*.09f),
                                    Plate(u,-.048f),v);
            });
            m.Panel(Gilt,16,4,(u,v)=>Vector3.Lerp(Plate(u,.048f),
                    V((u-.5f)*.294f,2.354f,.182f-.32f*(u-.5f)*(u-.5f)),v));
            Seam(m,Gleam,t=>Plate(t,.045f),.015f,16,.18f);
            Seam(m,Bronze,t=>Plate(t,-.045f),.011f,16);
            m.Kite(Gleam,V(0,2.201f,.314f),V(0,2.374f,.163f),V(.053f,0,0),.035f,.44f,.16f);
            m.Kite(Bronze,V(0,1.928f,.234f),V(0,2.102f,.302f),V(.028f,0,0),.011f);
            for (int s=-1; s<=1; s+=2)
            {
                m.Kite(Bronze,V(.13f*s,1.942f,.184f),V(.193f*s,2.173f,.133f),
                       V(.033f*s,0,-.091f),.051f,.62f);
                m.Rod(Gilt,V(.163f*s,2.152f,.025f),V(.216f*s,2.152f,.025f),.107f,.09f,10);
                m.Rod(Garnet,V(.216f*s,2.152f,.025f),V(.227f*s,2.152f,.025f),.063f,.057f,10);
                Seam(m,Gilt,t=>V(.107f*s,2.224f+.138f*Sin(t*PI),.224f-.359f*t),.019f,12);
            }
            // Horsehair in a curved bronze comb. The locks fan out behind the
            // neck, where the long tail is still visible from the front quarter.
            m.Turn(Bronze,10,S(2.36f,.088f,.126f,.022f),S(2.46f,.054f,.092f,.022f));
            Vector3 Plume(float t,float v, float side)
            {
                float a = -.92f+t*2.987f;
                float length = .246f+v*(.164f+.037f*Sin(41*t)+.073f*t);
                float width = .047f+v*(.048f+.011f*Sin(t*34));
                return V(side*width,2.209f+length*Cos(a)+.031f*v,
                         .039f-length*Sin(a)-.215f*t*t);
            }
            foreach (int s in new[]{-1,1})
            {
                m.Panel(Garnet,24,3,(u,v)=>Plume(u,v,s),0,true);
                Seam(m,Bronze,t=>Plume(t,0,s),.037f,19);
                Seam(m,Gilt,t=>Plume(t,.067f,s),.015f,18,.13f);
                for (int i=0; i<11; ++i)
                {
                    float t = .04f+i*.091f;
                    Seam(m,Vermilion,v=>Plume(t+.021f*v,v,s),.009f,4,.14f,.44f);
                }
            }
            m.Panel(Vermilion,24,2,(u,v)=>Plume(u,1,v*2-1),.17f,true);
            m.Panel(Garnet,5,3,(u,v)=>Plume(0,u,v*2-1),0,true);
            m.Panel(Garnet,5,3,(u,v)=>Plume(1,u,v*2-1),0,true);
        }

        static void Cuirass(Carving m)
        {
            m.Turn(Obsidian,14,S(1.006f,.29f,.195f),S(1.884f,.376f,.248f));
            m.Turn(Garnet,14,S(1.843f,.31f,.235f),S(1.986f,.219f,.202f));
            m.Turn(Gilt,14,S(1.898f,.306f,.233f),S(1.939f,.255f,.209f));
            for (int i=0; i<3; ++i)
            {
                float h = 1.137f+i*.103f, r = .268f+i*.029f;
                m.Turn(Iron,14,S(h,r+.026f,r*.823f),S(h+.121f,r,r*.736f));
                m.Turn(Bronze,14,S(h,r+.03f,r*.856f),S(h+.025f,r+.033f,r*.858f));
            }
            Vector3 Shell(float u,float v)
            {
                float a = u*2*PI;
                float ridge = .012f*Cos(16*a) * Sin(v*PI);
                return V(Sin(a)*(.286f+.113f*Sin(v*2.21f)+ridge),
                    1.356f+v*.51f+.104f*Abs(Sin(a))*(1-v),
                    Cos(a)*(.218f+.077f*Sin(v*2.77f)+ridge) + .014f*v);
            }
            m.Panel(Bronze,42,6,Shell);
            for (int i=-3; i<=3; ++i)
            {
                float flute = i*.061f;
                Seam(m,Gilt,t=>Shell(flute*(.65f+.48f*t),t),.014f,8,.08f,.55f);
            }
            Seam(m,Gilt,t=>Shell(t,0),.023f,24);
            Seam(m,Gleam,t=>Shell(t,.962f),.017f,24,.11f);
            SunBoss(m,V(0,1.715f,.303f),.195f,1,true);

            // Split front apron. The thigh plates remain free to swing below it.
            for (int s=-1; s<=1; s+=2)
            {
                Vector3 Apron(float u,float v) => V(s*(.029f+u*.163f+v*.049f),
                    1.192f-v*(.52f-.136f*u),.238f+v*(.089f+.025f*Sin(7*u))-.032f*u);
                m.Panel(Garnet,9,5,Apron,0,true);
                Seam(m,Gilt,t=>Apron(t,.954f),.012f,8,.17f);
                Seam(m,Vermilion,t=>Apron(.061f,t),.014f,7,.24f);
                m.Kite(Gilt,Apron(.48f,.854f),Apron(.48f,.388f),V(.04f,0,0),.018f);
            }
            m.Turn(Obsidian,14,S(1.089f,.313f,.249f),S(1.21f,.309f,.239f));
            m.Kite(Gilt,V(0,1.047f,.245f),V(0,1.25f,.245f),V(.135f,0,0),.049f);
            m.Kite(Garnet,V(0,1.091f,.285f),V(0,1.207f,.285f),V(.068f,0,0),.027f);
        }

        static void Panoply(Carving arm, Carving leg, int s)
        {
            float x = .487f*s;
            arm.Rod(Obsidian,V(.379f*s,1.86f,0),V(.523f*s,1.414f,.042f),.152f,.113f,10);
            // Overlapping scalloped lames underneath the raised shoulder shell.
            for(int i=0;i<3;i++)
            {
                float h = 1.562f+i*.099f, r = .167f+.034f*i;
                arm.Turn(i==2?Bronze:Iron,12,S(h,r,r,.015f,x),S(h+.139f,r*.834f,r*.876f,.015f,x));
                arm.Turn(Gilt,12,S(h,r+.012f,r+.012f,.015f,x),S(h+.03f,r+.014f,r+.014f,.015f,x));
            }
            Bead(arm,Bronze,V(x,1.813f,0),.25f,.204f,.265f,0,14);
            Vector3 Fan(float a,float t) => V(x+.255f*Cos(a)*Sin(t),1.813f+.21f*Cos(t),.267f*Sin(a)*Sin(t));
            for(int i=0;i<9;i++)
                Seam(arm,Gilt,t=>Fan(i*PI*2/9,t*1.43f+.137f),.013f,6,.11f);
            Seam(arm,Gleam,t=>Fan(t*PI*2,1.518f),.016f,17,.11f);
            Bead(arm,Iron,V(x,2.004f,0),.116f,.04f,.128f,0,8);
            Bead(arm,Gilt,V(x,2.032f,0),.079f,.027f,.077f,.14f,8);
            arm.Rod(Gilt,V(.515f*s,1.438f,.022f),V(.53f*s,1.375f,.069f),.132f,.147f,9);
            arm.Rod(Iron,V(.53f*s,1.375f,.069f),V(.542f*s,1.085f,.189f),.149f,.181f,10);
            arm.Rod(Bronze,V(.541f*s,1.176f,.142f),V(.541f*s,1.101f,.163f),.191f,.194f,10);
            arm.Turn(Obsidian,10,S(.874f,.121f,.143f,.214f,.538f*s),S(1.126f,.172f,.182f,.173f,.54f*s));
            arm.Kite(Gilt,V(.536f*s,1.021f,.373f),V(.526f*s,1.427f,.174f),V(.147f,0,0),.037f,.24f);
            arm.Kite(Fire,V(.536f*s,1.084f,.393f),V(.526f*s,1.35f,.259f),V(.044f,0,0),.024f,.38f,.93f);
            for(int i=0;i<4;i++)
            {
                float dx = (.436f+i*.067f)*s;
                arm.Rod(Bronze,V(dx,1.043f,.325f),V(dx,.899f,.294f),.047f,.037f,6);
                arm.Rod(Gilt,V(dx,.985f,.32f),V(dx,.95f,.313f),.048f,.046f,6);
            }

            float hip = .167f*s, foot = .225f*s;
            leg.Rod(Obsidian,V(hip,1.167f,0),V(foot,.628f,.032f),.155f,.117f,10);
            leg.Turn(Bronze,10,S(.737f,.149f,.16f,.04f,foot),S(1.064f,.153f,.179f,0,hip));
            leg.Turn(Gilt,10,S(.737f,.16f,.171f,.04f,foot),S(.769f,.16f,.171f,.04f,foot));
            leg.Turn(Iron,10,S(.169f,.109f,.117f,0,foot),S(.644f,.147f,.149f,.053f,foot));
            leg.Turn(Gilt,10,S(.529f,.154f,.16f,.043f,foot),S(.577f,.15f,.162f,.044f,foot));
            leg.Kite(Bronze,V(foot,.148f,.154f),V(foot,.631f,.228f),V(.118f,0,0),.038f,.73f);
            leg.Kite(Gilt,V(foot,.181f,.159f),V(foot,.598f,.236f),V(.029f,0,0),.043f,.56f);
            Bead(leg,Bronze,V(foot,.645f,.133f),.151f,.14f,.121f,0,10);
            leg.Kite(Gilt,V(foot,.533f,.231f),V(foot,.772f,.231f),V(.109f,0,0),.043f);
            leg.Turn(Obsidian,10,S(.008f,.139f,.223f,.085f,foot),S(.079f,.142f,.221f,.085f,foot));
            leg.Turn(Iron,10,S(.079f,.142f,.222f,.085f,foot),S(.214f,.113f,.147f,0,foot));
            leg.Turn(Bronze,10,S(.077f,.148f,.228f,.085f,foot),S(.108f,.142f,.22f,.079f,foot));
        }

        static void VotiveCape(Carving cape)
        {
            Vector3 Cloth(float u,float v)
            {
                float q = u*2-1;
                float crease = Sin(u*31+v*1.4f)+.37f*Sin(u*53+v*2.65f);
                float notch = .444f*Pow(1-Abs(q),9) + .12f*Abs(q);
                return V(q*(.381f+.167f*v)+.073f*v*v,1.925f-v*(1.559f-notch+.049f*crease),
                         -.235f-v*(.177f+v*.247f)+q*q*.129f+(.027f+.024f*v)*crease);
            }
            for(int side=0;side<2;side++)
            {
                Vector3 Train(float u,float v)
                {
                    float sep = v*v*v*v*.062f;
                    float middle = .5f+(side==0?-sep:sep);
                    return Cloth(Lerp(middle,side,u),v);
                }
                cape.Panel(Garnet,18,9,Train,0,true);
                Seam(cape,Gilt,t=>Train(t,.966f),.011f,20,.24f);
                Seam(cape,Vermilion,t=>Train(.955f,t),.023f,12,.12f);
                Seam(cape,Gilt,t=>Train(.037f,t),.01f,12,.12f);
                SunBoss(cape,Train(.45f,.777f)-V(0,0,.051f),.112f,-1,false);
            }
            Vector3 Collar(float u,float v)
            {
                float q = Abs(u*2-1);
                return Cloth(u,v*(.253f-.092f*q)) - V(0,0,.055f+.024f*Sin(v*8));
            }
            cape.Panel(Vermilion,23,4,Collar,0,true);
            Seam(cape,Gilt,t=>Collar(t,.95f),.014f,30,.15f);
            SunBoss(cape,V(0,1.389f,-.427f),.261f,-1,false);
        }
    }
}

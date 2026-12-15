using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        // The moon is on the left in the north-facing gameplay view. All
        // dimensions are in model space so seams and joints share landmarks.
        const string Silk = "1C5358", Fold = "10343D", CyanEdge = "376868", Velvet = "10272D",
                     Thread = "EDB355", Foil = "FFDC85", Ochre = "AF7028", Copper = "925522",
                     Ivory = "F3DAB0", Linen = "D4B888", Leather = "623B28", Sole = "321E20",
                     Skin = "E5A880", Shade = "C38461", Hair = "211B1B", Tress = "382627";
        static readonly Vector3 Grip = V(-.634f,1.754f,.26f);
        static readonly Vector3 Moon = V(-.655f,2.654f,.284f);
        static readonly Vector3 Heart = Moon + V(.041f,.008f,.004f);

        static Piece[] Eclipse()
        {
            var torso = new Carving(woven:true);
            var gown = new Carving(woven:true);
            var mantle = new Carving(woven:true);
            var head = new Carving(woven:true);
            var staff = new Carving(woven:true);
            var orb = new Carving(woven:true);
            var left = new Carving(woven:true);
            var right = new Carving(woven:true);
            var bootL = new Carving(woven:true);
            var bootR = new Carving(woven:true);
            Robes(torso, gown);
            Telescope(staff, orb);
            Portrait(head);
            StarChart(mantle);
            Arms(left, right);
            Boot(bootL, -.148f, -.056f);
            Boot(bootR, .148f, .082f);
            return new[]
            {
                new Piece(torso, "Silk doublet", V(0,1.515f,0)),
                new Piece(head, "Hood", V(0,2.11f,0)),
                new Piece(mantle, "Constellation mantle", V(0,2.035f,-.16f), true),
                new Piece(left, "Staff arm", V(-.266f,1.99f,0)),
                new Piece(right, "Casting arm", V(.266f,1.99f,0)),
                new Piece(bootL, "Left boot", V(-.148f,.204f,-.056f)),
                new Piece(bootR, "Right boot", V(.148f,.204f,.082f)),
                new Piece(gown, "Ivory gown", V(0,1.515f,0)),
                new Piece(staff, "Gilt crescent", Grip),
                new Piece(orb, "Moonstone", Heart)
            };
        }

        // Stitch a continuous strand in 3D along a curve. A nearly vertical
        // tangent needs a nearby transverse axis for the circular cross section.
        static void Seam(Carving m, string hex, Func<float,Vector3> path, float width, int steps = 12,
                         float glow = 0, float tip = 1)
        {
            var p = new Vector3[steps+1];
            var x = new Vector3[steps+1];
            var z = new Vector3[steps+1];
            for (int i = 0; i <= steps; i++) p[i] = path(i/(float)steps);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 d = (p[Min(steps,i+1)]-p[Max(0,i-1)]).normalized;
                Vector3 axis = i == 0 ? (Abs(d.y) < .83f ? Vector3.up : Vector3.forward) : z[i-1];
                x[i] = Vector3.Cross(d,axis).normalized;
                z[i] = Vector3.Cross(x[i],d).normalized;
            }
            m.Panel(hex, 5, steps, (u,v) => {
                int i = RoundToInt(v*steps);
                return p[i] + (x[i]*Sin(u*PI*2) + z[i]*Cos(u*PI*2))*Lerp(width,width*tip,v);
            }, glow);
        }

        static void Bead(Carving m, string hex, Vector3 center, float x, float y, float z, float glow = 0, int n = 10)
        {
            m.Panel(hex,n,n/2,(u,v) => {
                float a = u * PI * 2, b = (v-.5f)*(PI-.014f);
                return center + V(x*Cos(b)*Sin(a),y*Sin(b),z*Cos(b)*Cos(a));
            },glow);
        }

        static void Compass(Carving m, Vector3 center, float radius)
        {
            Vector3 w = V(radius,0,0), h = V(0,radius,0);
            m.Kite(Thread,center-w,center+w,h*.19f,radius*.16f,.5f,.32f);
            m.Kite(Foil,center-h*1.3f,center+h*1.3f,w*.21f,radius*.18f,.5f,.4f);
        }

        static void Loop(Carving m, Vector3 c, Vector3 a, Vector3 b, float r)
        {
            Seam(m, Thread,t => c+a*Cos(2*PI*t)+b*Sin(2*PI*t), r,16,.16f);
        }

        static void Telescope(Carving m, Carving orb)
        {
            Vector3 Axis(float y) => V(Grip.x,y,Grip.z + (y-Grip.y)*.027f);
            m.Rod(Sole, Axis(.043f), Axis(2.39f), .032f, .038f, 10);
            m.Rod(Ochre,Axis(.019f),Axis(.165f),.049f,.035f,10);
            m.Rod(Copper,Axis(1.48f),Axis(1.961f),.047f,.048f,10);
            m.Rod(Leather,Axis(1.583f),Axis(1.917f),.051f,.05f,10);
            foreach (float y in new[] {.034f,.141f,.39f,.78f,1.218f,1.484f,1.545f,1.921f,2.066f,2.246f})
            {
                float r = y < 1.42f ? .048f : .067f;
                m.Rod(Thread, Axis(y), Axis(y+.027f), r, r, 10,.21f);
            }
            m.Rod(Copper, Axis(2.208f),Axis(2.396f), .035f,.098f,10);
            m.Rod(Foil, Axis(2.317f),Axis(2.355f),.096f,.089f,10,.18f);

            // A tapered, rolled bronze moon with gold ridges. The inset arc
            // bows away from the luminous sphere, leaving a clearly open mouth.
            Vector3 Point(float u, float t, float depth)
            {
                float a = 1.025f + (PI-1.025f)*2*u;
                float taper = Sin(PI*u);
                float r = .344f-t*(.005f+.119f*taper);
                float h = Sin(a)*r;
                return Moon + V(Cos(a)*r,.953f*h-.303f*depth,.303f*h+.953f*depth);
            }
            foreach (float side in new[] {-1f,1f})
            {
                m.Panel(Thread,24,2,(u,v)=>Point(u,v,side*(.012f+.044f*Sin(PI*v))*Sin(PI*u)),.18f,true);
                Seam(m,Foil,t=>Point(t,.06f,side*.017f),.009f,22,.22f);
                Seam(m,Ochre,t=>Point(t,.91f,side*.016f),.011f,22,.18f);
                for (int i=0;i<5;i++)
                    Compass(m,Point(.25f+i*.125f,.48f,side*.054f),i==2?.037f:.022f);
            }
            m.Rod(Brass,Point(.5f,1,0),Heart,.015f,.009f,6,.2f);
            m.Rod(Brass,Axis(2.388f),Heart,.016f,.011f,6,.2f);
            Loop(m, Heart,V(.153f,0,0),V(0,.144f,.047f),.011f);

            Bead(orb,"24D9FF",Heart,.106f,.106f,.106f,1,16);
            foreach (float side in new[] {-1f,1f})
            {
                Bead(orb,"8AFFFF",Heart+V(.012f,.042f,.057f*side),.064f,.055f,.056f,1);
                Bead(orb,"EAFFFF",Heart+V(-.017f,.065f,.094f*side),.029f,.026f,.024f,1,8);
            }
        }

        static void Arms(Carving left, Carving right)
        {
            // An angled wrist and individual knuckles keep the grip closed
            // around the staff even when the shaft pivots during casting.
            Vector3 elbow = V(-.398f,1.605f,-.015f);
            left.Rod(Linen,V(-.248f,1.931f,0),elbow,.098f,.10f,10);
            left.Rod(Ivory,elbow,Grip,.161f,.067f,10);
            left.Rod(Ochre,Vector3.Lerp(elbow,Grip,.638f),Vector3.Lerp(elbow,Grip,.7f),.104f,.099f,10);
            left.Rod(Skin,Vector3.Lerp(elbow,Grip,.72f),Grip,.065f,.066f,9);
            Bead(left,Skin,Grip+V(.03f,0,-.049f),.077f,.103f,.065f);
            for (int i=0;i<4;i++)
                left.Rod(i==0?Skin:Shade, Grip+V(-.076f,.071f-i*.045f,-.016f),
                         Grip+V(.021f,.052f-i*.043f,.06f),.024f,.019f,6);
            left.Rod(Skin,Grip+V(.09f,.035f,.024f),Grip+V(-.017f,.072f,.08f),.03f,.02f,7);
            right.Rod(Linen,V(.253f,1.932f,0),V(.378f,1.603f,0),.095f,.112f,11);
            right.Rod(Ivory,V(.367f,1.728f,-.014f),V(.467f,1.289f,.105f),.099f,.124f,10);
            right.Rod(Thread,V(.439f,1.358f,.085f),V(.453f,1.335f,.094f),.127f,.129f,10,.09f);
            right.Rod(Skin,V(.452f,1.368f,.09f),V(.495f,1.159f,.153f),.069f,.057f,8);
            Bead(right,Skin,V(.506f,1.191f,.136f),.054f,.113f,.079f);
            for (int i=0;i<4;i++)
                right.Rod(i==0?Skin:Shade,V(.509f,1.156f,.192f-i*.034f),
                          V(.474f,1.02f+Abs(1-i)*.022f,.204f-i*.034f),.022f,.013f,6);
            right.Rod(Skin,V(.472f,1.233f,.177f),V(.434f,1.123f,.246f),.027f,.014f,7);
        }

        static void Boot(Carving m, float x, float z)
        {
            m.Turn(Sole,10,S(.013f,.098f,.189f,z+.078f,x),S(.071f,.103f,.195f,z+.078f,x));
            m.Turn(Leather,10,S(.071f,.103f,.195f,z+.078f,x),S(.185f,.092f,.12f,z+.036f,x));
            m.Turn(Sole,10,S(.135f,.091f,.128f,z+.032f,x),S(.55f,.102f,.103f,z,x));
            m.Turn(Ochre,10,S(.166f,.094f,.129f,z+.032f,x),S(.19f,.095f,.129f,z+.032f,x));
        }
    }
}

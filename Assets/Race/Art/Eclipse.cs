using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        // The moon is on the left in the north-facing gameplay view. All
        // dimensions are in model space so seams and joints share landmarks.
        const string Silk = "1C5358", Fold = "10343D",
                     Thread = "EDB355", Foil = "FFDC85", Ochre = "AF7028", Copper = "925522",
                     Ivory = "F3DAB0", Linen = "D4B888", Leather = "623B28", Sole = "321E20";
        static readonly Vector3 Grip = V(-.634f,1.754f,.26f);
        const float FerruleY = -.072f;
        static Vector3 StaffAxis(float y) => V(Grip.x,y,Grip.z + (y-Grip.y)*.027f);
        internal static Vector3 StaffTip => StaffAxis(FerruleY)-Grip;
        static readonly Vector3 Moon = V(-.655f,2.654f,.284f);
        static readonly Vector3 Heart = Moon + V(.041f,.008f,.004f);

        internal static void EquipEclipse(ArtRig rig)
        {
            const string key = "Eclipse equipment";
            if (!Library.TryGetValue(key, out var parts) || !parts[0].mesh)
            {
                var mantle = new Carving(true);
                var staff = new Carving(true);
                var orb = new Carving(true);
                StarChart(mantle);
                Telescope(staff, orb);
                parts = new[] {
                    new Piece(mantle, "Constellation mantle", V(0,2.035f,-.16f), true),
                    new Piece(staff, "Gilt crescent", Grip),
                    new Piece(orb, "Moonstone", Heart)
                };
                Library[key] = parts;
            }
            var shared = Weave;
            rig.mantle = parts[0].Drape(rig,shared);
            rig.staff = parts[1].Attach(rig.left,Grip,shared);
            rig.orb = parts[2].Attach(rig.staff,Grip,shared);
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
            // A narrower shaft fits the imported hand inside the gold rings.
            m.Rod(Sole, StaffAxis(.043f), StaffAxis(2.39f), .022f, .027f, 10);
            m.Rod(Ochre,StaffAxis(FerruleY),StaffAxis(.165f),.038f,.026f,10);
            m.Rod(Copper,StaffAxis(1.48f),StaffAxis(1.961f),.029f,.030f,10);
            m.Rod(Leather,StaffAxis(1.583f),StaffAxis(1.917f),.032f,.031f,10);
            foreach (float y in new[] {.034f,.141f,.39f,.78f,1.218f,1.484f,1.545f,1.921f,2.066f,2.246f})
            {
                float r = y < 1.42f ? .034f : .044f;
                m.Rod(Thread, StaffAxis(y), StaffAxis(y+.027f), r, r, 10,.21f);
            }
            m.Rod(Copper, StaffAxis(2.208f),StaffAxis(2.396f), .035f,.098f,10);
            m.Rod(Foil, StaffAxis(2.317f),StaffAxis(2.355f),.096f,.089f,10,.18f);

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
            m.Rod(Brass,StaffAxis(2.388f),Heart,.016f,.011f,6,.2f);
            Loop(m, Heart,V(.153f,0,0),V(0,.144f,.047f),.011f);

            Bead(orb,"24D9FF",Heart,.106f,.106f,.106f,1,16);
            foreach (float side in new[] {-1f,1f})
            {
                Bead(orb,"8AFFFF",Heart+V(.012f,.042f,.057f*side),.064f,.055f,.056f,1);
                Bead(orb,"EAFFFF",Heart+V(-.017f,.065f,.094f*side),.029f,.026f,.024f,1,8);
            }
        }
    }
}

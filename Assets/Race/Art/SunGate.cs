using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        // The threshold, cut stone and metalwork are one instanced mesh per seal.
        // Draw the dial on both faces for courses that approach from the north.
        public static void BuildGate(Transform gate, string sealColor)
        {
            string key = "Sun Gate " + sealColor;
            if (!Library.TryGetValue(key, out Piece[] parts) || !parts[0].mesh)
            {
                var m = new Carving();
                GateMasonry(m);
                GateLeaves(m);
                GateDial(m, -1, sealColor);
                GateDial(m, 1, sealColor);
                parts = new[] { new Piece(m, key, Vector3.zero) };
                Library[key] = parts;
            }
            parts[0].Attach(gate, Vector3.zero, Relief);
        }

        static class Court
        {
            public const string Joint = "594839", Ochre = "917454", Sand = "B89973",
                Lime = "D3B692", Cream = "E9D0A9", Bronze = "895229", Copper = "B77833",
                Gilt = "E9AD53", Edge = "FFD889", Patina = "483B30", Shadow = "302B26";
        }

        // The first corner of a four-sided Turn lies at -45 degrees.
        static Section Ashlar(float y, float width, float depth, float x = 0, float z = 0) =>
            S(y, width * .70710678f, depth * .70710678f, z, x);

        static void Course(Carving m, string color, float x, float bottom, float top,
            float width, float depth, float z = 0, float bevel = 0)
        {
            m.Turn(color, 4, Ashlar(bottom, width, depth, x, z),
                Ashlar(top, width - bevel, depth - bevel, x, z));
        }

        static void GateMasonry(Carving m)
        {
            Course(m, Court.Ochre, 0, -.05f, .075f, 5.94f, 2, -.15f, .06f);
            Course(m, Court.Sand, 0, .075f, .145f, 5.87f, 1.54f, -.08f, .052f);
            Course(m, Court.Gilt, 0, .145f, .153f, 5.74f, .073f, -.745f);
            Course(m, Court.Copper, 0, .076f, .084f, 5.76f, .049f, -1.032f);
            m.Kite(Court.Gilt, V(0,.154f,-.84f), V(0,.154f,-.43f), V(.22f,0,0), .031f);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = 2.59f * side;
                Course(m, Court.Sand, x, .09f, .38f, .82f, 1.29f, 0, .048f);
                Course(m, Court.Cream, x, .38f, .48f, .77f, 1.25f, 0, .13f);
                Course(m, Court.Ochre, x, .475f, 1.66f, .66f, .79f);
                // Two carved pilasters share the deep reveals of the doorway.
                for (int face = -1; face <= 1; face += 2)
                {
                    float z = face * .36f;
                    m.Turn(Court.Lime, 10, S(.475f,.285f,.25f,z,x), S(1.52f,.244f,.23f,z,x));
                    m.Turn(Court.Copper, 10, S(.48f,.3f,.26f,z,x), S(.554f,.3f,.26f,z,x));
                    for (int reed = -2; reed <= 2; reed++)
                    {
                        float dx = reed * .095f;
                        float dz = face * (.199f - reed * reed * .018f);
                        m.Rod(Court.Cream, V(x+dx,.56f,z+dz), V(x+dx*.88f,1.51f,z+dz),
                            .047f,.043f,5);
                    }
                    m.Turn(Court.Sand, 10, S(1.5f,.26f,.25f,z,x), S(1.62f,.318f,.29f,z,x));
                }
                Course(m, Court.Lime, x, 1.605f, 1.738f, .79f, 1.38f, 0, .051f);
                Course(m, Court.Bronze, x, 1.738f, 1.795f, .74f, 1.23f);
            }

            // Extend each voussoir along its tangent just enough to overlap its
            // neighbour. A narrower band of pale blocks forms the raised moulding.
            const int count = 19;
            Vector3 Arch(float angle) => V(2.574f*Mathf.Cos(angle),1.79f+1.844f*Mathf.Sin(angle),0);
            string[] stones = { Court.Sand, Court.Lime, "C3A97D", "B89A76", "D8BE98" };
            for (int i = 0; i < count; i++)
            {
                Vector3 a = Arch(i * Mathf.PI/count), b = Arch((i+1) * Mathf.PI/count);
                Vector3 axis = (b - a).normalized;
                bool key = i == count / 2;
                float size = key ? .502f : .452f;
                m.Rod(Court.Joint, a-axis*.052f, b+axis*.052f, .429f,.429f,4);
                m.Rod(stones[(i*3 + i/3) % stones.Length], a-axis*.021f, b+axis*.021f, size,size,4);
                for (int face = -1; face <= 1; face += 2)
                {
                    var relief = Vector3.forward * (.337f * face);
                    m.Rod(key ? Court.Cream : stones[(i+2) % stones.Length],
                        a+relief, b+relief, .168f,.168f, 4);
                }
            }
            Course(m, Court.Cream, 0, 3.286f, 3.98f, .37f, 1.01f, 0, -.16f);
            m.Kite(Court.Copper, V(0,3.98f,-.46f), V(0,3.98f,.46f), V(.197f,0,0),.017f);
        }

        static void GateLeaves(Carving m)
        {
            // Each dark bronze leaf follows the inside of the arch. A recessed
            // vertical slit separates their matching brass edge strips.
            Course(m, Court.Shadow, 0, .12f, 3.39f, .09f, .33f);
            for (int s = -1; s <= 1; s += 2)
            {
                Section Edge(float a)
                {
                    float w = 2.322f * Mathf.Cos(a);
                    return Ashlar(1.78f + 1.597f * Mathf.Sin(a), w, .44f, s*(w*.5f+.018f));
                }
                m.Turn(Court.Patina, 4, Ashlar(.14f,2.322f,.44f,s*1.179f),Edge(0));
                for (int i = 0; i < 10; i++)
                    m.Turn(Court.Patina, 4, Edge(i*Mathf.PI/20), Edge((i+1)*Mathf.PI/20));
                Course(m, Court.Copper, .063f*s, .145f, 3.32f, .065f, .511f);
                Course(m, Court.Copper, 2.17f*s, .145f, 1.79f, .079f, .51f);
                Course(m, Court.Gilt, 1.12f*s, .169f, .224f, 2.12f, .526f);
            }
        }

        static void GateDial(Carving m, int face, string seal)
        {
            // Compressed vertical radii follow the door's elliptical crown.
            Vector3 At(float x, float y, float depth) => V(x, 1.78f + y, face * depth);
            void Orbit(float rx, float ry, float depth, float gauge, string metal, int steps, bool half = false)
            {
                Vector3 p = At(rx, 0, depth);
                for (int i = 1; i <= steps; i++)
                {
                    float angle = i * Mathf.PI * (half ? 1 : 2) / steps;
                    Vector3 q = At(rx * Mathf.Cos(angle), ry * Mathf.Sin(angle), depth);
                    m.Rod(metal, p, q, gauge, gauge, 4, .24f);
                    p = q;
                }
            }

            Orbit(2.17f,1.508f,.25f,.051f,Court.Copper,20,true);
            Orbit(2.04f,1.404f,.245f,.022f,Court.Gilt,20,true);
            Orbit(1.945f,1.497f,.274f,.028f,Court.Copper,40);
            Orbit(1.678f,1.363f,.283f,.036f,Court.Gilt,40);
            Orbit(1.271f,1.112f,.285f,.027f,Court.Gilt,36);

            // Twelve stations on a divided scale, each with a flared four-point star.
            for (int i = 0; i < 48; i++)
            {
                float a = (i+.5f) * Mathf.PI / 24;
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                var normal = V(x,y,0);
                var across = V(-y,x,0);
                Vector3 tick = At(x*1.68f, y*1.363f,.295f);
                if (i % 4 == 1)
                {
                    m.Kite(Court.Gilt, tick-normal*.186f, tick+normal*.176f, across*.048f, .046f,.53f,.35f);
                    m.Kite(Court.Edge, tick-across*.113f, tick+across*.113f, normal*.037f,.039f,.5f,.34f);
                }
                else
                    m.Rod(Court.Gilt, tick, tick+normal*.077f,.014f,.019f,4,.36f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                // Engraved corner diagonals and bronze pivot plates.
                Vector3 corner = At(side*1.84f,-1.257f,.266f);
                m.Rod(Court.Copper, corner, At(side*1.025f,-.82f,.281f),.027f,.017f,4,.22f);
                m.Rod(Court.Gilt, corner, corner+Vector3.forward*(face*.051f), .132f,.077f,8,.21f);
                for (int k = 0; k < 6; k++)
                {
                    Vector3 pin = At(side*2.064f,-1.4f+.245f*k,.237f);
                    m.Rod(Court.Gilt, pin, pin+Vector3.forward*(face*.043f),.039f,.022f,5,.25f);
                }
            }

            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI/16;
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                bool point = i % 8 == 0;
                bool longRay = i % 2 == 0;
                float r = longRay ? 1.08f : .838f;
                var across = V(-y,x,0);
                m.Kite(point ? Court.Edge : longRay ? Court.Gilt : Court.Copper,
                    At(x*.366f,y*.329f,.346f),
                    At(x*(point ? 2.11f : r), y*(point ? 1.553f : r*.92f),.315f),
                    across*(point ? .15f : .087f),point ? .105f : .076f,.184f,longRay ? .42f : .21f);
            }
            Vector3 Hub(float depth) => At(0,0,depth);
            m.Rod(Court.Bronze, Hub(.328f), Hub(.44f), .573f,.53f,24);
            m.Rod(Court.Edge, Hub(.44f), Hub(.47f), .525f,.465f,24,.38f);
            m.Rod(Court.Copper, Hub(.47f), Hub(.51f), .465f,.417f,20,.22f);
            m.Rod(Court.Gilt, Hub(.51f), Hub(.595f), .417f,.21f,16,.39f);
            m.Rod(seal, Hub(.595f), Hub(.626f), .205f,.161f,10,.93f);
            m.Rod(seal, Hub(.626f), Hub(.694f), .161f,0,10,1);
        }
    }
}

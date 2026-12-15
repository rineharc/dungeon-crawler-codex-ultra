using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        static Piece[] Warden()
        {
            Vector3 hub = V(0,1.58f,0);
            var frame = new Carving(true);
            var jewel = new Carving(true);
            var wheel = new Carving(true);
            var west = new Carving(true);
            var east = new Carving(true);
            WardenFrame(frame, hub);
            WardenSun(jewel, hub);
            WardenWheel(wheel, hub);
            Vector3 l = WardenWing(west, -1);
            Vector3 r = WardenWing(east, 1);
            return new[] {
                new Piece(frame, "Gnomon", hub),
                new Piece(jewel, "Heart of noon", hub),
                new Piece(wheel, "Sidereal wheel", hub),
                new Piece(west, "West pinion", l),
                new Piece(east, "East pinion", r)
            };
        }

        // Sweep a shaped band around a true aperture. The oblique bands show the
        // depth of the instrument even when it turns edge-on to the camera.
        static void WardenRing(Carving m, Vector3 hub, Quaternion axis, string metal,
            float radius, float rim, float depth, int divisions, float glow)
        {
            m.Panel(metal, divisions, 6, (u,v) => {
                float a = Mathf.PI*2*u, b = Mathf.PI*2*v;
                float r = radius + rim*Mathf.Cos(b);
                return hub + axis*V(r*Mathf.Cos(a),r*Mathf.Sin(a),depth*Mathf.Sin(b));
            },glow);
        }

        static void WardenFrame(Carving m, Vector3 h)
        {
            WardenRing(m,h,Quaternion.identity,Obsidian,.659f,.049f,.118f,40,0);
            WardenRing(m,h,Quaternion.identity,Bronze,.711f,.018f,.057f,40,.08f);
            for (int face = -1; face<=1; face+=2)
            {
                var offset = Vector3.forward*(face*.091f);
                WardenRing(m,h+offset,Quaternion.identity,Gilt,.659f,.027f,.036f,40,.21f);
                for (int i=0;i<12;i++)
                {
                    float a = (i+.5f)*Mathf.PI/6;
                    Vector3 ray = V(Mathf.Cos(a),Mathf.Sin(a),0);
                    Vector3 stud = h+ray*.659f+offset;
                    m.Rod(Gleam,stud,stud+offset*.56f,.033f,.018f,5,.38f);
                    m.Kite(Bronze,stud+ray*.031f,stud+ray*.116f,
                        V(-ray.y,ray.x,0)*.029f,.025f,.36f);
                }
            }

            // The north index is a split lotus crown, repeated on the reverse.
            m.Turn(Iron,8,S(2.204f,.176f,.139f),S(2.322f,.119f,.106f));
            m.Turn(Gilt,8,S(2.322f,.128f,.116f),S(2.368f,.098f,.091f));
            m.Kite(Gilt,V(0,2.302f,0),V(0,2.708f,0),V(.087f,0,0),.081f,.41f,.28f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Kite(Gilt,V(.106f*s,2.209f,0),V(.356f*s,2.54f,-.016f),
                    V(.063f*s,-.033f,0),.044f,.36f,.18f);
                m.Kite(Garnet,V(.126f*s,2.246f,0),V(.178f*s,2.481f,-.007f),
                    V(.041f,0,0),.071f,.49f);
                m.Kite(Fire,V(0,2.351f,.068f*s),V(0,2.633f,.019f*s),V(.046f,0,0),.028f,.4f,.67f);
            }

            // A plumb bob and two open prongs hang below the six o'clock mark.
            m.Turn(Bronze,10,S(.829f,.127f,.117f),S(.945f,.193f,.147f));
            m.Turn(Gleam,10,S(.791f,.145f,.129f),S(.835f,.149f,.128f),.21f);
            m.Turn(Obsidian,10,S(.694f,.079f,.078f),S(.791f,.118f,.106f));
            m.Turn(Gilt,10,S(.611f,.141f,.112f),S(.703f,.082f,.081f));
            m.Turn(Garnet,8,S(.149f,0,0),S(.613f,.147f,.122f));
            for (int s=-1;s<=1;s+=2)
            {
                m.Kite(Gilt,V(.122f*s,.641f,0),V(0,.119f,0),V(.036f,0,0),.048f,.19f,.16f);
                m.Kite(Fire,V(0,.664f,.098f*s),V(0,.224f,.024f*s),V(.072f,0,0),.054f,.24f,.55f);
                m.Kite(Bronze,V(.292f*s,.973f,0),V(.255f*s,.484f,-.062f),
                    V(.08f,0,0),.055f,.28f);
                m.Kite(Gilt,V(.335f*s,.96f,0),V(.238f*s,.415f,-.067f),
                    V(.048f,0,0),.061f,.18f,.2f);
            }
        }

        static void WardenSun(Carving m, Vector3 h)
        {
            // Alternating deep and shallow cuts form a six-pointed, luminous
            // table on both ends of the ruby. Each facet retains its own normal.
            for (int face=-1; face<=1; face+=2)
            {
                Vector3 Cut(int i, int step)
                {
                    bool point = i%2==0;
                    float a = i*Mathf.PI/6;
                    float r = step==0 ? .319f : step==1 ? (point ? .289f : .224f) :
                        step==2 ? (point ? .193f : .078f) : .003f;
                    float z = step==0 ? 0 : step==1 ? .156f : step==2 ? .264f : .342f;
                    return h+V(Mathf.Cos(a)*r,Mathf.Sin(a)*r,face*z);
                }
                for (int i=0; i<12; i++)
                for (int step=0; step<3; step++)
                {
                    string enamel = step==0 ? (i%2==0 ? Vermilion : "DF3116") :
                        step==1 ? (i%2==0 ? Fire : "FF852B") : Sunfire;
                    m.Panel(enamel,1,1,(u,v) => Cut(i+((u==0)==(face>0) ? 0 : 1), step+(int)v),
                        step==0 ? .52f : 1);
                }
            }
            // Red pointed facets around the equator keep the crystal legible in profile.
            for (int i=0; i<12; i++)
            {
                float a=i*Mathf.PI/6;
                Vector3 d = V(Mathf.Cos(a),Mathf.Sin(a),0);
                m.Kite(i%2==0 ? Fire : Vermilion, h+d*.247f, h+d*.361f,
                    Vector3.forward*.114f, .043f,.45f,.68f);
            }
        }

        static void WardenWheel(Carving m,Vector3 h)
        {
            WardenRing(m,h,Quaternion.Euler(54,21,0),Gilt,.418f,.018f,.019f,32,.37f);
            WardenRing(m,h,Quaternion.Euler(-36,-51,0),Bronze,.466f,.019f,.022f,32,.23f);
            WardenRing(m,h,Quaternion.identity,Gleam,.401f,.018f,.023f,36,.37f);
            WardenRing(m,h,Quaternion.identity,Garnet,.55f,.041f,.062f,36,.12f);
            WardenRing(m,h,Quaternion.identity,Gilt,.59f,.017f,.028f,36,.24f);
            for (int i=0;i<36;i++)
            {
                float a = i*Mathf.PI/18;
                var n = V(Mathf.Cos(a),Mathf.Sin(a),0);
                var t = V(-n.y,n.x,0);
                bool hour = i%3==0, major = i%9==0;
                for (int s=-1;s<=1;s+=2)
                {
                    Vector3 p = h+Vector3.forward*(.052f*s);
                    if (hour)
                    {
                        m.Kite(major ? Gleam : Gilt,p+n*.397f,p+n*.609f,
                            t*(major ? .044f : .028f),.032f,.62f,.37f);
                    }
                    else
                        m.Kite(Gilt,p+n*.509f,p+n*.578f,t*.012f,.019f,.5f,.26f);
                }
            }
        }

        static Vector3 WardenWing(Carving m,int side)
        {
            Vector3 P(float x,float y,float z)=>V(x*side,y,z);
            var pivot = P(.647f,1.59f,-.055f);
            var elbow = P(.897f,1.76f,-.096f);
            var wrist = P(1.014f,2.142f,-.134f);
            m.Rod(Iron,pivot,elbow,.135f,.099f,8);
            m.Rod(Bronze,elbow,wrist,.095f,.044f,8);

            // Broad, hollow-backed primaries fan up and out. The narrower,
            // overlapping coverts hinge below the shoulder and curl inwards.
            var tips = new[] {
                P(1.051f,2.66f,-.242f), P(1.285f,2.558f,-.29f),
                P(1.454f,2.344f,-.323f), P(1.432f,2.102f,-.32f),
                P(1.384f,1.831f,-.311f), P(1.286f,1.543f,-.256f),
                P(1.16f,1.24f,-.181f), P(.972f,1.014f,-.097f)
            };
            for (int i=0; i<tips.Length; i++)
            {
                Vector3 root = Vector3.Lerp(elbow,pivot,i/9f);
                var knee = P(1.002f+.138f*Mathf.Sin(i*.47f),2.229f-.126f*i,-.068f);
                WardenVane(m,root,knee,tips[i],.098f+.022f*Mathf.Sin(i*.44f),i%3==0);
            }
            for (int j=0; j<4; j++)
            {
                var knee = P(.866f+.047f*j,1.99f-.132f*j,.121f);
                var tip = P(.912f+.101f*j,2.286f-.227f*j,.022f);
                WardenVane(m,pivot,knee,tip,.082f,j==0 || j==3);
            }
            // Bronze journal through the shoulder with matching enamel bosses.
            m.Rod(Bronze,pivot-Vector3.forward*.16f,pivot+Vector3.forward*.21f,.153f,.153f,12);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 p=pivot+Vector3.forward*(s>0 ? .21f : -.16f);
                m.Rod(Gilt,p,p+Vector3.forward*(s*.044f),.147f,.112f,12,.18f);
                m.Rod(Garnet,p+Vector3.forward*(s*.044f),p+Vector3.forward*(s*.085f),.106f,.061f,8);
                m.Rod(Fire,p+Vector3.forward*(s*.085f),p+Vector3.forward*(s*.096f),.057f,.024f,8,.42f);
            }
            return pivot;
        }

        // Quadratic swept vanes with a folded median and an exposed bright edge.
        static void WardenVane(Carving m,Vector3 a,Vector3 b,Vector3 c,float width,bool gilded)
        {
            for (int face=-1; face<=1; face+=2)
            {
                Vector3 Surface(float u,float v)
                {
                    Vector3 p=Vector3.Lerp(a,b,v), q=Vector3.Lerp(b,c,v);
                    Vector3 d=q-p;
                    Vector3 across=V(d.y,-d.x,0).normalized*face;
                    float r=width*(.35f+.87f*Mathf.Sin(v*Mathf.PI))*(1-.96f*v*v);
                    return Vector3.Lerp(p,q,v)+r*(u*across+
                        Vector3.forward*(face*.41f*(1-Mathf.Abs(u))));
                }
                void Strip(string tint,float left,float right,float glow)
                {
                    m.Panel(tint,1,6,(u,v)=>Surface(Mathf.Lerp(left,right,u),v),glow);
                }
                Strip(Gleam,-1,-.78f,.26f);
                Strip(gilded ? Gilt : Vermilion,-.78f,-.112f,.09f);
                Strip(Gilt,-.112f,.112f,.24f);
                Strip(gilded ? Bronze : Garnet,.112f,.85f,.07f);
                Strip(Obsidian,.85f,1,0);
            }
        }
    }
}

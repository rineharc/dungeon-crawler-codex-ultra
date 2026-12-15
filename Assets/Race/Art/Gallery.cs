using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        /// <summary>Paired arcades for a gate facing local -Z. Uses one shared mesh.</summary>
        public static void BuildGallery(Transform parent)
        {
            const string key = "Gallery of the two solstices";
            if (!Library.TryGetValue(key, out Piece[] parts) || !parts[0].mesh)
            {
                var m = new Carving();
                for (int s = -1; s <= 1; s += 2)
                {
                    GalleryWall(m, s);
                    RuinedArcade(m, s);
                    SolsticeBanner(m, s * 6.03f);
                    GalleryVines(m, s);
                }
                parts = new[] { new Piece(m, key, Vector3.zero) };
                Library[key] = parts;
            }
            parts[0].Attach(parent, Vector3.zero, Relief);
        }

        static void GalleryWall(Carving m, int s)
        {
            // The ring of the arch sits on the final course. Keep the masonry
            // near the gate continuous and break up the outer parapet.
            string[] rock = { "AE8D6C","B69675","C29F77","B39271","C8AD87","BA9878","AD8865" };
            var rng = new System.Random(s > 0 ? 317 : 541);
            float Rand() => (float)rng.NextDouble();
            Course(m,Court.Joint,s*5.47f,1.3f,4.09f,4.92f,.83f);
            Course(m,Court.Joint,s*9.47f,1.3f,1.76f,3.02f,.83f);
            // Staggered joints, chipped face edges and slightly unequal depths.
            for (int row=0; row<6; row++)
            {
                float bottom = 1.3f + row*.47f;
                float limit = row == 0 ? 11f : 7.94f;
                float x = 3;
                while (x < limit)
                {
                    float w = (.74f + Rand()*.46f) * (x==3 && row%2==0 ? .58f : 1);
                    if (x + w > limit - .4f) w = limit-x;
                    float center = s*(x+w*.5f);
                    float depth = 1.012f + .103f*Rand();
                    string tone = rock[rng.Next(rock.Length)];
                    Course(m,tone,center,bottom,bottom+.408f,w-.018f,depth,0,.025f);
                    Course(m,tone,center,bottom+.408f,bottom+.46f,w-.043f,depth-.025f,0,.056f);
                    x += w;
                }
            }

            // The inlaid belt survives under the fragmented cornice.
            Course(m,Court.Ochre,5.47f*s,3.941f,4.043f,4.94f,1.233f);
            Course(m,Court.Gilt,5.47f*s,4.043f,4.082f,4.94f,1.25f);
            for (int i=0; i<17; i++)
            {
                if (i==3 || (i==14 && s<0)) continue;
                Course(m,rock[i%rock.Length],s*(3.14f+i*.291f),4.083f,4.239f,.177f,1.379f);
            }
            for (int i=0; i<6; i++)
            {
                float x = s*(3.413f + i*.825f);
                float top = 4.392f+.039f*Rand();
                Course(m,i%3==1 ? Court.Sand : Court.Lime,x,4.17f,top,.809f,1.464f,0,.083f);
                if (i==0 || i==5 || i==(s>0 ? 1 : 3))
                    Course(m,rock[i],x,top,top+.146f*Rand()+.06f,.661f,1.155f,0,.176f);
            }

            // Quoins next to the gate and at the springing of the arcade.
            for (int j=0; j<2; j++)
            {
                float x = s*(j==0 ? 3.356f : 7.595f);
                for (int i=0; i<5; i++)
                {
                    float y = 1.302f+.53f*i;
                    Course(m,rock[(j+i*3)%rock.Length],x,y,y+.513f,
                        .65f-.054f*(i%2),1.393f-.05f*(i%2),0,.049f);
                }
                Course(m,Court.Sand,x,3.843f,3.96f,.676f,1.482f,0,-.032f);
                Course(m,Court.Cream,x,3.96f,4.108f,.701f,1.527f,0,.043f);
            }
        }

        // Cut wedge faces and mouldings share the same ellipse. The two
        // sides have lost different sections of their crowns.
        static void RuinedArcade(Carving m, int side)
        {
            float center = 9.235f * side;
            float outer = 10.602f * side;
            Course(m,Court.Sand,outer,1.75f,2.11f,.719f,1.206f,0,.059f);
            Course(m,Court.Ochre,outer,2.11f,2.322f,.639f,1.16f,0,-.036f);
            Course(m,Court.Lime,outer,2.322f,2.486f,.755f,1.369f,0,.052f);

            void Face(string hex,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                m.Panel(hex,1,1,(u,v) => v==0 ? (u==0 ? a : b) : (u==0 ? d : c));
            }

            Vector3 Corner(float angle,float r,float z) =>
                V(center+r*Mathf.Cos(angle),2.485f+(r+.159f)*Mathf.Sin(angle),z);

            void Wedge(string tint,float a,float b,float lo,float hi,float z0,float z1)
            {
                Vector3 p = Corner(a,lo,z0), q = Corner(b,lo,z0);
                Vector3 r = Corner(b,hi,z0), t = Corner(a,hi,z0);
                Vector3 dz = Vector3.forward*(z1-z0);
                Face(tint,p,q,r,t);
                Face(tint,t+dz,r+dz,q+dz,p+dz);
                Face(Court.Ochre,p,p+dz,q+dz,q);
                Face(tint,t,r,r+dz,t+dz);
                Face(tint,p,t,t+dz,p+dz);
                Face(tint,q,q+dz,r+dz,r);
            }

            string[] tint = { "B79570","CDAE86",Court.Sand,"D4B18B","B79676",Court.Lime };
            for (int i=0; i<15; i++)
            {
                if (side>0 ? i>=3 && i<=7 : i>=7 && i<=9) continue;
                float a = Mathf.PI*i/15+.004f, b = Mathf.PI*(i+1)/15-.004f;
                float hi = 1.672f + .04f*Mathf.Sin(2*i+.6f);
                Wedge(tint[(i*5+1)%6],a,b,1.107f,hi,-.51f,.55f);
                Wedge(tint[i%6],a,b,1.143f,1.29f,-.601f,-.502f);
                Wedge(Court.Lime,a,b,hi-.106f,hi+.014f,-.634f,-.502f);
            }
            // Fragments left on the sill below the opening.
            Course(m,Court.Sand,center-.3f*side,1.753f,1.924f,.753f,.679f,-.03f,.184f);
            m.Turn(Court.Lime,5,S(1.751f,.347f,.354f,.057f,center+.411f*side),
                S(2.007f,.207f,.227f,-.052f,center+.37f*side));
        }

        static void SolsticeBanner(Carving m, float x)
        {
            const float top = 4.068f;
            // Stitches use the same billowed cloth surface as the fabric. The
            // pointed hem hangs further forward than the suspended brass rod.
            Vector3 Cloth(float u,float v,float relief=0)
            {
                float w = u*2-1;
                float fold = .041f*Mathf.Sin(14*w+.85f*v) + .025f*Mathf.Cos(w*7-v);
                return V(x+w*.767f+v*v*.061f,top-v*(2.111f+.57f*(1-Mathf.Abs(w))),
                    -.891f-.258f*v-fold-relief);
            }
            m.Panel("17374A",20,10,(u,v)=>Cloth(u,v),.055f,true);
            for (int edge = 0; edge < 2; edge++)
            {
                float left = edge==0 ? .012f : .956f;
                m.Panel(Court.Gilt,1,10,(u,v)=>Cloth(left+.032f*u,v,.017f),.22f);
                m.Panel(Court.Copper,1,10,(u,v)=>Cloth(edge==0 ? .057f+.009f*u : .934f+.009f*u,v,.014f));
            }
            m.Panel(Court.Gilt,20,1,(u,v)=>Cloth(u,.965f+.035f*v,.019f),.29f);
            m.Panel(Court.Copper,20,1,(u,v)=>Cloth(u,.046f+.015f*v,.014f),.22f);

            // A compass in gold leaf. Stretch the north and south points so
            // they stay readable in the orthographic view from above.
            Vector3 Emblem(float dx,float dy,float lift)
            {
                float u = .5f+dx/1.534f;
                float v = (1.164f-dy)/(2.681f-.57f*Mathf.Abs(2*u-1));
                return Cloth(u,v,lift);
            }
            for (int k=0; k<16; k++)
            {
                float a=k*Mathf.PI/8, c=Mathf.Cos(a), s=Mathf.Sin(a);
                bool major=k%4==0, middle=k%2==0;
                float length = major ? .627f : middle ? .527f : .371f;
                float width = major ? .102f : middle ? .074f : .053f;
                m.Panel(major ? Court.Edge : middle ? Court.Gilt : "BA7B33",2,6,(u,v) => {
                    float r = .087f+v*(length-.087f);
                    float w = (u*2-1)*width*(1-.952f*v);
                    return Emblem(c*r-s*w,1.425f*(s*r+c*w),.046f+.018f*(1-Mathf.Abs(2*u-1)));
                },middle ? .51f : .24f);
                if (!middle)
                {
                    Vector3 stud=Emblem(.559f*c,.725f*s,.039f);
                    m.Rod(Court.Gilt,stud,stud+Vector3.back*.036f,.029f,.012f,5,.36f);
                }
            }
            Vector3 hub = Emblem(0,0,.045f);
            m.Rod(Court.Copper,hub,hub+Vector3.back*.058f,.169f,.127f,12,.29f);
            m.Rod(Court.Edge,hub+Vector3.back*.058f,hub+Vector3.back*.127f,.126f,0,10,.61f);
            m.Rod(Court.Copper,V(x-.997f,top,-.905f),V(x+.997f,top,-.905f),.062f,.062f,8,.12f);
            for (int s=-1; s<=1; s+=2)
            {
                float end = x+s*.908f;
                m.Rod(Court.Patina,V(end,top,-.55f),V(end,top,-.921f),.092f,.075f,8);
                m.Rod(Court.Gilt,V(end,top,-.906f),V(end+.202f*s,top,-.906f),.12f,.03f,8,.29f);
                m.Rod(Court.Gilt,V(x+s*.756f,top,-.906f),V(x+s*.82f,top,-.906f),.089f,.089f,8,.29f);
            }
            var tassel = Cloth(.5f,1);
            m.Kite(Court.Gilt,tassel,tassel+Vector3.down*.074f,Vector3.right*.033f,.033f,.46f,.26f);
        }

        static void GalleryVines(Carving m,int side)
        {
            var rng = new System.Random(side==1 ? 41 : 179);
            float R() => (float)rng.NextDouble();
            string[] leaves = { "997322","AD802B","D89528","EBAB39","FBC557","FFD778" };
            void Trail(float x,float length,float drift,float phase)
            {
                Vector3 Stem(float t) => V(side*(x+drift*t+.069f*Mathf.Sin(t*9+phase)),
                    4.439f-length*t, -.593f-.071f*Mathf.Cos(phase+6*t));
                var a = V(x*side,4.403f,-.023f);
                int n = Mathf.CeilToInt(length*4.9f)+1;
                for (int i=0; i<=n; i++)
                {
                    float t=i/(float)n;
                    Vector3 b = Stem(t);
                    m.Rod("73511F",a,b,.033f-.019f*t,.03f-.022f*t,3);
                    int pairs = i==0 ? 5 : i<4 ? 2 : 1;
                    for (int j=0; j<pairs; j++)
                    for (int s=-1; s<=1; s+=2)
                    {
                        var joint = Vector3.Lerp(a,b,(j+.51f)/pairs);
                        var tip = V(s*(.128f+.179f*R()),i==0 ? .03f+.111f*R() : -.108f-.202f*R(),
                            -.047f-.059f*R());
                        int shade = (i<=2 ? 2 : 0)+rng.Next(4);
                        var across = V(-tip.y,tip.x,.113f*R()).normalized;
                        m.Kite(leaves[shade],joint,joint+tip,across*(.051f+.047f*R()),.044f,.53f,.13f);
                    }
                    a=b;
                }
            }
            Trail(4.01f,side>0 ? 1.19f : 1.51f,.214f,1.3f);
            Trail(4.56f,side>0 ? 2.07f : 1.31f,-.12f,3.5f);
            Trail(4.83f,side>0 ? 1.06f : 2.02f,.061f,2.6f);
            Trail(7.018f,side>0 ? 1.63f : 2.31f,.095f,5.1f);
            Trail(7.39f,.915f,-.223f,3.34f);
        }
    }
}

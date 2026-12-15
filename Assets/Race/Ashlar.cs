using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall
{
    // A single textured mesh per chamber. Color is linear reflectance, alpha is
    // the baked contact shade from neighboring non-walkable cells.
    public sealed class Ashlar
    {
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<Vector2> local=new List<Vector2>(), grain=new List<Vector2>();
        readonly List<int> faces=new List<int>();
        readonly System.Random random;
        readonly Vector3[] corners=new Vector3[4];
        readonly Vector2[] texels=new Vector2[4];
        readonly float[] shade=new float[4];
        readonly static Vector2[] Signs={new(-1,-1),new(-1,1),new(1,1),new(1,-1)};
        Vector2 offset;
        Color paint;

        public Ashlar(System.Random random) { this.random=random; }
        float Rand() => (float)random.NextDouble();

        void Vertex(Vector3 p,Vector2 tile,Vector2 uv,float ao)
        {
            points.Add(p);
            local.Add(tile);
            grain.Add(uv);
            colors.Add(new Color(paint.r,paint.g,paint.b,ao));
        }

        void Face()
        {
            int n=points.Count-4;
            faces.Add(n); faces.Add(n+1); faces.Add(n+2);
            faces.Add(n); faces.Add(n+2); faces.Add(n+3);
        }

        public void Block(Vector3 top,float width,float length,float height,float bevel,
            Color tint,float yaw=0,int walls=0)
        {
            paint=tint;
            var rotation=Quaternion.Euler(0,yaw,0);
            offset=new Vector2(Rand(),Rand());
            Vector2 size=new Vector2(width,length)*.5f;
            for(int i=0;i<4;i++)
            {
                var s=Signs[i];
                var r=Vector2.Scale(s,size-Vector2.one*bevel*(.65f+.8f*Rand()));
                corners[i]=top+rotation*new Vector3(r.x,0,r.y);
                texels[i]=offset+r*.15f;
                float a=(walls & (1<<i))!=0 ? .72f : 1;
                if ((walls & (1<<((i+3)%4)))!=0) a*=.72f;
                shade[i]=a;
                Vertex(corners[i],s,texels[i],a);
            }
            Face();
            for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                Vector3 Outer(int k) => top+rotation*new Vector3(Signs[k].x*size.x,-bevel,Signs[k].y*size.y);
                Vector3 a=Outer(i),b=Outer(j);
                Vector2 u=texels[i],v=texels[j];
                Vector2 bias=(Signs[i]+Signs[j])*.075f;
                Vertex(corners[i],Signs[i],u,shade[i]);
                Vertex(a,Signs[i],u+bias*bevel,shade[i]*.75f);
                Vertex(b,Signs[j],v+bias*bevel,shade[j]*.75f);
                Vertex(corners[j],Signs[j],v,shade[j]);
                Face();
                Vector3 drop=Vector3.down*(height-bevel);
                Vertex(a,Signs[i],u,.98f);
                Vertex(a+drop,Signs[i],u+bias*height,.48f);
                Vertex(b+drop,Signs[j],v+bias*height,.48f);
                Vertex(b,Signs[j],v,.98f);
                Face();
            }
        }

        public void Attach(Transform room)
        {
            var mesh=new Mesh {name="Travertine", indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0,local);
            mesh.SetUVs(1,grain);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            room.gameObject.AddComponent<OwnedMesh>().mesh=mesh;
            room.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            room.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Look.Limestone;
        }
    }
}

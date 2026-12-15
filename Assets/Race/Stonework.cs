using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall
{
    // Flat facets share one texture atlas. Each room is one mesh plus a handful
    // of instanced plants and ornaments. Coordinates are local to its centre.
    public sealed class Stonework
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 paint)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; ++i) uv.Add(paint);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n); indices.Add(n+2); indices.Add(n+3);
        }

        public void Block(Vector3 p, float width, float depth, float h, string color,
            float edge = .04f, float glow = 0, float yaw = 0)
        {
            Vector2 paint = Art.Paint(color,glow);
            Quaternion q = Quaternion.Euler(0,yaw,0);
            Vector3 x = q*Vector3.right, z = q*Vector3.forward;
            Vector3 u = (width*.5f-edge)*x, v = (depth*.5f-edge)*z;
            Quad(p-u-v,p-u+v,p+u+v,p+u-v,paint);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = p-u-v, b = p-u+v;
                Vector3 c = p-x*width*.5f-z*depth*.5f-Vector3.up*edge;
                Vector3 d = c + z*depth;
                if (edge > 0) Quad(a,c,d,b,paint);
                Vector3 down = Vector3.down*(h-edge);
                Quad(c,c+down,d+down,d,paint);
                (u,v) = (-v,u); (x,z) = (-z,x); (width,depth) = (depth,width);
            }
        }

        public void Ring(Vector3 p, float radius, float thick, string color, int segments = 32, float glow = .6f)
        {
            Vector2 paint = Art.Paint(color,glow);
            for (int i = 0; i < segments; i++)
            {
                var a = Quaternion.Euler(0,360f*i/segments,0)*Vector3.forward;
                var b = Quaternion.Euler(0,360f*(i+1)/segments,0)*Vector3.forward;
                Quad(p+a*radius,p+b*radius,p+b*(radius-thick),p+a*(radius-thick),paint);
            }
        }

        public void Inlay(Vector3 a, Vector3 b, float startWidth, float endWidth, string hex, float glow=0)
        {
            Vector3 side = Vector3.Cross(Vector3.up,b-a).normalized*.5f;
            Quad(a-side*startWidth,b-side*endWidth,b+side*endWidth,a+side*startWidth,Art.Paint(hex,glow));
        }

        public void Attach(Transform root,bool cast=true)
        {
            var m = new Mesh {name = root.name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
            m.SetVertices(vertices);
            m.SetUVs(0,uv);
            m.SetTriangles(indices,0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.UploadMeshData(true);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var renderer=root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Art.Palette;
            if (!cast) renderer.shadowCastingMode=ShadowCastingMode.Off;
            root.gameObject.AddComponent<OwnedMesh>().mesh = m;
        }
    }
}

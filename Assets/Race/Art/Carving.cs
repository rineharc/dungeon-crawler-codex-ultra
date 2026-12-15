using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Off-axis elliptical cross sections allow folds, chipped silhouettes
        // and curved tips. Coordinates throughout the sculpt are in model space.
        readonly struct Section
        {
            public readonly Vector3 center;
            public readonly float x, z;
            public Section(float y, float width, float depth, float back = 0, float side = 0)
            {
                center = V(side, y, back);
                x = width;
                z = depth;
            }

            public Vector3 At(float a) => center + V(x * Mathf.Sin(a), 0, z * Mathf.Cos(a));
        }

        static Section S(float y, float w, float d, float z = 0, float x = 0) => new Section(y, w, d, z, x);

        // Build each moving part once. Separate triangle vertices keep the
        // dihedral edges hard and the UVs constant across an entire facet.
        sealed class Carving
        {
            readonly bool woven;
            public Carving(bool woven=false) { this.woven=woven; }
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector2> paint = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            Vector2 color;

            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = points.Count;
                points.Add(a); points.Add(b); points.Add(c);
                paint.Add(color); paint.Add(color); paint.Add(color);
                indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            }

            public void Turn(string hex, int n, Section low, Section high, float glow = 0)
            {
                color = Paint(hex, glow);
                for (int i = 0; i < n; ++i)
                {
                    float a = Mathf.PI * (2 * i - 1) / n, b = a + 2 * Mathf.PI / n;
                    Vector3 p = low.At(a), q = low.At(b), r = high.At(b), s = high.At(a);
                    if (low.x > 0)
                    {
                        Tri(p, q, r);
                        Tri(low.center, q, p);
                    }
                    if (high.x > 0)
                    {
                        Tri(p, r, s);
                        Tri(high.center, s, r);
                    }
                }
            }

            // Axis can point anywhere. Radius zero creates a clean, closed tip.
            public void Rod(string hex, Vector3 from, Vector3 to, float r, float s, int n = 6, float glow = 0)
            {
                color = Paint(hex, glow);
                Quaternion frame = Quaternion.FromToRotation(Vector3.up, to - from);
                for (int i = 0; i < n; ++i)
                {
                    float a = Mathf.PI * (2 * i - 1) / n, b = a + 2 * Mathf.PI / n;
                    Vector3 l = frame * V(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Vector3 h = frame * V(Mathf.Sin(b), 0, Mathf.Cos(b));
                    if (r > 0)
                    {
                        Tri(from + l * r, from + h * r, to + h * s);
                        Tri(from, from + h * r, from + l * r);
                    }
                    if (s > 0)
                    {
                        Tri(from + l * r, to + h * s, to + l * s);
                        Tri(to, to + l * s, to + h * s);
                    }
                }
            }

            // Diamond with a ridge, used for leaves, feathers, inlaid runes and cut stones.
            public void Kite(string hex, Vector3 from, Vector3 to, Vector3 halfWidth, float depth,
                             float widest = .45f, float glow = 0)
            {
                color = Paint(hex, glow);
                Vector3 at = Vector3.Lerp(from, to, widest);
                Vector3 rib = Vector3.Cross(halfWidth, to - from).normalized * depth;
                Vector3 l = at - halfWidth, r = at + halfWidth;
                Tri(from, r, at + rib); Tri(r, to, at + rib); Tri(to, l, at + rib); Tri(l, from, at + rib);
                Tri(from, l, at - rib); Tri(l, to, at - rib); Tri(to, r, at - rib); Tri(r, from, at - rib);
            }

            // Share grid vertices within a panel so the normals flow continuously
            // across fabric. Reverse faces have their own vertices for lighting.
            public void Panel(string hex, int width, int height, System.Func<float,float,Vector3> surface,
                              float glow = 0, bool lined = false)
            {
                Vector2 uv = Paint(hex, glow);
                for (int side = 0; side <= (lined ? 1 : 0); ++side)
                for (int v = 0; v <= height; ++v)
                for (int u = 0; u <= width; ++u)
                {
                    int i = points.Count;
                    points.Add(surface((side == 0 ? u : width-u) / (float)width, v / (float)height));
                    paint.Add(uv);
                    if (u == 0 || v == 0) continue;
                    indices.Add(i - width - 2); indices.Add(i - width - 1); indices.Add(i);
                    indices.Add(i - width - 2); indices.Add(i); indices.Add(i - 1);
                }
            }

            public Mesh Bake(string label, Vector3 pivot, bool drape = false)
            {
                for (int i = 0; i < points.Count; ++i) points[i] -= pivot;
                var mesh = new Mesh { name = label };
                mesh.SetVertices(points);
                mesh.SetUVs(0, paint);
                if (woven)
                {
                    // Use rest coordinates, so the cloth grain follows the skin.
                    var thread=new Vector2[points.Count];
                    for (int i=0;i<points.Count;i++)
                    {
                        var p=points[i];
                        thread[i]=new Vector2(p.x+p.z*.62f,p.y+p.z*.38f)*.63f;
                    }
                    mesh.SetUVs(1,thread);
                }
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                if (drape)
                {
                    // Three co-located pivots at the shoulders. A continuous
                    // blend from clasp to hem keeps the embroidery on the cloth.
                    var weights = new BoneWeight[points.Count];
                    for (int i = 0; i < weights.Length; ++i)
                    {
                        float t = Mathf.Clamp01(-points[i].y / 1.72f);
                        weights[i] = new BoneWeight {
                            boneIndex0 = 0, weight0 = (1-t)*(1-t),
                            boneIndex1 = 1, weight1 = 2*t*(1-t),
                            boneIndex2 = 2, weight2 = t*t
                        };
                    }
                    mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity };
                    mesh.boneWeights = weights;
                }
                mesh.UploadMeshData(!drape);
                return mesh;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Look
    {
        static Material limestone, mist;
        static Mesh prism;
        static Mesh halo;
        static readonly Dictionary<(string,float),Material> lights=new();
        public static GameObject Glow(Transform anchor,Vector3 point,string hex,float radius,bool flame=false)
        {
            if (!halo)
            {
                halo=new Mesh {
                    name="Glow",
                    vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(-.5f,.5f),new Vector3(.5f,.5f),new Vector3(.5f,-.5f)},
                    triangles=new[]{0,1,2,0,2,3},
                    bounds=new Bounds(Vector3.zero,Vector3.one*6)
                };
                halo.UploadMeshData(true);
            }
            var key=(hex,radius);
            if (!lights.TryGetValue(key,out var mat) || !mat)
            {
                mat=new Material(Resources.Load<Shader>("Sunfall/Halo")) { name=flame?"Firelight":"Starlight" };
                ColorUtility.TryParseHtmlString("#"+hex,out var color);
                mat.SetColor("_Color",color);
                mat.SetFloat("_Radius",radius);
                mat.SetFloat("_Flame",flame?1:0);
                lights[key]=mat;
            }
            var light=Stage.Node(mat.name,anchor,point);
            light.gameObject.AddComponent<MeshFilter>().sharedMesh=halo;
            var mesh=light.gameObject.AddComponent<MeshRenderer>();
            mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.sharedMaterial=mat;
            return light.gameObject;
        }
        public static Mesh Prism
        {
            get
            {
                if (prism) return prism;
                const int sides=6;
                var points=new Vector3[sides*6];
                var indices=new int[points.Length];
                for(int i=0;i<sides;i++)
                {
                    int k=i*6;
                    Vector3 Side(int n) => Quaternion.Euler(0,360f*n/sides,0)*Vector3.forward*.5f;
                    points[k]=points[k+4]=Side(i);
                    points[k+1]=points[k+3]=Side(i+1);
                    points[k+2]=Vector3.up*.5f;
                    points[k+5]=Vector3.down*.5f;
                }
                for (int i=0;i<indices.Length;i++) indices[i]=i;
                prism=new Mesh { name="Sun prism",vertices=points,triangles=indices };
                prism.RecalculateNormals();
                prism.UploadMeshData(true);
                return prism;
            }
        }

        public static Material Limestone
        {
            get
            {
                if (!limestone)
                {
                    limestone=new Material(Resources.Load<Shader>("Sunfall/Ashlar")) { name="Sunlit limestone" };
                    limestone.SetTexture("_BaseMap",Resources.Load<Texture2D>("Sunfall/Travertine"));
                }
                return limestone;
            }
        }

        public static void Sunlight(Camera camera)
        {
            camera.backgroundColor=new Color(.11f,.18f,.2f);
            var sun=RenderSettings.sun;
            sun.transform.rotation=Quaternion.Euler(38,-145,0);
            sun.color=new Color(1,.912f,.792f);
            sun.intensity=1.65f;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.92f;
            RenderSettings.ambientLight=new Color(.62f,.68f,.78f);
        }

        public static Transform Ravine(Transform parent)
        {
            if (!mist)
            {
                var image=Resources.Load<Texture2D>("Sunfall/Ravine");
                mist=new Material(Mat("FFFFFF",.8f)) { name="The valley below" };
                mist.SetColor("_BaseColor",Color.black);
                mist.SetTexture("_EmissionMap",image);
                mist.SetTextureScale("_BaseMap",Vector2.one*6);
            }
            var valley=GameObject.CreatePrimitive(PrimitiveType.Quad);
            valley.name="The valley below";
            valley.GetComponent<Collider>().enabled=false;
            Object.Destroy(valley.GetComponent<Collider>());
            var renderer=valley.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mist;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            valley.transform.SetParent(parent,false);
            valley.transform.localRotation=Quaternion.Euler(90,0,0);
            valley.transform.localScale=Vector3.one*360;
            return valley.transform;
        }

        static readonly Dictionary<(string,float),Material> cache = new Dictionary<(string,float),Material>();
        public static Material Mat(string hex, float glow = 0)
        {
            var key = (hex,glow);
            if (cache.TryGetValue(key, out var old) && old) return old;
            var m = new Material(Resources.Load<Material>(glow>0?"Stone":"Plain")) { name = hex };
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            m.SetColor("_BaseColor",c);
            m.SetFloat("_Smoothness",.08f);
            if (glow > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c.linear * glow);
            }
            cache[key] = m;
            return m;
        }
    }
}

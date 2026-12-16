using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall
{
    // The stage owns the GameObject. All instances share one disk and material,
    // with each portal's clock stored independently on its renderer.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class PortalVeil
    {
        static readonly int Phase=Shader.PropertyToID("_Phase");
        static Mesh disk;
        static Material veil;
        readonly MeshRenderer surface;
        readonly MaterialPropertyBlock state=new MaterialPropertyBlock();
        float lastTime=float.NaN;

        internal PortalVeil(Transform parent, Vector3 center, float radius, bool corrupted=false)
        {
            if (!disk) disk=Disk();
            if (!veil) veil=new Material(Resources.Load<Shader>("Sunfall/PortalVeil")) { name="Astral veil" };
            var plane=Stage.Node("Astral veil",parent,center);
            plane.localScale=new Vector3(radius,radius,1);
            plane.gameObject.AddComponent<MeshFilter>().sharedMesh=disk;
            surface=plane.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial=veil;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.receiveShadows=false;
            surface.lightProbeUsage=LightProbeUsage.Off;
            surface.reflectionProbeUsage=ReflectionProbeUsage.Off;
            state.SetFloat("_Corruption",corrupted ? 1 : 0);
            Pose(0);
        }

        internal void Pose(float time)
        {
            if (lastTime==time) return;
            lastTime=time;
            state.SetFloat(Phase,time);
            surface.SetPropertyBlock(state);
        }

        static Mesh Disk()
        {
            // Leave room for the shader's feathered edge outside the unit circle.
            const int sides=80;
            var points=new Vector3[sides+1];
            var triangles=new int[sides*3];
            for (int i=0;i<sides;i++)
            {
                float a=i*(2*Mathf.PI/sides);
                points[i+1]=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*1.025f;
                triangles[i*3+1]=1+(i+1)%sides;
                triangles[i*3+2]=1+i;
            }
            var mesh=new Mesh { name="Portal disk", vertices=points, triangles=triangles };
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

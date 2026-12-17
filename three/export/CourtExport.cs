#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace Starfall
{
    // Editor-only bridge. Write one room, its original meshes and skin weights,
    // and compact per-joint samples. The browser does all skinning and shading.
    public partial class CourtExport
    {
        [Serializable] class Geometry
        {
            public string name;
            public int count, indices, position, normal, uv, uv2, color, joints=-1, weights=-1, index;
        }
        [Serializable] class Surface
        {
            public int mesh, first, bones;
            public bool shadow;
            public string name, shader, material, texture, normal, metal;
            public float[] matrix;
        }
        [Serializable] class Clip
        {
            public string name;
            public int first, count;
            public float length;
        }
        [Serializable] class Body
        {
            public List<Surface> parts=new();
            public List<Clip> clips=new();
            public int channels;
            public float stride,walkStride;
            public string key;
        }
        [Serializable] class SceneData
        {
            public List<Geometry> meshes=new();
            public List<Surface> room=new();
            public Body mage=new(), lion=new();
            public List<Body> library=new();
        }
        readonly SceneData data=new();
        readonly Dictionary<Mesh,int> lookup=new();
        BinaryWriter packed;
        int Offset => checked((int)packed.BaseStream.Position);
        void Vec(Vector3 p) { packed.Write(p.x); packed.Write(p.y); packed.Write(-p.z); }
        void Vec(Vector2 p) { packed.Write(p.x); packed.Write(p.y); }
        // Reflect local and world Z. Matrix storage is column major in both engines.
        static float[] Convert(Matrix4x4 m)
        {
            var a=new float[16];
            for(int i=0;i<16;i++) a[i]=m[i]*((i/4==2)^(i%4==2)?-1:1);
            return a;
        }
        void Matrix(Matrix4x4 m) { foreach(var v in Convert(m)) packed.Write(v); }
        int GeometryId(Mesh mesh,bool skin)
        {
            if (lookup.TryGetValue(mesh,out int id)) return id;
            var g=new Geometry {name=mesh.name,count=mesh.vertexCount};
            g.position=Offset;
            foreach (var p in mesh.vertices) Vec(p);
            if (Offset-g.position!=g.count*12) throw new Exception("Unreadable mesh "+mesh.name);
            g.normal=Offset;
            foreach (var n in mesh.normals) Vec(n);
            g.uv=mesh.uv.Length==0 ? -1 : Offset;
            foreach (var uv in mesh.uv) Vec(uv);
            g.uv2=mesh.uv2.Length==0 ? -1 : Offset;
            foreach (var uv in mesh.uv2) Vec(uv);
            g.color=mesh.colors.Length==0 ? -1 : Offset;
            foreach (var c in mesh.colors)
            { packed.Write(c.r); packed.Write(c.g); packed.Write(c.b); packed.Write(c.a); }
            if (skin)
            {
                var weights=mesh.boneWeights;
                if (weights.Length!=g.count) throw new Exception("Invalid skin "+mesh.name);
                g.joints=Offset;
                foreach (var b in weights)
                { packed.Write((byte)b.boneIndex0); packed.Write((byte)b.boneIndex1); packed.Write((byte)b.boneIndex2); packed.Write((byte)b.boneIndex3); }
                g.weights=Offset;
                foreach (var b in weights)
                { packed.Write(b.weight0); packed.Write(b.weight1); packed.Write(b.weight2); packed.Write(b.weight3); }
            }
            var triangles=mesh.triangles;
            g.index=Offset;
            g.indices=triangles.Length;
            for (int i=0;i<triangles.Length;i+=3)
            { packed.Write(triangles[i]); packed.Write(triangles[i+2]); packed.Write(triangles[i+1]); }
            id=data.meshes.Count;
            data.meshes.Add(g);
            lookup.Add(mesh,id);
            return id;
        }
        static string PathFor(Material mat,string property)
        {
            var tex=mat.HasProperty(property)?mat.GetTexture(property):null;
            return tex?AssetDatabase.GetAssetPath(tex):"";
        }
        Surface SurfaceFor(Renderer r)
        {
            var skin=r as SkinnedMeshRenderer;
            var mesh=skin?skin.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
            var mat=r.sharedMaterial;
            return new Surface {
                name=r.name,mesh=GeometryId(mesh,skin),shader=mat.shader.name,material=mat.name,
                texture=PathFor(mat,"_BaseMap"),normal=PathFor(mat,"_BumpMap"),metal=PathFor(mat,"_MetallicGlossMap"),
                matrix=Convert(r.transform.localToWorldMatrix),shadow=r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off
            };
        }
        static bool Solid(Renderer r) => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)
            && r.sharedMaterial && r.sharedMaterial.shader!=Resources.Load<Shader>("Sunfall/Halo");

        void ExportBody(Transform actor,Body body,bool mage,Hero hero=null,int enemy=-1)
        {
            var rig=actor.GetComponent<ArtRig>();
            var channels=new List<Func<Matrix4x4>>();
            foreach(var renderer in actor.GetComponentsInChildren<Renderer>().Where(Solid))
            {
                var part=SurfaceFor(renderer);
                body.parts.Add(part);
                part.first=channels.Count;
                if(renderer is SkinnedMeshRenderer skin)
                {
                    var bind=skin.sharedMesh.bindposes;
                    var bones=skin.bones;
                    part.bones=bones.Length;
                    for(int i=0;i<bones.Length;i++)
                    {
                        var joint=bones[i];
                        var basis=bind[i];
                        channels.Add(()=>joint.localToWorldMatrix*basis);
                    }
                }
                else channels.Add(()=>renderer.transform.localToWorldMatrix);
            }
            var marker=hero!=null ? rig.orb ?? rig.bow ?? rig.right : mage?rig.orb:rig.flare.transform;
            channels.Add(()=>marker.localToWorldMatrix);
            body.channels=channels.Count;
            void Sample(string name,float seconds,Action<float,float,float> play)
            {
                int n=Max(10,CeilToInt(seconds*30));
                var clip=new Clip{name=name,length=seconds,first=Offset,count=n+1};
                for(int f=0;f<=n;f++)
                {
                    float t=f/(float)n;
                    play(t,t*seconds,f==0?0:seconds/n);
                    foreach(var channel in channels) Matrix(channel());
                }
                body.clips.Add(clip);
            }
            if(hero!=null || enemy>=0)
            {
                SampleGameClips(rig,body,hero,enemy,Sample);
                return;
            }
            if (mage)
            {
                void Frame(float time,float dt,float speed=0,float bolt=0,float nova=0,float dash=0)=>
                    rig.mage.Play(rig.mageClips,time,dt,Vector3.forward*speed,dash,bolt,nova,0);
                Sample("idle",4.3f,(a,t,d)=>Frame(t,d));
                Sample("bolt",.265f,(a,t,d)=>Frame(t,d,bolt:1-a));
                Sample("nova",.52f,(a,t,d)=>Frame(t,d,nova:1-a));
                Sample("dash",.19f,(a,t,d)=>Frame(t,d,dash:1-a));
                // Stabilize the run blend and capture a complete cycle, including cloak and staff.
                for(int i=0;i<18;i++) Frame(i/60f,1/60f,Trial.Speed);
                Sample("run",6.375f*Mage.Height/TripoMotion.ReferenceHeight/Trial.Speed,(a,t,d)=>Frame(t,d,Trial.Speed));
            }
            else
            {
                Sample("idle",3.8f,(a,t,d)=>rig.guardian.Play(t,d,0,0,1,0,0));
                Sample("warn",.72f,(a,t,d)=>rig.guardian.Play(t,d,0,a,1,0,0));
                Sample("leap",.31f,(a,t,d)=>rig.guardian.Play(t+.72f,d,0,0,a,0,0));
                Sample("run",2.65f*4*.14f/3.7f,(a,t,d)=>rig.guardian.Play(t,d,1,0,1,0,d*3.7f));
            }
        }
        public static void Run()
        {
            var path=Environment.GetEnvironmentVariable("COURT_OUTPUT")??"Builds/ThreeSource";
            Directory.CreateDirectory(path);
            using var writer=new BinaryWriter(File.Create(Path.Combine(path,"court.bin")));
            new CourtExport {packed=writer}.Write(path);
        }
        void Write(string path)
        {
            QualitySettings.SetQualityLevel(1,true);
            var catalog=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
            var trial=new Trial(catalog,Dungeon.Generate(catalog,42),Hero.Mage);
            const int index=21;
            var room=Object.Instantiate(Resources.Load<Chamber>("Rooms/"+trial.map.rooms[index].id));
            room.transform.position=Vector3.zero;
            room.Build(trial,index);
            foreach (var r in room.GetComponentsInChildren<Renderer>().Where(Solid)) data.room.Add(SurfaceFor(r));
            ExportBody(Art.Create("mage",null),data.mage,true);
            ExportBody(Expansion.Spawn(new Trial.Foe{model=1},null),data.lion,false);
            foreach (string key in new[]{"_BaseMap","_EmissionMap"})
                File.WriteAllBytes(Path.Combine(path,key+".png"),((Texture2D)Art.Palette.GetTexture(key)).EncodeToPNG());
            File.WriteAllText(Path.Combine(path,"scene.json"),JsonUtility.ToJson(data,true));
            Debug.Log($"STARFALL EXPORTED {data.room.Count} surfaces, {data.meshes.Count} meshes, {Offset} bytes");
        }
    }
}
#endif

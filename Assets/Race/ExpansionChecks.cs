#if UNITY_EDITOR || STARFALL_QA
using System;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Starfall
{
    public static class ExpansionChecks
    {
        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException("Expansion check failed: "+detail);
        }

        public static void Run()
        {
            var root=new GameObject("Court model tests");
            var mesh=new Mesh();
            try
            {
                for (int i=1;i<=44;i++)
                {
                    Transform instance=i<=10 ? Expansion.Spawn(new Trial.Foe { model=i,
                        ranged=i is 4 or 7 or 8 or 9 },root.transform) :
                        Expansion.Place(i,root.transform,Vector3.zero,0,1);
                    var part=instance.GetComponentInChildren<Renderer>();
                    var mat=part.sharedMaterial;
                    Require(mat && mat.GetTexture("_BaseMap") && mat.GetTexture("_BumpMap") &&
                        mat.GetTexture("_MetallicGlossMap") && mat.IsKeywordEnabled("_NORMALMAP") &&
                        mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP") &&
                        (!Application.isPlaying || mat.shader.isSupported && mat.passCount>0),"PBR "+i);
                    if (i<=10) CheckActor(instance,i,mesh);
                    else Require(part.GetComponent<MeshFilter>().sharedMesh.vertexCount>1000 &&
                        Mathf.Abs(part.bounds.size.magnitude-1)<.85f && Mathf.Abs(part.bounds.min.y)<.04f,"prop "+i);
                    instance.gameObject.SetActive(false);
                }
                Debug.Log("STARFALL EXPANSION PASS: 44 rendered assets, 10 animated rigs, 7 procedural");
            }
            finally
            {
                if (Application.isPlaying) { Object.Destroy(root); Object.Destroy(mesh); }
                else { Object.DestroyImmediate(root); Object.DestroyImmediate(mesh); }
            }
        }

        static void CheckActor(Transform actor,int id,Mesh mesh)
        {
            var rig=actor.GetComponent<ArtRig>();
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones=skin.bones;
            Require(rig.guardian!=null && rig.flare && bones.Length>=7 && bones.All(b=>b) &&
                bones.Length==skin.sharedMesh.bindposeCount,"skin "+id);
            Require((rig.guardian is CourtMotion)==(id is 2 or 3 or 7),"clip binding "+id);
            var mat=skin.sharedMaterial;
            int frame=0;
            Vector3[] Sample(float run,float cast,float hurt=0,bool paused=false)
            {
                if (!paused) frame++;
                Art.Animate(actor,frame/30f,run,cast,hurt);
                Require(actor.localPosition==Vector3.zero && actor.localRotation==Quaternion.identity &&
                    rig.flare.activeSelf==(cast>0) && (skin.sharedMaterial!=mat)==(hurt>.48f),"events "+id);
                return bones.Select(b=>b.position).ToArray();
            }
            float Delta(Vector3[] a,Vector3[] b) => a.Zip(b,Vector3.Distance).Max();
            void Bounds(string phase)
            {
                skin.BakeMesh(mesh,useScale:true);
                var bounds=new Bounds(skin.transform.position,Vector3.zero);
                bool first=true;
                foreach (var v in mesh.vertices)
                {
                    var p=skin.transform.TransformPoint(v);
                    if (first) { bounds.center=p; first=false; }
                    bounds.Encapsulate(p);
                }
                Debug.Log($"STARFALL POSE {id} {phase} {bounds}");
                Require(float.IsFinite(bounds.size.sqrMagnitude) && bounds.size.magnitude<7 &&
                    bounds.size.y>.45f && bounds.min.y>-.45f && bounds.min.y<1,"bounds "+id+" "+phase+" "+bounds);
            }

            var rest=Sample(0,0);
            Bounds("idle");
            for (int f=0;f<15;f++) Sample(0,0);
            float idle=Delta(rest,Sample(0,0));
            float moving=0;
            var previous=rest;
            for (int f=0;f<26;f++)
            {
                var next=Sample(1,0);
                if (f>6) moving=Mathf.Max(moving,Delta(previous,next));
                previous=next;
            }
            Bounds("travel");
            float action=0;
            for (int f=1;f<=21;f++) action=Mathf.Max(action,Delta(rest,Sample(0,f/21f)));
            Bounds("contact");
            var peak=Sample(0,1);
            float drift=Delta(peak,Sample(0,1,paused:true));
            Require(idle>.0001f && moving>.0001f && action>.035f && drift<.001f,
                $"motion {id} idle {idle} moving {moving} attack {action} pause drift {drift}");
            Sample(0,0);
            Require(rig.released==rig.lastPhase,"release "+id);
            for (int f=0;f<15;f++) Sample(0,0);
            var neutral=Sample(0,0);
            Require(Delta(neutral,Sample(0,0,1,true))>.001f,"hit pose "+id);
            Sample(0,0);
        }
    }
}
#endif

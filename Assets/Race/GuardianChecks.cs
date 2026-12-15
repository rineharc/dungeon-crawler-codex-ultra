#if UNITY_EDITOR || STARFALL_QA
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Starfall
{
    // Exercise the same live rigs in Workshop.Checks and the rendered QA build.
    public static class GuardianChecks
    {
        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException("Guardian check failed: "+detail);
        }

        public static void Run()
        {
            var root=new GameObject("Guardian QA");
            try
            {
                var melee=CheckGuardian("melee",1,root.transform);
                var ranged=CheckGuardian("ranged",5,root.transform);
                Require(ranged.x>melee.x,"ranged wingspan");
                Debug.Log($"STARFALL GUARDIAN RIG PASS: Sentinel {melee:F2}, Warden {ranged:F2}");
            }
            finally
            {
                root.SetActive(false);
                if (Application.isPlaying) Object.Destroy(root);
                else Object.DestroyImmediate(root);
            }
        }

        static Mesh MeshOf(Renderer part) => part is SkinnedMeshRenderer skin
            ? skin.sharedMesh : part.GetComponent<MeshFilter>().sharedMesh;

        static void VerifyBindings(ArtRig actor)
        {
            if (actor.kind=="melee")
            {
                var animator=actor.GetComponentInChildren<Animator>();
                var skin=actor.renderers[0] as SkinnedMeshRenderer;
                Require(animator && !animator.enabled && animator.avatar && animator.avatar.isValid &&
                    animator.isHuman,"Sentinel Humanoid");
                Require(skin && skin.bones.Length==67 && skin.sharedMesh.bindposeCount==67 &&
                    Array.TrueForAll(skin.bones,b=>b),"Sentinel skin");
                Require(actor.footL==animator.GetBoneTransform(HumanBodyBones.LeftFoot) &&
                    actor.footR==animator.GetBoneTransform(HumanBodyBones.RightFoot) &&
                    actor.left==animator.GetBoneTransform(HumanBodyBones.LeftHand) &&
                    actor.right==animator.GetBoneTransform(HumanBodyBones.RightHand),"Sentinel limbs");
                Require(actor.flare.transform.parent==actor.left,"Sentinel warning placement");
                return;
            }
            Require(actor.chest && actor.chest.Find("Frame") &&
                actor.chest.Find("Orbit")==actor.mantle && actor.chest.Find("Ruby")==actor.head &&
                actor.chest.Find("WingL")==actor.left && actor.chest.Find("WingR")==actor.right,
                "Warden assembly");
            Require(actor.flare.transform.parent==actor.head,"Warden warning placement");
        }

        static Vector3 StandingSize(ArtRig actor)
        {
            if (actor.renderers[0] is not SkinnedMeshRenderer body)
            {
                var bounds=actor.renderers[0].bounds;
                foreach (var part in actor.renderers) bounds.Encapsulate(part.bounds);
                return bounds.size;
            }

            // The imported bounds contain every pose. Compare the standing
            // Sentinel with the Warden's wings using the actual deformed mesh.
            var mesh=new Mesh();
            try
            {
                body.BakeMesh(mesh,useScale:true);
                var min=Vector3.positiveInfinity;
                var max=Vector3.negativeInfinity;
                foreach (var point in mesh.vertices)
                {
                    var p=body.transform.TransformPoint(point);
                    Require(float.IsFinite(p.sqrMagnitude),"invalid Sentinel vertex");
                    min=Vector3.Min(min,p);
                    max=Vector3.Max(max,p);
                }
                Require(Mathf.Abs(min.y-actor.transform.position.y)<.2f,"Sentinel ground contact");
                return max-min;
            }
            finally
            {
                if (Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
            }
        }

        static Vector3 CheckGuardian(string kind,int count,Transform root)
        {
            bool ranged=kind=="ranged";
            var actor=Art.Create(kind,root).GetComponent<ArtRig>();
            var idle=Art.Create(kind,root).GetComponent<ArtRig>();
            Require(actor && idle && actor!=idle && actor.kind==kind && actor.renderers.Length==count &&
                idle.renderers.Length==count && actor.flare && idle.flare,kind+" rig");
            VerifyBindings(actor);
            for (int i=0;i<count;i++)
            {
                var part=actor.renderers[i];
                var mesh=MeshOf(part);
                Require(mesh && mesh.vertexCount>0 && mesh==MeshOf(idle.renderers[i]),kind+" shared mesh");
                var mat=part.sharedMaterial;
                Require(mat && mat.GetTexture("_BaseMap") && mat.GetTexture("_BumpMap") &&
                    mat.GetTexture("_MetallicGlossMap"),kind+" surface maps");
                if (!ranged)
                    Require(mat.GetTexture("_EmissionMap") && mat.IsKeywordEnabled("_EMISSION") &&
                        (mat.globalIlluminationFlags & MaterialGlobalIlluminationFlags.RealtimeDirectEmission)!=0,
                        "Sentinel amber inlays");
            }

            // Compare the live limbs, not the skinned renderer transform.
            // The Warden's dial retains its extra travel after charging.
            int frame=0;
            float Pose(float run=0,float cast=0,float hurt=0)
            {
                float time=++frame/30f;
                Art.Animate(actor.transform,time,run,cast,hurt);
                Art.Animate(idle.transform,time,0,0,0);
                Require(actor.transform.localPosition==Vector3.zero && actor.transform.localRotation==Quaternion.identity,
                    kind+" root drift");
                Require(actor.flare.activeSelf==(cast>0) && !idle.flare.activeSelf,kind+" warning flare");
                for (int i=0;i<count;i++)
                {
                    var part=actor.renderers[i];
                    var mat=part.sharedMaterial;
                    Require(mat && mat.shader && !mat.shader.name.Contains("InternalErrorShader") &&
                        (!Application.isPlaying || mat.shader.isSupported && mat.passCount>0),kind+" shader");
                    Require((mat!=idle.renderers[i].sharedMaterial)==(hurt>.48f),kind+" damage flash and restore");
                    var matrix=part.transform.localToWorldMatrix;
                    for (int j=0;j<16;j++) Require(float.IsFinite(matrix[j]),kind+" transform");
                }
                return Mathf.Max(Quaternion.Angle(actor.left.rotation,idle.left.rotation),
                    Quaternion.Angle(actor.right.rotation,idle.right.rotation));
            }

            Pose();
            var size=StandingSize(actor);
            Require(float.IsFinite(size.sqrMagnitude) && size.x<5 && size.z>0 && size.z<4 &&
                (ranged ? size.x>2.4f && size.y>1.2f && size.y<4 : size.y>2.25f && size.y<3.3f),
                kind+" idle bounds "+size);

            float stride=0,windup=0,step=0;
            for (int i=0;i<60;i++)
            {
                stride=Mathf.Max(stride,Pose(run:1));
                if (!ranged) step=Mathf.Max(step,Mathf.Abs(actor.footL.position.z-actor.footR.position.z));
            }
            Require(stride>3 && (ranged || step>.35f),kind+" travel");
            for (int i=0;i<15;i++) Pose();
            int frames=Mathf.CeilToInt(new Trial.Foe { ranged=ranged }.Delay*30);
            for (int i=1;i<=frames;i++) windup=Mathf.Max(windup,Pose(cast:i/(float)frames));
            Require(windup>8,kind+" windup");
            var hand=actor.left.position;
            var spin=actor.mantle ? actor.mantle.localRotation : Quaternion.identity;
            Art.Animate(actor.transform,frame/30f,0,1,0);
            Require(Vector3.Distance(hand,actor.left.position)<.0001f &&
                (!ranged || Quaternion.Angle(spin,actor.mantle.localRotation)<.1f),kind+" paused pose");

            float DialLead() => Quaternion.Angle(actor.mantle.localRotation,idle.mantle.localRotation);
            float lead=ranged ? DialLead() : 0;
            Pose();
            Require(!actor.winding && actor.released==actor.lastPhase &&
                Mathf.Approximately(actor.lastPhase,frame/30f),kind+" release at "+actor.released+" on frame "+frame);
            for (int i=0;i<15;i++) Pose();
            Require(Pose()<1,kind+" recovery");
            if (ranged) Require(lead>15 && Mathf.Abs(lead-DialLead())<.1f,"dial recovery speed");
            Pose(hurt:1);
            Pose();
            return size;
        }
    }

#if STARFALL_QA
    public sealed partial class StarfallGame
    {
        // Stage the two First Light enemies in the gate aisle. The player
        // stays outside detection range. Trial.Step handles the windups,
        // attack releases and projectile motion on its normal game clock.
        System.Collections.IEnumerator GuardianMotionCapture()
        {
            System.IO.Directory.CreateDirectory("captures/guardian-motion");
            selectedHero=Hero.Mage;
            ApplyQuality(false);
            Begin(Dungeon.Tutorial(catalog),Mode.Lesson);
            while (busy) yield return null;
            Go(Page.Playing);
            artCapture=true;
            var guard=trial.foes.Find(e=>!e.ranged);
            var dial=trial.foes.Find(e=>e.ranged);
            Require(guard!=null && dial!=null,"guardian cast");
            trial.used[Array.FindIndex(trial.map.markers,m=>m.kind=="upgrade")]=true;
            // Hide floor guides only in this standalone close-up. Warning
            // flares on the actors remain visible throughout the shot.
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                if (r.name is "Telegraph" or "Compass") r.enabled=false;

            const int fps=30;
            int punches=0, shots=0;
            var gate=trial.gates[0];
            for (int frame=0; frame<8*fps; frame++)
            {
                // Two advances at the guardians' gameplay speeds. The
                // hovering Warden starts each move before the Sentinel.
                int March(int start,int length) => Mathf.Clamp(frame-start,0,length);
                float steps=(March(30,27)+March(134,18))*3.7f/fps;
                float glide=(March(22,40)+March(124,32))*1.8f/fps;
                guard.pos=gate-new Vector2(1.68f,2.85f+steps);
                dial.pos=gate+new Vector2(1.31f,-3.85f-glide);
                float turn=Mathf.Sin(2*Mathf.PI*frame/(8*fps));
                guard.facing=new Vector2(.28f-.12f*turn,-1).normalized;
                dial.facing=new Vector2(-.32f+.11f*turn,-1).normalized;
                trial.player=(guard.pos+dial.pos)*.5f-Vector2.up*17;
                if (frame==69 || frame==185) guard.wind=guard.Delay;
                if (frame==90 || frame==171) dial.wind=dial.Delay;
                bool winding=guard.wind>0, charging=dial.wind>0;
                trial.Step(1f/fps,(frame+1)*1000/fps,default);
                if (winding && guard.wind<=0) punches++;
                if (charging && dial.wind<=0)
                {
                    Require(trial.shots.Exists(s=>s.hostile),"Warden projectile");
                    shots++;
                }
                guard.running=frame>30 && frame<=57 || frame>134 && frame<=152;
                dial.running=frame>22 && frame<=62 || frame>124 && frame<=156;
                stage.Update(1f/fps);

                float arc=Mathf.Sin(Mathf.PI*frame/(8*fps-1));
                float yaw=-8+16*arc*arc;
                float travel=Mathf.SmoothStep(0,2.865f,(frame-18)/48f)+Mathf.SmoothStep(0,2.07f,(frame-120)/40f);
                var focus=Stage.At(gate-new Vector2(.09f,3.35f+travel),1.46f);
                view.orthographicSize=2.07f+.15f*arc;
                view.transform.rotation=Quaternion.Euler(17+4*arc,yaw,0);
                view.transform.position=focus-view.transform.forward*34;
                yield return Snap($"guardian-motion/{frame:D4}");
            }
            Require(punches==2 && shots==2 && guard.wind<=0 && dial.wind<=0,"guardian sequence");
            Debug.Log("STARFALL GUARDIAN CAPTURE PASS: 240 frames at 30 fps");
            Application.Quit();
        }
    }
#endif
}
#endif

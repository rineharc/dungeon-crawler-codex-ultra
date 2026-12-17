using System.Collections.Generic;
using UnityEngine;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    // No autonomous Update. All actors use the same simulation clock, including
    // when paused. Keep the actor root free for navigation, aiming and dashes.
    public sealed class ArtRig : MonoBehaviour
    {
        internal string kind;
        internal Transform chest, head, mantle, left, right, footL, footR;
        internal Renderer[] renderers;
        internal Material[] restMaterials;
        internal Warrior warriorClips;
        internal WarriorMotion warrior;
        internal Mage mageClips;
        internal MageMotion mage;
        internal Archer archerClips;
        internal ArcherMotion archer;
        internal Transform staff, orb, mid, hem, bow, draw, quiver;
        internal IGuardianMotion guardian;
        internal float lastPhase, running, lastWalked;
        internal bool flashed, winding;
        internal float flashThreshold=.48f;
        internal float released = -1;
        internal GameObject flare;

        internal void BindHumanoid(Animator avatar, Vector4 color)
        {
            chest=avatar.GetBoneTransform(B.Chest);
            head=avatar.GetBoneTransform(B.Head);
            left=avatar.GetBoneTransform(B.LeftHand);
            right=avatar.GetBoneTransform(B.RightHand);
            footL=avatar.GetBoneTransform(B.LeftFoot);
            footR=avatar.GetBoneTransform(B.RightFoot);
            // The court is backlit. Lift the imported albedo in the game
            // without changing the shared material or the hand-held props.
            var fill=new MaterialPropertyBlock();
            fill.SetVector("_BaseColor",color);
            avatar.GetComponentInChildren<SkinnedMeshRenderer>().SetPropertyBlock(fill);
        }

        internal void BindGuardian(IGuardianMotion motion, Transform anchor, Vector3 offset, float radius)
        {
            guardian=motion;
            CaptureMaterials();
            // The warning has its own additive material and stays out of hit flashes.
            flare=Look.Glow(anchor,offset,"FF5122",radius);
            flare.SetActive(false);
        }

        internal void CaptureMaterials()
        {
            renderers=GetComponentsInChildren<Renderer>();
            restMaterials=new Material[renderers.Length];
            for (int i=0; i<renderers.Length; i++) restMaterials[i]=renderers[i].sharedMaterial;
        }
    }

    public static partial class Art
    {
        readonly struct Piece
        {
            public readonly Mesh mesh;
            public readonly Vector3 pivot;
            public Piece(Carving part, string name, Vector3 origin, bool drape = false)
            {
                mesh = part.Bake(name, origin, drape);
                pivot = origin;
            }

            public Transform Drape(ArtRig rig, Material shared)
            {
                var cape = new GameObject(mesh.name).transform;
                cape.SetParent(rig.chest,false);
                rig.mid = new GameObject("Sway").transform;
                rig.hem = new GameObject("Billow").transform;
                rig.mid.SetParent(cape,false);
                rig.hem.SetParent(cape,false);
                var silk = cape.gameObject.AddComponent<SkinnedMeshRenderer>();
                silk.sharedMesh = mesh;
                silk.sharedMaterial = shared;
                silk.bones = new[] { cape, rig.mid, rig.hem };
                silk.rootBone = cape;
                silk.quality = SkinQuality.Bone4;
                silk.localBounds = new Bounds(V(0,-.92f,-.44f), V(2.5f,3,3.6f));
                return cape;
            }

            public Transform Attach(Transform parent, Vector3 offset, Material shared)
            {
                var child = new GameObject(mesh.name);
                child.transform.SetParent(parent, false);
                child.transform.localPosition = pivot - offset;
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial = shared;
                return child.transform;
            }
        }

        static readonly Dictionary<string, Piece[]> Library = new Dictionary<string, Piece[]>();

        public static Transform Create(string kind, Transform parent)
        {
            if (kind=="mage") return Mage.Spawn(parent);
            if (kind=="warrior") return Warrior.Spawn(parent);
            if (kind=="archer") return Archer.Spawn(parent);
            if (kind=="melee") return Sentinel.Spawn(parent);
            if (kind=="ranged") return Warden.Spawn(parent);

            if (!Library.TryGetValue(kind, out var model) || !model[0].mesh)
            {
                model=new[] { new Piece(Prop(kind),kind,Vector3.zero) };
                Library[kind]=model;
            }
            return model[0].Attach(parent,Vector3.zero,Relief);
        }

        public static void Animate(Transform model, float phase, float run, float cast, float hurt, float power=0,
            Vector3 velocity=default, float dash=0, float distance=-1, float leap=-1)
        {
            if (!model.TryGetComponent(out ArtRig rig)) return;
            run = Mathf.Clamp01(run);
            cast = Mathf.Clamp01(cast);
            hurt = Mathf.Clamp01(hurt);
            bool flash = hurt > rig.flashThreshold;
            if (rig.flashed != flash)
            {
                var tint = flash ? Look.Mat("FFE0B8", 1) : null;
                for (int i=0; i<rig.renderers.Length; i++)
                    rig.renderers[i].sharedMaterial = flash ? tint : rig.restMaterials[i];
                rig.flashed = flash;
            }

            float dt=Mathf.Max(0,phase-rig.lastPhase);
            rig.lastPhase=phase;
            if (rig.guardian!=null) AnimateGuardian(rig,phase,dt,run,cast,hurt,distance,leap);
            else if (rig.mage!=null) rig.mage.Play(rig.mageClips,phase,dt,velocity,dash,cast,power,hurt);
            else if (rig.archer!=null) rig.archer.Play(rig.archerClips,phase,dt,velocity,dash,cast,power,hurt);
            else rig.warrior.Play(rig.warriorClips,phase,dt,velocity,dash,cast,power,hurt);
        }
    }
}

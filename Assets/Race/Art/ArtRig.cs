using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    // No autonomous Update. All actors use the same simulation clock, including
    // when paused. Keep the actor root free for navigation, aiming and dashes.
    public sealed class ArtRig : MonoBehaviour
    {
        internal string kind;
        internal Transform chest, head, mantle, left, right, footL, footR;
        internal Vector3 chestHome, leftHome, rightHome;
        internal Renderer[] renderers;
        internal Material[] restMaterials;
        internal Warrior warriorClips;
        internal WarriorMotion warrior;
        internal Transform skirt, staff, orb, mid, hem, bow, ponytail;
        internal float lastPhase, gait, running;
        internal bool flashed, winding;
        internal float released = -1;
        internal GameObject flare;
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
                cape.localPosition = pivot - rig.chestHome;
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
            if (kind=="warrior") return Warrior.Spawn(parent);
            if (!Library.TryGetValue(kind, out Piece[] model) || !model[0].mesh)
            {
                model = kind switch {
                    "mage" => Eclipse(), "archer" => Archer(),
                    "melee" => Sentinel(), "ranged" => Warden(),
                    _ => new[] { new Piece(Prop(kind), kind, Vector3.zero) }
                };
                Library[kind] = model;
            }

            if (model.Length == 1) return model[0].Attach(parent, Vector3.zero, Relief);
            Material shared = Weave;

            var actor = new GameObject(kind);
            actor.transform.SetParent(parent, false);
            var rig = actor.AddComponent<ArtRig>();
            rig.kind = kind;
            rig.chest = model[0].Attach(actor.transform, Vector3.zero, shared);
            rig.chestHome = model[0].pivot;
            rig.head = model[1].Attach(rig.chest, rig.chestHome, shared);
            rig.mantle = kind is "mage" or "archer" ? model[2].Drape(rig,shared)
                : model[2].Attach(rig.chest, rig.chestHome, shared);
            if (kind=="archer") PrepareArcher(rig,model,shared);
            else
            {
                rig.left = model[3].Attach(rig.chest, rig.chestHome, shared);
                rig.right = model[4].Attach(rig.chest, rig.chestHome, shared);
            }
            if (model.Length > 5)
            {
                rig.footL = model[5].Attach(actor.transform, Vector3.zero, shared);
                rig.footR = model[6].Attach(actor.transform, Vector3.zero, shared);
                rig.leftHome = model[5].pivot;
                rig.rightHome = model[6].pivot;
            }
            if (kind == "mage")
            {
                rig.skirt = model[7].Attach(rig.chest,rig.chestHome,shared);
                rig.staff = model[8].Attach(rig.left,model[3].pivot,shared);
                rig.orb = model[9].Attach(rig.staff,model[8].pivot,shared);
            }
            rig.renderers = actor.GetComponentsInChildren<Renderer>();
            // Flares have their own additive material and stay out of damage flashes.
            if (kind == "ranged")
                rig.flare = Look.Glow(rig.head, Vector3.zero, Fire, 1.16f);
            if (kind == "melee")
                rig.flare = Look.Glow(rig.head, V(0,.212f,.28f), Fire, .72f);
            if (rig.flare) rig.flare.SetActive(false);
            return actor.transform;
        }

        static void Stride(Transform boot, Vector3 rest, float swing, float lift)
        {
            boot.localPosition = rest + V(0, Mathf.Max(0, lift) * .14f, swing * .19f);
            boot.localRotation = Quaternion.Euler(17 * swing, 0, 0);
        }

        public static void Animate(Transform model, float phase, float run, float cast, float hurt, float power=0,
            Vector3 velocity=default, float dash=0)
        {
            if (!model.TryGetComponent(out ArtRig rig)) return;
            run = Mathf.Clamp01(run);
            cast = Mathf.Clamp01(cast);
            hurt = Mathf.Clamp01(hurt);
            bool flash = hurt > .48f;
            if (rig.flashed != flash)
            {
                var tint = flash ? Look.Mat("FFE0B8", 1) : Weave;
                for (int i=0; i<rig.renderers.Length; i++)
                    rig.renderers[i].sharedMaterial = !flash && rig.restMaterials!=null ? rig.restMaterials[i] : tint;
                rig.flashed = flash;
            }

            if (rig.kind == "mage") AnimateEclipse(rig,phase,run,cast,hurt, power);
            else if (rig.warrior!=null)
            {
                float dt=Mathf.Max(0,phase-rig.lastPhase);
                rig.lastPhase=phase;
                rig.warrior.Play(rig.warriorClips,phase,dt,velocity,dash,cast,power,hurt);
            }
            else if (rig.kind == "archer") AnimateArcher(rig,phase,run,cast,hurt,power);
            else AnimateGuardian(rig,phase,run,cast,hurt);
        }
    }
}

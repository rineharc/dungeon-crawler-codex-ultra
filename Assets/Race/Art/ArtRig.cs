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
        internal Transform skirt, staff, orb, mid, hem;
        internal float lastPhase, gait, running;
        internal bool flashed;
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
            if (!Library.TryGetValue(kind, out Piece[] model) || !model[0].mesh)
            {
                model = kind == "mage" || kind == "melee" || kind == "ranged"
                        ? Character(kind) : new[] { new Piece(Prop(kind), kind, Vector3.zero) };
                Library[kind] = model;
            }

            if (model.Length == 1) return model[0].Attach(parent, Vector3.zero, Relief);
            Material shared = kind=="mage" ? Weave : Palette;

            var actor = new GameObject(kind);
            actor.transform.SetParent(parent, false);
            var rig = actor.AddComponent<ArtRig>();
            rig.kind = kind;
            rig.chest = model[0].Attach(actor.transform, Vector3.zero, shared);
            rig.chestHome = model[0].pivot;
            rig.head = model[1].Attach(rig.chest, rig.chestHome, shared);
            rig.mantle = kind == "mage" ? model[2].Drape(rig,shared) : model[2].Attach(rig.chest, rig.chestHome, shared);
            rig.left = model[3].Attach(rig.chest, rig.chestHome, shared);
            rig.right = model[4].Attach(rig.chest, rig.chestHome, shared);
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
            return actor.transform;
        }

        static void Stride(Transform boot, Vector3 rest, float swing, float lift)
        {
            boot.localPosition = rest + V(0, Mathf.Max(0, lift) * .14f, swing * .19f);
            boot.localRotation = Quaternion.Euler(17 * swing, 0, 0);
        }

        public static void Animate(Transform model, float phase, float run, float cast, float hurt)
        {
            if (!model.TryGetComponent(out ArtRig rig)) return;
            run = Mathf.Clamp01(run);
            cast = Mathf.Clamp01(cast);
            hurt = Mathf.Clamp01(hurt);
            bool flash = hurt > .48f;
            if (rig.flashed != flash)
            {
                var tint = flash ? Look.Mat("FFE0B8", 1) : rig.kind=="mage" ? Weave : Palette;
                foreach (Renderer part in rig.renderers) part.sharedMaterial = tint;
                rig.flashed = flash;
            }

            if (rig.kind == "mage")
            {
                AnimateEclipse(rig,phase,run,cast,hurt);
                return;
            }

            float breath = Mathf.Sin(phase * 3.7f), ripple = Mathf.Sin(phase * 5.5f + .4f);
            if (rig.kind == "ranged")
            {
                // Sun warden floats in a lazy figure eight, then raises both
                // pinions and draws itself up to telegraph a cast.
                rig.chest.localPosition = rig.chestHome + V(.04f * ripple, .11f * breath + cast * .15f, -.07f * hurt);
                rig.chest.localRotation = Quaternion.Euler(9 * run - 18 * hurt, 3 * ripple, 4 * breath);
                rig.head.localRotation = Quaternion.Euler(-6 * run, 4 * breath, 0);
                rig.mantle.localRotation = Quaternion.Euler(0, 0, phase * 31f + cast * 45);
                float fan = 12 * ripple + cast * 36;
                rig.left.localRotation = Quaternion.Euler(-10 * run, -8 * breath, -fan);
                rig.right.localRotation = Quaternion.Euler(-10 * run, 8 * breath, fan);
                return;
            }

            float gait = phase * 10;
            float swing = Mathf.Sin(gait) * run, lift = Mathf.Cos(gait) * run;
            float lean = run * 11 - hurt * 16 - cast * 17;
            float bob = .021f * breath + Mathf.Abs(lift) * .085f - hurt * .055f;
            rig.chest.localPosition = rig.chestHome + V(.025f * swing, bob, -.04f * hurt);
            rig.chest.localRotation = Quaternion.Euler(lean, -8 * swing - 11 * cast, 3 * swing);
            rig.head.localRotation = Quaternion.Euler(-lean * .58f + 2 * breath, 7 * swing + 10 * cast, 2 * ripple);
            rig.mantle.localRotation = Quaternion.Euler(6 * ripple + run * 26, 6 * swing, 3 * breath);

            rig.left.localRotation = Quaternion.Euler(27 * swing - 75 * cast, 0, -7 - 15 * cast);
            rig.right.localRotation = Quaternion.Euler(-27 * swing - 109 * cast, 0, 7 + 12 * cast);
            Stride(rig.footL, rig.leftHome, swing, lift);
            Stride(rig.footR, rig.rightHome, -swing, -lift);
        }
    }
}

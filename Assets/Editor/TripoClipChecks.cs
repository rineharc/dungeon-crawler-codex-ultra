using System;
using UnityEngine;

internal static class TripoClipChecks
{
    // Sample imported tracks on the actual skeleton to catch stale bone paths.
    internal static void Verify(string label, Animator rig, AnimationClip clip, string name)
    {
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(label + " clip check failed: " + message);
        }
        Check(clip && clip.legacy && clip.name == name && clip.length > 0, name + " binding");
        var hand = rig.GetBoneTransform(name == "box_01" ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var foot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
        var hips = rig.GetBoneTransform(HumanBodyBones.Hips);
        clip.SampleAnimation(rig.gameObject, 0);
        var startHand = hand.position;
        var startFoot = foot.position;
        float reach = 0, stride = 0;
        int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
        // Zero-based frames where stray finger weights pulled the Mage's skirt
        // farthest from the legs in each original take.
        int peak = name switch { "walk" => 60, "run" => 23, "cast" => 116, _ => -1 };
        if (label == "Mage") Check(frames >= peak, name + " missing skin sample");
        for (int i = 1; i <= frames; i++)
        {
            clip.SampleAnimation(rig.gameObject, clip.length * i / frames);
            if (label == "Mage" && i == peak) VerifyMageSkin(rig, name, i);
            Check(hips.position.y > .5f && hips.position.y < 2.1f, name + " hip scale");
            reach = Mathf.Max(reach, Vector3.Distance(hand.position, startHand));
            stride = Mathf.Max(stride, Vector3.Distance(foot.position, startFoot));
        }
        if (name == "walk" || name == "run")
            Check(stride > .3f && Vector3.Distance(foot.position, startFoot) < .02f, name + " loop");
        else Check(reach > (name == "idle" ? .01f : .15f), "static " + name);
        Debug.Log($"STARFALL {label} {name}: {frames} frames, hand travel {reach:F3}, foot travel {stride:F3}");
    }

    static void VerifyMageSkin(Animator rig, string clip, int frame)
    {
        var body = Array.Find(rig.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.bones.Length == 67);
        if (!body) throw new InvalidOperationException("Mage clip check failed: missing body skin");
        var baked = new Mesh();
        try
        {
            body.BakeMesh(baked, useScale: true);
            var points = baked.vertices;
            var indices = baked.triangles;
            if (indices.Length == 0) throw new InvalidOperationException("Mage clip check failed: empty skin");
            for (int i = 0; i < points.Length; i++) points[i] = body.transform.TransformPoint(points[i]);

            // The repaired mesh stays below 6.5% of standing height. The
            // original run stretched one short edge to almost 30%.
            const float limit = Starfall.Mage.Height * .10f;
            for (int i = 0; i < indices.Length; i++)
            {
                int a = indices[i], b = indices[i % 3 == 2 ? i - 2 : i + 1];
                float length = Vector3.Distance(points[a], points[b]);
                if (!(length < limit))
                    throw new InvalidOperationException($"Mage clip check failed: {clip} frame {frame}, " +
                        $"skin edge {a}-{b} length {length:F3}, limit {limit:F3}");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(baked); }
    }
}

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
        for (int i = 1; i <= frames; i++)
        {
            clip.SampleAnimation(rig.gameObject, clip.length * i / frames);
            Check(hips.position.y > .5f && hips.position.y < 2.1f, name + " hip scale");
            reach = Mathf.Max(reach, Vector3.Distance(hand.position, startHand));
            stride = Mathf.Max(stride, Vector3.Distance(foot.position, startFoot));
        }
        if (name == "walk" || name == "run")
            Check(stride > .3f && Vector3.Distance(foot.position, startFoot) < .02f, name + " loop");
        else Check(reach > (name == "idle" ? .01f : .15f), "static " + name);
        Debug.Log($"STARFALL {label} {name}: {frames} frames, hand travel {reach:F3}, foot travel {stride:F3}");
    }
}

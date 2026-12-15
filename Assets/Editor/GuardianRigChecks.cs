using System;
using Starfall;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class GuardianRigChecks
{
    [MenuItem("Starfall/Test guardian rigs")]
    public static void Run()
    {
        var source = Resources.Load<Sentinel>("Sunfall/Sentinel");
        var warden = Resources.Load<Warden>("Sunfall/Warden");
        if (!source || !source.prefab || !warden || !warden.prefab)
            throw new InvalidOperationException("Missing Sentinel or Warden prefab");
        var sample = new GameObject("Guardian import checks");
        try
        {
            var guard = Art.Create("melee", sample.transform);
            var rig = guard.GetComponentInChildren<Animator>();
            var skin = guard.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!rig || !skin || skin.sharedMesh != source.prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh)
                throw new InvalidOperationException("Sentinel skin does not match its prefab");
            TripoClipChecks.Verify("Sentinel", rig, source.idle, "idle");
            TripoClipChecks.Verify("Sentinel", rig, source.walk, "walk");
            TripoClipChecks.Verify("Sentinel", rig, source.attack, "box_01");

            var dial = Art.Create("ranged", sample.transform);
            var pieces = dial.GetComponentsInChildren<MeshFilter>();
            foreach (var name in new[] { "Frame", "Orbit", "Ruby", "WingL", "WingR" })
            {
                var part = Array.Find(pieces, mesh => mesh.name == name);
                var expected = warden.prefab.transform.Find(name);
                if (!part || !part.sharedMesh || !expected || part.sharedMesh != expected.GetComponent<MeshFilter>().sharedMesh)
                    throw new InvalidOperationException("Warden mesh does not match prefab " + name);
            }
        }
        finally { Object.DestroyImmediate(sample); }

        GuardianChecks.Run();
    }
}

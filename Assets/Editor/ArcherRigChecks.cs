using System;
using Starfall;
using UnityEditor;
using UnityEngine;

public static class ArcherRigChecks
{
    [MenuItem("Starfall/Test Archer rig")]
    public static void Run()
    {
        var source = Resources.Load<Archer>("Sunfall/Archer");
        if (!source) throw new InvalidOperationException("Missing Archer resource");
        new RangedRigChecks(Hero.Archer).Run(source.prefab, source.idle, source.walk, source.run, source.shoot, "shoot");
    }

    internal static Transform VerifyBow(Animator rig, Transform bow)
    {
        var draw = bow.Find("Draw");
        var cord = bow.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!draw || !cord || !cord.sharedMesh || cord.sharedMesh.bindposeCount != 2 ||
            cord.bones.Length != 2 || cord.bones[0] != bow || cord.bones[1] != draw)
            throw new InvalidOperationException("Archer bowstring skin is not attached to the draw point");
        var weights = cord.sharedMesh.boneWeights;
        if (!Array.Exists(weights, w => w.boneIndex0 == 0 && w.weight0 > .9f) ||
            !Array.Exists(weights, w => w.boneIndex0 == 1 && w.weight0 > .9f))
            throw new InvalidOperationException("Bowstring must have both fixed and moving vertices");
        if (!rig.GetBoneTransform(HumanBodyBones.Chest).Find("Sunfall quiver"))
            throw new InvalidOperationException("Archer quiver missing from the chest");
        return draw;
    }
}

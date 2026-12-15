using System;
using Starfall;
using UnityEditor;
using UnityEngine;

public static class MageRigChecks
{
    [MenuItem("Starfall/Test Mage rig")]
    public static void Run()
    {
        var source = Resources.Load<Mage>("Sunfall/Mage");
        if (!source) throw new InvalidOperationException("Missing Mage resource");
        new RangedRigChecks(Hero.Mage).Run(source.prefab, source.idle, source.walk, source.run, source.cast, "cast");
    }
}

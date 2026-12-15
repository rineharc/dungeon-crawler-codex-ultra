using System;
using System.Linq;
using Starfall;
using UnityEngine;
using Object = UnityEngine.Object;

// The two ranged loadouts layer independent primary and skill poses over
// locomotion. Check the shared contract on each hero's own runtime prefab.
internal sealed class RangedRigChecks
{
    readonly Hero hero;

    internal RangedRigChecks(Hero hero) => this.hero = hero;

    void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(hero.name + " rig check failed: " + detail);
    }

    internal void Run(GameObject prefab, AnimationClip idle, AnimationClip walk, AnimationClip run,
        AnimationClip attack, string attackName)
    {
        Check(prefab, "missing runtime prefab");
        var group = new GameObject(hero.name + " action checks");
        try
        {
            var player = Art.Create(hero.model, group.transform);
            var rig = player.GetComponentInChildren<Animator>();
            Check(rig && rig.avatar && rig.avatar.isValid && rig.isHuman && !rig.enabled, "Humanoid avatar");
            var body = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(body && body.sharedMesh, "missing prefab skin");
            var skin = player.GetComponentsInChildren<SkinnedMeshRenderer>()
                .SingleOrDefault(s => s.sharedMesh == body.sharedMesh);
            Check(skin && skin.bones.Length == 67 && skin.bones.Length == skin.sharedMesh.bindposeCount &&
                skin.bones.All(b => b),
                "playable skin bindings");
            var material = skin.sharedMaterial;
            Check(material && material.mainTexture && material.GetTexture("_BumpMap") &&
                material.GetTexture("_MetallicGlossMap"), "missing body textures");

            TripoClipChecks.Verify(hero.name, rig, idle, "idle");
            TripoClipChecks.Verify(hero.name, rig, walk, "walk");
            TripoClipChecks.Verify(hero.name, rig, run, "run");
            TripoClipChecks.Verify(hero.name, rig, attack, attackName);
            VerifyActions(player, rig);
            Art.Animate(player, 10, 0, 0, 1);
            Check(skin.sharedMaterial != material, "missing hit flash");
            Art.Animate(player, 10, 0, 0, 0);
            Check(skin.sharedMaterial == material, "body material lost after flash");
            Debug.Log($"STARFALL {hero.name.ToUpperInvariant()} RIG PASS: {skin.bones.Length} bones, four clips, actions, pause and hit flash");
        }
        finally { Object.DestroyImmediate(group); }
    }

    // A second instance takes the same steps without attacking. Both pairs of
    // feet should stay in sync even as the hands move separately.
    void VerifyActions(Transform player, Animator rig)
    {
        var baseline = Art.Create(hero.model, player.parent);
        var control = baseline.GetComponentInChildren<Animator>();
        var origin = new Vector3(5, 0, -3);
        var facing = Quaternion.Euler(0, 52, 0);
        player.SetPositionAndRotation(origin, facing);
        baseline.SetPositionAndRotation(origin, facing);
        var right = rig.GetBoneTransform(HumanBodyBones.RightHand);
        var left = rig.GetBoneTransform(HumanBodyBones.LeftHand);
        var footL = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
        var footR = rig.GetBoneTransform(HumanBodyBones.RightFoot);
        bool archer = hero == Hero.Archer;
        var gear = left.Find(archer ? "The gilded bough" : "Gilt crescent");
        Check(gear, "missing left-hand equipment");
        var draw = archer ? ArcherRigChecks.VerifyBow(rig, gear) : null;
        var fingers = archer ? rig.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate) : null;
        if (archer) Check(fingers, "missing draw hand joint");
        if (!archer) Check(gear.Find("Moonstone"), "staff attachment");
        var grip = gear.localPosition;
        var gripRotation = gear.localRotation;
        var heelL = Vector3.zero;
        var heelR = Vector3.zero;
        float Gap(Transform limb, HumanBodyBones key) =>
            Vector3.Distance(limb.position, control.GetBoneTransform(key).position);

        const float dt = 1f / 60;
        float time = 0;
        foreach (float speed in new[] { 0f, .34f, 1f })
        {
            float attack = 0, skill = 0, riseL = 0, riseR = 0;
            float shotDraw = 0, volleyDraw = 0;
            var relaxed = draw ? draw.localPosition : Vector3.zero;
            var velocity = Vector3.forward * (Trial.Speed * speed);
            for (int i = 0; i < 180; i++)
            {
                time += dt;
                // Let the Archer reach full draw before overlapping the attacks.
                int overlap = archer ? 106 : 97;
                int shot = i >= overlap ? overlap : 30;
                float cast = i < shot ? 0 : Mathf.Max(0, 1 - (i - shot) * dt / hero.interval);
                float power = i < 90 ? 0 : Mathf.Max(0, 1 - (i - 90) * dt / hero.duration);
                Art.Animate(baseline, time, speed, 0, 0, velocity: velocity);
                Art.Animate(player, time, speed, cast, 0, power, velocity);
                Check(player.position == origin && player.rotation == facing, "root drift");
                Check(gear.localPosition == grip && gear.localRotation == gripRotation, "unstable grip");
                if (!archer) Check(Vector3.Dot(gear.up, Vector3.up) > .6f, "inverted staff");
                if (cast > 0 && power <= 0) attack = Mathf.Max(attack, Gap(right, HumanBodyBones.RightHand));
                if (power > 0 && cast <= 0) skill = Mathf.Max(skill, Gap(left, HumanBodyBones.LeftHand));
                if (draw && Vector3.Distance(draw.position, fingers.position) < .01f)
                {
                    float pull = Vector3.Distance(draw.localPosition, relaxed);
                    if (cast > 0 && power <= 0) shotDraw = Mathf.Max(shotDraw, pull);
                    if (power > 0 && cast <= 0) volleyDraw = Mathf.Max(volleyDraw, pull);
                }
                if (speed == 0)
                {
                    if (i == 0) { heelL = footL.position; heelR = footR.position; }
                    const float tolerance = .002f;
                    Check(Vector3.Distance(footL.position, heelL) < tolerance &&
                        Vector3.Distance(footR.position, heelR) < tolerance, "standing feet slid");
                }
                else
                {
                    Check(Gap(footL, HumanBodyBones.LeftFoot) < .001f &&
                        Gap(footR, HumanBodyBones.RightFoot) < .001f, "casting interrupted stride");
                    riseL = Mathf.Max(riseL, footL.position.y - footR.position.y);
                    riseR = Mathf.Max(riseR, footR.position.y - footL.position.y);
                }
                if (i == 37)
                {
                    var pose = right.position;
                    Art.Animate(player, time, speed, cast, 0, power, velocity);
                    Check(Vector3.Distance(pose, right.position) < .0001f, "paused " + hero.attack + " moved");
                }
            }
            Debug.Log($"STARFALL {hero.name} speed {speed:F2}: {hero.attack} {attack:F3}, {hero.skill} {skill:F3}, foot lift {riseL:F3}/{riseR:F3}");
            Check(attack > .1f && skill > .1f, "missing ability movement");
            if (archer)
            {
                Debug.Log($"STARFALL Archer string draw: Quickshot {shotDraw:F3}, Volley {volleyDraw:F3}");
                Check(shotDraw > .05f && volleyDraw > .05f, "string did not follow the draw hand");
                Check(Vector3.Distance(draw.localPosition, relaxed) < .01f, "bowstring failed to recover");
            }
            if (speed > 0) Check(Mathf.Min(riseL, riseR) > .06f, "missing footfall");
        }
    }
}

using System;
using System.Linq;
using Starfall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Exercise the imported model in isolation, without entering a run or changing the prefab.
public static class WarriorRigChecks
{
    const string Folder = "Assets/Characters/CinderVigil/";
    public const string StudyScene = Folder + "WarriorStudy.unity";

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Warrior rig check failed: " + message);
    }

    [MenuItem("Starfall/Test Warrior rig")]
    public static void Run()
    {
        AnimationClip[] clips;
        var scene = EditorSceneManager.OpenPreviewScene(StudyScene);
        try
        {
            var study = scene.GetRootGameObjects().Select(o => o.GetComponent<WarriorStudy>()).Single(s => s);
            Check(study.front && study.side && study.front != study.side && study.GetComponent<Camera>(), "study views");
            Check(study.front.GetComponentInChildren<Animator>() && study.side.GetComponentInChildren<Animator>(), "study actors");
            clips = new[] { study.idle, study.walk, study.run, study.slash };
            Check(study.useTripo && clips.All(c => c && c.legacy && c.length > 0), "Tripo track bindings");
            Check(clips.Select(c => c.name).SequenceEqual(new[] { "idle", "walk", "run", "slash" }), "clip order");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Warrior.prefab");
        Check(prefab, "missing prefab");
        var playable = Resources.Load<Warrior>("Sunfall/Warrior");
        Check(playable && playable.prefab == prefab &&
            clips.SequenceEqual(new[] { playable.idle, playable.walk, playable.run, playable.slash }),
            "game and study must share the same rig and motion tracks");
        VerifyGameplay();
        var model = Object.Instantiate(prefab);
        var baked = new Mesh();
        try
        {
            var animator = model.GetComponentInChildren<Animator>();
            Check(animator && animator.avatar && animator.avatar.isValid && animator.avatar.isHuman, "Humanoid avatar");
            animator.Rebind();
            animator.enabled = false;
            var skin = model.GetComponentsInChildren<SkinnedMeshRenderer>()
                .OrderByDescending(s => s.sharedMesh.vertexCount).First();
            Check(skin.sharedMaterial && skin.sharedMaterial.mainTexture, "body material");
            Check(skin.sharedMaterial.GetTexture("_BumpMap") && skin.sharedMaterial.GetTexture("_MetallicGlossMap"), "surface maps");
            Check(skin.bones.Length == skin.sharedMesh.bindposeCount && skin.bones.All(b => b), "skin bindings");
            Transform Bone(HumanBodyBones key)
            {
                var bone = animator.GetBoneTransform(key);
                Check(bone, "missing " + key);
                return bone;
            }
            Bone(HumanBodyBones.LeftHand);
            Bone(HumanBodyBones.RightHand);
            Bone(HumanBodyBones.Head);
            var hips = Bone(HumanBodyBones.Hips);
            Vector3[] Sample()
            {
                skin.BakeMesh(baked);
                var points = baked.vertices;
                for (var i = 0; i < points.Length; i++)
                {
                    points[i] = skin.transform.TransformPoint(points[i]);
                    Check(float.IsFinite(points[i].sqrMagnitude), "invalid vertex");
                }
                return points;
            }
            var rest = Sample();
            float height = rest.Max(p => p.y) - rest.Min(p => p.y);
            Check(Mathf.Abs(height - WarriorStudy.Height) < .02f, "unexpected model scale");
            foreach (bool left in new[] { true, false })
            {
                var upper = Bone(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var knee = Bone(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var foot = Bone(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var planted = Bone(left ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                Check(upper.IsChildOf(hips) && knee.IsChildOf(upper) && foot.IsChildOf(knee), "leg hierarchy");
                Check(upper.position.y > knee.position.y && knee.position.y > foot.position.y, "leg proportions");
                Vector3 origin = foot.position;
                Vector3 fixedFoot = planted.position;
                var rotation = knee.localRotation;
                knee.Rotate(model.transform.right, 50, Space.World);
                Vector3 displacement = foot.position - origin;
                Check(displacement.magnitude > height * .08f, "knee motion");
                var bent = Sample();
                int moved = 0, still = 0, crossed = 0;
                for (int i = 0; i < rest.Length; i++)
                {
                    var delta = bent[i] - rest[i];
                    if (Vector3.Distance(rest[i], origin) < height * .09f && (delta - displacement).magnitude < height * .1f)
                        moved++;
                    if (Vector3.Distance(rest[i], fixedFoot) < height * .09f)
                    {
                        still++;
                        if (delta.magnitude > height * .005f) crossed++;
                    }
                }
                Check(moved > 20 && still > 20 && crossed == 0, "independent boot deformation on " + knee.name);
                knee.localRotation = rotation;
                Debug.Log($"STARFALL {knee.name}: {moved} boot vertices followed, {still} stayed planted");
            }
            animator.enabled = true;
            var motion = new WarriorMotion(model.transform, animator, WarriorStudy.Height);
            VerifyMotion(model.transform, animator, skin, baked, rest, motion);
            VerifyTripo(motion, animator, clips);
            Debug.Log($"STARFALL WARRIOR RIG PASS: {skin.bones.Length} bones and {rest.Length} vertices");
        }
        finally
        {
            Object.DestroyImmediate(baked);
            Object.DestroyImmediate(model);
        }
    }

    // Count the actual touchdowns and flight time of each gait. Ankle
    // height alone cannot distinguish a toe roll from a floating boot.
    sealed class Contacts
    {
        int frames, airborne, leftLandings, rightLandings;
        bool wasLeft, wasRight;

        public void Record(float left, float right)
        {
            bool l = left < .012f, r = right < .012f;
            if (!l && !r) airborne++;
            if (frames > 0 && l && !wasLeft) leftLandings++;
            if (frames > 0 && r && !wasRight) rightLandings++;
            frames++;
            wasLeft = l;
            wasRight = r;
        }

        public void Verify(bool running)
        {
            float flight = airborne / (float)frames;
            string gait = running ? "run" : "walk";
            Debug.Log($"STARFALL Warrior {gait}: landings {leftLandings}/{rightLandings}, flight {flight:P0}");
            Check(leftLandings >= 2 && rightLandings >= 2 && Math.Abs(leftLandings - rightLandings) <= 1,
                "uneven " + gait);
            Check(running ? flight > .15f && flight < .55f : flight < .05f, gait + " support");
        }
    }

    // Compare two synchronized players. Only one uses abilities, so foot
    // divergence reveals accidental replacement of the locomotion tracks.
    static void VerifyGameplay()
    {
        var group = new GameObject("Warrior action checks");
        try
        {
            var player = Art.Create(Hero.Warrior.model, group.transform);
            var baseline = Art.Create(Hero.Warrior.model, group.transform);
            var actor = player.GetComponentInChildren<Animator>();
            var other = baseline.GetComponentInChildren<Animator>();
            Transform Limb(Animator rig, HumanBodyBones bone) => rig.GetBoneTransform(bone);
            var hand = Limb(actor, HumanBodyBones.RightHand);
            var offhand = Limb(actor, HumanBodyBones.LeftHand);
            var left = Limb(actor, HumanBodyBones.LeftFoot);
            var right = Limb(actor, HumanBodyBones.RightFoot);
            var shield = actor.transform.parent.Find("Left grip");
            var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(shield && hand.Find("Right grip") && skin && skin.bones.Length == 67, "equipped gameplay rig");
            float swing = 0, block = 0, time = 0;
            foreach (var axis in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                float span = 0;
                var velocity = axis * Trial.Speed;
                for (int i = 0; i < 75; i++)
                {
                    time += 1f / 60;
                    float cast = Mathf.Clamp01(1 - (i % 30) / (60 * Hero.Warrior.interval));
                    Art.Animate(baseline, time, 1, 0, 0, velocity: velocity);
                    Art.Animate(player, time, 1, cast, 0, .5f, velocity);
                    Check(Vector3.Distance(left.position, Limb(other, HumanBodyBones.LeftFoot).position) < .001f &&
                        Vector3.Distance(right.position, Limb(other, HumanBodyBones.RightFoot).position) < .001f,
                        "Cleave or Aegis interrupted a step");
                    Check(Vector3.Distance(offhand.position, shield.position) < .12f, "detached shield");
                    swing = Mathf.Max(swing, hand.position.y - Limb(other, HumanBodyBones.RightHand).position.y);
                    block = Mathf.Max(block, offhand.position.y - Limb(other, HumanBodyBones.LeftHand).position.y);
                    if (i > 12) span = Mathf.Max(span, Mathf.Abs(Vector3.Dot(left.position - right.position, axis)));
                }
                Check(span > .5f, "missing stride along " + axis);
            }
            Check(swing > .5f && block > .15f, "missing upper body actions");
            Art.Animate(player, time, 1, 0, 0, velocity: Vector3.left);
            var pause = hand.position;
            Art.Animate(player, time, 1, 0, 0, velocity: Vector3.left);
            Check(Vector3.Distance(pause, hand.position) < .0001f && player.position == Vector3.zero,
                "gameplay pose drift while paused");
            Debug.Log("STARFALL WARRIOR GAMEPLAY PASS: four directions, simultaneous Cleave and Aegis, pause");
            VerifyStanding(player, left, right, time);
        }
        finally { Object.DestroyImmediate(group); }
    }

    // Measure in the player's frame so a world-space offset cannot pass as a step.
    static void VerifyStanding(Transform player, Transform left, Transform right, float time)
    {
        var origin = new Vector3(5, 0, -3);
        var facing = Quaternion.Euler(0, 72, 0);
        player.SetPositionAndRotation(origin, facing);
        Vector3 Foot(Transform ankle) => player.InverseTransformPoint(ankle.position);
        void Pose(float cast)
        {
            Art.Animate(player, time, 0, cast, 0);
            Check(player.position == origin && player.rotation == facing, "stationary root drift");
        }

        // Let the previous run settle, then watch a complete idle cycle.
        const float dt = 1f / 60;
        for (int i = 0; i < 30; i++) { time += dt; Pose(0); }
        var startL = Foot(left);
        var startR = Foot(right);
        var stance = startR - startL;
        Check(stance.x > .40f && stance.x < .78f && Mathf.Abs(stance.z) > .16f,
            $"idle stance too narrow or square {stance}");
        for (int i = 0; i < 90; i++)
        {
            time += .1f;
            Pose(0);
            Check(Vector3.Distance(Foot(left), startL) < .04f && Vector3.Distance(Foot(right), startR) < .04f,
                "sliding boots during idle");
        }

        var peakL = Vector3.zero;
        var peakR = Vector3.zero;
        float driftL = 0, driftR = 0;
        int frames = Mathf.CeilToInt(Hero.Warrior.interval / dt);
        for (int i = 0; i <= frames; i++)
        {
            time += dt;
            float cast = Mathf.Clamp01(1 - i * dt / Hero.Warrior.interval);
            Pose(cast);
            var l = Foot(left);
            var r = Foot(right);
            peakL = Vector3.Max(peakL, l - startL);
            peakR = Vector3.Max(peakR, r - startR);
            driftL = Mathf.Max(driftL, Vector3.Distance(l, startL));
            driftR = Mathf.Max(driftR, Vector3.Distance(r, startR));
            Pose(cast);
            Check(Vector3.Distance(Foot(left), l) < .0001f && Vector3.Distance(Foot(right), r) < .0001f,
                "stationary Cleave changed while paused");
        }
        var step = peakL.z > peakR.z ? peakL : peakR;
        float support = peakL.z > peakR.z ? driftR : driftL;
        Check(step.z > .14f && step.y > .04f, $"stationary Cleave missed its step {step}");
        Check(support < .055f, $"support boot drifted {support:F3} during Cleave");
        Check(Vector3.Distance(Foot(left), startL) < .04f && Vector3.Distance(Foot(right), startR) < .04f,
            "stationary Cleave failed to recover its stance");
        Debug.Log($"STARFALL WARRIOR STANCE PASS: width {stance.x:F3}, stagger {Mathf.Abs(stance.z):F3}, " +
            $"step {step.z:F3}, lift {step.y:F3}, support drift {support:F3}");
    }

    static void VerifyTripo(WarriorMotion motion, Animator animator, AnimationClip[] clips)
    {
        var root = animator.transform.parent;
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var grip = hand.Find("Right grip");
        var offset = grip.localPosition;
        var start = root.position;
        foreach (var clip in clips)
        {
            bool slash = clip.name == "slash";
            motion.SampleClip(clip, 0, slash);
            var hipStart = hips.position;
            var footStart = left.position;
            var handStart = hand.position;
            float stride = 0, reach = 0, sway = 0;
            int count = Mathf.RoundToInt(clip.length * clip.frameRate);
            for (int i = 1; i <= count; i++)
            {
                motion.SampleClip(clip, clip.length * i / count, slash);
                Check(root.position == start && grip.localPosition == offset, "Tripo root or grip drift");
                Check(hips.position.y > .45f && hips.position.y < 1.35f, "Tripo hip scale in " + clip.name);
                stride = Mathf.Max(stride, Mathf.Abs(left.position.y - right.position.y));
                reach = Mathf.Max(reach, Vector3.Distance(hand.position, handStart));
                sway = Mathf.Max(sway, Vector3.Distance(hips.position, hipStart));
            }
            Debug.Log($"STARFALL Tripo {clip.name}: {count} frames, foot lift {stride:F3}, hand travel {reach:F3}, hip travel {sway:F3}");
            if (!slash)
                Check(Vector3.Distance(left.position, footStart) < .01f &&
                    Vector3.Distance(hand.position, handStart) < .01f, "loop seam in " + clip.name);
            if (clip.name == "walk" || clip.name == "run")
                Check(sway < .3f && stride > (clip.name == "walk" ? .12f : .25f), "stationary " + clip.name);
            else
                Check(reach > (slash ? .3f : .04f), "static " + clip.name);
        }
        motion.ShowGear(false);
        motion.SampleClip(clips[1], .3f);
        var foot = left.position;
        var unarmed = hand.position;
        motion.ShowGear(true);
        motion.SampleClip(clips[1], .3f);
        Check(Vector3.Distance(foot, left.position) < .0001f && Vector3.Distance(unarmed, hand.position) > .02f,
            "equipment correction changed stride or failed to adapt arm");
        motion.Pose(0, .5f, Vector3.zero, 0, 0, 0, 0);
        Check(grip.gameObject.activeSelf && hips.position.y > 1, "local reference after Tripo");
    }

    static void VerifyMotion(Transform root, Animator animator, SkinnedMeshRenderer skin, Mesh baked,
        Vector3[] rest, WarriorMotion motion)
    {
        var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        var shield = root.Find("Left grip");
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var blade = hand.Find("Right grip");
        Check(shield && blade && shield.childCount == 1 && blade.childCount == 1, "grip sockets");
        var grip = blade.localPosition;
        var orientation = blade.localRotation;
        Vector3 Finger(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
        var knuckles = (Finger(HumanBodyBones.RightMiddleProximal) + Finger(HumanBodyBones.RightRingProximal)) / 2;
        Check(Vector3.Distance(blade.position, knuckles) < .04f, "right grip outside palm");
        var walk = new Contacts();
        var run = new Contacts();
        var soles = Enumerable.Range(0, rest.Length).Where(i => rest[i].y < .10f).ToArray();
        var start = root.position;
        const int rate = 30;
        float liftL = 0, liftR = 0, floor = 1, cleave = 0, guard = 0, dash = 0;
        WarriorStudy.Sample(motion, root, false, 0, 0);
        Check(blade.TransformDirection(Vector3.down).y > .4f, "inverted idle carry");
        float idleShield = shield.position.y;
        float idleBlade = blade.position.y;
        float idleHip = animator.GetBoneTransform(HumanBodyBones.Hips).position.y;
        var vertices = new System.Collections.Generic.List<Vector3>(skin.sharedMesh.vertexCount);
        for (int i = 1; i < WarriorStudy.Length * rate; i++)
        {
            float time = i / (float)rate;
            WarriorStudy.Sample(motion, root, false, time, 1f / rate);
            Check(root.position == start, "root drift");
            Check(float.IsFinite((left.position + right.position + shield.position + blade.position).sqrMagnitude),
                "invalid motion at frame " + i);
            Check(Vector3.Distance(grip, blade.localPosition) < .001f &&
                Quaternion.Angle(orientation, blade.localRotation) < .1f, "sliding grip at frame " + i);
            bool walking = time > 2.2f && time < 4.8f;
            bool running = time > 5.6f && time < 8;
            if (walking || running)
            {
                var separation = root.InverseTransformPoint(right.position).x - root.InverseTransformPoint(left.position).x;
                Check(separation > .1f && separation < .26f, "stride width");
            }
            if (walking)
            {
                liftL = Mathf.Max(liftL, left.position.y - right.position.y);
                liftR = Mathf.Max(liftR, right.position.y - left.position.y);
            }
            if (time > 8.9f && time < 9.7f)
                dash = Mathf.Max(dash, idleHip - animator.GetBoneTransform(HumanBodyBones.Hips).position.y);
            if (time > 10.4f && time < 12.6f) cleave = Mathf.Max(cleave, blade.position.y - idleBlade);
            if (time > 13 && time < 14.8f) guard = Mathf.Max(guard, shield.position.y - idleShield);
            if (walking || running || i % 5 == 0)
            {
                skin.BakeMesh(baked);
                baked.GetVertices(vertices);
                var matrix = skin.transform.localToWorldMatrix;
                float lowL = float.PositiveInfinity, lowR = float.PositiveInfinity;
                foreach (int index in soles)
                {
                    float y = matrix.MultiplyPoint3x4(vertices[index]).y;
                    if (rest[index].x < 0) lowL = Mathf.Min(lowL, y);
                    else lowR = Mathf.Min(lowR, y);
                }
                if (walking) walk.Record(lowL, lowR);
                if (running) run.Record(lowL, lowR);
                floor = Mathf.Min(floor, Mathf.Min(lowL, lowR));
            }
        }
        Debug.Log($"STARFALL WARRIOR MOTION: steps {liftL:F3}/{liftR:F3}, lowest {floor:F3}, dash {dash:F3}, Cleave {cleave:F3}, guard {guard:F3}");
        walk.Verify(false);
        run.Verify(true);
        Check(liftL > .08f && liftR > .08f && floor > -.02f && floor < .02f, "foot contact");
        Check(dash > .13f && cleave > .25f && guard > .12f, "ability poses");
    }
}

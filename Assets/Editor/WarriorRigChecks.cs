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
        var scene = EditorSceneManager.OpenPreviewScene(StudyScene);
        try
        {
            var study = scene.GetRootGameObjects().Select(o => o.GetComponent<WarriorStudy>()).Single(s => s);
            Check(study.front && study.side && study.front != study.side && study.GetComponent<Camera>(), "study views");
            Check(study.front.GetComponentInChildren<Animator>() && study.side.GetComponentInChildren<Animator>(), "study actors");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Warrior.prefab");
        Check(prefab, "missing prefab");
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
                Vector3 motion = foot.position - origin;
                Check(motion.magnitude > height * .08f, "knee motion");
                var bent = Sample();
                int moved = 0, still = 0, crossed = 0;
                for (int i = 0; i < rest.Length; i++)
                {
                    var delta = bent[i] - rest[i];
                    if (Vector3.Distance(rest[i], origin) < height * .09f && (delta - motion).magnitude < height * .1f)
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
            VerifyMotion(model.transform, animator, skin, baked, rest);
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

    static void VerifyMotion(Transform root, Animator animator, SkinnedMeshRenderer skin, Mesh baked, Vector3[] rest)
    {
        var motion = new WarriorMotion(root, animator, WarriorStudy.Height);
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

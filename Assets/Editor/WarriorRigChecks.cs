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
            VerifyMotion(model.transform, animator, skin, baked);
            Debug.Log($"STARFALL WARRIOR RIG PASS: {skin.bones.Length} bones and {rest.Length} vertices");
        }
        finally
        {
            Object.DestroyImmediate(baked);
            Object.DestroyImmediate(model);
        }
    }

    static void VerifyMotion(Transform root, Animator animator, SkinnedMeshRenderer skin, Mesh baked)
    {
        var motion = new WarriorMotion(root, animator, WarriorStudy.Height);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        var shield = root.Find("Left grip");
        var blade = root.Find("Right grip");
        Check(shield && blade && shield.childCount == 1 && blade.childCount == 1, "grip sockets");
        var start = root.position;
        const int rate = 30;
        float liftL = 0, liftR = 0, floor = 1, cleave = 0, guard = 0, dash = 0;
        WarriorStudy.Sample(motion, root, false, 0, 0);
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
            if (time > 2.2f && time < 4.8f)
            {
                liftL = Mathf.Max(liftL, left.position.y - right.position.y);
                liftR = Mathf.Max(liftR, right.position.y - left.position.y);
            }
            if (time > 8.9f && time < 9.7f)
                dash = Mathf.Max(dash, idleHip - animator.GetBoneTransform(HumanBodyBones.Hips).position.y);
            if (time > 10.4f && time < 12.6f) cleave = Mathf.Max(cleave, blade.position.y - idleBlade);
            if (time > 13 && time < 14.8f) guard = Mathf.Max(guard, shield.position.y - idleShield);
            if (i % 5 == 0)
            {
                skin.BakeMesh(baked);
                baked.GetVertices(vertices);
                var matrix = skin.transform.localToWorldMatrix;
                foreach (var p in vertices) floor = Mathf.Min(floor, matrix.MultiplyPoint3x4(p).y);
            }
        }
        Debug.Log($"STARFALL WARRIOR MOTION: steps {liftL:F3}/{liftR:F3}, lowest {floor:F3}, dash {dash:F3}, Cleave {cleave:F3}, guard {guard:F3}");
        Check(liftL > .08f && liftR > .08f && floor > -.02f && floor < .02f, "foot contact");
        Check(dash > .13f && cleave > .25f && guard > .12f, "ability poses");
    }
}

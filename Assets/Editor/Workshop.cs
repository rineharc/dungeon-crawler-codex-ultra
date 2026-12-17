using System;
using System.IO;
using System.Linq;
using Starfall;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class Workshop
{
    const string Scene = "Assets/Scenes/Starfall.unity";
    const string Folder = "Assets/Resources/Rooms/";
    static Catalog Catalog => JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);

    [MenuItem("Starfall/Rebuild rooms and scene bindings")]
    public static void Prepare()
    {
        var c = Catalog;
        Dungeon.ValidateCatalog(c);
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Resources","Rooms");
        foreach (var d in c.designs)
        {
            string path = Folder + d.id + ".prefab";
            var root = new GameObject(d.id);
            var chamber = root.AddComponent<Chamber>();
            chamber.designId = d.id;
            chamber.tiles = d.tiles;
            chamber.accent = d.role == "combat" || d.role == "shortcut" ? "DF9369" :
                d.role == "puzzle" ? "F1BC56" : "76CCCD";
            PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
        }
        const string stone = "Assets/Resources/Stone.mat";
        if (!AssetDatabase.LoadAssetAtPath<Material>(stone))
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.enableInstancing = true;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.white);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            AssetDatabase.CreateAsset(mat,stone);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            var plain = new Material(mat) {enableInstancing = false};
            plain.DisableKeyword("_EMISSION");
            plain.SetColor("_EmissionColor", Color.black);
            AssetDatabase.CreateAsset(plain,"Assets/Resources/Plain.mat");
        }

        var scene = EditorSceneManager.OpenScene(Scene);
        var game = Object.FindAnyObjectByType<StarfallGame>();
        if (!game) game = new GameObject("Starfall").AddComponent<StarfallGame>();
        game.view = Camera.main;
        game.view.orthographic = true;
        game.view.orthographicSize = 10.2f;
        game.view.clearFlags = CameraClearFlags.SolidColor;
        game.view.backgroundColor = new Color(.052f,.074f,.16f);
        game.view.farClipPlane = 140;
        game.view.transform.SetPositionAndRotation(new Vector3(0,29,-18),Quaternion.Euler(58,0,0));
        game.controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Resources/Run.inputactions");
        game.catalogSource = Resources.Load<TextAsset>("Catalog");
        var sun = Object.FindAnyObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(48,-35,0);
        sun.color = new Color(1,.9f,.76f);
        sun.intensity = 1.28f;
        sun.shadows = LightShadows.Hard;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.53f,.62f,.8f);
        RenderSettings.skybox = null;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Verify();
    }

    static string HeroFolder(Hero hero) =>
        "Assets/Characters/" + (hero == Hero.Mage ? "Eclipse" : hero == Hero.Warrior ? "CinderVigil" : "Sunfall");

    internal static void CheckHeroMaterial(Hero hero, Material material)
    {
        if (!material || material.shader.name != "Universal Render Pipeline/Lit" ||
            material.GetTexture("_BumpMap") || material.GetTexture("_MetallicGlossMap") ||
            material.IsKeywordEnabled("_NORMALMAP") || material.IsKeywordEnabled("_METALLICSPECGLOSSMAP") ||
            material.GetFloat("_Metallic") != 0 || material.GetFloat("_Smoothness") != .5f)
            throw new Exception(hero.name + " must use a base-color-only Lit body material");

        var map = material.GetTexture("_BaseMap") as Texture2D;
        var path = HeroFolder(hero) + "/BaseColor";
        int size = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget)
            == BuildTargetGroup.Standalone ? 8192 : 2048;
        if (!map || material.mainTexture != map || Path.ChangeExtension(AssetDatabase.GetAssetPath(map), null) != path ||
            map.width != size || map.height != size || map.mipmapCount < 2 || map.mipmapLimitGroup != "HeroBodies")
            throw new Exception($"Expected {size}px hero map in HeroBodies at {path}");
    }

    [MenuItem("Starfall/Verify catalog and scene")]
    public static void Verify()
    {
        foreach (var name in new[]{"Meridian","Heroes","Ravine","Travertine"})
        {
            var image = Resources.Load<Texture2D>("Sunfall/"+name);
            if (!image || image.width < 1024 || image.height < 720)
                throw new Exception("Missing or undersized Sunfall texture "+name);
        }
        foreach (var name in new[]{"Ashlar","Weave","Halo","PortalVeil","Spring","Ability","Defeat","Impact"})
        {
            var shader = Resources.Load<Shader>("Sunfall/"+name);
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new Exception("Missing or invalid Sunfall shader "+name);
        }
        Debug.Log("STARFALL SUNFALL PASS: 4 textures and 8 shaders");
        foreach (var hero in Hero.All)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{HeroFolder(hero)}/{hero.name}.prefab");
            var body = prefab ? prefab.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (!body) throw new Exception("Missing body on " + hero.name + " prefab");
            CheckHeroMaterial(hero, body.sharedMaterial);
        }
        Debug.Log("STARFALL HERO TEXTURES PASS: three matching base colors");
        var c = Catalog;
        Dungeon.ValidateCatalog(c);
        foreach (var d in c.designs)
        {
            var p = AssetDatabase.LoadAssetAtPath<Chamber>(Folder+d.id+".prefab");
            if (!p || p.designId != d.id || !d.tiles.SequenceEqual(p.tiles))
                throw new Exception("Missing or stale prefab " + d.id + ". Rebuild rooms.");
        }
        if (Directory.GetFiles(Folder,"*.prefab").Length!=c.designs.Length) throw new Exception("Orphan prefab");
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Scene);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(Scene,OpenSceneMode.Additive);
        var game = scene.GetRootGameObjects().Select(g=>g.GetComponent<StarfallGame>()).FirstOrDefault(g=>g);
        if (!game || !game.view || !game.controls || !game.catalogSource)
            throw new Exception("Missing scene bindings");
        if (opened) EditorSceneManager.CloseScene(scene,true);
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Resources/Run.inputactions");
        foreach (var key in new[]{"Move","Walk","Aim","Fire","Skill","Dash","Use","Pause","Accept","Back","Retry","Map"})
            if (actions == null || actions.FindAction(key)==null) throw new Exception("Missing input "+key);
        string json = Dungeon.Json(Dungeon.Generate(c,42));
        Debug.Log("STARFALL SEED 42 SHA256 "+Dungeon.Hash(json));
        if (File.Exists("shared/seed-42.json") && json != File.ReadAllText("shared/seed-42.json"))
            throw new Exception("Unity and CLI maps differ");
        if (File.Exists("shared/tutorial.json") && Dungeon.Json(Dungeon.Tutorial(c)) != File.ReadAllText("shared/tutorial.json"))
            throw new Exception("Tutorial changed");
        Debug.Log("STARFALL VERIFIED "+c.designs.Length+" rooms");
    }

    [MenuItem("Starfall/Preview room catalog")]
    public static void Preview()
    {
        var c = Catalog;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var all = new GameObject("Catalog preview (close without saving)");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(all,scene);
        for (int i=0; i<c.designs.Length; i++)
        {
            var d = c.designs[i];
            Transform root = new GameObject(d.id).transform;
            root.SetParent(all.transform,false);
            root.position = new Vector3(31*(i%5),0,-31*(i/5));
            for (int y=0; y<13; y++)
            for (int x=0; x<13; x++)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
                o.transform.SetParent(root,false);
                o.transform.localPosition = new Vector3((x-6)*2,0,(6-y)*2);
                o.transform.localScale = new Vector3(1.95f,d.tiles[y][x]=='#'?2:.15f,1.95f);
            }
            foreach (var spot in d.spots)
            {
                var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                o.name=spot.kind;
                o.transform.SetParent(root,false);
                o.transform.localPosition=new Vector3(2*spot.x,1,2*spot.y);
            }
        }
        Selection.activeGameObject=all;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    [MenuItem("Starfall/Build/Linux")] public static void Linux() => Build(BuildTarget.StandaloneLinux64,"Linux/Starfall.x86_64");
    [MenuItem("Starfall/Build/Windows")] public static void Windows() => Build(BuildTarget.StandaloneWindows64,"Windows/Starfall.exe");
    [MenuItem("Starfall/Build/macOS")] public static void Mac() => Build(BuildTarget.StandaloneOSX,"Mac/Starfall.app");
    [MenuItem("Starfall/Build/Android")] public static void Android() => Build(BuildTarget.Android,"Android/Starfall.apk");
    [MenuItem("Starfall/Build/iOS")] public static void IOS() => Build(BuildTarget.iOS,"iOS");

    public static void Play()
    {
        EditorSceneManager.OpenScene(Scene);
        // Allow startup indexers to finish before Unity reloads the scene.
        EditorApplication.delayCall += ()=>EditorApplication.delayCall += ()=>EditorApplication.isPlaying=true;
    }

    public static void Checks()
    {
        Verify();
        Slice.Run();
        HeroChecks.Run();
        RaceChecks.Run();
        WarriorRigChecks.Run();
        MageRigChecks.Run();
        ArcherRigChecks.Run();
        GuardianRigChecks.Run();
        RelicChecks.Run();
        ExpansionChecks.Run();
        EncounterChecks.Run();
        CombatChecks.Run();
    }

    public static void LinuxQA() => Build(BuildTarget.StandaloneLinux64,"QA/Starfall.x86_64",true);

    [MenuItem("Starfall/Build/Warrior study (Linux)")]
    public static void WarriorLinux() => Build(BuildTarget.StandaloneLinux64,
        "Warrior/Linux/Warrior.x86_64",scene:WarriorRigChecks.StudyScene);

    static void Build(BuildTarget target,string output,bool qa=false,string scene=Scene)
    {
        Verify();
        if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))
            throw new Exception("Install platform support for "+target);
        string path = "Builds/"+output;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            extraScriptingDefines = qa ? new[]{"STARFALL_QA"} : Array.Empty<string>(),
            scenes = new[]{scene}, target=target, locationPathName=path, options=BuildOptions.None });
        if (result.summary.result!=BuildResult.Succeeded) throw new Exception("Build failed: "+target);
        Debug.Log("STARFALL BUILT " + path);
    }
}

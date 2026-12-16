using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;

// Stage in Assets/Editor when rebuilding the normalized source collection.
public sealed class ExpansionImport : AssetPostprocessor
{
    const string Root = "Assets/Resources/Sunfall/Expansion/";
    bool Entry(out int id)
    {
        id=0;
        return assetPath.StartsWith(Root,StringComparison.Ordinal) &&
            int.TryParse(assetPath.Substring(Root.Length,2),out id);
    }

    void OnPreprocessModel()
    {
        if (!Entry(out int id)) return;
        var imp=(ModelImporter)assetImporter;
        bool clips=id==2 || id==3 || id==7;
        imp.globalScale=1;
        imp.animationType=clips ? ModelImporterAnimationType.Legacy :
            id<=10 ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        imp.preserveHierarchy=true;
        imp.importAnimation=clips;
        imp.animationCompression=ModelImporterAnimationCompression.Off;
        imp.importCameras=imp.importLights=imp.importBlendShapes=false;
        imp.materialImportMode=ModelImporterMaterialImportMode.None;
        imp.isReadable=false;
    }

    void OnPreprocessTexture()
    {
        if (!Entry(out int id)) return;
        var imp=(TextureImporter)assetImporter;
        imp.textureType=assetPath.EndsWith("Normal.jpg") ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture=assetPath.EndsWith("BaseColor.jpg");
        imp.maxTextureSize=id<=10 ? 2048 : 1024;
        imp.isReadable=false;
        imp.alphaIsTransparency=false;
        imp.mipmapEnabled=true;
        foreach (var target in new [] {"iPhone","Android"})
        {
            var mobile=imp.GetPlatformTextureSettings(target);
            mobile.overridden=true;
            mobile.maxTextureSize=id<=10 ? 1024 : 512;
            mobile.format=TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(mobile);
        }
    }

    public static void Bake()
    {
        for (int id=1; id<=44; id++)
        {
            string path=Root+id.ToString("D2")+"/";
            Texture2D Map(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(path+file)
                ?? throw new InvalidOperationException(path+file);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path+"Surface.mat");
            if (!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path+"Surface.mat");
            }
            mat.SetTexture("_BaseMap",Map("BaseColor.jpg"));
            mat.mainTexture=Map("BaseColor.jpg");
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BumpMap",Map("Normal.jpg"));
            mat.SetFloat("_BumpScale",.84f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap",Map("MetallicSmoothness.png"));
            mat.SetFloat("_Metallic",1);
            mat.SetFloat("_Smoothness",.74f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            // Tidecaller's fins are open sheets with visible undersides.
            if (id==8) mat.SetFloat("_Cull",0);
            mat.enableInstancing=true;
            EditorUtility.SetDirty(mat);
            var model=path+"Model.fbx";
            if (!File.Exists(model)) continue;
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(model);
            var part=src.GetComponentsInChildren<Renderer>().Single();
            var clips=AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>();
            Debug.Log($"STARFALL MODEL {id} {part.name} {part.bounds} {part.transform.eulerAngles} {part.transform.lossyScale} "+
                (part is SkinnedMeshRenderer s ? s.bones.Length : 0)+" joints "+
                string.Join(" ",clips.Select(c=>$"{c.name} {c.length}")));
        }
        AssetDatabase.SaveAssets();
    }
}

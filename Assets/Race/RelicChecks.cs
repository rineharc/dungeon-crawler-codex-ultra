#if UNITY_EDITOR || STARFALL_QA
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Starfall
{
    public sealed class RelicChecks
    {
        internal static readonly (string kind,string label,string color)[] Items = {
            ("upgrade","blessing","CC97FF"), ("switch","seal",Stage.Gold),
            ("heal","healing",Stage.Mint), ("exit","portal",Stage.Mint)
        };

        readonly Dictionary<string,Mesh> meshes=new();

        static void Check(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException("Relic check failed: "+detail);
        }

        public static RelicChecks Run()
        {
            var checks=new RelicChecks();
            var root=new GameObject("Relic checks");
            try
            {
                foreach (var item in Items)
                {
                    var anchor=Stage.Node(item.kind,root.transform,new Vector3(3*checks.meshes.Count,0,-5));
                    var relic=CourtRelic.Spawn(item.kind,anchor,item.color);
                    checks.Verify(item.kind,relic,anchor);
                }
                Debug.Log("STARFALL RELIC CHECKS PASS: four models, placement, surface maps, pause and reuse");
                return checks;
            }
            finally
            {
                root.SetActive(false);
                if (Application.isPlaying) Object.Destroy(root);
                else Object.DestroyImmediate(root);
            }
        }

        internal static Bounds Geometry(CourtRelic relic)
        {
            var model=relic.transform.Find("Model");
            Check(model,"missing model on "+relic.name);
            var parts=model.GetComponentsInChildren<MeshRenderer>();
            Check(parts.Length>0,"no visible geometry on "+relic.name);
            var bounds=parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            return bounds;
        }

        static void CheckSurface(Transform parent,string name,float time)
        {
            var shader=Resources.Load<Shader>("Sunfall/"+name);
            var surface=Array.Find(parent.GetComponentsInChildren<MeshRenderer>(),
                part=>part.sharedMaterial && part.sharedMaterial.shader==shader);
            Check(shader && surface && surface.enabled && (!Application.isPlaying || shader.isSupported),name+" surface");
            var state=new MaterialPropertyBlock();
            surface.GetPropertyBlock(state);
            Check(Mathf.Approximately(state.GetFloat("_Phase"),time),name+" clock");
        }

        static void CheckInlays(MeshRenderer[] parts,string label,bool used=false)
        {
            var state=new MaterialPropertyBlock();
            foreach (var part in parts)
            {
                var mat=part.sharedMaterial;
                Check(mat.GetTexture("_EmissionMap") && mat.IsKeywordEnabled("_EMISSION"),
                    label+" missing illuminated inlay on "+part.name);
                part.GetPropertyBlock(state);
                Check((state.GetColor("_EmissionColor").maxColorComponent>0)==!used,
                    label+" inlay brightness on "+part.name);
            }
        }

        static void CheckMotion(string kind,CourtRelic relic,float time)
        {
            if (kind=="exit" || kind=="heal")
            {
                relic.Pose(time,false);
                CheckSurface(relic.transform.Find("Active"),kind=="exit" ? "PortalVeil" : "Spring",time);
                return;
            }
            var moving=relic.transform.Find(kind=="upgrade" ? "Model/Jewel" : "Model/Dial");
            Check(moving,kind+" moving part");
            var angle=moving.localRotation;
            float height=moving.localPosition.y;
            relic.Pose(time,false);
            Check(Quaternion.Angle(angle,moving.localRotation)>1,kind+" failed to turn");
            if (kind=="upgrade")
                Check(Mathf.Abs(height-moving.localPosition.y)>.001f,"jewel failed to hover");
        }

        void Verify(string kind,CourtRelic relic,Transform anchor)
        {
            Check(relic && relic.isActiveAndEnabled,kind+" spawn");
            const float sample=.75f;
            relic.Pose(sample,false);
            var bounds=Geometry(relic);
            var size=bounds.size;
            Check(float.IsFinite(size.sqrMagnitude) && size.y>.2f && size.z>.1f &&
                Mathf.Abs(bounds.min.y-anchor.position.y)<.2f &&
                (kind=="exit" ? size.x>3.4f && size.x<5.8f && size.y>3.4f && size.y<6 :
                    size.x>1.25f && size.x<3 && size.y<3.6f),kind+" bounds "+bounds);
            var parts=relic.transform.Find("Model").GetComponentsInChildren<MeshRenderer>();
            foreach (var part in parts)
            {
                var mesh=part.GetComponent<MeshFilter>()?.sharedMesh;
                Check(part.enabled && mesh && mesh.vertexCount>0,kind+" missing mesh");
#if UNITY_EDITOR
                Check(UnityEditor.AssetDatabase.GetAssetPath(mesh).EndsWith(".fbx",StringComparison.OrdinalIgnoreCase),
                    kind+" mesh is not from an imported FBX");
#endif
                var mat=part.sharedMaterial;
                Check(mat && mat.shader && mat.shader.name=="Universal Render Pipeline/Lit" &&
                    (!Application.isPlaying || mat.shader.isSupported) &&
                    mat.GetTexture("_BaseMap") && mat.GetTexture("_BumpMap") &&
                    mat.GetTexture("_MetallicGlossMap"),kind+" surface maps");
            }
            var body=parts[0].GetComponent<MeshFilter>().sharedMesh;
            Check(!meshes.ContainsValue(body),kind+" duplicates a different relic");
            meshes.Add(kind,body);

            CheckInlays(parts,kind);
            var effects=relic.transform.Find("Active");
            Check(effects && effects.gameObject.activeSelf,kind+" active effects");
            var nodes=relic.GetComponentsInChildren<Transform>(true);
            var pose=Array.ConvertAll(nodes,node=>node.localToWorldMatrix);
            relic.Pose(sample,false);
            for (int i=0;i<nodes.Length;i++)
                Check(nodes[i].localToWorldMatrix==pose[i],kind+" moved while paused");
            CheckMotion(kind,relic,1.25f);
            relic.Pose(1.25f,true);
            relic.Pose(1.85f,true);
            if (kind=="exit") CheckSurface(effects,"PortalVeil",1.85f);
            else Check(!effects.gameObject.activeSelf && Geometry(relic).max.y<bounds.max.y-.5f,
                kind+" failed to retract after use");
            Check(Array.TrueForAll(parts,p=>p.enabled && p.gameObject.activeInHierarchy),kind+" disappeared after use");
            CheckInlays(parts,kind+" after use",kind!="exit");
            relic.Pose(sample,false);
            Check(effects.gameObject.activeSelf,kind+" effects on reset");
            if (kind=="exit") CheckSurface(effects,"PortalVeil",sample);
            if (kind=="heal") CheckSurface(effects,"Spring",sample);
            CheckInlays(parts,kind+" on reset");
            var restored=Geometry(relic);
            var offset=relic.transform.position-anchor.position;
            Check(offset.x*offset.x+offset.z*offset.z<.0001f && Vector3.Distance(bounds.center,restored.center)<.01f &&
                Vector3.Distance(size,restored.size)<.01f,kind+" drift after reset");
            Debug.Log($"STARFALL {kind} geometry {size:F2}");
        }

#if STARFALL_QA
        internal void CheckMarkers(Trial trial)
        {
            var live=Object.FindObjectsByType<CourtRelic>(FindObjectsInactive.Exclude);
            int matched=0;
            for (int i=0;i<trial.map.markers.Length;i++)
            {
                string kind=trial.map.markers[i].kind;
                if (!meshes.TryGetValue(kind,out var expected)) continue;
                Vector2 point=trial.Point(i);
                var relic=Array.Find(live,r=>(point-new Vector2(r.transform.position.x,r.transform.position.z))
                    .sqrMagnitude<.0001f);
                Check(relic && relic.transform.Find("Model").GetComponentInChildren<MeshFilter>().sharedMesh==expected,
                    kind+" binding at "+point);
                if (kind!="exit")
                    Check(relic.transform.Find("Active").gameObject.activeSelf==!trial.used[i],kind+" usage at "+point);
                matched++;
            }
            Check(matched==live.Length,"unexpected number of relics");
            Debug.Log($"STARFALL QA matched {matched} relics on seed {trial.map.seed}");
        }
#endif
    }

#if STARFALL_QA
    public sealed partial class StarfallGame
    {
        IEnumerator RelicMotionCapture()
        {
            System.IO.Directory.CreateDirectory("captures/relic-motion");
            selectedHero=Hero.Mage;
            ApplyQuality(false);
            Begin(Dungeon.Tutorial(catalog),Mode.Lesson);
            while (busy) yield return null;
            Go(Page.Playing);
            RelicChecks.Run().CheckMarkers(trial);
            yield return RelicGallery(true);
            Debug.Log("STARFALL RELIC CAPTURE PASS: 240 frames at 30 fps");
            Application.Quit();
        }

        // Use the live court and the gameplay factory for all four studies.
        // The tutorial has no healing fountain, so stage one prop at a time.
        IEnumerator RelicGallery(bool movie)
        {
            var home=(view.transform.position,view.transform.rotation,view.orthographicSize);
            var display=new GameObject("Relic study");
            var gate=GameObject.Find("Seal "+Stage.Seals[0]);
            try
            {
                artCapture=true;
                int index=0;
                foreach (var item in RelicChecks.Items)
                {
                    // Elevate the lens to see the horizontal dial and the
                    // healing pool. Leave the arcade open behind the portal.
                    var (offset,pitch,from,to)=item.kind switch {
                        "upgrade" => (new Vector2(-.46f,-4.45f),22f,-21f,8f),
                        "switch" => (new Vector2(0,-3.65f),42f,19f,-10f),
                        "heal" => (new Vector2(-1.28f,-4.32f),31f,-22f,5f),
                        _ => (new Vector2(0,-5.5f),14f,13f,-10f)
                    };
                    if (gate && item.kind=="exit") gate.SetActive(false);
                    var anchor=Stage.Node(item.label,display.transform,Stage.At(trial.gates[0]+offset));
                    var relic=CourtRelic.Spawn(item.kind,anchor,item.color);
                    relic.Pose(0,false);
                    var bounds=RelicChecks.Geometry(relic);
                    float angle=pitch*Mathf.Deg2Rad;
                    float height=bounds.size.y*Mathf.Cos(angle)+bounds.size.z*Mathf.Sin(angle);
                    float zoom=Mathf.Max(height*.63f,bounds.size.x*.44f);
                    for (int frame=movie ? 0 : 30;frame<60;frame++)
                    {
                        relic.Pose(frame/30f,false);
                        float arc=Mathf.SmoothStep(0,1,frame/59f);
                        view.transform.rotation=Quaternion.Euler(pitch+2-4*arc,Mathf.Lerp(from,to,arc),0);
                        view.orthographicSize=zoom*Mathf.Lerp(1.045f,.975f,arc);
                        view.transform.position=bounds.center-view.transform.forward*34;
                        if (movie) yield return Snap($"relic-motion/{index++:D4}");
                        if (frame==30) yield return Snap(item.label);
                        if (!movie) break;
                    }
                    anchor.gameObject.SetActive(false);
                }
            }
            finally
            {
                display.SetActive(false);
                Destroy(display);
                if (gate) gate.SetActive(true);
                (view.transform.position,view.transform.rotation,view.orthographicSize)=home;
                artCapture=false;
            }
        }
    }
#endif
}
#endif

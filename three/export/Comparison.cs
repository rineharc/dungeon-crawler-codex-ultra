#if STARFALL_QA
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;
using System.IO;
using Clock = System.Diagnostics.Stopwatch;

namespace Starfall
{
    // Injected only into the disposable Unity project by stage.py.
    public sealed partial class StarfallGame
    {
        IEnumerator Comparison()
        {
            bool bench=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-courtBench")>=0;
            ApplyQuality(false);
            mode=Mode.Random;
            selectedHero=Hero.Mage;
            var map=Dungeon.Generate(catalog,42);
            var refs=JsonUtility.FromJson<Shots>(File.ReadAllText("views.json"));
            trial=new Trial(catalog,map,selectedHero);
            var lion=trial.foes.Find(e=>e.model==1);
            trial.foes.Clear();
            trial.foes.Add(lion);
            if (bench) trial.objects.Clear();
            var center=trial.Center(21);
            trial.player=center+new Vector2(-2,-2);
            lion.pos=center+new Vector2(2,1);
            trial.facing=(lion.pos-trial.player).normalized;
            stage=new Stage(view,trial);
            if (bench) trial.effect=stage.Burst;
            else trial.effect=Effect;
            Go(Page.Playing);
            artCapture=true;
            if (bench)
            {
                yield return CourtBenchmark(center,lion,System.Array.Find(refs.views,v=>v.id=="court"));
                Application.Quit();
                yield break;
            }
            Directory.CreateDirectory("captures/reference");
            for (int f=0;f<=43;f++)
            {
                ComparisonStep(f);
                foreach(var v in refs.views)
                {
                    if(v.frame!=f) continue;
                    ComparisonCamera(center,v);
                    yield return Snap("reference/"+v.id);
                }
            }
            Debug.Log("STARFALL REFERENCE PASS");
            Application.Quit();
        }

        void ComparisonStep(int frame)
        {
            var input=new Command {move=frame>=10 && frame<=24 ? Vector2.up : Vector2.zero,fire=frame>=38};
            for(int i=0;i<3;i++) trial.Step(1f/72,(3*frame+i+1)*1000/72,input);
            view.transform.rotation=Quaternion.Euler(48,0,0);
            stage.Update(1f/24);
        }
        void ComparisonCamera(Vector2 center,ShotView v)
        {
            view.orthographicSize=v.half;
            view.transform.rotation=Quaternion.Euler(v.pitch,v.yaw,0);
            view.transform.position=Stage.At(center+new Vector2(v.x,-v.z),v.y)-view.transform.forward*34;
        }

        [System.Serializable] class CourtConfig
        {
            public int width,height,warmup,cycles,frames,targetFps;
            public bool capture;
        }
        [System.Serializable] class CourtResult
        {
            public int width,height,warmup,cycles,frames,shadowSize,msaa,heroMap,lionMap,targetFps;
            public float renderScale;
            public string renderer,api,version,driver,quality,cameraAA;
            public bool post,offscreen;
            public double[] ms;
        }
        static int MapSize(Material material)
        {
            var map=(Texture2D)material.GetTexture("_BaseMap");
            return map.width >> map.activeMipmapLimit;
        }

        IEnumerator CourtBenchmark(Vector2 center,Trial.Foe lion,ShotView camera)
        {
            var cfg=JsonUtility.FromJson<CourtConfig>(File.ReadAllText("bench.json"));
            Require(cfg.frames==84 && cfg.warmup>=1 && cfg.cycles>=1 && cfg.width>0 && cfg.height>0,"court benchmark config");
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=cfg.targetFps>0?cfg.targetFps:-1;
            OnDemandRendering.renderFrameInterval=1;

            // Stage toggles nearby chamber roots each frame. Suppress their
            // renderers and shadow casters once, keeping the entire Arcade.
            var mage=CheckPlayable(Hero.Mage);
            var root=mage.transform.parent;
            var rig=root.Find(Expansion.Names[1]).GetComponent<ArtRig>();
            var compass=rig.transform.Find("Compass").gameObject;
            var shadows=System.Array.ConvertAll(rig.renderers,r=>r.shadowCastingMode);
            int chambers=0;
            foreach (Transform child in root)
            {
                if (child.TryGetComponent<Chamber>(out var chamber))
                {
                    if (child.position==Stage.At(center))
                    {
                        Require(chamber.designId=="arcade","benchmark room");
                        chambers++;
                        continue;
                    }
                }
                else if (!child.name.StartsWith("Seal ") &&
                    child.name is not ("Arcade" or "start" or "exit" or "switch" or "heal" or "upgrade")) continue;
                foreach (var r in child.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            }
            Require(chambers==1,"one benchmark chamber");
            ComparisonCamera(center,camera);
            yield return null;
            if (Screen.width!=cfg.width || Screen.height!=cfg.height)
            {
                var target=new RenderTexture(cfg.width,cfg.height,24,RenderTextureFormat.ARGB32);
                Require(target.Create(),"benchmark render target");
                view.targetTexture=target;
                view.aspect=cfg.width/(float)cfg.height;
            }
            var rp=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var extra=view.GetUniversalAdditionalCameraData();
            var result=new CourtResult
            {
                width=view.pixelWidth,height=view.pixelHeight,offscreen=view.targetTexture!=null,
                warmup=cfg.warmup,cycles=cfg.cycles,frames=cfg.frames,targetFps=cfg.targetFps,
                renderer=SystemInfo.graphicsDeviceName,api=SystemInfo.graphicsDeviceType.ToString(),
                driver=SystemInfo.graphicsDeviceVersion,version=Application.unityVersion,
                quality=QualitySettings.names[QualitySettings.GetQualityLevel()],
                heroMap=MapSize(CheckBody(mage).sharedMaterial),lionMap=MapSize(rig.renderers[0].sharedMaterial),
                renderScale=rp.renderScale,shadowSize=rp.mainLightShadowmapResolution,msaa=rp.msaaSampleCount,
                post=extra.renderPostProcessing,cameraAA=extra.antialiasing.ToString(),
                ms=new double[checked(cfg.frames*cfg.cycles)]
            };
            Require(result.width==cfg.width && result.height==cfg.height && result.renderScale==1,"benchmark resolution");
            // Between consecutive player-loop boundaries. The fixed simulation
            // interval controls poses only. Measurements always use wall time.
            double toMs=1000d/Clock.Frequency;
            long previous=0;
            for (int cycle=-cfg.warmup;cycle<cfg.cycles;cycle++)
            {
                if (cycle==0) previous=Clock.GetTimestamp();
                // The 84th frame follows the full dissolve, which has already
                // released the defeat material. Restore the same rig in place.
                trial.hp=Trial.MaxHealth;
                trial.player=center+new Vector2(-2,-2);
                trial.shots.Clear();
                trial.hazards.Clear();
                trial.focus=0;
                trial.cast=trial.hurt=0;
                lion.pos=center+new Vector2(2,1);
                lion.hp=lion.maxHp;
                lion.facing=Vector2.down;
                lion.wind=lion.hurt=lion.cool=lion.memory=lion.recovery=lion.lift=0;
                lion.leap=-1;
                lion.attacking=false;
                lion.walked=rig.lastWalked=0;
                trial.facing=(lion.pos-trial.player).normalized;
                compass.SetActive(true);
                for(int i=0;i<shadows.Length;i++) rig.renderers[i].shadowCastingMode=shadows[i];
                stage.Update(0);
                for(int f=0;f<cfg.frames;f++)
                {
                    ComparisonStep(f);
                    ComparisonCamera(center,camera);
                    if (cycle==-System.Math.Max(1,cfg.warmup/2) && cfg.capture && f==8)
                    {
                        yield return new WaitForEndOfFrame();
                        var image=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes("unity.png",image.EncodeToPNG());
                        Destroy(image);
                    }
                    yield return null;
                    if (cycle<0) continue;
                    long now=Clock.GetTimestamp();
                    result.ms[cycle*cfg.frames+f]=(now-previous)*toMs;
                    previous=now;
                }
                Require(lion.hp==0 && trial.hp==Trial.MaxHealth && !rig.gameObject.activeSelf,"complete benchmark duel");
            }
            File.WriteAllText("unity.json",JsonUtility.ToJson(result));
            Debug.Log($"STARFALL BENCHMARK PASS {result.renderer}, {result.width}x{result.height}, {result.ms.Length} frames");
        }
        [System.Serializable] class ShotView
        {
            public string id;
            public int frame;
            public float pitch,yaw,x,y,z,half;
        }
        [System.Serializable] class Shots { public ShotView[] views; }
    }
}
#endif

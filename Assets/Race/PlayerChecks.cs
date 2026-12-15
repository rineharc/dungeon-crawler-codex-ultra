#if STARFALL_QA
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Timer = System.Diagnostics.Stopwatch;

namespace Starfall
{
    // This code is compiled only by Workshop.LinuxQA. The optional HTTP check
    // uses a real monotonic clock and a local, disposable leaderboard.
    public sealed partial class StarfallGame
    {
        bool checking, artCapture;
        void BeginChecks()
        {
            checking=true;
            Application.runInBackground=true;
            Application.logMessageReceived += FailOnError;
            StartCoroutine(Exercise());
        }
        void FailOnError(string message,string trace,LogType level)
        {
            if (level==LogType.Error || level==LogType.Exception || level==LogType.Assert)
                Application.Quit(3);
        }
        static void Require(bool ok,string what)
        {
            if (!ok) throw new InvalidOperationException("QA failure: "+what);
        }
        IEnumerator Snap(string label)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var texture=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes("captures/"+label+".png", texture.EncodeToPNG());
            Destroy(texture);
        }

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

        void CheckMage(string phase)
        {
            ArtRig mage=null;
            foreach (var rig in FindObjectsByType<ArtRig>(FindObjectsInactive.Exclude))
            {
                if (rig.name!="mage" && rig.kind!="mage") continue;
                Require(!mage,"multiple active mages after "+phase);
                mage=rig;
            }
            Require(mage && mage.isActiveAndEnabled && mage.name=="mage" && mage.kind=="mage","active mage after "+phase);
            Require(mage.transform.position==Stage.At(trial.player),"mage position after "+phase);
            foreach (var bone in mage.GetComponentsInChildren<Transform>())
            {
                var matrix=bone.localToWorldMatrix;
                for (int i=0;i<16;i++) Require(Finite(matrix[i]),"invalid transform on "+bone.name);
            }

            // Include the three-bone cloth in the mesh checks. Its explicit culling
            // volume allows for wind, so take the standing height from rigid pieces.
            var pieces=mage.renderers;
            Require(pieces!=null && pieces.Length==10 && mage.staff && mage.orb,"incomplete mage rig");
            Require(mage.mantle.TryGetComponent(out SkinnedMeshRenderer mantle) && mantle.bones.Length==3,"missing cloth rig");
            float bottom=float.PositiveInfinity,top=float.NegativeInfinity;
            foreach (var part in pieces)
            {
                Require(part && part.enabled && part.gameObject.activeInHierarchy,"missing mage piece");
                var mesh=part==mantle ? mantle.sharedMesh : part.GetComponent<MeshFilter>().sharedMesh;
                Require(mesh && mesh.vertexCount>0,"missing mesh on "+part.name);
                var bounds=part.bounds;
                Require(Finite(bounds.center.sqrMagnitude) && Finite(bounds.size.sqrMagnitude)
                        && bounds.size.y>0,"invalid bounds on "+part.name);
                if (part!=mantle)
                {
                    bottom=Mathf.Min(bottom,bounds.min.y);
                    top=Mathf.Max(top,bounds.max.y);
                }
                var mat=part.sharedMaterial;
                Require(mat && mat.shader && mat.shader.isSupported && mat.passCount>0
                        && !mat.shader.name.Contains("InternalErrorShader"),"invalid shader on "+part.name);
                Require(mat.GetTexture("_BaseMap") && mat.GetTexture("_EmissionMap")
                        && Finite(mat.GetFloat("_Smoothness")),"invalid palette on "+part.name);
                var ink=mat.GetColor("_BaseColor");
                var glow=mat.GetColor("_EmissionColor");
                for (int i=0;i<4;i++) Require(Finite(ink[i]) && Finite(glow[i]),"invalid color on "+part.name);
            }
            float height=top-bottom;
            Require(Mathf.Abs(bottom-mage.transform.position.y)<.25f && height>2.35f && height<4.5f,
                $"mage bounds after {phase} [{bottom:F2}, {top:F2}]");
            Debug.Log($"STARFALL QA mage after {phase} • {pieces.Length} pieces • height {height:F2}");
        }

        IEnumerator MagePortrait()
        {
            var position=trial.player;
            var facing=trial.facing;
            try
            {
                trial.player=trial.Center(0);
                trial.facing=Vector2.down;
                stage.Update(0);
                stage.Update(0); // Return to idle after moving, without advancing animation time.
                CheckMage("entering play");
                yield return Snap("mage");
            }
            finally
            {
                trial.player=position;
                trial.facing=facing;
                stage.Update(0);
                stage.Update(0);
            }
        }

        // Close views for reviewing the actual runtime model and materials.
        // The normal gameplay captures above and below always include the HUD.
        IEnumerator Study()
        {
            var position=trial.player;
            var facing=trial.facing;
            var angle=view.transform.rotation;
            try
            {
                artCapture=true;
                trial.facing=Vector2.up;
                stage.Update(0);
                view.orthographicSize=4.64f;
                view.transform.rotation=Quaternion.Euler(33,0,0);
                view.transform.position=Stage.At(position+Vector2.up*2.65f,1.5f)-view.transform.forward*34;
                yield return Snap("court-detail");

                trial.facing=new Vector2(.37f,-1).normalized;
                stage.Update(0);
                view.orthographicSize=2.25f;
                view.transform.rotation=Quaternion.Euler(23,0,0);
                view.transform.position=Stage.At(position,1.44f)-view.transform.forward*34;
                yield return Snap("mage-detail");
            }
            finally
            {
                artCapture=false;
                trial.facing=facing;
                view.transform.rotation=angle;
                stage.Update(0);
            }
        }

        // Pose the two live tutorial actors by the gate for a shared close-up.
        // The subsequent shortcut captures use their actual encounter positions.
        IEnumerator GuardianPortrait()
        {
            var guard=trial.foes.Find(e=>!e.ranged);
            var dial=trial.foes.Find(e=>e.ranged);
            Require(guard!=null && dial!=null,"tutorial guardians");
            var homes=(guard.pos,dial.pos,guard.facing,dial.facing,trial.player,view.transform.rotation);
            var center=trial.gates[0]-Vector2.up*4.43f;
            try
            {
                artCapture=true;
                trial.player=center-Vector2.up*6+Vector2.right*.27f;
                guard.pos=center-Vector2.right*1.74f;
                dial.pos=center+Vector2.right*1.34f;
                guard.facing=new Vector2(.45f,-1).normalized;
                dial.facing=new Vector2(-.27f,-1).normalized;
                view.transform.rotation=Quaternion.Euler(17,0,0);
                foreach (string label in new[]{"guardians","guardians-reverse"})
                {
                    stage.Update(0);
                    view.orthographicSize=2.03f;
                    view.transform.position=Stage.At(center,1.4f)-view.transform.forward*34;
                    yield return Snap(label);
                    guard.facing=-guard.facing;
                    dial.facing=-dial.facing;
                }
            }
            finally
            {
                artCapture=false;
                (guard.pos,dial.pos,guard.facing,dial.facing,trial.player,view.transform.rotation)=homes;
                stage.Update(0);
            }
        }

        IEnumerator Exercise()
        {
            Directory.CreateDirectory("captures");
            selectedHero=Hero.Mage;
            ApplyQuality(false);
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Snap("title");
            Require(buttons.Count>=5,"title");
            var pad=InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.down});
            yield return null;
            Navigate(true);
            Require(focus==1,"gamepad selection");
            InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.up});
            yield return null;
            Navigate(true);
            Require(focus==0,"gamepad return");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            Require(Navigate(true),"gamepad confirm");
            Require(page==Page.Heroes && !busy && !timer.IsRunning,"character selection before loading");
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return Snap("heroes");
            Require(buttons.Count==4 && focus==0,"hero cards and back");
            Navigate(true);
            InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.right});
            yield return null;
            Navigate(true);
            Require(focus==1,"gamepad warrior focus");
            InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.left});
            yield return null;
            Navigate(true);
            Require(focus==0,"gamepad mage focus");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            Require(Navigate(true),"gamepad hero confirm");
            while (busy) yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.left,rightTrigger=1,leftTrigger=1}
                .WithButton(GamepadButton.West));
            yield return null;
            var padCommand=ReadCommand();
            Require(padCommand.move.x<-.8f && padCommand.fire && padCommand.use && padCommand.skill,"gamepad actions");
            Require(SkipIntro,"gamepad skip practice");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            Require(!SkipIntro && ReadCommand().dash,"gamepad dash during practice");
            InputSystem.RemoveDevice(pad);
            Debug.Log("STARFALL QA gamepad passed");
            Require(page==Page.Intro && timer.ElapsedMilliseconds==0,"untimed lesson");
            yield return Snap("lesson");
            Begin(trial.map,Mode.Lesson);
            while (busy) yield return null;
            Require(page==Page.Count && !timer.IsRunning,"countdown");
            stage.Update(.01f,1);
            yield return Snap("preview");
            Go(Page.Playing);
            yield return MagePortrait();
            CheckGuardians();
            timer.Restart();
            var t=trial;
            int marker=Array.FindIndex(t.map.markers,m=>m.kind=="upgrade");
            t.player=t.Point(marker);
            t.Step(.016f,4000,new Command{use=true});
            Require(t.offer==marker,"offer");
            stage.Update(.016f);
            yield return Snap("upgrade");
            t.Choose(true);
            t.player=t.gates[0]-Vector2.up*6;
            t.Step(.016f,5500,default);
            stage.Update(.016f);
            yield return Snap("sun-gate");
            yield return Study();
            yield return GuardianPortrait();
            marker=Array.FindIndex(t.map.markers,m=>m.kind=="switch");
            t.player=t.Point(marker);
            t.Step(.016f,17933,new Command{use=true});
            stage.Update(.24f);
            yield return Snap("switch");
            t.player=t.Center(3);
            for(int i=0;i<18;i++) t.Step(.016f,20000+i*16,new Command {fire=i==16});
            stage.Update(.29f);
            yield return Snap("shortcut");
            // Approach the Sentinel during the Warden's first cast.
            var pursuer=t.foes.Find(e=>!e.ranged);
            t.player=pursuer.pos+new Vector2(1.38f,-1.13f);
            for (int i=0;i<23;i++)
            {
                t.Step(.016f,20300+i*16,new Command {move=i>=13?Vector2.down:Vector2.zero});
                stage.Update(.016f);
            }
            Require(pursuer.wind>0 && t.foes.Exists(e=>e.ranged && e.wind>0),"both warnings visible");
            yield return Snap("warnings");
            t.player=t.Point(Array.FindIndex(t.map.markers,m=>m.kind=="exit"));
            t.Step(.016f,38500,default);
            Require(t.won,"exit");
            End();
            yield return Snap("result");
            ApplyQuality(false);
            var restart=Timer.StartNew();
            for(int n=0;n<5;n++)
            {
                Begin(t.map,Mode.Lesson);
                while (busy) yield return null;
                Require(trial!=t && !trial.Ended && !trial.Upgraded && trial.hp==6 && trial.ms==0 && !trial.Open(0),"retry");
                t=trial;
            }
            Debug.Log("STARFALL QA 5 retries including frame waits: "+restart.ElapsedMilliseconds+"ms");
            CheckMage("five retries");
            yield return CheckHeroes();
            ApplyQuality(true);
            NewMap(42);
            Require(page==Page.Heroes && pendingMap.seed==42,"seeded hero selection");
            SelectHero(Hero.Mage);
            while (busy) yield return null;
            Go(Page.Playing);
            showMap=true;
            yield return Snap("route");
            showMap=false;
            yield return null;
            var screen=InputSystem.AddDevice<Touchscreen>();
            yield return null;
            void Finger(int id,Vector2 ui,UnityEngine.InputSystem.TouchPhase phase)
            {
                Vector2 p=origin+ui*scale;
                InputSystem.QueueStateEvent(screen,new TouchState {
                    touchId=id,position=new Vector2(p.x,Screen.height-p.y),phase=phase });
            }
            showMap=true;
            Finger(5,SkillButton,UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Require(!ReadCommand().skill,"hidden touch skill");
            Finger(5,SkillButton,UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            showMap=false;
            Finger(1,Pad+Vector2.right*60,UnityEngine.InputSystem.TouchPhase.Began);
            Finger(2,CastButton,UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            var cmd=ReadCommand();
            Require(cmd.move.x>.65f && cmd.fire,"touch stick and fire");
            Debug.Log("STARFALL QA touch stick and fire passed");
            Finger(3,DashButton,UnityEngine.InputSystem.TouchPhase.Began);
            Finger(4,SkillButton,UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            var taps=ReadCommand();
            Require(taps.dash && taps.skill,"touch dash and skill");
            yield return Snap("touch");
            for (int i=0;i<10;i++) yield return null;
            var watch=Timer.StartNew();
            const int frames=90;
            for (int i=0;i<frames;i++)
            {
                cmd=ReadCommand();
                if (i%30==0) trial.player=trial.Center(1+i/30);
                trial.Step(1f/60,i*1000/60,cmd);
                stage.Update(1f/60);
                yield return null;
            }
            Debug.Log($"STARFALL QA {frames} frames {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} " +
                $"quality={QualitySettings.GetQualityLevel()} simulated multitouch {frames/watch.Elapsed.TotalSeconds:F2} FPS");
            InputSystem.RemoveDevice(screen);
            touch=false;
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-checkWeekly")>=0)
            {
                Require(server=="http://127.0.0.1:8080","loopback test only");
                yield return weekly.Load();
                Require(weekly.map!=null,weekly.error ?? "no map");
                Require(weekly.hash==Dungeon.Hash(Dungeon.Json(Dungeon.Generate(catalog,weekly.map.seed))),"shared map");
                yield return weekly.SaveName("Sky QA");
                Require(weekly.error==null,weekly.error);
                Home();
                Go(Page.Weekly);
                PickHero(weekly.map,Mode.Ranked);
                yield return null;
                Require(page==Page.Heroes && weekly.attempt==null && !timer.IsRunning,"no premature attempt");
                Back();
                Require(page==Page.Weekly && weekly.attempt==null,"cancel ranked selection");
                weekly.week="2020-01-06";
                yield return weekly.Begin();
                Require(weekly.map==null && weekly.attempt==null && weekly.error!=null,"expired challenge");
                yield return weekly.Load();
                Require(weekly.map!=null && weekly.error==null,"refresh after rollover");
                PickHero(weekly.map,Mode.Ranked);
                SelectHero(Hero.Warrior);
                while (busy) yield return null;
                Require(page==Page.Count && mode==Mode.Ranked && trial.hero==Hero.Warrior && weekly.attempt!=null,
                    weekly.error ?? "ranked start");
                string previousAttempt=weekly.attempt;
                Pause();
                Require(converted && mode==Mode.Practice,"pause conversion");
                Home();
                Go(Page.Weekly);
                PickHero(weekly.map,Mode.Ranked);
                SelectHero(Hero.Archer);
                while (busy) yield return null;
                Require(page==Page.Count && mode==Mode.Ranked && trial.hero==Hero.Archer &&
                    weekly.attempt!=null && weekly.attempt!=previousAttempt,weekly.error ?? "ranked restart");
                Debug.Log("STARFALL QA weekly loaded "+weekly.hash);
                yield return new WaitForSecondsRealtime(2);
                Go(Page.Playing);
                timer.Restart();
                yield return Drive();
                End();
                while (busy) yield return null;
                Require(weekly.receipt!=null && weekly.receipt.accepted,weekly.error ?? "ranked receipt");
                yield return Snap("weekly");
                yield return weekly.Finish(trial);
                Require(weekly.error==null,weekly.error);
                yield return weekly.Scores(0);
                Require(weekly.board?.personal!=null && weekly.board.personal.rank>0,"personal rank");
                Go(Page.Scores);
                yield return Snap("scores");
                Debug.Log($"STARFALL QA WEEKLY PASS time={trial.ms} rank={weekly.board.personal.rank}");
            }
            Debug.Log("STARFALL PLAYER PASS");
            Application.Quit();
        }

        IEnumerator Drive()
        {
            var t=trial;
            var m=t.map;
            var goals=new List<int>{Array.FindIndex(m.markers,p=>p.kind=="upgrade")};
            foreach (var g in m.gates) goals.AddRange(g.switches);
            goals.Add(Array.FindIndex(m.markers,p=>p.kind=="exit"));
            int ticks=0;
            foreach(int id in goals)
            {
                var route=Route.Path(t,t.player,t.Point(id));
                Require(route!=null,"pilot path");
                for(int i=0;i<route.Count && !t.Ended;i++)
                {
                    while (i+1<route.Count && i>0 && route[i]-route[i-1]==route[i+1]-route[i]) i++;
                    while (!t.Ended && (route[i]-t.player).magnitude>.12f)
                    {
                        if ((ticks+1)*1000/60 > timer.ElapsedMilliseconds)
                        {
                            stage.Update(Time.unscaledDeltaTime);
                            yield return null;
                            continue;
                        }
                        var delta=route[i]-t.player;
                        t.Step(1/60f,++ticks*1000/60,new Command{move=delta.normalized,dash=delta.magnitude>5.1f,
                            fire=true,skill=t.skillRecharge==0,use=true});
                        if(t.offer>=0) t.Choose(true);
                        Require(t.ms<600000 && t.hp>0,"pilot timeout or death");
                    }
                }
                Debug.Log("STARFALL QA marker "+id+" at "+t.ms);
            }
            Require(t.won,"weekly exit");
        }
    }
}
#endif

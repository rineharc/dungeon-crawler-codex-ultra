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
        bool checking;
        // A spent shrine now takes time to retract. Keep the foreground
        // clear throughout staged studies, including their first frame.
        CourtRelic[] hiddenRelics;
        bool artCapture
        {
            get => hiddenRelics!=null;
            set
            {
                if (value==artCapture) return;
                if (value) hiddenRelics=FindObjectsByType<CourtRelic>(FindObjectsInactive.Exclude);
                foreach (var relic in hiddenRelics) if (relic) relic.gameObject.SetActive(!value);
                if (!value) hiddenRelics=null;
            }
        }
        void BeginChecks()
        {
            checking=true;
            Application.runInBackground=true;
            Application.logMessageReceived += FailOnError;
            var args=Environment.GetCommandLineArgs();
            if (Array.IndexOf(args,"-mageMotion")>=0) StartCoroutine(MotionCapture(Hero.Mage));
            else if (Array.IndexOf(args,"-warriorMotion")>=0) StartCoroutine(MotionCapture(Hero.Warrior));
            else if (Array.IndexOf(args,"-archerMotion")>=0) StartCoroutine(MotionCapture(Hero.Archer));
            else if (Array.IndexOf(args,"-guardianMotion")>=0) StartCoroutine(GuardianMotionCapture());
            else if (Array.IndexOf(args,"-relicMotion")>=0) StartCoroutine(RelicMotionCapture());
            else if (Array.IndexOf(args,"-travel")>=0)
                StartCoroutine(TravelCapture(Array.IndexOf(args,"-movie")>=0));
            else if (Array.IndexOf(args,"-combat")>=0)
                StartCoroutine(CombatCapture(Array.IndexOf(args,"-movie")>=0));
            else if (Array.IndexOf(args,"-court")>=0)
                StartCoroutine(ExpansionCapture(Array.IndexOf(args,"-movie")>=0));
            else StartCoroutine(Exercise());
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

        ArtRig CheckRangedHero(Hero hero,string phase)
        {
            var actor=CheckPlayable(hero);
            Require(actor.isActiveAndEnabled && actor.name==hero.model,"active "+hero.name+" after "+phase);
            if (hero==Hero.Mage)
            {
                float tipHeight=actor.staff.TransformPoint(Art.StaffTip).y-actor.transform.position.y;
                Require(Mathf.Abs(tipHeight)<.035f,$"Mage idle staff after {phase} at {tipHeight:F3}");
            }
            foreach (var bone in actor.GetComponentsInChildren<Transform>())
            {
                var matrix=bone.localToWorldMatrix;
                for (int i=0;i<16;i++) Require(Finite(matrix[i]),"invalid transform on "+bone.name);
            }

            var body=CheckBody(actor);
            Require(actor.mantle.GetComponent<SkinnedMeshRenderer>(),hero.name+" cloth");
            foreach (var part in actor.renderers)
            {
                var mat=part.sharedMaterial;
                Require(mat.passCount>0 && !mat.shader.name.Contains("InternalErrorShader") &&
                    mat.GetTexture("_BaseMap") && Finite(mat.GetFloat("_Smoothness")),hero.name+" material on "+part.name);
                if (part!=body) Require(mat.GetTexture("_EmissionMap"),hero.name+" palette on "+part.name);
            }

            // Culling bounds include the whole animation range. Measure the
            // standing body itself, independent of equipment and moving cloth.
            var posed=new Mesh();
            try
            {
                // Return unscaled vertices. TransformPoint below applies the
                // conversion from the reference rig to gameplay height once.
                body.BakeMesh(posed, useScale:true);
                float bottom=float.PositiveInfinity,top=float.NegativeInfinity;
                foreach (var p in posed.vertices)
                {
                    var point=body.transform.TransformPoint(p);
                    Require(Finite(point.sqrMagnitude),"invalid hero vertex");
                    bottom=Mathf.Min(bottom,point.y);
                    top=Mathf.Max(top,point.y);
                }
                float height=top-bottom;
                Require(Mathf.Abs(bottom-actor.transform.position.y)<.25f && height>2.25f && height<3.2f,
                    $"{hero.name} bounds after {phase} [{bottom:F2}, {top:F2}]");
                Debug.Log($"STARFALL QA {hero.name} after {phase} • {body.bones.Length} bones • height {height:F2}");
            }
            finally { Destroy(posed); }
            return actor;
        }

        // Record each playable hero in First Light at a fixed simulation rate.
        IEnumerator MotionCapture(Hero hero)
        {
            var folder=hero.model+"-motion";
            Directory.CreateDirectory("captures/"+folder);
            bool archer=hero==Hero.Archer;
            selectedHero=hero;
            ApplyQuality(false);
            Begin(Dungeon.Tutorial(catalog),Mode.Lesson);
            while (busy) yield return null;
            Go(Page.Playing);
            artCapture=true;
            trial.used[Array.FindIndex(trial.map.markers,m=>m.kind=="upgrade")]=true;
            trial.player=trial.gates[0]-Vector2.up*4.55f;
            trial.facing=new Vector2(archer ? .72f : .38f,-1).normalized;
            stage.Update(0);
            if (hero==Hero.Warrior) CheckBody(CheckPlayable(hero));
            else CheckRangedHero(hero,"motion capture");
            const int fps=30;
            for (int frame=0;frame<8*fps;frame++)
            {
                // Cut from a casting portrait at the gate to a tracking
                // shot down the unobstructed central aisle of the atrium.
                if (frame==120)
                {
                    trial.player=trial.Center(0)+Vector2.up*8.65f;
                    trial.facing=Vector2.down;
                    stage.Update(0);
                }
                float speed=frame<120 ? 0 : frame<165 ? .34f : frame<206 ? 1 : 0;
                // Track the Archer's off-axis Quickshot during the run.
                if (archer && frame>=165)
                {
                    float turn=Mathf.SmoothStep(0,.46f,(frame-165)/16f)-Mathf.SmoothStep(0,.46f,(frame-192)/13f);
                    trial.facing=new Vector2(turn,-1).normalized;
                }
                trial.Step(1f/fps,(frame+1)*1000/fps,new Command {
                    aim=trial.facing, move=Vector2.down*speed, fire=frame==36 || frame==56 || frame==185,
                    skill=frame==84, dash=frame==206
                });
                stage.Update(1f/fps);
                float yaw=frame<120 ? Mathf.SmoothStep(-12,19,frame/119f) : Mathf.SmoothStep(19,56,(frame-120)/119f);
                view.transform.rotation=Quaternion.Euler(frame<120 ? 17 : 23,yaw,0);
                view.orthographicSize=frame<120 ? Mathf.SmoothStep(2.1f,archer ? 3.8f : 3.4f,(frame-60)/40f) : 2.4f;
                var center=Stage.At(trial.player,1.47f);
                if (archer) center+=view.transform.right*(frame<120 ? .72f : .36f);
                view.transform.position=center-view.transform.forward*34;
                yield return Snap($"{folder}/{frame:D4}");
            }
            Debug.Log($"STARFALL {hero.name.ToUpperInvariant()} CAPTURE PASS: 240 frames at 30 fps");
            Application.Quit();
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
                stage.Update(.2f); // Settle the stride after teleporting into the portrait.
                CheckRangedHero(Hero.Mage,"entering play");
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
            bool archer=trial.hero==Hero.Archer;
            int stone=Array.FindIndex(trial.map.markers,m=>m.kind=="upgrade");
            bool used=trial.used[stone];
            try
            {
                artCapture=true;
                trial.used[stone]=true;
                trial.facing=Vector2.up;
                stage.Update(.2f);
                view.orthographicSize=archer ? 2.25f : 4.64f;
                view.transform.rotation=Quaternion.Euler(archer ? 20 : 33,0,0);
                view.transform.position=Stage.At(archer ? position : position+Vector2.up*2.65f,1.5f)-view.transform.forward*34;
                yield return Snap(archer ? "archer-back" : "court-detail");

                trial.facing=new Vector2(.37f,-1).normalized;
                stage.Update(0);
                view.orthographicSize=2.25f;
                view.transform.rotation=Quaternion.Euler(23,0,0);
                view.transform.position=Stage.At(position,1.44f)-view.transform.forward*34;
                yield return Snap(archer ? "archer-detail" : "mage-detail");
                if (archer)
                {
                    var aim=new Vector2(.86f,-1).normalized;
                    var actor=CheckPlayable(Hero.Archer);
                    for (int i=0;i<50;i++)
                    {
                        trial.Step(1/60f,(i+1)*1000/60,new Command { aim=aim, fire=i==0 });
                        stage.Update(1/60f);
                        if (i==1 || i==7)
                        {
                            var arrow=GameObject.Find("Quickshot");
                            var target=i==1 ? actor.bow.position : Stage.At(trial.shots[0].pos,1);
                            Require(arrow && Vector3.Distance(arrow.transform.position,target)<.06f,
                                i==1 ? "Quickshot origin" : "Quickshot flight");
                        }
                        if (i!=5) continue;
                        Require(trial.cast>0 && trial.shots.Count==1,"Quickshot release");
                        view.transform.rotation=Quaternion.Euler(18,24,0);
                        view.orthographicSize=2.15f;
                        view.transform.position=Stage.At(position,1.35f)+view.transform.right*.94f-view.transform.forward*34;
                        yield return Snap("quickshot");
                    }
                }
            }
            finally
            {
                artCapture=false;
                trial.used[stone]=used;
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
            GuardianChecks.Run();
            ExpansionChecks.Run();
            var relics=RelicChecks.Run();
            relics.CheckMarkers(trial);
            yield return RelicGallery(false);
            var start=trial.player;
            foreach (var item in RelicChecks.Items)
            {
                if (item.kind=="exit" || item.kind=="heal") continue;
                int id=Array.FindIndex(trial.map.markers,m=>m.kind==item.kind);
                Require(id>=0,item.kind+" in First Light");
                trial.player=trial.Point(id)-Vector2.up*4;
                stage.Update(0);
                stage.Update(.01f);
                yield return Snap(item.label+"-play");
            }
            trial.player=start;
            stage.Update(0);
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
            relics.CheckMarkers(t);
            yield return Snap("sun-gate");
            yield return Study();
            yield return GuardianPortrait();
            marker=Array.FindIndex(t.map.markers,m=>m.kind=="switch");
            t.player=t.Point(marker);
            t.Step(.016f,17933,new Command{use=true});
            stage.Update(.24f);
            relics.CheckMarkers(t);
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
            var portal=t.Point(Array.FindIndex(t.map.markers,m=>m.kind=="exit"));
            t.player=portal-Vector2.up*2.72f;
            t.facing=Vector2.up;
            stage.Update(0);
            stage.Update(.25f);
            yield return Snap("portal-play");
            t.player=portal;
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
            CheckRangedHero(Hero.Mage,"five retries");
            relics.CheckMarkers(trial);
            yield return CheckHeroes();
            ApplyQuality(true);
            NewMap(42);
            Require(page==Page.Heroes && pendingMap.seed==42,"seeded hero selection");
            SelectHero(Hero.Mage);
            while (busy) yield return null;
            Go(Page.Playing);
            relics.CheckMarkers(trial);
            showMap=true;
            yield return Snap("route");
            showMap=false;
            int spring=Array.FindIndex(trial.map.markers,m=>m.kind=="heal");
            Require(spring>=0,"healing room on seed 42");
            var spawn=trial.player;
            trial.player=trial.Point(spring)-Vector2.up*4;
            stage.Update(0);
            stage.Update(.04f);
            yield return Snap("healing-play");
            trial.player=spawn;
            stage.Update(0);
            var visit=new Trial(catalog,trial.map);
            visit.player=visit.Point(spring);
            visit.Step(.016f,16,default);
            Require(!visit.used[spring],"save fountain while at full health");
            visit.hp-=2;
            visit.Step(.016f,32,default);
            Require(visit.used[spring] && visit.hp==Trial.MaxHealth,"fountain restores two hearts");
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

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

        IEnumerator Exercise()
        {
            Directory.CreateDirectory("captures");
            yield return new WaitForSecondsRealtime(1.5f);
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
            while (busy) yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.left,rightTrigger=1}
                .WithButton(GamepadButton.West));
            yield return null;
            var padCommand=ReadCommand();
            Require(padCommand.move.x<-.8f && padCommand.fire && padCommand.use,"gamepad actions");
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
            marker=Array.FindIndex(t.map.markers,m=>m.kind=="switch");
            t.player=t.Point(marker);
            t.Step(.016f,17933,new Command{use=true});
            stage.Update(.24f);
            yield return Snap("switch");
            t.player=t.Center(3);
            for(int i=0;i<18;i++) t.Step(.016f,20000+i*16,new Command {fire=i==16});
            stage.Update(.29f);
            yield return Snap("shortcut");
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
            NewMap(42);
            while (busy) yield return null;
            Go(Page.Playing);
            showMap=true;
            yield return Snap("route");
            showMap=false;
            ApplyQuality(true);
            yield return null;
            var screen=InputSystem.AddDevice<Touchscreen>();
            yield return null;
            void Finger(int id,Vector2 ui,UnityEngine.InputSystem.TouchPhase phase)
            {
                Vector2 p=origin+ui*scale;
                InputSystem.QueueStateEvent(screen,new TouchState {
                    touchId=id,position=new Vector2(p.x,Screen.height-p.y),phase=phase });
            }
            Finger(1,Pad+Vector2.right*60,UnityEngine.InputSystem.TouchPhase.Began);
            Finger(2,CastButton,UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            var cmd=ReadCommand();
            Require(cmd.move.x>.65f && cmd.fire,"touch stick and fire");
            Debug.Log("STARFALL QA touch stick and fire passed");
            Finger(3,DashButton,UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Require(ReadCommand().dash,"touch dash");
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
                Begin(weekly.map,Mode.Ranked);
                while (busy) yield return null;
                Require(page==Page.Count && mode==Mode.Ranked,weekly.error ?? "ranked start");
                Pause();
                Require(converted && mode==Mode.Practice,"pause conversion");
                Begin(weekly.map,Mode.Ranked);
                while (busy) yield return null;
                Require(page==Page.Count && mode==Mode.Ranked,weekly.error ?? "ranked restart");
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
                        t.Step(1/60f,++ticks*1000/60,new Command{move=delta.normalized,dash=delta.magnitude>5.1f,fire=true,use=true});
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

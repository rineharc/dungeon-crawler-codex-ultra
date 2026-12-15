#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        // A real Play Mode test using Input System events, the normal Update loop
        // and monotonic clock. No teleporting or changing objectives.
        IEnumerator Probe()
        {
            Application.logMessageReceived += (msg,trace,kind) =>
            {
                if ((kind == LogType.Exception || kind == LogType.Assert || kind == LogType.Error) &&
                    (trace.Contains("Starfall.") || trace.Contains("Assets/Race/")))
                {
                    Console.Error.WriteLine(msg+"\n"+trace);
                    EditorApplication.delayCall += ()=>EditorApplication.Exit(3);
                }
            };
            Debug.Log("STARFALL PLAY starting");
            Application.runInBackground=true;
            // Batch mode has no focused Game view. Route the virtual keyboard
            // there for this test process without changing a project asset.
            InputSystem.settings=Instantiate(InputSystem.settings);
            InputSystem.settings.editorInputBehaviorInPlayMode=
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb = InputSystem.AddDevice<Keyboard>();
            void Queue(params Key[] down) => InputSystem.QueueStateEvent(kb,new KeyboardState(down));
            void Check(bool ok,string error)
            {
                if (!ok) throw new Exception("Play probe: " + error);
            }
            selectedHero=Hero.Warrior;
            Begin(Dungeon.Tutorial(catalog),Mode.Lesson);
            double deadline=Time.realtimeSinceStartupAsDouble+20;
            while (busy || page==Page.Count)
            {
                Check(Time.realtimeSinceStartupAsDouble<deadline,"load timeout");
                yield return null;
            }
            Debug.Log("STARFALL PLAY clock started");
            Check(page==Page.Playing && timer.IsRunning && trial.ms<200,"clock start");
            var t=trial;
            Queue(Key.S,Key.C);
            yield return null;
            Check(Mathf.Abs(ReadCommand().move.magnitude-.34f)<.001f,"walk modifier");
            Queue(Key.S);
            yield return null;
            Check(ReadCommand().move.magnitude>.99f,"run after walking");
            Queue();
            yield return null;
            bool blocked=false;
            int Find(string kind) => Array.FindIndex(t.map.markers,m=>m.kind==kind);
            var goals=new[]{Find("upgrade"),Find("switch"),Find("exit")};
            foreach (var goal in goals)
            {
                var route=Route.Path(t,t.player,t.Point(goal));
                Check(route!=null,"route");
                foreach (var target in route)
                {
                    int until=t.ms+5000;
                    while (!t.Ended && (target-t.player).magnitude>.29f)
                    {
                        Vector2 delta=target-t.player;
                        Key dir=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)?
                            (delta.x>0?Key.D:Key.A):(delta.y>0?Key.W:Key.S);
                        if (t.skillRecharge==0) Queue(dir,Key.F,Key.Q);
                        else Queue(dir,Key.F);
                        yield return null;
                        blocked |= t.hero==Hero.Warrior && t.power>0;
                        Check(t.won || (page==Page.Playing && t.ms<until && t.ms<95000),"movement stalled at "+t.player+" toward "+target+" page="+page+" input="+keys["Move"].ReadValue<Vector2>());
                    }
                }
                Queue();
                yield return null;
                if (goal==goals[2]) break;
                Queue(Key.E);
                yield return null;
                Check(goal!=goals[0] || t.offer>=0,"no upgrade");
                Queue(Key.Digit1);
                yield return null;
                Queue();
                yield return null;
                Check(t.swift,"no Windstep");
                Debug.Log("STARFALL PLAY "+t.map.markers[goal].kind+" at "+t.ms+"ms");
            }
            Check(blocked,"Aegis input");
            Check(t.won && page==Page.Result && !timer.IsRunning && t.events.Count==2,"finish");
            Queue(Key.R);
            yield return null;
            Queue();
            while (busy) yield return null;
            Check(page==Page.Count && trial!=t && trial.ms==0 && !trial.Open(0) && !trial.Upgraded && trial.hp==6,"retry");
            Check(trial.hero==Hero.Warrior && trial.skillRecharge==0 && trial.power==0,"retry loadout");
            InputSystem.RemoveDevice(kb);
            Debug.Log("STARFALL PLAY PASS: keyboard Aegis, upgrade, switch, exit, result, retry in "+t.ms+"ms");
            EditorApplication.Exit(0);
        }
    }
}
#endif

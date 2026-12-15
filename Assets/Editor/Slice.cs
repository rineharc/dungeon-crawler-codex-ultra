using System;
using UnityEditor;
using UnityEngine;
using Starfall;

public static class Slice
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception("Slice failed: " + detail);
    }

    [MenuItem("Starfall/Test five rooms")]
    public static void Run()
    {
        var catalog = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
        var map = Dungeon.Tutorial(catalog);
        var t = new Trial(catalog,map);
        int MarkerOf(string k) => Array.FindIndex(map.markers, x => x.kind == k);
        var finish = t.Point(MarkerOf("exit"));
        var start = t.player;
        int ticks = 0;
        void Walk(Vector2 target)
        {
            var path = Route.Path(t, t.player, target);
            Check(path != null,"route to " + target);
            foreach (var p in path)
                while (!t.Ended && (t.player - p).magnitude > .09f)
                {
                    t.Step(1/60f, ++ticks*1000/60, new Command {move = (p-t.player).normalized, fire = true, use = true});
                    Check(ticks < 18000, "stuck at " + t.player);
                }
        }
        Check(!t.Open(0) && Route.Path(t,start,finish)==null, "gate locked");
        Walk(t.Point(MarkerOf("upgrade")));
        t.Choose(true);
        Check(t.swift, "upgrade");
        Walk(t.gates[0] - Vector2.up);
        for (int i = 0; i < 24; i++)
            t.Step(1/60f, ++ticks*1000/60, new Command {move = Vector2.up, dash = true});
        Check(t.player.y < t.gates[0].y && t.Clear(t.player), "dash through lock");
        Walk(t.Point(MarkerOf("switch")));
        Check(t.Open(0), "gate still closed");
        Walk(t.Center(3)); // guarded shortcut
        Walk(finish);
        Check(t.won && t.events.Count==2 && t.events[1].atMs==t.ms, "finish");
        int result = t.ms;
        t.Step(1, result + 1000, default);
        Check(t.ms==result, "results included");
        t = new Trial(catalog,map);
        Check(t.player == start && t.hp==6 && t.ms==0 && !t.Open(0) && !t.Upgraded && t.foes.Count>=2, "reset");
        t.player = t.foes.Find(e=>!e.ranged).pos;
        for (int i = 1; i < 1500 && !t.Ended; i++) t.Step(1/60f,i*1000/60,default);
        Check(t.hp==0 && !t.won,"death");
        t = new Trial(catalog,map);
        Check(!t.Ended && t.hp==6 && t.ms==0 && !t.Upgraded && !t.Open(0) &&
            t.shots.Count == 0 && t.events.Count == 0 && t.foes.TrueForAll(e=>e.hp>0),"death retry");
        Debug.Log("STARFALL SLICE PASS: " + result + " ms, gate, dash, switch, upgrade, shortcut, finish, death and retries");
    }
}

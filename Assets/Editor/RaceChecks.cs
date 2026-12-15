using System;
using Starfall;
using UnityEditor;
using UnityEngine;

// Run in batch with -executeMethod RaceChecks.Run. No scene, wall clock or rendering needed.
// These are simulated race times, not frame-rate measurements or human playtest data.
public static class RaceChecks
{
    static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException("Race check failed: " + detail);
    }

    [MenuItem("Starfall/Test generated runs")]
    public static void Run()
    {
        var catalog = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
        // Golden hashes come from the self-contained linux-x64 command line generator.
        CheckSeed(catalog, 0, "406d5d08e5899e3d42a041aed70bcf87460417404127d1a9756b394d5fb22ace");
        CheckSeed(catalog, 42, "147689b6b7b1b7aa87f686597475cd30ffecf2ac9cabde830f6de02c3f3cc095");
        CheckSeed(catalog, -756, "ccabd03f505ad1296b59695d7b54f781a93490e5923fd9b42a229b65a7ff4a88");
        Debug.Log("STARFALL RACES PASS: 3 CLI hash matches, 18 finishes, 3 heroes, both switch orders and upgrades");
    }

    static void CheckSeed(Catalog c, int seed, string expected)
    {
        var map = Dungeon.Generate(c, seed, Debug.LogWarning);
        var json = Dungeon.Json(map);
        Check(Dungeon.Hash(json) == expected, $"seed {seed} differs from CLI");
        map = JsonUtility.FromJson<Map>(json);
        Dungeon.Validate(c, map);
        Check(map.gates.Length == 2, "missing gate");
        CheckDashes(new Trial(c, map));
        foreach (var hero in Hero.All)
        {
            RunRace(new Trial(c, map, hero), false, 60);
            RunRace(new Trial(c, map, hero), true, 30);
        }
    }

    static void CheckDashes(Trial t)
    {
        // Direct, edge and diagonal attempts at each locked join. Both sides of each
        // gate have three open floor cells so a faulty check would let the burst through.
        for (int i = 0; i < t.gates.Length; i++)
        {
            var join = t.map.joins[t.map.gates[i].join];
            var forward = (t.Center(join.b) - t.Center(join.a)).normalized;
            var right = new Vector2(forward.y, -forward.x);
            for (int side = -1; side <= 1; side++)
            for (int turn = -1; turn <= 1; turn++)
            {
                t.player = t.gates[i] - forward * 2 + right * (2 * side);
                t.recharge = 0;
                Check(t.Clear(t.player), "gate approach blocked");
                t.Step(.2f, 200, new Command { move = forward + turn * right, dash = true });
                Check(t.Clear(t.player) && Vector2.Dot(t.player - t.gates[i], forward) < 0, "dash crossed gate");
            }
        }
    }

    static void RunRace(Trial t, bool reverse, int hz)
    {
        var m = t.map;
        int seed = m.seed;
        int upgrade = Array.FindIndex(m.markers, p => p.kind == "upgrade");
        int exit = Array.FindIndex(m.markers, p => p.kind == "exit");
        int ticks = 0, dashes = 0, hits = 0, warnings = 0, kills = 0;
        t.effect = (kind, _) =>
        {
            if (kind == "dash") dashes++;
            if (kind == "hurt") hits++;
            if (kind == "warning") warnings++;
            if (kind == "shatter") kills++;
        };

        void Travel(int marker)
        {
            var path = Route.Path(t, t.player, t.Point(marker));
            Check(path != null, $"seed {seed} has no route to marker {marker}");
            // Follow straight segments to their endpoints. Request a burst only if there
            // is space to land before the next corner. Aim assist and enemies stay live.
            for (int i = 0; i < path.Count && !t.Ended; i++)
            {
                while (i + 1 < path.Count && i > 0 && path[i] - path[i - 1] == path[i + 1] - path[i])
                    i++;
                while (!t.Ended && Vector2.Distance(t.player, path[i]) > .12f)
                {
                    Vector2 delta = path[i] - t.player;
                    t.Step(1f / hz, ++ticks * 1000 / hz, new Command {
                        move = delta.normalized, fire = true, use = true, dash = delta.magnitude > 5.1f,
                        skill = t.skillRecharge==0 && t.foes.Exists(e=>e.hp>0 && (e.pos-t.player).sqrMagnitude<25)
                    });
                    Check(t.Clear(t.player), $"seed {seed} entered a wall");
                    Check(ticks < 600 * hz, $"seed {seed} stuck at {t.player} moving to {path[i]}");
                    if (t.offer >= 0) t.Choose(!reverse);
                }
            }
            Check(t.hp > 0, $"{t.hero.name} seed {seed} died at {t.ms} ms, {kills} kills, {hits} hits, reverse={reverse}");
        }

        Travel(upgrade);
        Check(reverse ? t.pierce : t.swift, $"seed {seed} missed upgrade");
        for (int g = 0; g < m.gates.Length; g++)
        {
            int[] switches = m.gates[g].switches;
            for (int i = 0; i < switches.Length; i++)
            {
                Check(!t.Open(g) && Route.Path(t, t.player, t.Point(exit)) == null, "gate bypass");
                Travel(switches[reverse ? switches.Length - 1 - i : i]);
            }
            Check(t.Open(g), "gate still locked");
        }
        Travel(exit);
        Check(t.won && t.events.Count == 4 && t.events[3].atMs == t.ms, $"seed {seed} missing finish");
        Check(dashes > 0 && kills > 0 && warnings > 0, "expected live combat and dashes");
        Debug.Log($"STARFALL SIM hero={t.hero.name} seed={seed} reverse={reverse} hz={hz} ms={t.ms} hp={t.hp} " +
            $"hits={hits} kills={kills}/{t.foes.Count} warnings={warnings} dashes={dashes}");
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Starfall;

// Dependency-free executable tests. Run from repository root.
var options = new JsonSerializerOptions { IncludeFields = true };
Catalog Load() => JsonSerializer.Deserialize<Catalog>(File.ReadAllBytes("Assets/Resources/Catalog.json"), options);
Map Read(string json) => JsonSerializer.Deserialize<Map>(json, options);
var c = Load();
int rejected = 0;

void Check(bool condition, string detail)
{
    if (!condition) throw new Exception(detail);
}

void Broken(string label, Action action)
{
    try { action(); }
    catch (InvalidDataException) { rejected++; return; }
    throw new Exception("Validator accepted " + label);
}

void CheckFixture(string name, Map m)
{
    var bytes = File.ReadAllBytes("shared/" + name + ".json");
    var json = Dungeon.Json(m);
    Check(Encoding.UTF8.GetBytes(json).SequenceEqual(bytes), "Fixture drift: " + name);
    Check(Convert.ToHexStringLower(SHA256.HashData(bytes)) == Dungeon.Hash(json), "Hash mismatch: " + name);
    var copy = Read(json);
    Dungeon.Validate(c, copy);
    Check(Dungeon.Json(copy) == json, "Unstable round trip: " + name);
    Console.WriteLine($"{name} {Dungeon.Hash(json)}");
}

var tutorial = Dungeon.Tutorial(c);
CheckFixture("tutorial", tutorial);
CheckFixture("seed-42", Dungeon.Generate(c, 42));
Check(c.designs.Length >= 12, "Catalog too small");
Check(tutorial.rooms.Length == 5 && tutorial.gates.Length == 1, "Tutorial structure");
Check(!Dungeon.Walkable(c, tutorial, 0, 0, -6), "Open southern edge");
Check(Dungeon.Walkable(c, tutorial, 0, 1, 6), "Missing northern door");

var sample = Dungeon.Json(Dungeon.Generate(c, 42));
void BadMap(string label, Action<Map> breakMap)
{
    var map = Read(sample);
    breakMap(map);
    Broken(label, () => Dungeon.Validate(c, map));
}

BadMap("schema", m => m.schema++);
BadMap("version", m => m.content = "2");
BadMap("rules", m => m.rules = "2");
BadMap("empty room", m => m.rooms[3] = null);
BadMap("missing prefab ID", m => m.rooms[3].id = "unknown");
BadMap("overlap", m => m.rooms[1] = m.rooms[0]);
BadMap("mismatched socket", m => m.rooms[0].rotation = (m.rooms[0].rotation + 2) % 4);
BadMap("invalid rotation", m => m.rooms[0].rotation = -1);
BadMap("nonadjacent join", m => m.joins[0].b = m.rooms.Length - 1);
BadMap("duplicate reversed join", m => m.joins[1] = new Join { a = 1, b = 0 });
BadMap("unsafe start", m => m.markers[0].x = 6);
BadMap("repeated switch", m => m.gates[1].switches[1] = m.gates[1].switches[0]);
BadMap("missing switch", m => m.gates[0].switches[0] = m.markers.Length);
BadMap("non-switch", m => m.gates[0].switches[0] = 0);
BadMap("self-locked switch", m => {
    var room = m.markers[m.gates[0].switches[0]].room;
    m.gates[0].join = Array.FindIndex(m.joins, j => j.b == room);
});
BadMap("circular gate dependencies", m => {
    var a = m.gates[0].switches;
    var b = m.gates[1].switches;
    (a[0], b[0]) = (b[0], a[0]);
});
BadMap("bypass", m => m.gates[1].join = m.joins.Length - 1);
BadMap("inaccessible exit", m => {
    int exit = m.markers.Single(p => p.kind == "exit").room;
    m.joins = m.joins.Where(j => j.b != exit).ToArray();
});

void BadCatalog(string label, Action<Catalog> breakCatalog)
{
    var broken = Load();
    breakCatalog(broken);
    Broken(label, () => Dungeon.ValidateCatalog(broken));
}

BadCatalog("duplicate ID", a => a.designs[1].id = a.designs[0].id);
BadCatalog("open edge", a => a.designs[0].tiles[12] = "#####...#####");
BadCatalog("blocked throat", a => a.designs[0].tiles[1] = "#....###....#");
BadCatalog("isolated interior", a => a.designs[0].tiles[6] = "############.");
BadCatalog("wall spawn", a => a.designs[0].spots[0].x = -3);
BadCatalog("empty rotation set", a => a.designs[0].rotations = Array.Empty<int>());
Console.WriteLine($"Invalid maps and catalogs rejected: {rejected}");

// Remove the north/south shortcut variants to force retries on quarter-turned plans.
// The fixed fallback faces north and uses east/west shortcuts.
var limited = Load();
foreach (var d in limited.designs.Where(d => d.role == "shortcut")) d.rotations = new[] { 1 };
bool retried = false, fellBack = false;
for (int seed = 0; seed < 256 && !(retried && fellBack); seed++)
{
    var log = new List<string>();
    var m = Dungeon.Generate(limited, seed, log.Add);
    Dungeon.Validate(limited, m);
    Check(m.seed == seed && m.gates.Length == 2, "Retry lost requested seed or objectives");
    if (log.Count > Dungeon.Attempts)
    {
        Check(log.Count == Dungeon.Attempts + 1 && log.Last().Contains("fallback"), "Unbounded retries");
        fellBack = true;
    }
    else if (log.Count > 0) retried = true;
}
Check(retried && fellBack, "Did not exercise retry and fallback");
Console.WriteLine("Restricted catalog fixture: bounded retry and fallback verified");

// Include signed seed boundaries and use a hostile negative sign to catch culture-dependent JSON.
var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
culture.NumberFormat.NegativeSign = "negative";
CultureInfo.CurrentCulture = culture;
foreach (int seed in new[] { int.MinValue, -756, -1, 0, int.MaxValue })
{
    string json = Dungeon.Json(Dungeon.Generate(c, seed));
    Check(Read(json).seed == seed, "Signed seed drift");
    Check(json == Dungeon.Json(Dungeon.Generate(c, seed)), "Unstable generation");
}
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

const int count = 1000;
int failures = 0, retries = 0, fallbacks = 0, solved = 0, min = int.MaxValue, max = 0;
var layouts = new HashSet<string>();
var designs = new HashSet<string>();
for (int seed = 0; seed < count; seed++)
{
    try
    {
        var m = Dungeon.Generate(c, seed, s => {
            if (s.Contains("fallback")) fallbacks++;
            else retries++;
            Console.Error.WriteLine(s);
        });
        Dungeon.Validate(c, m);
        Check(m.seed == seed && m.gates.Length == 2 && m.gates[0].switches.Length == 1 &&
            m.gates[1].switches.Length == 2, "Wrong generated objectives");
        Check(m.rooms.Length <= 38, "Room count exceeds budget");
        Check(Dungeon.Json(m) == Dungeon.Json(Dungeon.Generate(c, seed)), "Unstable map bytes");
        foreach (var room in m.rooms) designs.Add(room.id);
        int distance = Grid.Solve(c, m);
        min = Math.Min(min, distance);
        max = Math.Max(max, distance);
        solved++;
        m.seed = 0; // Never count an otherwise identical course as distinct based on seed.
        layouts.Add(Dungeon.Hash(Dungeon.Json(m)));
    }
    catch (Exception e)
    {
        Console.Error.WriteLine($"seed {seed}: {e}");
        failures++;
    }
}
Console.WriteLine($"seeds={count} failures={failures} rejectedAttempts={retries} fallback={fallbacks}/{count} " +
    $"duplicates={solved - layouts.Count} gridSolved={solved} designs={designs.Count} shortestTiles={min}..{max}");
Check(failures == 0 && solved == count && fallbacks == 0 && layouts.Count == count, "Seed regression");

using System;
using System.Collections.Generic;
using System.IO;

namespace Starfall
{
    public static partial class Dungeon
    {
        static void Require(bool predicate, string message)
        {
            if (!predicate) throw new InvalidDataException(message);
        }

        static bool IsId(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 32) return false;
            foreach (char ch in text)
                if (!(ch >= 'a' && ch <= 'z' || ch >= '0' && ch <= '9' || ch == '_' || ch == '-'))
                    return false;
            return true;
        }

        public static void ValidateCatalog(Catalog c)
        {
            Require(c != null && c.content == Content && c.designs != null && c.designs.Length > 0,
                "Unsupported or missing room catalog");
            var ids = new HashSet<string>();
            foreach (var d in c.designs)
            {
                Require(d != null && IsId(d.id) && ids.Add(d.id), "Invalid or duplicate room id");
                Require(IsId(d.role) && !string.IsNullOrEmpty(d.ports), "Missing role or ports in " + d.id);
                foreach (char ch in d.ports)
                    Require(Directions.IndexOf(ch) >= 0 && d.ports.IndexOf(ch) == d.ports.LastIndexOf(ch),
                        "Invalid or repeated port in " + d.id);
                Require(d.rotations != null && d.rotations.Length > 0, "Missing rotations in " + d.id);
                foreach (int turn in d.rotations)
                    Require(turn >= 0 && turn < 4 && Array.IndexOf(d.rotations, turn) == Array.LastIndexOf(d.rotations, turn),
                        "Invalid or repeated rotation in " + d.id);

                ValidateFloor(d);
                Require(d.spots != null, "Missing spots in " + d.id);
                var occupied = new HashSet<int>();
                foreach (var s in d.spots)
                {
                    Require(s != null && (s.kind == "start" || s.kind == "exit" || s.kind == "switch" ||
                        s.kind == "melee" || s.kind == "ranged" || s.kind == "heal" || s.kind == "upgrade"),
                        "Unknown marker in " + d.id);
                    Require(s.x > -Radius && s.x < Radius && s.y > -Radius && s.y < Radius &&
                        d.tiles[Radius - s.y][Radius + s.x] == '.' && occupied.Add(s.y * Size + s.x),
                        "Unsafe spawn in " + d.id);
                }
            }
        }

        // Prove every interior tile is connected even with all sockets sealed.
        // Reopening any subset of sockets then preserves that component.
        static void ValidateFloor(Design d)
        {
            Require(d.tiles != null && d.tiles.Length == Size, "Bad height in " + d.id);
            int first = -1, count = 0;
            var floor = new bool[Size * Size];
            for (int row = 0; row < Size; row++)
            {
                string line = d.tiles[row];
                Require(line != null && line.Length == Size, "Bad width in " + d.id);
                for (int col = 0; col < Size; col++)
                {
                    char ch = line[col];
                    Require(ch == '.' || ch == '#', "Bad tile");
                    int x = col - Radius, y = Radius - row;
                    if (Math.Abs(x) == Radius || Math.Abs(y) == Radius)
                    {
                        bool door = Math.Min(Math.Abs(x), Math.Abs(y)) <= 1 &&
                            d.ports.IndexOf(Directions[Direction(x, y)]) >= 0;
                        Require(door == (ch == '.'), "Boundary disagrees with port in " + d.id);
                    }
                    else if (ch == '.')
                    {
                        first = row * Size + col;
                        floor[first] = true;
                        count++;
                    }
                }
            }

            Require(first >= 0, "Empty room " + d.id);
            foreach (char ch in d.ports)
                for (int lateral = -1; lateral <= 1; lateral++)
                {
                    int x = lateral, y = Radius - 1;
                    Rotate(ref x, ref y, Directions.IndexOf(ch));
                    Require(floor[(Radius - y) * Size + Radius + x], "Blocked throat in " + d.id);
                }

            var queue = new Queue<int>();
            void Visit(int index)
            {
                if (!floor[index]) return;
                floor[index] = false;
                queue.Enqueue(index);
                count--;
            }
            Visit(first);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Visit(i - 1);
                Visit(i + 1);
                Visit(i - Size);
                Visit(i + Size);
            }
            Require(count == 0, "Disconnected floor in " + d.id);
        }

        public static void Validate(Catalog c, Map m)
        {
            ValidateCatalog(c);
            ValidateMap(c, m);
        }

        static void ValidateMap(Catalog c, Map m)
        {
            Require(m != null && m.schema == Schema && m.generator == Version && m.rules == Rules &&
                m.content == c.content, "Unsupported map version");
            Require(m.rooms != null && m.rooms.Length >= 5 && m.rooms.Length <= 64 &&
                m.joins != null && m.joins.Length >= 4 && m.joins.Length <= 128 &&
                m.markers != null && m.markers.Length >= 4 && m.markers.Length <= 256 &&
                m.gates != null && m.gates.Length >= 1 && m.gates.Length <= 4, "Map array size out of range");
            var occupied = new HashSet<int>();
            int n = m.rooms.Length;
            var neighbours = new List<int>[n];
            for (int i = 0; i < n; i++)
            {
                var r = m.rooms[i];
                Require(r != null && r.x >= -64 && r.x <= 64 && r.y >= -64 && r.y <= 64 &&
                    occupied.Add(r.y * 129 + r.x), "Overlapping room or invalid position");
                Require(Array.IndexOf(Lookup(c, r.id).rotations, r.rotation) >= 0, "Invalid room rotation");
                neighbours[i] = new List<int>(4);
            }
            var doors = new int[n, n];
            foreach (var j in m.joins)
            {
                Require(j != null && j.a >= 0 && j.a < n && j.b >= 0 && j.b < n &&
                    !neighbours[j.a].Contains(j.b), "Invalid or duplicate join");
                var a = m.rooms[j.a];
                var b = m.rooms[j.b];
                int dx = b.x - a.x, dy = b.y - a.y;
                Require(Math.Abs(dx) + Math.Abs(dy) == 1, "Non-adjacent rooms");
                Require(Walkable(c, m, j.a, dx * Radius, dy * Radius) &&
                    Walkable(c, m, j.b, -dx * Radius, -dy * Radius), "Mismatched doorways");
                neighbours[j.a].Add(j.b);
                neighbours[j.b].Add(j.a);
            }

            // Placements are bound to the exact rotated catalog anchors.
            var expected = Assemble(c, m.seed, m.rooms, m.joins).markers;
            Require(expected.Length == m.markers.Length, "Missing or unexpected marker");
            int start = -1, end = -1, numSwitches = 0, upgrades = 0;
            var switchBits = new int[n];
            for (int i = 0; i < expected.Length; i++)
            {
                var s = m.markers[i];
                var e = expected[i];
                Require(s != null && s.kind == e.kind && s.room == e.room && s.x == e.x && s.y == e.y,
                    "Misplaced spawn or marker order mismatch");
                switch (s.kind)
                {
                    case "start": Require(start == -1, "Duplicate start"); start = s.room; break;
                    case "exit": Require(end == -1, "Duplicate exit"); end = s.room; break;
                    case "upgrade": upgrades++; break;
                    case "switch": numSwitches++; break;
                }
            }
            Require(start >= 0 && end >= 0 && start != end && upgrades == 1, "Expected one start, exit and upgrade");
            foreach (var s in m.markers)
                Require(s.room != start || (s.kind != "ranged" && s.kind != "melee"), "Enemy at start");

            int bit = 1;
            foreach (var g in m.gates)
            {
                Require(g != null && g.join >= 0 && g.join < m.joins.Length &&
                    g.switches != null && (g.switches.Length == 1 || g.switches.Length == 2), "Invalid gate");
                var j = m.joins[g.join];
                Require(doors[j.a, j.b] == 0, "Duplicate gate");
                foreach (int i in g.switches)
                {
                    Require(i >= 0 && i < expected.Length && expected[i].kind == "switch", "Wrong switch link");
                    int room = expected[i].room;
                    Require(switchBits[room] == 0, "Repeated switch room");
                    switchBits[room] = bit;
                    doors[j.a, j.b] |= bit;
                    bit <<= 1;
                    numSwitches--;
                }
                doors[j.b, j.a] = doors[j.a, j.b];
            }
            Require(numSwitches == 0, "Unlinked switch");
            Solve(start, end, neighbours, switchBits, doors, bit);
        }

        // A graph vertex represents a proven connected floor. A second dimension records
        // which switches have actually been reached, so traversing a cycle cannot unlock a door.
        static void Solve(int start, int end, List<int>[] neighbours, int[] switches, int[,] doors, int states)
        {
            int n = neighbours.Length;
            var visited = new bool[states, n];
            var queue = new Queue<int>();
            void Push(int room, int mask)
            {
                if (visited[mask, room]) return;
                visited[mask, room] = true;
                queue.Enqueue(mask * n + room);
            }

            Push(start, 0);
            while (queue.Count > 0)
            {
                int state = queue.Dequeue();
                int room = state % n, mask = state / n;
                Require(room != end || mask == states - 1, "Exit bypasses a required switch");
                // Passing a pedestal is different from activating it. Explore both so an
                // unguarded path through a switch room cannot conceal a gate bypass.
                Push(room, mask | switches[room]);
                foreach (int next in neighbours[room])
                    if ((mask & doors[room, next]) == doors[room, next]) Push(next, mask);
            }
            for (int room = 0; room < n; room++)
                Require(visited[states - 1, room], "Unreachable room, switch or exit");
        }
    }
}

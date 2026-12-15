using System;
using System.Collections.Generic;
using System.IO;

namespace Starfall
{
    public static partial class Dungeon
    {
        public const int Attempts = 4;

        public static Map Generate(Catalog c, int seed, Action<string> log = null)
        {
            ValidateCatalog(c);
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                try
                {
                    var m = new Layout(c, seed, attempt).Build();
                    ValidateMap(c, m);
                    return m;
                }
                catch (InvalidDataException e)
                {
                    log?.Invoke($"seed={seed} attempt={attempt + 1} rejected: {e.Message}");
                }
            }

            // Fixed choices give a tested two-gate course. Keep the requested seed in the
            // metadata and still validate against today's catalog. Never emit invalid data.
            log?.Invoke($"seed={seed} fallback");
            var backup = new Layout(c, seed, -1).Build();
            ValidateMap(c, backup);
            return backup;
        }

        sealed class Layout
        {
            sealed class Node
            {
                public int x, y;
                public string role;
                public string ports = "";
            }

            readonly Catalog catalog;
            readonly int seed;
            readonly bool fallback;
            readonly List<Node> nodes = new List<Node>();
            readonly List<Join> joins = new List<Join>();
            ulong state;

            public Layout(Catalog catalog, int seed, int attempt)
            {
                this.catalog = catalog;
                this.seed = seed;
                fallback = attempt < 0;
                state = unchecked((uint)seed | (ulong)(uint)attempt << 32);
            }

            // SplitMix64 with explicit wraparound. Fallback always takes option zero.
            int Pick(int count)
            {
                if (fallback) return 0;
                unchecked
                {
                    ulong z = state += 0x9e3779b97f4a7c15UL;
                    z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
                    z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
                    return (int)((z ^ (z >> 31)) % (ulong)count);
                }
            }
            int Sign() => Pick(2) == 0 ? 1 : -1;

            public Map Build()
            {
                // Plan the spine first. Each bend occurs at least two rows away from
                // either fork, leaving a three-row band for levers and return paths.
                nodes.Add(new Node { role = "entrance" });
                int first = Leg(0, 1, "junction");
                int second = Leg(first, 2, "fork");
                Leg(second, 2, "exit");

                int solo = Branch(first, Sign(), true, 2);
                int side = Sign();
                int left = Branch(second, side, true, 1);
                int right = Branch(second, -side, false, 0);
                Reward(first, second);

                // Rotate the complete plan before fitting a catalog design to every
                // required socket. Iteration order is the catalog order, then turns.
                int orientation = Pick(4);
                var rooms = new Room[nodes.Count];
                for (int i = 0; i < rooms.Length; i++) rooms[i] = Fit(i, rooms, orientation);
                var m = Assemble(catalog, seed, rooms, joins.ToArray());
                // On the spine, join i goes from room i to room i+1.
                m.gates = new[] { Lock(m, first, solo), Lock(m, second, left, right) };
                return m;
            }

            int Leg(int from, int rise, string target)
            {
                int direction = Sign(), run = 1 + Pick(2);
                for (int i = 0; i < rise; i++) from = Add(from, 0, 1);
                for (int i = 0; i < run; i++) from = Add(from, direction, 0);
                from = Add(from, 0, 1);
                return Add(from, 0, 1, target);
            }

            int Branch(int fork, int sign, bool shortcut, int remaining)
            {
                int a = Add(fork, sign, 0, shortcut ? "fork" : "combat");
                int b = Add(a, sign, 0, shortcut ? "shortcut" : "combat");
                int c = Add(b, sign, 0, shortcut ? "fork" : "combat");
                int bend = Sign();
                if (shortcut)
                {
                    // Trading two additional rooms for a safe heal is optional.
                    int detour = Add(a, 0, bend, "haven");
                    detour = Add(detour, sign, 0, "reward");
                    detour = Add(detour, sign, 0, "haven");
                    Connect(detour, c);
                }
                int last = c;
                // Reserve one puzzle, one final cache and four rooms per arm still to come.
                if (nodes.Count + 2 + remaining * 4 < 38 && Pick(2) == 1) last = Add(c, sign, 0);
                return Pick(2) == 0 ? Add(last, sign, 0, "puzzle") : Add(last, 0, -bend, "puzzle");
            }

            void Reward(int first, int second)
            {
                // Grow a cache off an unused edge of the spine between the two locks.
                int side = Sign();
                for (int i = first + 1; i < second; i++)
                {
                    if (Free(nodes[i].x + side, nodes[i].y))
                    {
                        Add(i, side, 0, "reward");
                        return;
                    }
                }
                throw new InvalidDataException("No open edge for reward");
            }

            bool Free(int x, int y)
            {
                foreach (var n in nodes) if (n.x == x && n.y == y) return false;
                return true;
            }

            int Add(int from, int dx, int dy, string role = "combat")
            {
                int x = nodes[from].x + dx, y = nodes[from].y + dy;
                Require(Free(x, y), "Room overlap in plan");
                int index = nodes.Count;
                nodes.Add(new Node { role = role, x = x, y = y });
                Connect(from, index);
                return index;
            }

            void Connect(int a, int b)
            {
                int dir = Direction(nodes[b].x - nodes[a].x, nodes[b].y - nodes[a].y);
                nodes[a].ports += Directions[dir];
                nodes[b].ports += Directions[(dir + 2) % 4];
                joins.Add(new Join { a = a, b = b });
            }

            Room Fit(int index, Room[] rooms, int orientation)
            {
                Node n = nodes[index];
                int x = n.x, y = n.y;
                Rotate(ref x, ref y, orientation);
                var room = new Room { x = x, y = y };
                // Prefer variety at joins and distinct puzzle silhouettes across the map.
                var recent = new HashSet<string>();
                for (int i = 0; i < index; i++)
                    if ((n.role == "puzzle" && nodes[i].role == n.role) ||
                        Math.Abs(n.x - nodes[i].x) + Math.Abs(n.y - nodes[i].y) == 1)
                        recent.Add(rooms[i].id);
                int count = 0;
                bool repeating = true;
                foreach (var d in catalog.designs)
                {
                    if (d.role != n.role) continue;
                    bool repeat = recent.Contains(d.id);
                    if (!repeating && repeat) continue;
                    foreach (int turn in d.rotations)
                    {
                        bool fits = true;
                        foreach (char port in n.ports)
                        {
                            int local = (Directions.IndexOf(port) + orientation + 4 - turn) % 4;
                            if (d.ports.IndexOf(Directions[local]) < 0) fits = false;
                        }
                        if (!fits) continue;
                        if (repeating && !repeat)
                        {
                            count = 0;
                            repeating = false;
                        }
                        // Reservoir sampling avoids allocations for candidate lists.
                        count++;
                        if (count > 1 && (fallback || Pick(count) != 0)) continue;
                        room.id = d.id;
                        room.rotation = turn;
                    }
                }
                Require(count > 0, "No matching design for " + n.role + " " + n.ports);
                return room;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace Starfall
{
    public static partial class Dungeon
    {
        public const int Schema = 1, Radius = 6, Size = Radius * 2 + 1;
        public const string Version = "1", Rules = "1", Content = "1";
        const string Directions = "NESW";

        // Tile coordinates are relative to each room centre, positive Y north.
        public static bool Walkable(Catalog c, Map m, int room, int x, int y)
        {
            if (x < -Radius || x > Radius || y < -Radius || y > Radius) return false;
            var r = m.rooms[room];
            if (Math.Abs(x) == Radius || Math.Abs(y) == Radius)
            {
                // Every unconnected opening becomes a full wall, even beside a neighbour.
                int dir = Direction(x, y);
                bool open = false;
                foreach (var j in m.joins)
                {
                    if (j.a != room && j.b != room) continue;
                    var other = m.rooms[j.a == room ? j.b : j.a];
                    if (Direction(other.x - r.x, other.y - r.y) != dir) continue;
                    open = true;
                    break;
                }
                if (!open) return false;
            }
            Rotate(ref x, ref y, 4 - r.rotation);
            return Lookup(c, r.id).tiles[Radius - y][Radius + x] == '.';
        }

        // Each clockwise turn sends north to east.
        static void Rotate(ref int x, ref int y, int turns)
        {
            for (int i = 0; i < turns; ++i)
            {
                int oldX = x;
                x = y;
                y = -oldX;
            }
        }

        static int Direction(int dx, int dy) =>
            Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? 1 : 3) : (dy > 0 ? 0 : 2);

        static Design Lookup(Catalog c, string id)
        {
            foreach (var d in c.designs)
                if (d.id == id) return d;
            throw new InvalidDataException("Unknown room " + id);
        }

        public static Map Tutorial(Catalog c)
        {
            ValidateCatalog(c);
            // The altar's long outer gallery competes with the shorter, guarded south return.
            var rooms = new[]
            {
                new Room { id = "atrium", x = 0, y = 0 },
                new Room { id = "dial", x = 0, y = 1 },
                new Room { id = "altar", x = 1, y = 1 },
                new Room { id = "gauntlet", x = 1, y = 0 },
                new Room { id = "spire", x = 0, y = 2 }
            };
            var joins = new[]
            {
                new Join { a = 0, b = 1 }, new Join { a = 1, b = 2 },
                new Join { a = 2, b = 3 }, new Join { a = 3, b = 0 },
                new Join { a = 1, b = 4 }
            };
            var m = Assemble(c, 0, rooms, joins);
            m.gates = new[] { Lock(m, 4, 2) };
            ValidateMap(c, m);
            return m;
        }

        static Map Assemble(Catalog c, int seed, Room[] rooms, Join[] joins)
        {
            var markers = new List<Marker>();
            for (int i = 0; i < rooms.Length; i++)
                foreach (var spot in Lookup(c, rooms[i].id).spots)
                {
                    int x = spot.x, y = spot.y;
                    Rotate(ref x, ref y, rooms[i].rotation);
                    markers.Add(new Marker { room = i, x = x, y = y, kind = spot.kind });
                }
            return new Map {
                schema = Schema, generator = Version, content = Content, rules = Rules, seed = seed,
                rooms = rooms, joins = joins, markers = markers.ToArray()
            };
        }

        static Gate Lock(Map map, int join, params int[] rooms)
        {
            int[] switches = new int[rooms.Length];
            for (int i = 0; i < rooms.Length; i++)
            {
                int room = rooms[i];
                switches[i] = Array.FindIndex(map.markers, s => s.room == room && s.kind == "switch");
            }
            return new Gate { join = join, switches = switches };
        }
    }
}

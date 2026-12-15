using System;
using System.Collections.Generic;
using System.Linq;
using Starfall;

// Independent tile-level oracle. Flatten the same Walkable mask used by the game.
// Neighbours are inferred from world positions, never from the generator's graph.
// A gate blocks its three crossing tiles until all of its switches have been hit.
static class Grid
{
    public static int Solve(Catalog c, Map m)
    {
        const int size = Dungeon.Size, half = Dungeon.Radius;
        int minX = m.rooms.Min(r => r.x), minY = m.rooms.Min(r => r.y);
        int width = size * (m.rooms.Max(r => r.x) - minX + 1) + 2;
        int height = size * (m.rooms.Max(r => r.y) - minY + 1) + 2;
        int tiles = width * height;

        int Cell(int room, int x, int y)
        {
            int col = (m.rooms[room].x - minX) * size + half + x + 1;
            int row = (m.rooms[room].y - minY) * size + half + y + 1;
            return row * width + col;
        }
        int Position(Marker p) => Cell(p.room, p.x, p.y);

        var floor = new bool[tiles];
        for (int room = 0; room < m.rooms.Length; room++)
        for (int x = -half; x <= half; x++)
        for (int y = -half; y <= half; y++)
            floor[Cell(room, x, y)] = Dungeon.Walkable(c, m, room, x, y);

        int start = Position(m.markers.Single(p => p.kind == "start"));
        int exit = Position(m.markers.Single(p => p.kind == "exit"));
        var switches = new int[tiles];
        var locks = new int[tiles];
        int states = 1;
        foreach (var gate in m.gates)
        {
            int required = 0;
            foreach (int marker in gate.switches)
            {
                switches[Position(m.markers[marker])] = states;
                required |= states;
                states *= 2;
            }
            var j = m.joins[gate.join];
            int dx = m.rooms[j.b].x - m.rooms[j.a].x;
            int dy = m.rooms[j.b].y - m.rooms[j.a].y;
            for (int k = -1; k <= 1; k++)
                locks[Cell(j.a, dx * half + dy * k, dy * half + dx * k)] = required;
        }

        var visited = new bool[states * tiles];
        var masks = new bool[states];
        var q = new Queue<int>();
        void Visit(int tile, int state)
        {
            if (!floor[tile] || (locks[tile] & state) != locks[tile]) return;
            int key = state * tiles + tile;
            if (visited[key]) return;
            visited[key] = true;
            q.Enqueue(key);
        }
        Visit(start, 0);
        int shortest = -1;
        for (int step = 0; q.Count > 0; step++)
        {
            for (int left = q.Count; left > 0; left--)
            {
                int next = q.Dequeue();
                int tile = next % tiles, state = next / tiles;
                masks[state] = true;
                if (tile == exit)
                {
                    if (state != 7) throw new Exception("Gate bypass");
                    if (shortest < 0) shortest = step;
                }
                Visit(tile, state | switches[tile]);
                Visit(tile - 1, state);
                Visit(tile + 1, state);
                Visit(tile - width, state);
                Visit(tile + width, state);
            }
        }
        if (shortest < 0 || !masks[3] || !masks[5]) throw new Exception("Exit or switch order inaccessible");
        return shortest - 3; // Three interaction steps, independent of path length.
    }
}

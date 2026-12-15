using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public static class Route
    {
        static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        // Used both for floor pulses and exercising the same route as a player.
        public static List<Vector2> Path(Trial trial, Vector2 from, Vector2 to)
        {
            var start = Trial.Cell(from);
            var end = Trial.Cell(to);
            var queue = new Queue<Vector2Int>();
            var via = new Dictionary<Vector2Int,Vector2Int>();
            queue.Enqueue(start);
            via.Add(start,start);
            while (queue.Count != 0)
            {
                var current = queue.Dequeue();
                if (current == end)
                {
                    var result = new List<Vector2>();
                    while (current != start)
                    {
                        result.Add((Vector2)current*2);
                        current = via[current];
                    }
                    result.Reverse();
                    return result;
                }
                foreach (var offset in Directions)
                {
                    var next = current + offset;
                    if (!trial.floor.Contains(next) || via.ContainsKey(next) ||
                        !trial.Clear((Vector2)(current + next))) continue;
                    via.Add(next,current);
                    queue.Enqueue(next);
                }
            }
            return null;
        }
    }
}

using System;

namespace Starfall
{
    // Public fields only. Unity JsonUtility and the CLI bind the same wire format.
    [Serializable] public sealed class Catalog
    {
        public string content;
        public Design[] designs;
    }

    [Serializable] public sealed class Design
    {
        public string id, role, ports;
        public int[] rotations;
        public string[] tiles;
        public Spot[] spots;
    }

    [Serializable] public sealed class Spot
    {
        public string kind;
        public int x, y;
    }

    [Serializable] public sealed class Map
    {
        public int schema;
        public string generator, content, rules;
        public int seed;
        public Room[] rooms;
        public Join[] joins;
        public Marker[] markers;
        public Gate[] gates;
    }

    [Serializable] public sealed class Room
    {
        public string id;
        public int x, y, rotation;
    }

    [Serializable] public sealed class Join
    {
        public int a, b;
    }

    [Serializable] public sealed class Marker
    {
        public string kind;
        public int room, x, y;
    }

    [Serializable] public sealed class Gate
    {
        public int join;
        public int[] switches;
    }
}

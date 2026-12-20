using System;

namespace EscapeFromSahur
{
    [Serializable] public class Catalog
    {
        public int schema = 1;
        public Room[] rooms;
        public string[] edges, hides;
        public Placement[] spawns, sites;
        public Mode[] modes;
        public TableRow[] achievements, clips, cues;
    }

    [Serializable] public class Room
    {
        public string id, name;
        public float[] center;
    }

    [Serializable] public class Placement
    {
        public string id;
        public string[] rooms;
    }

    [Serializable] public class Mode
    {
        public string id;
        public int lives, batteries;
        public float speed, hearing, vision, memory, checkChance, cooldown, reward, grace;
        public bool glass;
    }

    [Serializable] public class TableRow
    {
        public string key;
        public string[] fields;
    }
}

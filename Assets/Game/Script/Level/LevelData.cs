using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace CarJam
{
    [Serializable]
    public sealed class LevelData
    {
        public int level;
        public string diff;
        public int size;
        public float timer;
        public bool tutorial;
        public List<CellData> map;
    }

    [Serializable]
    public sealed class CellData
    {
        public string t;
        public int r;
        public string o;
        public int? d;
        public JObject props;
    }
}

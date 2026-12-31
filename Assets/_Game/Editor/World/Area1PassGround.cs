using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// The mountain pass's ground (spec-area-1-design-mountain-pass). <c>Tools/World/pass_plan.py --export</c> works the heights out
    /// from <c>pass.json</c> and writes them to <c>pass-ground.bin</c>: the whole western terrain, and the box of the valley the pass
    /// reaches into, as absolute heights. This class only reads them, so the shapes live in one place. It also says where the pass
    /// has roads, bare rock and no trees, for both terrains.
    /// </summary>
    public sealed class Area1PassGround
    {
        public const string FILE = "docs/World/Areas/area-001/pass-ground.bin", DATA = "docs/World/Areas/area-001/pass.json";
        private const int MAGIC = 0x53534150;
        private const float MIN_Y = -30f, HEIGHT = 600f, SIZE = 1000f;
        private const float VIEW_TREE = 14f;    // a grown tree's height, for a spot in the corner's view that has none yet

        public readonly struct Way
        {
            public readonly string Id;
            public readonly Vector2[] Points;
            public readonly float Half;
            public Way(string id, Vector2[] points, float half) { Id = id; Points = points; Half = half; }
            public bool Road => Id.StartsWith("pass-road", StringComparison.Ordinal);
        }

        public int Resolution { get; private set; }
        /// <summary>The western terrain's heights in metres, rows along z.</summary>
        public float[,] West { get; private set; }
        public IReadOnlyList<Way> Ways => _ways;
        public IReadOnlyList<(string id, Vector2 center, Vector2 size)> Shelves => _shelves;

        private readonly List<Way> _ways = new List<Way>();
        private readonly List<(string id, Vector2 center, Vector2 size)> _shelves = new List<(string, Vector2, Vector2)>();
        private int _boxX, _boxZ;
        private float[,] _box;
        private Vector2[] _gorge, _slide, _slideWay;
        private float _slideWayHalf;
        private Vector2 _eye, _bearings;
        private float _eyeY, _viewTo, _viewAim, _wayClear, _shelfClear;

        /// <summary>False with a problem when a file is missing or broken.</summary>
        public static bool TryLoad(out Area1PassGround pass, out string problem)
        {
            pass = null;
            try
            {
                var read = new Area1PassGround();
                read.ReadHeights(Area1TerrainSculpt.PathOf(FILE));
                read.ReadData(JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf(DATA))));
                pass = read;
                problem = null;
                return true;
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is Newtonsoft.Json.JsonException || e is ArgumentException || e is InvalidCastException || e is NullReferenceException)
            {
                problem = $"the mountain pass can't be read ({e.Message})";
                return false;
            }
        }

        private void ReadHeights(string path)
        {
            using var reader = new BinaryReader(File.OpenRead(path));
            if (reader.ReadInt32() != MAGIC) throw new FormatException($"{FILE} is not a pass ground");
            Resolution = reader.ReadInt32();
            _boxX = reader.ReadInt32();
            _boxZ = reader.ReadInt32();
            int width = reader.ReadInt32(), depth = reader.ReadInt32();
            if (reader.BaseStream.Length != 24L + 2L * ((long)Resolution * Resolution + (long)width * depth)) throw new FormatException($"{FILE} has the wrong length");
            West = Grid(reader, Resolution, Resolution);
            _box = Grid(reader, depth, width);
        }

        private static float[,] Grid(BinaryReader reader, int rows, int columns)
        {
            var grid = new float[rows, columns];
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < columns; x++)
                    grid[z, x] = reader.ReadUInt16() / 65535f * HEIGHT + MIN_Y;
            return grid;
        }

        private void ReadData(JObject data)
        {
            Vector2[] Points(JToken list) => list.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
            foreach (JToken way in data["ways"]) if (way["id"] != null) _ways.Add(new Way((string)way["id"], Points(way["points"]), (float)way["half"]));
            foreach (JToken shelf in data["shelves"])
                if (shelf["id"] != null) _shelves.Add(((string)shelf["id"], new Vector2((float)shelf["rect"][0], (float)shelf["rect"][1]), new Vector2((float)shelf["rect"][2], (float)shelf["rect"][3])));
            _gorge = Points(data["gorge"]["points"]);
            _slide = Points(data["slide"]["line"]);
            _slideWay = Points(data["slide"]["way"]["points"]);
            _slideWayHalf = (float)data["slide"]["way"]["half"];
            JToken trees = data["trees"], view = trees["view"];
            (_wayClear, _shelfClear) = ((float)trees["ways"], (float)trees["shelves"]);
            _eye = new Vector2((float)view["from"][0], (float)view["from"][1]);
            _bearings = new Vector2((float)view["bearings"][0], (float)view["bearings"][1]);
            (_eyeY, _viewTo, _viewAim) = ((float)view["eye"], (float)view["to"], (float)view["aim"]);
        }

        /// <summary>True on the valley's ground that belongs to the pass.</summary>
        public bool InValley(Vector2 p)
        {
            float step = SIZE / (Resolution - 1);
            return p.x <= (_boxX + _box.GetLength(1) - 1) * step - SIZE * 0.5f && p.y >= _boxZ * step - SIZE * 0.5f && p.y <= (_boxZ + _box.GetLength(0) - 1) * step - SIZE * 0.5f;
        }

        /// <summary>Puts the pass's ground into the valley's heights (metres, rows along z).</summary>
        public void Apply(float[,] valley)
        {
            for (int z = 0; z < _box.GetLength(0); z++)
                for (int x = 0; x < _box.GetLength(1); x++)
                    valley[z + _boxZ, x + _boxX] = _box[z, x];
        }

        /// <summary>Metres past the edge of the nearest cart road (negative on it).</summary>
        public float RoadDistance(Vector2 p) => Distance(p, w => w.Road);

        /// <summary>Metres past the edge of the nearest way, the path over the slide included.</summary>
        public float WayDistance(Vector2 p) => Mathf.Min(Distance(p, _ => true), Math.PolylineDistance(p, _slideWay, out _) - _slideWayHalf);

        private float Distance(Vector2 p, Func<Way, bool> which)
        {
            float best = float.PositiveInfinity;
            foreach (Way way in _ways) if (which(way)) best = Mathf.Min(best, Math.PolylineDistance(p, way.Points, out _) - way.Half);
            return best;
        }

        public float ShelfDistance(Vector2 p, out string id)
        {
            float best = float.PositiveInfinity;
            id = null;
            foreach ((string shelf, Vector2 center, Vector2 size) in _shelves)
            {
                float d = Math.RectDistance(p, center, size);
                if (d >= best) continue;
                (best, id) = (d, shelf);
            }
            return best;
        }

        public float GorgeDistance(Vector2 p) => p.x > -500f ? float.PositiveInfinity : Math.PolylineDistance(p, _gorge, out _);
        public float SlideDistance(Vector2 p) => Math.PolylineDistance(p, _slide, out _);

        /// <summary>True where no tree may stand: on the ways and shelves, on the slide, and in the corner's view of the camp.</summary>
        public bool TreeFree(Vector2 p, float ground, float tall = VIEW_TREE)
        {
            if (p.x < -200f && (WayDistance(p) < _wayClear || ShelfDistance(p, out _) < _shelfClear || SlideDistance(p) < 26f)) return true;
            Vector2 to = p - _eye;
            float far = to.magnitude, bearing = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            return far > 8f && far < _viewTo && bearing > _bearings.x && bearing < _bearings.y && ground + tall > _eyeY + (_viewAim - _eyeY) * far / 332f;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Editor.World
{
    /// <summary>
    /// State of the camp ground pass (spec-area-1-camp-ground-pass), stored in <c>docs/World/Areas/area-001/camp-ground-edits.bin</c>:
    /// <list type="bullet">
    /// <item>the zones' window (terrain cells) the rest refers to;</item>
    /// <item><see cref="Base"/>: the window's weights before the pass, which zone edges blend over and which cells leaving
    /// the window get back;</item>
    /// <item><see cref="Rules"/> / <see cref="RulesGrass"/>: what the rules painted last time, before hand edits, so a capture
    /// diffs the live terrain against it (never against rules recomputed from a changed file or scene);</item>
    /// <item><see cref="Alpha"/> / <see cref="Grass"/>: hand-edited cells, keyed <c>z * Resolution + x</c>; a stored cell wins
    /// over the rules as a whole;</item>
    /// <item><see cref="PaintedHash"/>: hash of the window as last painted or captured; another live hash means uncaptured
    /// hand edits.</item>
    /// </list>
    /// Window arrays are [z, x(, layer)] with z, x from the window's corner. Pure: no Unity calls but file IO.
    /// </summary>
    public sealed class CampGroundEdits
    {
        public const string FILE = "docs/World/Areas/area-001/camp-ground-edits.bin";
        private const int VERSION = 2;          // 1 had no Rules / RulesGrass
        private const string MAGIC = "CGE1";
        public const int ALPHA_TOLERANCE = 2;   // in 1/255 steps: the terrain stores weights as bytes
        private const int MAX_RESOLUTION = 8192;

        public int Resolution;                  // alphamap and detail resolution the cells index into
        public int X0, Z0, Width, Height;
        public uint PaintedHash;
        public int Layers, Kinds;
        public byte[] Base;                     // [z, x, layer]
        public byte[] Rules;                    // [z, x, layer]
        public byte[] RulesGrass;               // [kind, z, x]
        public readonly Dictionary<int, byte[]> Alpha = new Dictionary<int, byte[]>();
        public readonly Dictionary<int, byte[]> Grass = new Dictionary<int, byte[]>();

        public static byte ToByte(float weight) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(weight * 255f)));

        public bool Contains(int x, int z) => x >= X0 && z >= Z0 && x < X0 + Width && z < Z0 + Height;

        /// <summary>The stored base weights of a terrain cell, or false when the cell is outside the stored window.</summary>
        public bool TryGetBase(int x, int z, float[] weights)
        {
            if (Base == null || !Contains(x, z) || weights.Length != Layers) return false;
            int i = ((z - Z0) * Width + x - X0) * Layers;
            for (int l = 0; l < Layers; l++) weights[l] = Base[i + l] / 255f;
            return true;
        }

        public void SetBase(float[,,] window)
        {
            Layers = window.GetLength(2);
            Base = Pack(window);
        }

        /// <summary>Stores what the rules painted (before hand edits) over the window.</summary>
        public void SetRules(float[,,] window, int[][,] grass)
        {
            Layers = window.GetLength(2);
            Kinds = grass.Length;
            Rules = Pack(window);
            RulesGrass = new byte[Kinds * Height * Width];
            for (int k = 0; k < Kinds; k++)
                for (int z = 0; z < Height; z++)
                    for (int x = 0; x < Width; x++)
                        RulesGrass[(k * Height + z) * Width + x] = (byte)Math.Min(255, grass[k][z, x]);
        }

        /// <summary>
        /// Replaces the hand edits with the window's cells where <paramref name="live"/> differs from the stored
        /// <see cref="Rules"/>: weights by more than the tolerance in any layer, grass counts by anything. Cells outside the
        /// window are dropped. False when there are no stored rules or the arrays don't fit the window.
        /// </summary>
        public bool Recapture(float[,,] live, int[][,] liveGrass)
        {
            if (Rules == null || RulesGrass == null || live.GetLength(0) != Height || live.GetLength(1) != Width
                || live.GetLength(2) != Layers || liveGrass.Length != Kinds) return false;
            Alpha.Clear();
            Grass.Clear();
            for (int z = 0; z < Height; z++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int key = (Z0 + z) * Resolution + X0 + x;
                    int i = (z * Width + x) * Layers;
                    bool paint = false;
                    for (int l = 0; l < Layers && !paint; l++) paint = Math.Abs(Rules[i + l] - ToByte(live[z, x, l])) > ALPHA_TOLERANCE;
                    if (paint)
                    {
                        var w = new byte[Layers];
                        for (int l = 0; l < Layers; l++) w[l] = ToByte(live[z, x, l]);
                        Alpha[key] = w;
                    }

                    bool grass = false;
                    for (int k = 0; k < Kinds && !grass; k++) grass = RulesGrass[(k * Height + z) * Width + x] != liveGrass[k][z, x];
                    if (grass)
                    {
                        var c = new byte[Kinds];
                        for (int k = 0; k < Kinds; k++) c[k] = (byte)Math.Min(255, liveGrass[k][z, x]);
                        Grass[key] = c;
                    }
                }
            }
            return true;
        }

        /// <summary>Lays the stored cells over a window of weights and grass at (x0, z0). Cells outside it are skipped.</summary>
        public int Apply(int resolution, int x0, int z0, float[,,] alpha, int[][,] grass)
        {
            if (resolution != Resolution) return 0;
            int h = alpha.GetLength(0), w = alpha.GetLength(1), layers = alpha.GetLength(2), applied = 0;
            foreach (KeyValuePair<int, byte[]> cell in Alpha)
            {
                int x = cell.Key % resolution - x0, z = cell.Key / resolution - z0;
                if (x < 0 || z < 0 || x >= w || z >= h || cell.Value.Length != layers) continue;
                for (int l = 0; l < layers; l++) alpha[z, x, l] = cell.Value[l] / 255f;
                applied++;
            }
            foreach (KeyValuePair<int, byte[]> cell in Grass)
            {
                int x = cell.Key % resolution - x0, z = cell.Key / resolution - z0;
                if (x < 0 || z < 0 || x >= w || z >= h || cell.Value.Length != grass.Length) continue;
                for (int k = 0; k < grass.Length; k++) grass[k][z, x] = cell.Value[k];
                applied++;
            }
            return applied;
        }

        /// <summary>FNV-1a over a window's weights (as the terrain stores them, bytes) and grass counts.</summary>
        public static uint Hash(float[,,] alpha, int[][,] grass)
        {
            uint h = 2166136261;
            void Add(int v) { unchecked { h = (h ^ (uint)v) * 16777619; } }
            int rows = alpha.GetLength(0), cols = alpha.GetLength(1), layers = alpha.GetLength(2);
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < cols; x++)
                {
                    for (int l = 0; l < layers; l++) Add(ToByte(alpha[z, x, l]));
                    for (int k = 0; k < grass.Length; k++) Add(grass[k][z, x]);
                }
            return h;
        }

        /// <summary>Writes a temporary file, then swaps it in: a failed write never leaves a broken file behind.</summary>
        public void Save(string path = FILE)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = path + ".tmp";
            using (var writer = new BinaryWriter(File.Create(temp)))
            {
                writer.Write(MAGIC.ToCharArray());
                writer.Write(VERSION);
                writer.Write(Resolution);
                writer.Write(X0); writer.Write(Z0); writer.Write(Width); writer.Write(Height);
                writer.Write(PaintedHash);
                writer.Write(Layers);
                writer.Write(Kinds);
                WriteBytes(writer, Base);
                WriteBytes(writer, Rules);
                WriteBytes(writer, RulesGrass);
                WriteCells(writer, Alpha);
                WriteCells(writer, Grass);
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        /// <summary>False with a problem when the file is broken; true with null when there is no file.</summary>
        public static bool TryLoad(out CampGroundEdits edits, out string problem, string path = FILE)
        {
            edits = null;
            problem = null;
            if (!File.Exists(path)) return true;
            try
            {
                using var reader = new BinaryReader(File.OpenRead(path));
                if (new string(reader.ReadChars(MAGIC.Length)) != MAGIC) { problem = $"{path} is not a camp ground edits file"; return false; }
                int version = reader.ReadInt32();
                if (version != 1 && version != VERSION) { problem = $"{path} has version {version}; expected {VERSION}"; return false; }
                var e = new CampGroundEdits
                {
                    Resolution = reader.ReadInt32(),
                    X0 = reader.ReadInt32(), Z0 = reader.ReadInt32(), Width = reader.ReadInt32(), Height = reader.ReadInt32(),
                    PaintedHash = reader.ReadUInt32(),
                    Layers = reader.ReadInt32(),
                };
                if (e.Resolution <= 0 || e.Resolution > MAX_RESOLUTION || e.X0 < 0 || e.Z0 < 0 || e.Width <= 0 || e.Height <= 0
                    || e.X0 + e.Width > e.Resolution || e.Z0 + e.Height > e.Resolution || e.Layers <= 0 || e.Layers > 32)
                {
                    problem = $"{path}: window or resolution out of range";
                    return false;
                }
                long cells = (long)e.Width * e.Height;
                if (version == 1)
                {
                    e.Base = ReadBytes(reader, cells * e.Layers, allowEmpty: true);
                }
                else
                {
                    e.Kinds = reader.ReadInt32();
                    if (e.Kinds <= 0 || e.Kinds > 16) { problem = $"{path}: grass kind count out of range"; return false; }
                    e.Base = ReadBytes(reader, cells * e.Layers, allowEmpty: true);
                    e.Rules = ReadBytes(reader, cells * e.Layers, allowEmpty: true);
                    e.RulesGrass = ReadBytes(reader, cells * e.Kinds, allowEmpty: true);
                }
                ReadCells(reader, e.Alpha, e.Resolution);
                ReadCells(reader, e.Grass, e.Resolution);
                if (reader.BaseStream.Position != reader.BaseStream.Length) { problem = $"{path} has trailing bytes"; return false; }
                edits = e;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException
                || ex is InvalidDataException)
            {
                problem = $"{path} is broken ({ex.Message})";
                return false;
            }
        }

        private byte[] Pack(float[,,] window)
        {
            if (window.GetLength(0) != Height || window.GetLength(1) != Width)
                throw new ArgumentException($"window is {window.GetLength(0)} x {window.GetLength(1)}, expected {Height} x {Width}");
            int layers = window.GetLength(2);
            var bytes = new byte[Height * Width * layers];
            for (int z = 0; z < Height; z++)
                for (int x = 0; x < Width; x++)
                    for (int l = 0; l < layers; l++)
                        bytes[(z * Width + x) * layers + l] = ToByte(window[z, x, l]);
            return bytes;
        }

        private static void WriteBytes(BinaryWriter writer, byte[] bytes)
        {
            writer.Write(bytes?.Length ?? 0);
            if (bytes != null) writer.Write(bytes);
        }

        private static byte[] ReadBytes(BinaryReader reader, long expected, bool allowEmpty)
        {
            int length = reader.ReadInt32();
            if (length == 0 && allowEmpty) return null;
            if (length != expected) throw new InvalidDataException($"a block holds {length} bytes, expected {expected}");
            byte[] bytes = reader.ReadBytes(length);
            if (bytes.Length != length) throw new EndOfStreamException();
            return bytes;
        }

        private static void WriteCells(BinaryWriter writer, Dictionary<int, byte[]> cells)
        {
            writer.Write(cells.Count);
            var keys = new List<int>(cells.Keys);
            keys.Sort(); // same edits, same bytes
            foreach (int key in keys)
            {
                writer.Write(key);
                writer.Write((byte)cells[key].Length);
                writer.Write(cells[key]);
            }
        }

        private static void ReadCells(BinaryReader reader, Dictionary<int, byte[]> cells, int resolution)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > resolution * resolution) throw new InvalidDataException("cell count out of range");
            for (int i = 0; i < count; i++)
            {
                int key = reader.ReadInt32();
                if (key < 0 || key >= resolution * resolution) throw new InvalidDataException($"cell {key} is outside the terrain");
                int length = reader.ReadByte();
                byte[] values = reader.ReadBytes(length);
                if (values.Length != length) throw new EndOfStreamException();
                cells[key] = values;
            }
        }
    }
}

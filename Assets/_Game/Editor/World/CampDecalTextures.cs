using System;
using System.IO;
using Game.Core;
using UnityEditor;
using UnityEngine;
using Kind = Game.Editor.World.CampDecalRules.Kind;

namespace Game.Editor.World
{
    /// <summary>
    /// Builds the camp ground decal textures and materials (spec-area-1-camp-ground-decals): cart ruts, boot prints, a
    /// puddle and an ash ring, each a Base colour (alpha = blend), a Normal and a Mask packed for URP Lit (R metallic 0,
    /// G occlusion, A smoothness: it fills both the metallic and the occlusion slot), for a <c>Game/GroundMark</c> material
    /// on the draped decal meshes of <see cref="CampDecalPlacer"/>. Shapes are drawn from seeded noise; earth colour and fine relief come from the Poly Haven
    /// CC0 mud textures of the camp ground layers, so a decal matches the ground under it. Every run gives the same files.
    /// Materials are made only when missing, so a hand tune survives.
    /// </summary>
    public static class CampDecalTextures
    {
        private const string TAG = "[CampDecals]";

        public const string FOLDER = "Assets/_Game/Art/Environment/Camp/Decals/";
        // URP Lit's ForwardLit pass with fixed alpha blend, no depth write and no other pass (Shaders/GroundMark.shader,
        // generated from URP's Lit.shader). Not URP Lit itself: its material validation moves any queue back to 3000 ± 50.
        public const string SHADER = "Game/GroundMark";
        // Right after the terrain (Geometry-100 = 1900) and before every other opaque (2000+), so whatever lies on the
        // ground and the grass draw over the marks.
        public const int QUEUE = 1950;
        private const string SOURCES = "Assets/_Game/Art/TerrainLayers/Textures/";
        private const float SOURCE_METRES = 2f;   // ground one source texture covers (a strip tile must be a whole number of these)
        private const int SEED = 23;

        /// <summary>How each kind is drawn: texture size, the ground it covers at scale 1, draw order, normal blend.</summary>
        private static readonly (int w, int h, float metresU, float metresV, int order, float normalBlend, bool strip)[] Specs =
        {
            (512, 1024, 1.9f, 4f, 0, 1f, true),      // ruts: two grooves 1.2 m apart, a 4 m tile along the line
            (512, 1024, 1f, 2f, 1, 1f, true),        // prints: three trails, a 2 m tile
            (1024, 1024, 2.6f, 2.6f, 3, 1f, false),  // puddle
            (1024, 1024, 2.9f, 2.9f, 2, 0.6f, false),// ash ring
        };

        public static string Name(Kind kind) => kind.ToString();
        public static string MaterialPath(Kind kind) => $"{FOLDER}M_Decal_{Name(kind)}.mat";
        public static string TexturePath(Kind kind, string map) => $"{FOLDER}T_Decal_{Name(kind)}_{map}.png";

        [MenuItem("Tools/World/Build Camp Decal Textures")]
        public static void BuildMenu()
        {
            if (!TryBuild(out string problem)) GameLog.Error(TAG, $"{problem}; stopped.");
        }

        public static bool TryBuild(out string problem)
        {
            problem = null;
            var shader = Shader.Find(SHADER);
            if (shader == null) { problem = $"{SHADER} is missing"; return false; }
            Texture2D wetColor = null, wetNormal = null, earthColor = null, earthNormal = null;
            try
            {
                if (!TryLoadSource("T_WetMud_BaseColor.jpg", out wetColor, out problem)
                    || !TryLoadSource("T_WetMud_Normal.png", out wetNormal, out problem)
                    || !TryLoadSource("T_TroddenEarth_BaseColor.jpg", out earthColor, out problem)
                    || !TryLoadSource("T_TroddenEarth_Normal.png", out earthNormal, out problem))
                    return false;

                Directory.CreateDirectory(FOLDER);
                foreach (Kind kind in (Kind[])Enum.GetValues(typeof(Kind)))
                {
                    bool wet = kind == Kind.Ruts || kind == Kind.Puddle;
                    Surface s = Draw(kind, wet ? wetColor : earthColor, wet ? wetNormal : earthNormal);
                    Write(kind, s);
                }
                AssetDatabase.Refresh();
                foreach (Kind kind in (Kind[])Enum.GetValues(typeof(Kind))) Import(kind);
                int made = 0;
                foreach (Kind kind in (Kind[])Enum.GetValues(typeof(Kind))) if (MakeMaterial(kind, shader)) made++;
                AssetDatabase.SaveAssets();
                GameLog.Info(TAG, $"Built the decal textures in {FOLDER}; {made} new materials (existing ones kept).");
                return true;
            }
            catch (Exception e)
            {
                problem = $"the build failed ({e.Message})";
                return false;
            }
            finally
            {
                foreach (Texture2D t in new[] { wetColor, wetNormal, earthColor, earthNormal })
                {
                    if (t != null) UnityEngine.Object.DestroyImmediate(t);
                }
            }
        }

        // --- Drawing ----------------------------------------------------------------------------------------------------

        /// <summary>What a kind's painter fills per pixel; turned into the three maps by <see cref="Write"/>.</summary>
        private sealed class Surface
        {
            public int W, H;
            public float MetresU, MetresV;
            public bool Strip;            // wraps along V
            public float[] Height;        // metres, relative
            public float[] Alpha;
            public float[] Darken;        // multiplies the source colour
            public Color[] Tint;          // replaces the source colour by Tint.a
            public float[] Smooth, Occlusion, Detail;   // Detail: strength of the source's fine relief
            public Color[] SourceColor;
            public Vector3[] SourceNormal;
        }

        private static Surface Draw(Kind kind, Texture2D color, Texture2D normal)
        {
            var spec = Specs[(int)kind];
            int n = spec.w * spec.h;
            var s = new Surface
            {
                W = spec.w, H = spec.h, MetresU = spec.metresU, MetresV = spec.metresV, Strip = spec.strip,
                Height = new float[n], Alpha = new float[n], Darken = new float[n], Tint = new Color[n],
                Smooth = new float[n], Occlusion = new float[n], Detail = new float[n],
                SourceColor = new Color[n], SourceNormal = new Vector3[n],
            };
            for (int y = 0; y < s.H; y++)
            {
                for (int x = 0; x < s.W; x++)
                {
                    int i = y * s.W + x;
                    float su = (x + 0.5f) / s.W * s.MetresU / SOURCE_METRES, sv = (y + 0.5f) / s.H * s.MetresV / SOURCE_METRES;
                    s.SourceColor[i] = color.GetPixelBilinear(su, sv);
                    Color nc = normal.GetPixelBilinear(su, sv);
                    s.SourceNormal[i] = new Vector3(nc.r * 2f - 1f, nc.g * 2f - 1f, nc.b * 2f - 1f);
                    s.Darken[i] = 1f;
                    s.Occlusion[i] = 1f;
                    s.Smooth[i] = 0.2f;
                    s.Detail[i] = 0.7f;
                }
            }
            switch (kind)
            {
                case Kind.Ruts: DrawRuts(s); break;
                case Kind.Prints: DrawPrints(s); break;
                case Kind.Puddle: DrawPuddle(s); break;
                default: DrawAsh(s); break;
            }
            return s;
        }

        /// <summary>Two wobbling grooves with pushed-up lips, churned mud between, standing water in the deepest stretches.</summary>
        private static void DrawRuts(Surface s)
        {
            for (int y = 0; y < s.H; y++)
            {
                float v = (y + 0.5f) / s.H;
                float breaks = Mathf.Lerp(0.55f, 1f, Smooth01(Fbm(0.3f, v, 1, 4, 2, SEED + 1), 0.3f, 0.6f));
                for (int x = 0; x < s.W; x++)
                {
                    int i = y * s.W + x;
                    float u = (x + 0.5f) / s.W;
                    float churn = Fbm(u, v, 6, 12, 4, SEED + 2);
                    float depth = 0f, lip = 0f;
                    for (int g = 0; g < 2; g++)
                    {
                        float centre = (g == 0 ? 0.185f : 0.815f) + (Fbm(g * 0.5f, v, 1, 3, 3, SEED + 10 + g) - 0.5f) * 0.05f;
                        float half = 0.05f * Mathf.Lerp(0.8f, 1.25f, Fbm(g * 0.5f + 0.25f, v, 1, 6, 2, SEED + 20 + g));
                        float d = Mathf.Abs(u - centre);
                        depth = Mathf.Max(depth, Smooth01(half, half * 0.35f, d) * Mathf.Lerp(0.75f, 1f, churn));
                        lip = Mathf.Max(lip, Mathf.Exp(-Sq((d - half * 1.55f) / (half * 0.55f))));
                    }
                    float water = Smooth01(0.55f, 0.75f, Fbm(u, v, 3, 8, 3, SEED + 3)) * Smooth01(0.7f, 0.95f, depth);
                    float edge = Smooth01(0f, 0.09f, u) * Smooth01(1f, 0.91f, u);
                    float trodden = 0.35f + 0.2f * churn;
                    s.Height[i] = -0.06f * depth + 0.02f * lip + 0.012f * churn;
                    s.Alpha[i] = Mathf.Clamp01(Mathf.Max(Mathf.Max(depth * 0.95f, lip * 0.6f), trodden) * edge * breaks);
                    s.Darken[i] = Mathf.Lerp(1f, 0.62f, depth) * Mathf.Lerp(1f, 0.55f, water);
                    s.Smooth[i] = Mathf.Lerp(Mathf.Lerp(0.22f, 0.42f, depth), 0.82f, water);
                    s.Occlusion[i] = 1f - 0.3f * depth;
                    s.Detail[i] = Mathf.Lerp(0.8f, 0.1f, water);
                }
            }
        }

        /// <summary>Three trails of boot prints (two fresh, crossing ways; one old and smeared), wrapping along the strip.</summary>
        private static void DrawPrints(Surface s)
        {
            var prints = new System.Collections.Generic.List<(Vector2 at, float angle, bool left, float strength)>();
            void Trail(float across, int steps, bool up, float strength, int seed)
            {
                float step = s.MetresV / steps, phase = Hash01(seed, 0) * step;
                for (int k = 0; k < steps; k++)
                {
                    bool left = (k & 1) == 0;
                    float side = (left ? -1f : 1f) * 0.075f * (up ? 1f : -1f);
                    float jitter = (Hash01(seed, k * 3 + 1) - 0.5f) * 0.03f;
                    float angle = (up ? 0f : 180f) + (left ? -7f : 7f) * (up ? 1f : -1f) + (Hash01(seed, k * 3 + 2) - 0.5f) * 10f;
                    float fade = strength * Mathf.Lerp(0.55f, 1f, Hash01(seed, k * 3 + 3));
                    prints.Add((new Vector2(across + side + jitter, phase + k * step), angle, left, fade));
                }
            }
            Trail(-0.14f, 6, true, 1f, SEED + 30);
            Trail(0.15f, 6, false, 0.9f, SEED + 31);
            Trail(0.01f, 5, true, 0.45f, SEED + 32);

            for (int y = 0; y < s.H; y++)
            {
                for (int x = 0; x < s.W; x++)
                {
                    int i = y * s.W + x;
                    var p = new Vector2(((x + 0.5f) / s.W - 0.5f) * s.MetresU, (y + 0.5f) / s.H * s.MetresV);
                    float inside = 0f, rim = 0f, tread = 0f;
                    foreach (var pr in prints)
                    {
                        for (int wrap = -1; wrap <= 1; wrap++)
                        {
                            Vector2 local = Rotate(p - pr.at - new Vector2(0f, wrap * s.MetresV), -pr.angle);
                            if (local.sqrMagnitude > 0.06f) continue;
                            float sdf = SoleDistance(local, pr.left);
                            float partial = Smooth01(0.25f, 0.5f, Noise2(local.x * 14f + pr.at.x * 7f, local.y * 14f + pr.at.y * 3f));
                            float k = Smooth01(0.006f, -0.006f, sdf) * pr.strength * Mathf.Lerp(0.5f, 1f, partial);
                            if (k > inside) { inside = k; tread = 0.5f + 0.5f * Mathf.Sin(local.y * 2f * Mathf.PI / 0.022f); }
                            rim = Mathf.Max(rim, Mathf.Exp(-Sq((sdf - 0.012f) / 0.008f)) * pr.strength * 0.8f);
                        }
                    }
                    float churn = Fbm((x + 0.5f) / s.W, (y + 0.5f) / s.H, 4, 8, 3, SEED + 33);
                    s.Height[i] = -0.018f * inside * (0.8f + 0.2f * tread) + 0.006f * rim;
                    s.Alpha[i] = Mathf.Clamp01(Mathf.Max(inside * 0.9f, rim * 0.45f) * Mathf.Lerp(0.8f, 1f, churn));
                    s.Darken[i] = Mathf.Lerp(1f, 0.6f, inside);
                    s.Smooth[i] = Mathf.Lerp(0.2f, 0.4f, inside);
                    s.Occlusion[i] = 1f - 0.2f * inside;
                }
            }
        }

        /// <summary>Shallow water with a ragged edge and a band of wet, darker mud round it.</summary>
        private static void DrawPuddle(Surface s)
        {
            var mud = new Color(0.1f, 0.085f, 0.07f, 1f);
            for (int y = 0; y < s.H; y++)
            {
                for (int x = 0; x < s.W; x++)
                {
                    int i = y * s.W + x;
                    Vector2 d = new Vector2((x + 0.5f) / s.W - 0.5f, (y + 0.5f) / s.H - 0.5f);
                    float r = d.magnitude, angle = Mathf.Atan2(d.y, d.x) / (2f * Mathf.PI) + 0.5f;
                    float edge = 0.29f + (Fbm(angle, 0.5f, 5, 1, 3, SEED + 40) - 0.5f) * 0.12f + (Noise2(d.x * 18f, d.y * 18f) - 0.5f) * 0.04f;
                    float water = Smooth01(edge + 0.008f, edge - 0.008f, r);
                    float wet = Smooth01(edge + 0.14f, edge, r) * Mathf.Lerp(0.6f, 1f, Noise2(d.x * 9f + 3f, d.y * 9f));
                    s.Height[i] = -0.012f * wet;
                    s.Alpha[i] = Mathf.Clamp01(Mathf.Max(water * 0.95f, wet * 0.7f));
                    s.Darken[i] = Mathf.Lerp(1f, 0.5f, wet);
                    s.Tint[i] = new Color(mud.r, mud.g, mud.b, water * 0.6f);
                    s.Smooth[i] = Mathf.Lerp(Mathf.Lerp(0.25f, 0.55f, wet), 0.9f, water);
                    s.Detail[i] = Mathf.Lerp(0.7f, 0.08f, water);
                }
            }
        }

        /// <summary>Grey ash with charcoal flecks round a fire, thinning out in blotches onto a ring of hard-trodden earth.</summary>
        private static void DrawAsh(Surface s)
        {
            for (int y = 0; y < s.H; y++)
            {
                for (int x = 0; x < s.W; x++)
                {
                    int i = y * s.W + x;
                    Vector2 d = new Vector2((x + 0.5f) / s.W - 0.5f, (y + 0.5f) / s.H - 0.5f);
                    float r = d.magnitude;
                    float blotch = Noise2(d.x * 7f + 11f, d.y * 7f + 5f) * 0.6f + Noise2(d.x * 19f, d.y * 19f) * 0.4f;
                    float ash = Smooth01(0.44f, 0.18f, r + (blotch - 0.5f) * 0.18f);
                    float trodden = Smooth01(0.49f, 0.4f, r) * Smooth01(0.16f, 0.3f, r) * 0.45f;
                    float fleck = Smooth01(0.72f, 0.8f, Noise2(d.x * 90f, d.y * 90f)) * ash;
                    float grey = 0.36f + 0.12f * Noise2(d.x * 40f + 2f, d.y * 40f);
                    Color ashColor = Color.Lerp(new Color(grey, grey * 0.98f, grey * 0.94f), new Color(0.04f, 0.035f, 0.03f), fleck);
                    s.Height[i] = 0.004f * ash * Noise2(d.x * 60f, d.y * 60f) - 0.004f * trodden;
                    s.Alpha[i] = Mathf.Clamp01(Mathf.Max(ash * 0.95f, trodden));
                    s.Darken[i] = Mathf.Lerp(1f, 0.7f, trodden / 0.45f);
                    s.Tint[i] = new Color(ashColor.r, ashColor.g, ashColor.b, Mathf.Clamp01(ash * 1.2f));
                    s.Smooth[i] = Mathf.Lerp(0.18f, 0.06f, ash);
                    s.Occlusion[i] = 1f - 0.1f * ash;
                    s.Detail[i] = Mathf.Lerp(0.6f, 0.25f, ash);
                }
            }
        }

        /// <summary>Signed distance (metres) to a boot sole 0.28 m long: a forefoot and a heel joined smoothly, the inner
        /// edge straighter than the outer.</summary>
        private static float SoleDistance(Vector2 p, bool left)
        {
            if (!left) p.x = -p.x;
            float fore = Ellipse(p - new Vector2(-0.008f, 0.05f), new Vector2(0.048f, 0.088f));
            float heel = Ellipse(p - new Vector2(0.004f, -0.088f), new Vector2(0.04f, 0.05f));
            float k = 0.03f, h = Mathf.Clamp01(0.5f + 0.5f * (heel - fore) / k);
            return Mathf.Lerp(heel, fore, h) - k * h * (1f - h);
        }

        private static float Ellipse(Vector2 p, Vector2 r)
        {
            float k = new Vector2(p.x / r.x, p.y / r.y).magnitude;
            return (k - 1f) * Mathf.Min(r.x, r.y);
        }

        // --- Writing ----------------------------------------------------------------------------------------------------

        private static void Write(Kind kind, Surface s)
        {
            int n = s.W * s.H;
            var baseColor = new Color[n];
            var normal = new Color[n];
            var mask = new Color[n];
            float du = s.MetresU / s.W, dv = s.MetresV / s.H;
            for (int y = 0; y < s.H; y++)
            {
                for (int x = 0; x < s.W; x++)
                {
                    int i = y * s.W + x;
                    float hx = (s.Height[y * s.W + Mathf.Min(x + 1, s.W - 1)] - s.Height[y * s.W + Mathf.Max(x - 1, 0)]) / (2f * du);
                    int yUp = s.Strip ? (y + 1) % s.H : Mathf.Min(y + 1, s.H - 1), yDown = s.Strip ? (y - 1 + s.H) % s.H : Mathf.Max(y - 1, 0);
                    float hy = (s.Height[yUp * s.W + x] - s.Height[yDown * s.W + x]) / (2f * dv);
                    var shape = new Vector3(-hx, -hy, 1f).normalized;
                    Vector3 detail = Vector3.Lerp(Vector3.forward, s.SourceNormal[i], s.Detail[i]);
                    // Whiteout blend of the shape's normal and the source's fine relief.
                    Vector3 nrm = new Vector3(shape.x + detail.x, shape.y + detail.y, shape.z * detail.z).normalized;
                    normal[i] = new Color(nrm.x * 0.5f + 0.5f, nrm.y * 0.5f + 0.5f, nrm.z * 0.5f + 0.5f, 1f);

                    Color src = s.SourceColor[i] * s.Darken[i];
                    Color c = Color.Lerp(src, s.Tint[i], s.Tint[i].a);
                    baseColor[i] = new Color(c.r, c.g, c.b, s.Alpha[i]);
                    mask[i] = new Color(0f, s.Occlusion[i], 0f, s.Smooth[i]);
                }
            }
            Save(TexturePath(kind, "BaseColor"), s.W, s.H, baseColor, false);
            Save(TexturePath(kind, "Normal"), s.W, s.H, normal, true);
            Save(TexturePath(kind, "Mask"), s.W, s.H, mask, true);
        }

        private static void Save(string path, int w, int h, Color[] pixels, bool linear)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, linear);
            try
            {
                tex.SetPixels(pixels);
                tex.Apply(false);
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        private static void Import(Kind kind)
        {
            bool strip = Specs[(int)kind].strip;
            foreach (string map in new[] { "BaseColor", "Normal", "Mask" })
            {
                string path = TexturePath(kind, map);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException($"{path} was not imported as a texture");
                importer.textureType = map == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = map == "BaseColor";
                importer.alphaSource = map == "Normal" ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = map == "BaseColor";
                importer.mipmapEnabled = true;
                importer.wrapModeU = TextureWrapMode.Clamp;
                importer.wrapModeV = strip ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.anisoLevel = strip ? 4 : 1;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Makes the kind's material when it's missing (true). An existing one is never touched, so a hand tune survives
        /// (one on another shader only gets a warning: delete it to have it rebuilt, then place the decals again).
        /// Drawn at <see cref="QUEUE"/> + the kind's order; blend, depth and passes are fixed by the shader.
        /// </summary>
        private static bool MakeMaterial(Kind kind, Shader shader)
        {
            string path = MaterialPath(kind);
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old != null)
            {
                if (old.shader != shader) GameLog.Warn(TAG, $"{path} is on {old.shader.name}, not {SHADER}: kept; delete it to rebuild it.");
                return false;
            }
            var spec = Specs[(int)kind];
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(kind, "Mask"));
            var m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = true };
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(kind, "BaseColor")));
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(kind, "Normal")));
            m.SetFloat("_BumpScale", spec.normalBlend);
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetFloat("_Smoothness", 1f);             // the map's alpha is the smoothness
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetTexture("_OcclusionMap", mask);
            m.SetFloat("_OcclusionStrength", 1f);
            m.SetFloat("_Surface", 1f);                // the Lit pass writes alpha only for a transparent surface
            m.SetFloat("_ReceiveShadows", 1f);
            m.renderQueue = QUEUE + spec.order;
            AssetDatabase.CreateAsset(m, path);
            return true;
        }

        private static bool TryLoadSource(string file, out Texture2D tex, out string problem)
        {
            tex = null;
            problem = null;
            string path = SOURCES + file;
            if (!File.Exists(path)) { problem = $"source texture {path} is missing"; return false; }
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, file.Contains("Normal"));
            if (!tex.LoadImage(File.ReadAllBytes(path), false))
            {
                UnityEngine.Object.DestroyImmediate(tex);
                tex = null;
                problem = $"{path} could not be read";
                return false;
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            return true;
        }

        // --- Noise ------------------------------------------------------------------------------------------------------

        /// <summary>Value noise that wraps: u over <paramref name="cellsU"/> cells, v over <paramref name="cellsV"/>, both
        /// doubling per octave, so a strip tiles along V (and U) seamlessly. Result about 0..1.</summary>
        private static float Fbm(float u, float v, int cellsU, int cellsV, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Value(u * cellsU, v * cellsV, cellsU, cellsV, seed + o * 101) * amp;
                norm += amp;
                amp *= 0.5f;
                cellsU *= 2;
                cellsV *= 2;
            }
            return sum / norm;
        }

        private static float Value(float x, float y, int periodX, int periodY, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Lattice(x0, y0, periodX, periodY, seed), b = Lattice(x0 + 1, y0, periodX, periodY, seed);
            float c = Lattice(x0, y0 + 1, periodX, periodY, seed), d = Lattice(x0 + 1, y0 + 1, periodX, periodY, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Lattice(int x, int y, int px, int py, int seed)
        {
            x = ((x % px) + px) % px;
            y = ((y % py) + py) % py;
            return CampGroundRules.Hash(x + seed * 7919, y - seed * 104729);
        }

        private static float Noise2(float x, float y) => Mathf.PerlinNoise(x + 100f, y + 100f);
        private static float Hash01(int seed, int k) => CampGroundRules.Hash(seed, k * 31 + 7);
        private static float Sq(float x) => x * x;

        /// <summary>Smoothstep from <paramref name="from"/> (0) to <paramref name="to"/> (1); works either way round.</summary>
        private static float Smooth01(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static Vector2 Rotate(Vector2 p, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }
    }
}

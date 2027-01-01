using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The water on both sides of the rapids (spec-area-1-design-mountain-pass): the river, deep enough to swim, ends at the rapids,
    /// and west of it a mountain river comes down the ravine in two falls and runs thin over the gorge's bed (no water volume: the player wades). Run it again after the
    /// fort dungeon's place command, which cuts the river's boxes and surfaces anew, and after a change of the gorge.
    /// </summary>
    public static class Area1PassWater
    {
        private const string TAG = "[Area1PassWater]", ROOT = "MountainPassWater", VOLUME = "Environment/Water_Volume";
        private const string WATER = "Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Water.mat";
        private const string TORRENT = "Assets/_Game/Art/Environment/Pass/Materials/M_Pass_Torrent.mat";
        private const string BED = "Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Bed.mat";
        private const string MIST = "Assets/_Game/Art/Environment/Wilds/Materials/M_Wilds_ClampSmoke.mat";

        private const float FOOT = 20f;   // a river piece that starts within so many metres east of the rapids' foot is drawn out to it

        /// <summary>
        /// True for a piece of the river (its west and east ends, world x) whose west end belongs at the rapids' foot and isn't there. The piece
        /// east of the fort dungeon's dry pocket starts far from it and stays: drawn out, it would flood the dungeon.
        /// </summary>
        internal static bool EndsAtFoot(float west, float east, float foot) => west <= foot + FOOT && Mathf.Abs(west - foot) > 0.01f && east > foot;

        private static bool Overlap(BoxCollider a, BoxCollider b)
        {
            bool Over(float ca, float sa, float cb, float sb) => (sa + sb) * 0.5f - Mathf.Abs(ca - cb) > 1e-3f;
            return Over(a.center.x, a.size.x, b.center.x, b.size.x) && Over(a.center.z, a.size.z, b.center.z, b.size.z);
        }

        [MenuItem("Tools/World/Place Mountain Pass Water")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Stop Play first."); return; }
            JObject water = (JObject)JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf(Area1PassGround.DATA)))["water"];
            GameObject volume = GameObject.Find(VOLUME);
            Terrain valley = Area1Terrain.Valley, pass = Area1Terrain.Pass;
            if (volume == null || valley == null || pass == null) { GameLog.Error(TAG, $"needs {VOLUME} and both terrains"); return; }

            // The river stops at the foot of the rapids.
            float foot = (float)water["from"], west = volume.transform.InverseTransformPoint(new Vector3(foot, 0f, 0f)).x;
            float World(float x) => volume.transform.TransformPoint(new Vector3(x, 0f, 0f)).x;      // the volume is scaled by its size: its own x isn't metres
            int cut = 0;
            foreach (BoxCollider box in volume.GetComponents<BoxCollider>())
            {
                float left = box.center.x - box.size.x * 0.5f, right = box.center.x + box.size.x * 0.5f;
                if (!EndsAtFoot(World(left), World(right), foot)) continue;
                Undo.RecordObject(box, "Pass water");
                box.center = new Vector3((west + right) * 0.5f, box.center.y, box.center.z);
                box.size = new Vector3(right - west, box.size.y, box.size.z);
                cut++;
            }
            foreach (Transform surface in volume.transform)
            {
                if (!surface.TryGetComponent(out MeshRenderer _)) continue;
                float left = surface.localPosition.x - surface.localScale.x * 0.5f, right = surface.localPosition.x + surface.localScale.x * 0.5f;
                if (!EndsAtFoot(World(left), World(right), foot)) continue;
                Undo.RecordObject(surface, "Pass water");
                surface.localPosition = new Vector3((west + right) * 0.5f, surface.localPosition.y, surface.localPosition.z);
                surface.localScale = new Vector3(right - west, surface.localScale.y, surface.localScale.z);
                cut++;
            }

            // The pieces lie round the fort dungeon's dry pocket and never over one another: one that does has water in the dungeon.
            BoxCollider[] pieces = volume.GetComponents<BoxCollider>();
            for (int i = 0; i < pieces.Length; i++)
                for (int j = i + 1; j < pieces.Length; j++)
                    if (Overlap(pieces[i], pieces[j])) GameLog.Error(TAG, $"two pieces of {VOLUME} lie over each other: the fort dungeon is under water. Don't save; reload the scene.");

            // The stream over the gorge's bed.
            GameObject old = GameObject.Find(ROOT);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(ROOT);
            Undo.RegisterCreatedObjectUndo(root, "Pass water");
            Vector2[] line = ((JArray)water["line"]).Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
            float depth = (float)water["stream"];
            Profile(line, Ground, depth, 1.5f, out Vector2[] run, out float[] bed, out float[] top);
            var stream = new Area1WildsRules.Stream
            {
                Id = "pass-stream", Line = run, Width = (float)water["width"], Bank = 2f, Bed = bed, Depth = top.Select((y, i) => y - bed[i]).ToArray(),
            };
            var flow = AssetDatabase.LoadAssetAtPath<Material>(WATER);
            var pebbles = AssetDatabase.LoadAssetAtPath<Material>(BED);
            // Down a rock step it falls narrow, not in a sheet as wide as the river, and spreads over the pool at its foot.
            List<StreamWaterMesh.Section> sections = StreamWaterMesh.Sections(stream, 0f, stream.Length, stream.WaterReach, Ground, true, true);
            float[] falls = sections.Select(s => Mathf.InverseLerp(0.5f, 1f, s.White)).ToArray();
            for (int i = 0; i < sections.Count; i++)
            {
                StreamWaterMesh.Section s = sections[i];
                float narrow = Enumerable.Range(Mathf.Max(0, i - 2), 5).Where(k => k < falls.Length).Average(k => falls[k]);
                float half = Mathf.Lerp(stream.WaterReach, FALL_HALF * 2.6f, narrow), sway = 0.14f * Mathf.Sin(s.Along * 0.9f);
                (s.Left, s.Right) = (Mathf.Min(s.Left, half * (1f + sway)), Mathf.Min(s.Right, half * (1f - sway)));
                // A torrent: runs of broken water between calmer pools, with no ledge of its own.
                float rapid = Mathf.InverseLerp(0.38f, 0.66f, Mathf.PerlinNoise(s.Along / 15f, 7.3f)) * (0.75f + 0.25f * Mathf.PerlinNoise(s.Along / 3.1f, 2.7f));
                (s.White, s.Froth) = (Mathf.Max(s.White, 0.24f * rapid), Mathf.Max(s.Froth, rapid));
                sections[i] = s;
            }
            Mesh ribbon = StreamWaterMesh.Build(sections, "PassStreamWater");
            Mesh stones = StreamWaterMesh.BuildBed(stream, 0f, stream.Length, stream.BedReach, Ground, "PassStreamBed");
            if (flow == null || pebbles == null || ribbon == null || stones == null) { GameLog.Error(TAG, "no stream: material or mesh missing"); return; }
            // The gorge's walls rise right out of the water: pebbles there are drawn as long streaks, so they end where the bank steepens.
            stones.colors = stones.colors.Zip(stones.normals, (c, n) => new Color(c.r, c.g, c.b, c.a * Mathf.InverseLerp(0.62f, 0.82f, n.y))).ToArray();
            Area1Wilds.MeshPiece("Water", root.transform, ribbon, Torrent(flow));
            Area1Wilds.MeshPiece("Bed", root.transform, stones, pebbles);
            if (Area1PassGround.TryLoad(out Area1PassGround read, out string problem)) CampStream(root.transform, read.Camp, Ground, flow, pebbles);
            else GameLog.Error(TAG, $"{problem}; no stream in the camp");
            foreach (JObject h in water["haze"]?.OfType<JObject>() ?? Enumerable.Empty<JObject>()) Haze(root.transform, h);
            if (water["mist"] is JObject mist) Mist(root.transform, mist);
            EditorSceneManager.MarkSceneDirty(root.scene);
            GameLog.Info(TAG, $"Done: {cut} river pieces end at x {(float)water["from"]:F0}, stream {stream.Length:F0} m long.");

            float Ground(Vector2 p) => Area1BlockoutBuilder.Ground(p.x < -500f ? pass : valley, p);
        }

        // The gorge's own water, made once from the stream's: cold melt water, more foam round every stone. A hand tune survives.
        private static Material Torrent(Material stream)
        {
            var made = AssetDatabase.LoadAssetAtPath<Material>(TORRENT);
            if (made != null) return made;
            made = new Material(stream);
            made.SetColor("_ShallowColor", new Color(0.33f, 0.42f, 0.40f));
            made.SetColor("_DeepColor", new Color(0.13f, 0.24f, 0.25f));
            made.SetFloat("_FoamWidth", 0.11f);
            made.SetFloat("_FlowSpeed", 1.9f);
            made.SetFloat("_WhiteSpeed", 3.2f);
            made.SetFloat("_FrothStrength", 0.7f);
            made.SetFloat("_RippleStrength", 0.24f);
            made.SetFloat("_RippleStretch", 3.2f);
            made.SetFloat("_WhiteCover", 0.62f);
            AssetDatabase.CreateAsset(made, TORRENT);
            return made;
        }

        private const float FALL_HALF = 0.6f;     // metres either side of a fall's line

        /// <summary>
        /// The night camp's stream: down the two rock steps, a pool, over the road, down the gorge's wall. Its surface comes from the
        /// ground: a basin fills to the height of its outflow, and a fall runs narrow over the highest rock across it.
        /// </summary>
        private static void CampStream(Transform root, Area1PassGround.Hollow camp, System.Func<Vector2, float> ground, Material flow, Material pebbles)
        {
            StreamProfile(camp, ground, out Vector2[] line, out float[] bed, out float[] top);
            var stream = new Area1WildsRules.Stream
            {
                Id = "pass-camp-stream", Line = line, Width = camp.StreamWidth, Bank = 1.2f, Bed = bed, Depth = top.Select((y, i) => y - bed[i]).ToArray(),
            };
            List<StreamWaterMesh.Section> sections = StreamWaterMesh.Sections(stream, 0f, stream.Length, 2.6f, ground, true, true);
            for (int i = 0; i < sections.Count; i++)
            {
                StreamWaterMesh.Section s = sections[i];
                float half = Mathf.Lerp(2.6f, FALL_HALF * (1f + 0.2f * Mathf.Sin(s.Along * 1.7f)), Mathf.InverseLerp(0.35f, 0.9f, s.White));
                (s.Left, s.Right) = (Mathf.Min(s.Left, half), Mathf.Min(s.Right, half));
                sections[i] = s;
            }
            // Pebbles from the pool to the lip of the drop; the falls run over bare rock.
            int pool = 0;
            for (int i = 1; i < line.Length; i++) if ((line[i] - camp.Pool).sqrMagnitude < (line[pool] - camp.Pool).sqrMagnitude) pool = i;
            int lip = System.Array.FindLastIndex(line, p => camp.Past(p) < 0f);
            Mesh ribbon = StreamWaterMesh.Build(sections, "PassCampWater"), stones = StreamWaterMesh.BuildBed(stream, Along(pool), Along(lip), 2.8f, ground, "PassCampBed");
            if (ribbon == null || stones == null) { GameLog.Error(TAG, "no mesh for the camp's stream; left out"); return; }
            Area1Wilds.MeshPiece("CampWater", root, ribbon, flow);
            Area1Wilds.MeshPiece("CampBed", root, stones, pebbles);

            float Along(int point)
            {
                float walked = 0f;
                for (int i = 1; i <= point; i++) walked += (line[i] - line[i - 1]).magnitude;
                return walked;
            }
        }

        /// <summary>The camp stream's line in short steps, the ground under it and the water's surface.</summary>
        internal static void StreamProfile(Area1PassGround.Hollow camp, System.Func<Vector2, float> ground, out Vector2[] points, out float[] bed, out float[] top)
        {
            Profile(camp.Stream.Take(camp.Stream.Length - 1).Concat(camp.StreamDown).ToArray(), ground, camp.StreamDepth, 0.8f, out points, out bed, out top);
        }

        private static void Profile(Vector2[] raw, System.Func<Vector2, float> ground, float depth, float step, out Vector2[] points, out float[] bed, out float[] top)
        {
            const float FALL = 0.7f;
            var line = new List<Vector2>();
            for (int i = 1; i < raw.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((raw[i] - raw[i - 1]).magnitude / step));
                for (int k = 0; k < n; k++) line.Add(Vector2.Lerp(raw[i - 1], raw[i], k / (float)n));
            }
            line.Add(raw[raw.Length - 1]);
            points = line.ToArray();
            bed = new float[line.Count];
            top = new float[line.Count];
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 way = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized, side = new Vector2(-way.y, way.x) * FALL_HALF;
                bed[i] = ground(line[i]);
                bool falls = ground(line[i] - way * 0.5f) - ground(line[i] + way * 0.5f) > FALL;
                top[i] = (falls ? Mathf.Max(bed[i], ground(line[i] + side), ground(line[i] - side)) : bed[i]) + depth;
            }
            for (int i = line.Count - 2; i >= 0; i--) top[i] = Mathf.Max(top[i], top[i + 1]);
        }

        private static Vector3 Point(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);

        private static void Haze(Transform root, JObject h)
        {
            var area = new GameObject("Haze_" + (string)h["name"]).AddComponent<HazeArea>();
            area.transform.SetParent(root, false);
            area.transform.position = Point(h["at"]);
            area.transform.localScale = Point(h["size"]);
            var so = new SerializedObject(area);
            so.FindProperty("_factor").floatValue = (float)h["factor"];
            so.FindProperty("_ease").floatValue = (float)h["ease"];
            so.FindProperty("_sky").floatValue = (float?)h["sky"] ?? 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Slow banks of mist over the water, seen from the bridges above. Few and large, and gone past the far end of the gorge.
        private static void Mist(Transform root, JObject m)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MIST);
            if (material == null) { GameLog.Warn(TAG, $"no mist: {MIST} missing"); return; }
            var holder = new GameObject("Mist");
            holder.transform.SetParent(root, false);
            holder.transform.position = Point(m["at"]);
            var system = holder.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            (main.loop, main.prewarm, main.duration, main.maxParticles) = (true, true, 24f, (int)m["count"]);
            main.startLifetime = new ParticleSystem.MinMaxCurve(20f, 28f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve((float)m["grain"][0], (float)m["grain"][1]);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.78f, 0.82f, 0.85f, (float)m["alpha"]);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = (int)m["count"] / 24f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = Point(m["size"]);
            ParticleSystem.VelocityOverLifetimeModule drift = system.velocityOverLifetime;
            (drift.enabled, drift.space) = (true, ParticleSystemSimulationSpace.World);
            drift.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            drift.y = new ParticleSystem.MinMaxCurve(0f, 0.08f);
            drift.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            ParticleSystem.RotationOverLifetimeModule turn = system.rotationOverLifetime;
            (turn.enabled, turn.z) = (true, new ParticleSystem.MinMaxCurve(-0.03f, 0.03f));
            system.colorOverLifetime.Fade(0.3f, 0.7f);
            var drawn = holder.GetComponent<ParticleSystemRenderer>();
            (drawn.sharedMaterial, drawn.sortMode, drawn.maxParticleSize) = (material, ParticleSystemSortMode.Distance, 2f);
            drawn.sortingOrder = 1;     // over every water surface, whichever piece of it is nearer
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            holder.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
        }
    }
}

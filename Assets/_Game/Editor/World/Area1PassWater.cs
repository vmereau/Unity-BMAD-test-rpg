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
    /// The water on both sides of the landslide (spec-area-1-design-mountain-pass): the river, deep enough to swim, ends at the slide,
    /// and west of it only a thin stream runs over the gorge's bed (no water volume: the player wades). Run it again after the
    /// fort dungeon's place command, which cuts the river's boxes and surfaces anew, and after a change of the gorge.
    /// </summary>
    public static class Area1PassWater
    {
        private const string TAG = "[Area1PassWater]", ROOT = "MountainPassWater", VOLUME = "Environment/Water_Volume";
        private const string WATER = "Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Water.mat";
        private const string BED = "Assets/_Game/Art/Environment/Wilds/Materials/M_Stream_Bed.mat";
        private const string MIST = "Assets/_Game/Art/Environment/Wilds/Materials/M_Wilds_ClampSmoke.mat";

        [MenuItem("Tools/World/Place Mountain Pass Water")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Stop Play first."); return; }
            JObject water = (JObject)JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf(Area1PassGround.DATA)))["water"];
            GameObject volume = GameObject.Find(VOLUME);
            Terrain valley = Area1Terrain.Valley, pass = Area1Terrain.Pass;
            if (volume == null || valley == null || pass == null) { GameLog.Error(TAG, $"needs {VOLUME} and both terrains"); return; }

            // The river stops at the slide.
            float west = volume.transform.InverseTransformPoint(new Vector3((float)water["from"], 0f, 0f)).x;
            int cut = 0;
            foreach (BoxCollider box in volume.GetComponents<BoxCollider>())
            {
                float left = box.center.x - box.size.x * 0.5f, right = box.center.x + box.size.x * 0.5f;
                if (left > west - 1e-4f || right < west) continue;
                Undo.RecordObject(box, "Pass water");
                box.center = new Vector3((west + right) * 0.5f, box.center.y, box.center.z);
                box.size = new Vector3(right - west, box.size.y, box.size.z);
                cut++;
            }
            foreach (Transform surface in volume.transform)
            {
                if (!surface.TryGetComponent(out MeshRenderer _)) continue;
                float left = surface.localPosition.x - surface.localScale.x * 0.5f, right = surface.localPosition.x + surface.localScale.x * 0.5f;
                if (left > west - 1e-4f || right < west) continue;
                Undo.RecordObject(surface, "Pass water");
                surface.localPosition = new Vector3((west + right) * 0.5f, surface.localPosition.y, surface.localPosition.z);
                surface.localScale = new Vector3(right - west, surface.localScale.y, surface.localScale.z);
                cut++;
            }

            // The stream over the gorge's bed.
            GameObject old = GameObject.Find(ROOT);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(ROOT);
            Undo.RegisterCreatedObjectUndo(root, "Pass water");
            Vector2[] line = ((JArray)water["line"]).Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
            float depth = (float)water["stream"];
            var stream = new Area1WildsRules.Stream
            {
                Id = "pass-stream", Line = line, Width = (float)water["width"], Bank = 2f,
                Bed = line.Select(p => Ground(p)).ToArray(), Depth = line.Select(_ => depth).ToArray(),
            };
            var flow = AssetDatabase.LoadAssetAtPath<Material>(WATER);
            var pebbles = AssetDatabase.LoadAssetAtPath<Material>(BED);
            // Down the cliff it is a narrow fall, not a sheet as wide as the stream: it spreads over the pool at its foot.
            List<StreamWaterMesh.Section> sections = StreamWaterMesh.Sections(stream, 0f, stream.Length, stream.WaterReach, Ground, true, true);
            float foot = Vector2.Distance(line[0], line[1]);
            for (int i = 0; i < sections.Count; i++)
            {
                StreamWaterMesh.Section s = sections[i];
                float wide = Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(foot * 0.6f, foot + 6f, s.Along))), sway = 0.12f * Mathf.Sin(s.Along * 1.7f);
                (s.Left, s.Right) = (s.Left * wide * (1f + sway), s.Right * wide * (1f - sway));
                sections[i] = s;
            }
            Mesh ribbon = StreamWaterMesh.Build(sections, "PassStreamWater");
            Mesh stones = StreamWaterMesh.BuildBed(stream, foot, stream.Length, stream.BedReach, Ground, "PassStreamBed");
            if (flow == null || pebbles == null || ribbon == null || stones == null) { GameLog.Error(TAG, "no stream: material or mesh missing"); return; }
            Area1Wilds.MeshPiece("Water", root.transform, ribbon, flow);
            Area1Wilds.MeshPiece("Bed", root.transform, stones, pebbles);
            if (Area1PassGround.TryLoad(out Area1PassGround read, out string problem)) CampStream(root.transform, read.Camp, Ground, flow, pebbles);
            else GameLog.Error(TAG, $"{problem}; no stream in the camp");
            foreach (JObject h in water["haze"]?.OfType<JObject>() ?? Enumerable.Empty<JObject>()) Haze(root.transform, h);
            if (water["mist"] is JObject mist) Mist(root.transform, mist);
            EditorSceneManager.MarkSceneDirty(root.scene);
            GameLog.Info(TAG, $"Done: {cut} river pieces cut at x {(float)water["from"]:F0}, stream {stream.Length:F0} m long.");

            float Ground(Vector2 p) => Area1BlockoutBuilder.Ground(p.x < -500f ? pass : valley, p);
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
            const float STEP = 0.8f, FALL = 0.7f;
            var line = new List<Vector2>();
            Vector2[] raw = camp.Stream.Take(camp.Stream.Length - 1).Concat(camp.StreamDown).ToArray();
            for (int i = 1; i < raw.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((raw[i] - raw[i - 1]).magnitude / STEP));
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
                top[i] = (falls ? Mathf.Max(bed[i], ground(line[i] + side), ground(line[i] - side)) : bed[i]) + camp.StreamDepth;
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
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            holder.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
        }
    }
}

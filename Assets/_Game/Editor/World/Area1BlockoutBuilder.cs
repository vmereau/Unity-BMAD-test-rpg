using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Rebuilds the camp's palisade under Area1_Blockout/CampEdge from docs/World/Areas/area-001/layout.json. Each
    /// panel is a box (its collider, and what hand edits pin); once the edits are applied, every panel is given a wall
    /// of logs from the palisade kit, fitted to the ground (<see cref="PalisadeMesh"/>). Without the kit the boxes stay
    /// graybox. Same layout, terrain and kit, same result. Rebake the NavMesh after a run.
    /// </summary>
    public static class Area1BlockoutBuilder
    {
        private const string TAG = "[Area1BlockoutBuilder]";

        private const string BLOCKOUT_ROOT = "Area1_Blockout";
        private const string CAMP_EDGE = "CampEdge";
        private const string TIMBER = "Assets/_Game/Art/Materials/Blockout_Timber.mat";

        private static readonly string[] FenceIds =
        {
            "outer-fence", "outer-fence-stub", "outer-fence-2", "outer-fence-3", "outer-fence-4", "outer-fence-5", "hill-palisade",
            "inner-fence-west", "inner-fence-east", "dock-fence-upper", "dock-fence-lower",
            "compound-fence-upper", "compound-fence-lower",
            GANG_FENCE,   // last: panel numbers count across lines, so a line added earlier would rename every later panel
        };

        /// <summary>
        /// A point on the camp side of each line: rails and lashings go on the face turned to it. The outer ring looks
        /// into the camp, the hill line into the fort, the inner fences into the Company yard, the spurs into the compound.
        /// </summary>
        private static readonly Dictionary<string, Vector2> CampSide = new Dictionary<string, Vector2>
        {
            { "hill-palisade", new Vector2(25f, -52f) },
            { "inner-fence-west", new Vector2(0f, -20f) },
            { "inner-fence-east", new Vector2(0f, -20f) },
            { "dock-fence-upper", new Vector2(0f, 64f) },
            { "dock-fence-lower", new Vector2(0f, 64f) },
            { "compound-fence-upper", new Vector2(-9.5f, 64f) },
            { "compound-fence-lower", new Vector2(-9.5f, 64f) },
            { GANG_FENCE, new Vector2(45f, 45f) },   // the gang house's side: the bridge is outside
        };
        private static readonly Vector2 CampMiddle = new Vector2(0f, 0f);

        /// <summary>A point on a line's camp side.</summary>
        internal static Vector2 CampPoint(string line) => CampSide.TryGetValue(line, out Vector2 inside) ? inside : CampMiddle;

        /// <summary>
        /// Lines whose panels reach less deep than <see cref="PANEL_BURY"/>: the smuggling tunnel passes 0.9 m under
        /// the gang fence's ground on its way into the gang house (Prefabs/World/GangHouse/CLAUDE.md -> Tunnel).
        /// </summary>
        private static readonly Dictionary<string, float> LineBury = new Dictionary<string, float> { { GANG_FENCE, 0.4f } };

        private const float POST_CLEAR = 0.8f;            // of a post's radius: the logs beside a post press into it a little
        // The warehouse's junction logs stand 0.14 m inside its footprint and are 0.2 m in radius (build_warehouse.py),
        // so their outer face is this far outside the rectangle the panels are clipped to.
        private const float WAREHOUSE_LOG_CLEAR = 0.06f;
        private const int SEED_STEP = 7919;
        private static readonly float[] GroundReach = { -0.4f, -0.2f, 0f, 0.2f, 0.4f }; // across the wall, past a post's faces
        private const float RAIL_GROUND_REACH = 0.25f;    // where the rail hangs, on the camp side
        private const float JOINT_TOLERANCE = 0.05f;      // two panels still share a joint when their ends are this close
        private const float RUN_ON_TOLERANCE = 0.01f;     // consecutive panels cut from one line
        private const float MIN_FLAT_FORWARD = 1e-6f;     // a panel stood on end has no direction along the ground

        /// <summary>What the log pass needs to know about a panel that its transform does not say.</summary>
        private sealed class PanelInfo
        {
            public Transform Panel;
            public string Line;
            public int Seed;
            public int Previous = -1, Next = -1;   // the panels it runs on from and into, by index; -1 at a gap or an end
            public bool ClippedStart, ClippedEnd;  // cut short at the warehouse: it ends against a junction log
        }

        private const string WAREHOUSE_FEATURE = "warehouse";
        private const string SHORE_RAIL_FEATURE = "shore-rail";
        private const string RAMP_RAIL_FEATURE = "ramp-rail";

        private const string GANG_FENCE = "gang-fence";
        private const string LEAST_TOPS = "leastTops";   // optional on a fence: per panel along the line, the world height its top never comes under (null: none)

        private const string BLOCKER_LAYER = "Ignore Raycast";

        private const float PANEL_LENGTH = 3f;
        private const float PANEL_THICKNESS = 0.6f;
        private const float PANEL_OVERLAP = 0.3f;     // past each end, so no gap opens at a corner
        private const float PANEL_HEIGHT = 5f;
        private const float PANEL_MIN_CLEARANCE = 3f; // above the highest ground under a panel, for steep rims
        private const float PANEL_BURY = 1.5f;
        private const float PANEL_JITTER = 0.3f;
        private const int GROUND_SAMPLES = 7;
        private const int SEED = 1337;

        private const float TOWER_WIDTH = 2.5f;
        private const float TOWER_HEIGHT = 7f;

        private const float BREAK_HALF_WIDTH = 4f;
        private const float RAIL_HEIGHT = 1.1f;
        private const float RAIL_THICKNESS = 0.12f;
        private const float POST_HEIGHT = 1.3f;
        private const float POST_WIDTH = 0.3f;
        private const float BLOCKER_HEIGHT = 6f;
        private const float BLOCKER_BURY = 1f;
        private const float BLOCKER_DEPTH = 1f;
        private const float NOT_WALKABLE_DEPTH = 2f;
        private const int NOT_WALKABLE_AREA = 1;

        private const float SHORE_RAIL_PIECE = 3f;
        private const int SHORE_RAIL_GAP_EVERY = 3;       // every third piece is missing; each line divides evenly, so pieces run up to 3 m
        private const float SHORE_RAIL_POST_HEIGHT = 0.7f;
        private const float SHORE_RAIL_POST_WIDTH = 0.14f;
        private const float SHORE_RAIL_BAR = 0.08f;
        private const float SHORE_RAIL_POST_BURY = 0.4f;
        private const float SHORE_RAIL_SAG = 0.12f;       // ends sit at different heights, so it reads as neglected
        private const float SHORE_RAIL_NAV_MARGIN = 0.35f; // agent radius: Not Walkable areas aren't eroded
        private const float RAMP_RAIL_POST_HEIGHT = 1.1f;  // waist-high on the drop, where the shore rail only marks a line

        [MenuItem("Tools/World/Build Area 1 Camp Edge")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                GameLog.Error(TAG, "Leave play mode first; nothing changed.");
                return;
            }

            if (!Run(GameObject.Find(BLOCKOUT_ROOT), true, out string problem)) GameLog.Error(TAG, problem);
        }

        /// <summary>Builds into <paramref name="root"/>, which <see cref="Area1HandEditsWindow"/> points at a temporary clone with <paramref name="applyEdits"/> off.</summary>
        /// <param name="onlyLine">For a look test: give log walls to this line only and leave the others as boxes.</param>
        internal static bool Run(GameObject root, bool applyEdits, out string problem, string onlyLine = null)
        {
            problem = null;
            Terrain terrain = Terrain.activeTerrain;
            Material timber = AssetDatabase.LoadAssetAtPath<Material>(TIMBER);
            if (terrain == null || root == null || timber == null)
            {
                problem = $"Need an active terrain, {BLOCKOUT_ROOT} and {TIMBER}; nothing changed.";
                return false;
            }

            if (!TryLoadFeatures(out Dictionary<string, JObject> features, out problem))
            {
                problem = $"{problem}; nothing changed.";
                return false;
            }

            if (!Area1HandEdits.TryLoad(out Area1HandEdits edits, out problem)) return false;

            if (onlyLine != null && !FenceIds.Contains(onlyLine))
            {
                problem = $"'{onlyLine}' is not a palisade line; nothing changed.";
                return false;
            }

            Transform old = root.transform.Find(CAMP_EDGE);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var edge = new GameObject(CAMP_EDGE).transform;
            edge.SetParent(root.transform, false);

            Vector2 breakPoint = Position(features["fence-break"]);
            List<PanelInfo> panels = BuildPalisade(features, terrain, timber, edge, breakPoint);
            BuildArrivalGate(features, terrain, timber, edge);
            string stretch = BuildBrokenStretch(features["outer-fence-3"], terrain, timber, edge, breakPoint, applyEdits);
            BuildRail("ShoreRail", features[SHORE_RAIL_FEATURE], SHORE_RAIL_GAP_EVERY, SHORE_RAIL_POST_HEIGHT, terrain, timber, edge);
            BuildRail("RampRail", features[RAMP_RAIL_FEATURE], 0, RAMP_RAIL_POST_HEIGHT, terrain, timber, edge);

            if (!applyEdits) return true;

            var hash = PositionHash(edge); // before the edits, which may remove it, and so it still compares two builds
            edits.Apply(root.transform, Area1HandEdits.IsCampEdge);
            if (CampGatesBuilder.CanSeat(features, CampGatesBuilder.ARRIVAL_GATE, out CampGatesBuilder.Facts arrival, out _, out _))
                CampGatesBuilder.Seat(edge.Find(CampGatesBuilder.ARRIVAL_GATE), arrival);   // the root's pose is the model's, never a saved edit's
            // From here the root is rebuilt, so the scene is dirty whatever the log pass does.
            EditorSceneManager.MarkSceneDirty(root.scene);
            CampSmallSites.Finish(root.transform);
            string wall = DressPalisade(panels, terrain, onlyLine); // after the edits: a panel raised or removed by hand decides its logs
            GameLog.Info(TAG, $"Done. {panels.Count} palisade panels built, position hash {hash}, {wall}, {stretch}. "
                + "Save the scene (the wall meshes are already on disk) and rebake the NavMesh.");
            return true;
        }

        [MenuItem("Tools/World/Rebuild Area 1 Gang Fence")]
        private static void RebuildGangFence()
        {
            if (EditorApplication.isPlaying)
            {
                GameLog.Error(TAG, "Leave play mode first; nothing changed.");
                return;
            }

            if (!RebuildLine(GameObject.Find(BLOCKOUT_ROOT), GANG_FENCE, out string problem)) GameLog.Error(TAG, problem);
        }

        /// <summary>
        /// Rebuilds one palisade line from the layout and leaves the rest of CampEdge as it stands: the other lines'
        /// panels and wall meshes, the rails, the gate and what was changed by hand there. Panel numbers stay the full run's.
        /// </summary>
        internal static bool RebuildLine(GameObject root, string line, out string problem)
        {
            Terrain terrain = Terrain.activeTerrain;
            Material timber = AssetDatabase.LoadAssetAtPath<Material>(TIMBER);
            Transform edge = root != null ? root.transform.Find(CAMP_EDGE) : null;
            if (terrain == null || edge == null || timber == null)
            {
                problem = $"Need an active terrain, {BLOCKOUT_ROOT}/{CAMP_EDGE} and {TIMBER}; nothing changed.";
                return false;
            }
            if (!FenceIds.Contains(line))
            {
                problem = $"'{line}' is not a palisade line; nothing changed.";
                return false;
            }
            if (!TryLoadFeatures(out Dictionary<string, JObject> features, out problem))
            {
                problem = $"{problem}; nothing changed.";
                return false;
            }
            if (!Area1HandEdits.TryLoad(out Area1HandEdits edits, out problem)) return false;

            if (!PalisadeKit.TryLoad(out _, out _, out problem))
            {
                problem = $"{problem}; nothing changed.";
                return false;
            }

            // Built before the old one goes: a build that throws leaves the old line standing.
            Transform old = edge.Find(line);
            List<PanelInfo> panels = BuildPalisade(features, terrain, timber, edge, Position(features["fence-break"]), line);
            Transform fresh = edge.GetChild(edge.childCount - 1);
            // Panels taken away by hand are fine; a line changed in the layout and not built yet shifts every later number.
            string[] missing = panels.Where(p => p.Panel == null).Select(p => p.Line).Distinct().ToArray();
            if (missing.Length > 0) GameLog.Warn(TAG, $"Panels the layout draws are not in the scene: {string.Join(", ", missing)}. If those lines changed in the layout, build the whole Camp Edge.");
            if (old != null)
            {
                fresh.SetSiblingIndex(old.GetSiblingIndex());
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            edits.Apply(root.transform, path => path == $"{CAMP_EDGE}/{line}" || path.StartsWith($"{CAMP_EDGE}/{line}/"));
            EditorSceneManager.MarkSceneDirty(root.scene);
            string wall = DressPalisade(panels, terrain, line);
            GameLog.Info(TAG, $"Rebuilt '{line}' alone: {wall}. Save the scene (the wall meshes are already on disk), rebuild the palisade feet and rebake the NavMesh.");
            return true;
        }

        internal static IEnumerable<Transform> OwnedTops(Transform root)
        {
            Transform edge = root.Find(CAMP_EDGE);
            if (edge != null) yield return edge;
        }

        /// <param name="onlyLine">Build this line only. The others are counted as in a full run and their standing panels taken as they are.</param>
        private static List<PanelInfo> BuildPalisade(Dictionary<string, JObject> features, Terrain terrain, Material timber, Transform edge, Vector2 breakPoint, string onlyLine = null)
        {
            var built = new List<PanelInfo>();
            int count = 0;
            JObject warehouse = features[WAREHOUSE_FEATURE];
            Vector2 warehouseAt = Position(warehouse);
            var warehouseSize = new Vector2((float)warehouse["w"], (float)warehouse["d"]);
            // The fort's stone wall stands on one palisade line (FortWallsBuilder): that line's panels are still counted, so
            // every later Panel_NNN keeps its name, but none is built. Without the fort's prefab the palisade is built as before.
            string stoneLine = FortWallsBuilder.CanSeat(features, out FortWallsBuilder.Facts fort, out _) ? fort.ReplacedPalisade : null;
            // The arrival towers' log walls are the fence where they stand: no panel runs into one.
            var towers = new List<Vector2>();
            float towerYaw = 0f;
            if (CampGatesBuilder.CanSeat(features, CampGatesBuilder.ARRIVAL_GATE, out CampGatesBuilder.Facts arrival, out _, out _))
            {
                towerYaw = arrival.Yaw;
                foreach ((string _, float z, float _, float _) in CampGatesBuilder.TowerPads)
                {
                    Vector3 offset = arrival.Rotation * new Vector3(0f, 0f, z);
                    towers.Add(arrival.Centre + new Vector2(offset.x, offset.z));
                }
            }
            foreach (string id in FenceIds)
            {
                bool keeps = onlyLine != null && id != onlyLine;
                Transform group = keeps ? edge.Find(id) : new GameObject(id).transform;
                if (!keeps) group.SetParent(edge, false);
                var leastTops = features[id][LEAST_TOPS] as JArray;

                var random = new System.Random(SEED ^ StableHash(id)); // from the id, so adding or changing a line leaves the others' heights alone
                int inLine = 0;
                Vector2 runsOnFrom = Vector2.zero;
                bool canRunOn = false;
                foreach ((Vector2 start, Vector2 end) in Area1TerrainMath.CutPanels(Points(features[id]), PANEL_LENGTH, breakPoint, BREAK_HALF_WIDTH))
                {
                    float jitter = ((float)random.NextDouble() * 2f - 1f) * PANEL_JITTER; // drawn first, so a skipped panel leaves the rest alone
                    Vector2 a = start, b = end;
                    inLine++;
                    if (!Area1TerrainMath.ClipOutsideRect(ref a, ref b, warehouseAt, warehouseSize)) // its walls are the fence here
                    {
                        canRunOn = false;
                        continue;
                    }
                    bool inTower = false;
                    foreach (Vector2 tower in towers)
                        inTower |= !Area1TerrainMath.ClipOutsideRect(ref a, ref b, tower, Vector2.one * (CampGatesBuilder.TOWER_FENCE_HALF * 2f), towerYaw);
                    if (inTower) // counted, so every later Panel_NNN keeps its name
                    {
                        count++;
                        canRunOn = false;
                        continue;
                    }
                    if (id == stoneLine)
                    {
                        count++;
                        canRunOn = false;
                        continue;
                    }

                    if (keeps)
                    {
                        Transform standing = group != null ? group.Find($"Panel_{count:000}") : null;
                        built.Add(new PanelInfo { Panel = standing, Line = id, ClippedStart = a != start, ClippedEnd = b != end });
                        count++;
                        continue;
                    }

                    GroundUnder(terrain, a, b, out float low, out float mean, out float high);
                    float top = Mathf.Max(mean + PANEL_HEIGHT + jitter, high + PANEL_MIN_CLEARANCE);
                    if (leastTops != null && inLine <= leastTops.Count && IsNumber(leastTops[inLine - 1])) top = Mathf.Max(top, (float)leastTops[inLine - 1]);
                    float bottom = low - (LineBury.TryGetValue(id, out float bury) ? bury : PANEL_BURY);

                    Vector2 middle = (a + b) * 0.5f;
                    Vector2 along = b - a;
                    Transform panel = Box($"Panel_{count:000}", group, timber,
                        new Vector3(middle.x, (top + bottom) * 0.5f, middle.y),
                        new Vector3(PANEL_THICKNESS, top - bottom, along.magnitude + PANEL_OVERLAP * 2f));
                    panel.rotation = Yaw(along);
                    count++;

                    var info = new PanelInfo
                    {
                        Panel = panel, Line = id, Seed = SEED ^ StableHash(id) ^ (inLine * SEED_STEP),
                        ClippedStart = a != start, ClippedEnd = b != end,
                    };
                    if (canRunOn && !info.ClippedStart && Vector2.Distance(runsOnFrom, a) < RUN_ON_TOLERANCE)
                    {
                        info.Previous = built.Count - 1;
                        built[info.Previous].Next = built.Count;
                    }
                    built.Add(info);
                    runsOnFrom = b;
                    canRunOn = !info.ClippedEnd;
                }
                if (!keeps && leastTops != null && leastTops.Count != inLine) GameLog.Warn(TAG, $"'{id}' has {inLine} panels and {leastTops.Count} {LEAST_TOPS}: the heights are on the wrong panels.");
            }
            return built;
        }

        /// <summary>
        /// Gives every panel still standing its wall of logs, read from the panel as it is now: its box top is the line
        /// no log comes under, its length the span to fill. Returns a line for the log.
        /// </summary>
        private static string DressPalisade(List<PanelInfo> panels, Terrain terrain, string onlyLine)
        {
            if (!PalisadeKit.TryLoad(out PalisadeKitData kit, out Material[] materials, out string problem))
            {
                GameLog.Error(TAG, $"{problem}; the palisade stays graybox.");
                return "no log kit (graybox)";
            }

            float clear = kit.Posts.Max(p => p.Radius) * POST_CLEAR;
            var meshes = new Dictionary<string, Mesh>();
            var owners = new List<(Transform panel, string name)>();
            int skipped = 0;
            try
            {
                for (int i = 0; i < panels.Count; i++)
                {
                    PanelInfo info = panels[i];
                    if (!Stands(info.Panel) || (onlyLine != null && info.Line != onlyLine)) continue;
                    if (!TrySpan(info.Panel, out Vector3 start, out Vector3 end))
                    {
                        skipped++; // too short for a log, or tipped over by hand: it keeps its box
                        continue;
                    }

                    string name = $"{info.Line}_{info.Panel.name}";
                    meshes[name] = PalisadeMesh.Build(kit, Stretch(panels, i, start, end, terrain, clear, kit.RailOffset));
                    owners.Add((info.Panel, name));
                }
            }
            catch
            {
                foreach (Mesh mesh in meshes.Values) UnityEngine.Object.DestroyImmediate(mesh); // none was saved
                throw;
            }

            if (skipped > 0) GameLog.Warn(TAG, $"{skipped} palisade panels have no span to stand logs on; they stay boxes.");
            if (owners.Count == 0) return "no panel to give logs to (the saved wall meshes were left alone)";

            long triangles = 0;
            foreach (Mesh mesh in meshes.Values)
                for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;

            Dictionary<string, Mesh> saved = PalisadeKit.Save(meshes, onlyLine != null);
            foreach ((Transform panel, string name) in owners)
            {
                panel.GetComponent<MeshFilter>().sharedMesh = saved[name];
                panel.GetComponent<MeshRenderer>().sharedMaterials = materials;
            }
            return $"{owners.Count} log walls, {triangles} triangles";
        }

        /// <summary>The two ends of the line a panel's logs stand on, read from the panel as it is now (its box overlaps its neighbours).</summary>
        private static bool TrySpan(Transform panel, out Vector3 start, out Vector3 end)
        {
            start = end = panel.position;
            Vector3 forward = panel.forward;
            forward.y = 0f;
            float half = panel.lossyScale.z * 0.5f - PANEL_OVERLAP;
            if (half <= 0f || forward.sqrMagnitude < MIN_FLAT_FORWARD) return false;

            forward.Normalize();
            start = panel.position - forward * half;
            end = panel.position + forward * half;
            return true;
        }

        /// <summary>
        /// The panel a panel runs on from or into, if it still stands where the build joined them: a panel moved or
        /// turned by hand no longer shares the joint, and each side then closes on its own post.
        /// </summary>
        private static Transform Joined(List<PanelInfo> panels, int index, Vector3 joint, bool itsEnd)
        {
            if (index < 0 || !Stands(panels[index].Panel) || !TrySpan(panels[index].Panel, out Vector3 start, out Vector3 end)) return null;
            return Vector2.Distance(Flat(itsEnd ? end : start), Flat(joint)) <= JOINT_TOLERANCE ? panels[index].Panel : null;
        }

        private static PalisadeStretch Stretch(List<PanelInfo> panels, int index, Vector3 start, Vector3 end, Terrain terrain, float clear, float railOffset)
        {
            PanelInfo info = panels[index];
            Transform panel = info.Panel;
            Vector3 forward = (end - start).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector2 camp = CampPoint(info.Line);
            float campSide = Vector3.Dot(right, new Vector3(camp.x - panel.position.x, 0f, camp.y - panel.position.z)) >= 0f ? 1f : -1f;
            float top = Top(panel);
            Transform previous = Joined(panels, info.Previous, start, true);
            Transform next = Joined(panels, info.Next, end, false);

            return new PalisadeStretch
            {
                Length = Vector3.Distance(start, end),
                Ground = along => GroundAcross(terrain, start + forward * along, right),
                RailGround = along => Ground(terrain, Flat(start + forward * along + right * (campSide * RAIL_GROUND_REACH))),
                Bottom = panel.position.y - panel.lossyScale.y * 0.5f,
                TopMid = top,
                // a lower panel climbs to its taller neighbour's top at the joint, so the top line has no cliff in it
                TopStart = previous != null ? Mathf.Max(top, Top(previous)) : top,
                TopEnd = next != null ? Mathf.Max(top, Top(next)) : top,
                JointTopStart = previous != null ? Mathf.Min(top, Top(previous)) : top,
                JointTopEnd = next != null ? Mathf.Min(top, Top(next)) : top,
                CampSide = campSide,
                PostAtStart = !info.ClippedStart && !SharesPost(panels, index, start),
                PostAtEnd = !info.ClippedEnd && next == null,
                ClearStart = info.ClippedStart ? WAREHOUSE_LOG_CLEAR : clear,
                ClearEnd = info.ClippedEnd ? WAREHOUSE_LOG_CLEAR : clear,
                RunsOn = next != null,
                RailPastStart = previous != null ? PalisadeMesh.RailMitre(Turn(previous.forward, forward), campSide, railOffset) : 0f,
                RailPastEnd = next != null ? PalisadeMesh.RailMitre(Turn(forward, next.forward), campSide, railOffset) : 0f,
                Seed = info.Seed,
                ToMesh = panel.worldToLocalMatrix * Matrix4x4.TRS(new Vector3(start.x, 0f, start.z), Quaternion.LookRotation(forward), Vector3.one),
            };
        }

        private static float Turn(Vector3 from, Vector3 to) =>
            Vector3.SignedAngle(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z), Vector3.up);

        /// <summary>Two lines can start on one point (the arrival gate's, the wood gate's): the first one built stands the post, not both.</summary>
        private static bool SharesPost(List<PanelInfo> panels, int index, Vector3 joint)
        {
            for (int i = 0; i < index; i++)
            {
                PanelInfo other = panels[i];
                if (other.Line == panels[index].Line || other.ClippedStart || !Stands(other.Panel) || !TrySpan(other.Panel, out Vector3 start, out _)) continue;
                if (Vector2.Distance(Flat(start), Flat(joint)) <= JOINT_TOLERANCE) return true;
            }
            return false;
        }

        /// <summary>The lowest ground across the wall's thickness: on a bank the outer face of a log stands lower than its axis.</summary>
        private static float GroundAcross(Terrain terrain, Vector3 at, Vector3 right)
        {
            float lowest = float.PositiveInfinity;
            foreach (float across in GroundReach) lowest = Mathf.Min(lowest, Ground(terrain, Flat(at + right * across)));
            return lowest;
        }

        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        private static bool Stands(Transform panel) => panel != null && panel.gameObject.activeSelf;

        private static float Top(Transform panel) => panel.position.y + panel.lossyScale.y * 0.5f;

        /// <summary>Two towers cap the fence ends either side of the road. No leaves or blocker: the pass blocker is the story lock.</summary>
        private static void BuildArrivalGate(Dictionary<string, JObject> features, Terrain terrain, Material timber, Transform edge)
        {
            // The generated gate (CampGatesBuilder: towers, gangway, leaves, notice post in movable pieces) while the
            // fence ends are where the model was fitted; otherwise the graybox towers.
            if (CampGatesBuilder.CanSeat(features, CampGatesBuilder.ARRIVAL_GATE, out CampGatesBuilder.Facts facts, out GameObject prefab, out string problem))
            {
                CampGatesBuilder.Instantiate(prefab, edge, CampGatesBuilder.ARRIVAL_GATE, facts);
                return;
            }
            GameLog.Error(TAG, $"{problem}: built the graybox arrival towers instead.");
            var gate = new GameObject("ArrivalGate").transform;
            gate.SetParent(edge, false);

            Vector2[] west = Points(features["outer-fence-2"]);
            Vector2 left = west[west.Length - 1];
            Vector2 right = Points(features["outer-fence-3"])[0];

            GateTower("Tower_L", gate, terrain, timber, left, right - left);
            GateTower("Tower_R", gate, terrain, timber, right, right - left);
        }

        private static void GateTower(string name, Transform parent, Terrain terrain, Material timber, Vector2 at, Vector2 across)
        {
            Vector2 half = across.normalized * (TOWER_WIDTH * 0.5f);
            GroundUnder(terrain, at - half, at + half, out float low, out float mean, out _);
            float top = mean + TOWER_HEIGHT;
            float bottom = low - PANEL_BURY;
            Transform tower = Box(name, parent, timber, new Vector3(at.x, (top + bottom) * 0.5f, at.y),
                new Vector3(TOWER_WIDTH, top - bottom, TOWER_WIDTH));
            tower.rotation = Yaw(across);
        }

        /// <summary>A post-and-bar line that follows the ground. With <paramref name="gapEvery"/> above 0, that piece is left out each time, as a walkable gap.</summary>
        private static void BuildRail(string name, JObject feature, int gapEvery, float postHeight, Terrain terrain, Material timber, Transform edge)
        {
            var rail = new GameObject(name).transform;
            rail.SetParent(edge, false);

            var random = new System.Random(SEED);
            int index = 0;
            foreach ((Vector2 a, Vector2 b) in Area1TerrainMath.CutPanels(Points(feature), SHORE_RAIL_PIECE, Vector2.zero, 0f))
            {
                float sag = (float)random.NextDouble() * SHORE_RAIL_SAG;
                index++;
                if (gapEvery > 0 && index % gapEvery == 0) continue;

                float groundA = Ground(terrain, a), groundB = Ground(terrain, b);
                foreach ((Vector2 at, float ground, string end) in new[] { (a, groundA, "A"), (b, groundB, "B") })
                {
                    float bottom = ground - SHORE_RAIL_POST_BURY;
                    float height = postHeight + SHORE_RAIL_POST_BURY;
                    Box($"Post_{index:00}_{end}", rail, timber, new Vector3(at.x, bottom + height * 0.5f, at.y),
                        new Vector3(SHORE_RAIL_POST_WIDTH, height, SHORE_RAIL_POST_WIDTH));
                }

                var from = new Vector3(a.x, groundA + postHeight - sag, a.y);
                var to = new Vector3(b.x, groundB + postHeight, b.y);
                Transform bar = Box($"Bar_{index:00}", rail, timber, (from + to) * 0.5f, new Vector3(SHORE_RAIL_BAR, SHORE_RAIL_BAR, Vector3.Distance(from, to)));
                bar.rotation = Quaternion.LookRotation(to - from);

                // The bar and posts are too thin for a bake to see, so the NavMesh would run straight through them.
                var volume = new GameObject($"NotWalkable_{index:00}").transform;
                volume.SetParent(rail, false);
                volume.SetPositionAndRotation((from + to) * 0.5f, Yaw(b - a));
                var notWalkable = volume.gameObject.AddComponent<NavMeshModifierVolume>();
                notWalkable.center = Vector3.zero;
                notWalkable.size = new Vector3(SHORE_RAIL_POST_WIDTH + SHORE_RAIL_NAV_MARGIN * 2f, BLOCKER_HEIGHT, Vector2.Distance(a, b) + SHORE_RAIL_NAV_MARGIN * 2f);
                notWalkable.area = NOT_WALKABLE_AREA;
            }
        }

        /// <summary>
        /// The collapsed stretch and its repair works, dressed by <see cref="BrokenStretchBuilder"/>: open to sight, and
        /// to a player who climbs over. Without its model it falls back to the graybox rail. Returns a line for the log.
        /// </summary>
        /// <param name="report">Off for a hand-edit scan, which builds the same thing again and should not log it twice.</param>
        private static string BuildBrokenStretch(JObject fence, Terrain terrain, Material timber, Transform edge, Vector2 at, bool report)
        {
            var stretch = new GameObject("BrokenStretch").transform;
            stretch.SetParent(edge, false);

            Vector2 direction = NearestSegmentDirection(Points(fence), at);
            if (BrokenStretchBuilder.TryLoad(out BrokenStretchBuilder.Kit kit, out string problem))
            {
                BrokenStretchBuilder.Build(kit, stretch, new StretchFrame(at, direction, CampMiddle), terrain);
                if (report && Vector2.Distance(at, BrokenStretchBuilder.SunkAt) > BrokenStretchBuilder.SUNK_TOLERANCE)
                    GameLog.Warn(TAG, $"The break point moved to {at}, but the ground was sunk and painted for it at {BrokenStretchBuilder.SunkAt}: "
                        + "the hollow and its bare earth are stale there. Smooth it by hand, capture the sculpt, and move BrokenStretchBuilder.SunkAt.");
                return $"broken stretch dressed ({kit.Parts.Length} parts)";
            }

            if (report) GameLog.Error(TAG, $"{problem}; the broken stretch stays graybox.");
            BuildGrayboxStretch(stretch, direction, terrain, timber, at);
            return "broken stretch graybox";
        }

        /// <summary>
        /// The placeholder: open to sight, closed to walking. The rail sits above the tents-to-fire rays. The blocker is on
        /// Ignore Raycast so sight tests and the camera skip it, and bakes collect render meshes, so the NavMesh needs its
        /// own volume.
        /// </summary>
        private static void BuildGrayboxStretch(Transform stretch, Vector2 direction, Terrain terrain, Material timber, Vector2 at)
        {
            Quaternion yaw = Yaw(direction);
            float ground = Ground(terrain, at);
            float width = BREAK_HALF_WIDTH * 2f;

            Transform rail = Box("Rail", stretch, timber, new Vector3(at.x, ground + RAIL_HEIGHT, at.y),
                new Vector3(RAIL_THICKNESS, RAIL_THICKNESS, width));
            rail.rotation = yaw;
            UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());

            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 p = at + direction * (side * (BREAK_HALF_WIDTH - PANEL_OVERLAP - POST_WIDTH));
                Transform post = Box(side < 0f ? "Post_A" : "Post_B", stretch, timber,
                    new Vector3(p.x, ground + POST_HEIGHT * 0.5f, p.y), new Vector3(POST_WIDTH, POST_HEIGHT, POST_WIDTH));
                post.rotation = yaw;
                UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            }

            var blocker = new GameObject("Blocker").transform;
            blocker.SetParent(stretch, false);
            blocker.SetPositionAndRotation(new Vector3(at.x, ground + BLOCKER_HEIGHT * 0.5f - BLOCKER_BURY, at.y), yaw);
            blocker.gameObject.layer = LayerMask.NameToLayer(BLOCKER_LAYER);

            var wall = blocker.gameObject.AddComponent<BoxCollider>();
            wall.size = new Vector3(BLOCKER_DEPTH, BLOCKER_HEIGHT, width);

            var notWalkable = blocker.gameObject.AddComponent<NavMeshModifierVolume>();
            notWalkable.center = Vector3.zero; // the package default sits 1 m up, which would lift the volume off the ground
            notWalkable.size = new Vector3(NOT_WALKABLE_DEPTH, BLOCKER_HEIGHT, width);
            notWalkable.area = NOT_WALKABLE_AREA;
        }

        private static Vector2 NearestSegmentDirection(Vector2[] line, Vector2 point)
        {
            Vector2 best = Vector2.right;
            float closest = float.PositiveInfinity;
            for (int i = 1; i < line.Length; i++)
            {
                float distance = Area1TerrainMath.PolylineDistance(point, new[] { line[i - 1], line[i] }, out _);
                if (distance >= closest) continue;
                closest = distance;
                best = (line[i] - line[i - 1]).normalized;
            }
            return best;
        }

        internal static Transform Box(string name, Transform parent, Material material, Vector3 position, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            box.isStatic = true;
            return box.transform;
        }

        /// <summary>Yaw whose local Z runs along <paramref name="direction"/>.</summary>
        internal static Quaternion Yaw(Vector2 direction) =>
            Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up);

        internal static void GroundUnder(Terrain terrain, Vector2 a, Vector2 b, out float low, out float mean, out float high)
        {
            low = float.PositiveInfinity;
            high = float.NegativeInfinity;
            float sum = 0f;
            for (int i = 0; i < GROUND_SAMPLES; i++)
            {
                float height = Ground(terrain, Vector2.Lerp(a, b, i / (GROUND_SAMPLES - 1f)));
                low = Mathf.Min(low, height);
                high = Mathf.Max(high, height);
                sum += height;
            }
            mean = sum / GROUND_SAMPLES;
        }

        internal static float Ground(Terrain terrain, Vector2 p) =>
            terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;

        /// <summary>FNV-1a, because string.GetHashCode can change between runs.</summary>
        private static int StableHash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619;
            }
            return (int)hash;
        }

        /// <summary>FNV-1a over child positions, for comparing two runs.</summary>
        private static uint PositionHash(Transform root)
        {
            uint hash = 2166136261;
            foreach (Transform child in root.GetComponentsInChildren<Transform>())
            {
                Vector3 p = child.position;
                foreach (float value in new[] { p.x, p.y, p.z })
                {
                    hash ^= (uint)Mathf.RoundToInt(value * 100f);
                    hash *= 16777619;
                }
            }
            return hash;
        }

        internal static bool TryReadLayout(out Dictionary<string, JObject> features, out string problem)
        {
            features = null;
            problem = null;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs/World/Areas/area-001/layout.json"));
            if (!File.Exists(path))
            {
                problem = $"Layout not found at {path}";
                return false;
            }

            features = JObject.Parse(File.ReadAllText(path))["features"].Cast<JObject>().ToDictionary(f => (string)f["id"]);
            return true;
        }

        private static bool TryLoadFeatures(out Dictionary<string, JObject> features, out string problem)
        {
            features = null;
            if (!TryReadLayout(out Dictionary<string, JObject> found, out problem)) return false;

            string missing = FenceIds.FirstOrDefault(id => !found.TryGetValue(id, out JObject fence) || !HasPoints(fence))
                ?? new[] { "fence-break", "arrival-gate" }.FirstOrDefault(id => !found.TryGetValue(id, out JObject point) || !HasPosition(point))
                ?? new[] { SHORE_RAIL_FEATURE, RAMP_RAIL_FEATURE }.FirstOrDefault(id => !found.TryGetValue(id, out JObject rail) || !HasPoints(rail));
            if (missing != null)
            {
                problem = $"Layout has no usable feature '{missing}'";
                return false;
            }

            if (!found.TryGetValue(WAREHOUSE_FEATURE, out JObject warehouse) || !HasPosition(warehouse) || !IsNumber(warehouse["w"]) || !IsNumber(warehouse["d"]))
            {
                problem = $"Layout has no usable feature '{WAREHOUSE_FEATURE}'";
                return false;
            }

            features = found;
            return true;
        }

        internal static bool HasPoints(JObject feature) =>
            feature["points"] is JArray points && points.Count >= 2
            && points.All(p => p is JArray pair && pair.Count >= 2 && IsNumber(pair[0]) && IsNumber(pair[1]));

        internal static bool HasPosition(JObject feature) => IsNumber(feature["x"]) && IsNumber(feature["z"]);

        internal static bool IsNumber(JToken token) => token != null && (token.Type == JTokenType.Float || token.Type == JTokenType.Integer);

        internal static Vector2[] Points(JObject feature) =>
            feature["points"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();

        internal static Vector2 Position(JObject feature) => new Vector2((float)feature["x"], (float)feature["z"]);
    }
}

using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Graybox of the Quarry Road Wilds (spec-area-1-design-quarry-road-wilds), built by <see cref="Area1SitesBuilder"/>:
    /// the spider cave under the scarp (root <c>Cave</c>) and the sites' massing (root <c>Wilds</c>). Everything is placed
    /// in world metres from wilds.json and layout.json; both roots are replaced on every Sites run.
    /// </summary>
    internal static class Area1Wilds
    {
        internal const string ROOT = "Wilds";

        private const float WALL = 1f;          // thickness of every cave wall, floor and roof
        private const float BEND = 1.5f;        // tunnel pieces overlap by this much at a bend
        private const float TUNNEL_WIDTH = 3f;
        private const float LEDGE_STEP = 1f;    // rise between two of the Tooth's ledges
        private const int SEED = 4117;
        private const float LINK_OUT = 2f;      // a NavMesh link starts this far outside an opening
        private const float LINK_IN = 3f;       // and ends this far inside the mouth

        // ------------------------------------------------------------------------------------ cave

        /// <summary>
        /// True when the mouth is in a rock face: 2 m in, the ground stands above the tunnel's roof. A cave dug into flat
        /// ground would open under a hole in the floor, so the caller refuses to build it.
        /// </summary>
        internal static bool MouthIsInAFace(Area1WildsRules rules, Terrain terrain, out string problem)
        {
            Area1WildsRules.Cave cave = rules.TheCave;
            Vector2 mouth = cave.Tunnel[0], into = (cave.Tunnel[1] - mouth).normalized;
            float foot = Area1BlockoutBuilder.Ground(terrain, mouth - into), inside = Area1BlockoutBuilder.Ground(terrain, mouth + into * 2f);
            problem = inside - foot >= cave.TunnelHeight + WALL ? null
                : $"the cave mouth at ({mouth.x:0.#}, {mouth.y:0.#}) is not in a rock face (ground {foot:0.0} m at its foot, {inside:0.0} m two metres in): run Tools/World/Build Area 1 Terrain first, or move the mouth onto the scarp";
            return problem == null;
        }

        internal static void BuildCave(Area1WildsRules rules, Terrain terrain, Material stone, GameObject rockLow, Transform root)
        {
            Area1WildsRules.Cave cave = rules.TheCave;
            Vector2 mouth = cave.Tunnel[0];
            float mouthGround = Area1BlockoutBuilder.Ground(terrain, mouth - (cave.Tunnel[1] - mouth).normalized);
            root.position = new Vector3(mouth.x, mouthGround, mouth.y);

            Area1WildsRules.Box c = cave.Chamber, l = cave.Ledge;
            float roof = Mathf.Max(c.Floor + c.H, l.Floor + l.H);

            // Tunnel: from the mouth at the scarp's foot, bending, up to the chamber's floor.
            float total = 0f;
            for (int i = 1; i < cave.Tunnel.Length; i++) total += Vector2.Distance(cave.Tunnel[i - 1], cave.Tunnel[i]);
            float walked = 0f;
            for (int i = 1; i < cave.Tunnel.Length; i++)
            {
                float from = Mathf.Lerp(mouthGround, c.Floor, walked / total);
                walked += Vector2.Distance(cave.Tunnel[i - 1], cave.Tunnel[i]);
                float to = Mathf.Lerp(mouthGround, c.Floor, walked / total);
                Tube($"Tunnel_{i}", root, stone, At(cave.Tunnel[i - 1], from), At(cave.Tunnel[i], to), TUNNEL_WIDTH, cave.TunnelHeight,
                    i == 1 ? 0f : BEND, BEND, 0f, Turn(cave.Tunnel, i - 1), Turn(cave.Tunnel, i));
            }

            // Chamber: the tunnel comes in through the west wall; the ledge room opens high in the north wall.
            Transform chamber = Group("Chamber", root);
            float west = c.X - c.W * 0.5f, east = c.X + c.W * 0.5f, south = c.Z - c.D * 0.5f, north = c.Z + c.D * 0.5f;
            Slab("Floor", chamber, stone, west - WALL, east + WALL, c.Floor - WALL, c.Floor, south - WALL, north + WALL);
            Slab("Roof", chamber, stone, west - WALL, east + WALL, roof, roof + WALL, south - WALL, north + WALL);
            Slab("Wall_South", chamber, stone, west - WALL, east + WALL, c.Floor, roof, south - WALL, south);
            Slab("Wall_East", chamber, stone, east, east + WALL, c.Floor, roof, south, north);
            float doorZ = cave.Tunnel[cave.Tunnel.Length - 1].y, doorHalf = TUNNEL_WIDTH * 0.5f + 0.9f;
            float doorSouth = Mathf.Max(south, doorZ - doorHalf), doorNorth = Mathf.Min(north, doorZ + doorHalf);
            if (doorSouth > south) Slab("Wall_West_S", chamber, stone, west - WALL, west, c.Floor, roof, south, doorSouth);
            Slab("Wall_West_N", chamber, stone, west - WALL, west, c.Floor, roof, doorNorth, north);
            Slab("Wall_West_Header", chamber, stone, west - WALL, west, c.Floor + cave.TunnelHeight, roof, doorSouth, doorNorth);
            float ledgeWest = l.X - l.W * 0.5f, ledgeEast = l.X + l.W * 0.5f, ledgeNorth = l.Z + l.D * 0.5f;
            Slab("Wall_North_Low", chamber, stone, west - WALL, east + WALL, c.Floor, l.Floor, north, north + WALL);
            Slab("Wall_North_W", chamber, stone, west - WALL, ledgeWest, l.Floor, roof, north, north + WALL);
            Slab("Wall_North_E", chamber, stone, ledgeEast, east + WALL, l.Floor, roof, north, north + WALL);

            // Ledge room: a balcony over the chamber. The drop is one way; the way in is the chimney.
            Transform ledge = Group("Ledge", root);
            Slab("Floor", ledge, stone, ledgeWest - WALL, ledgeEast + WALL, l.Floor - WALL, l.Floor, north + WALL, ledgeNorth + WALL);
            Slab("Roof", ledge, stone, ledgeWest - WALL, ledgeEast + WALL, roof, roof + WALL, north + WALL, ledgeNorth + WALL);
            Slab("Wall_West", ledge, stone, ledgeWest - WALL, ledgeWest, l.Floor, roof, north + WALL, ledgeNorth);
            Slab("Wall_East", ledge, stone, ledgeEast, ledgeEast + WALL, l.Floor, roof, north + WALL, ledgeNorth);
            float gapHalf = cave.ChimneyWidth * 0.5f + 0.8f;
            Slab("Wall_North_W", ledge, stone, ledgeWest - WALL, cave.ChimneyFrom.x - gapHalf, l.Floor, roof, ledgeNorth, ledgeNorth + WALL);
            Slab("Wall_North_E", ledge, stone, cave.ChimneyFrom.x + gapHalf, ledgeEast + WALL, l.Floor, roof, ledgeNorth, ledgeNorth + WALL);
            Slab("Wall_North_Header", ledge, stone, cave.ChimneyFrom.x - gapHalf, cave.ChimneyFrom.x + gapHalf, l.Floor + cave.TunnelHeight, roof, ledgeNorth, ledgeNorth + WALL);

            // Chimney: a level stub square through the ledge room's wall, then a ramp up to the scarp top; the ramp's last
            // metres are open to the sky.
            Vector2[] chimney = cave.Chimney;
            Vector2 down = cave.ChimneyDown;
            float exitGround = Area1BlockoutBuilder.Ground(terrain, cave.ChimneyExit - down * 1.5f);
            int last = chimney.Length - 1;
            for (int i = 1; i <= last; i++)
            {
                bool ramp = i == last;
                Tube(ramp ? "Chimney" : $"ChimneyFoot_{i}", root, stone, At(chimney[i - 1], l.Floor), At(chimney[i], ramp ? exitGround : l.Floor),
                    cave.ChimneyWidth, cave.TunnelHeight, i == 1 ? 0f : BEND, ramp ? 0f : BEND, ramp ? Area1WildsRules.CHIMNEY_HOLE + 1f : 0f,
                    Turn(chimney, i - 1), Turn(chimney, i), roofPastEnds: false);
                // A roof run past a joint between a level piece and a ramp hangs under 1.8 m over the walk and shuts it,
                // so those roofs stop at the joint and a block over it closes the crack between them.
                if (!ramp)
                    Area1BlockoutBuilder.Box($"ChimneyCap_{i}", root, stone, At(chimney[i], l.Floor + cave.TunnelHeight + WALL + 1.7f),   // its underside clears the ramp's first metres
                        new Vector3(cave.ChimneyWidth + WALL * 2f, 1.8f, cave.ChimneyWidth + WALL * 2f));
            }

            // The hole starts a metre before the ramp's top end: a level sill fills that gap, or a walker going down drops
            // into it and stays there.
            Transform sill = Area1BlockoutBuilder.Box("Chimney_Sill", root, stone, At(cave.ChimneyExit - down * 1f, exitGround - 0.5f),
                new Vector3(cave.ChimneyWidth + WALL * 2f, 1f, 2f));   // ends flush with the ramp's top: any overlap is a step
            sill.rotation = Quaternion.LookRotation(new Vector3(down.x, 0f, down.y), Vector3.up);

            // A bake collects the terrain without its holes, so the NavMesh stops at the face and at the chimney's top:
            // one link carries agents through each opening.
            Vector2 inward = (cave.Tunnel[1] - mouth).normalized;
            Link(root, At(mouth - inward * LINK_OUT, mouthGround), At(mouth + inward * LINK_IN, Mathf.Lerp(mouthGround, c.Floor, LINK_IN / total)), TUNNEL_WIDTH - 1f);
            float rampRun = Vector2.Distance(chimney[last - 1], cave.ChimneyExit), linkDown = Mathf.Min(rampRun - 1f, Area1WildsRules.CHIMNEY_HOLE + 2.5f);
            Link(root, At(cave.ChimneyExit - down * LINK_OUT, exitGround), At(cave.ChimneyExit + down * linkDown, Mathf.Lerp(exitGround, l.Floor, linkDown / rampRun)),
                cave.ChimneyWidth - 0.8f);

            // Rocks: around the mouth, so the opening reads as a crack between boulders, and a ring at the chimney's top.
            var random = new System.Random(SEED);
            float Spin() => (float)random.NextDouble() * 360f;
            Vector2 into = (cave.Tunnel[1] - mouth).normalized, side = new Vector2(-into.y, into.x);
            int index = 0;
            void Rock(Vector2 at, float lift, GameObject prefab, Vector3 scale)
            {
                var position = new Vector3(at.x, Area1BlockoutBuilder.Ground(terrain, at) + lift, at.y);
                Area1SitesBuilder.PlaceRock(prefab, $"Rock_{index++:00}", root, position, Spin(), scale);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Rock(mouth + side * s * 4.8f - into * 0.6f, -0.5f, rockLow, new Vector3(1.3f, 1.9f, 1.3f));
                Rock(mouth + side * s * 7.5f - into * 1.8f, -0.4f, rockLow, new Vector3(1.5f, 1.3f, 1.5f));
                Rock(mouth + side * s * 4.2f - into * 4f, -0.3f, rockLow, Vector3.one);
            }
            Vector2 across = new Vector2(-down.y, down.x);
            foreach (float s in new[] { -1f, 1f })
            {
                // The low rock is 6 to 7 m across: nearer than this it closes the ramp.
                Rock(cave.ChimneyExit + down * 1f + across * s * 5.6f, -0.5f, rockLow, Vector3.one);
                Rock(cave.ChimneyExit + down * 5f + across * s * 5.2f, -0.5f, rockLow, new Vector3(0.9f, 0.8f, 0.9f));
            }
            Rock(cave.ChimneyExit + down * 10f, -0.2f, rockLow, Vector3.one);   // over the roofed stretch, clear of the open one

            // The hole in the face is taller than the tunnel: a block over the roof closes the window above it.
            float lintelLow = mouthGround + cave.TunnelHeight + WALL * 0.5f;
            Vector3 lintel = At(mouth + into * 1.9f, lintelLow + 2.25f);
            Transform block = Area1BlockoutBuilder.Box("Mouth_Lintel", root, stone, lintel, new Vector3(2.4f, 4.5f, TUNNEL_WIDTH + WALL * 2f));
            block.rotation = Quaternion.LookRotation(new Vector3(-into.y, 0f, into.x), Vector3.up);
        }

        // ----------------------------------------------------------------------------------- sites

        internal static void BuildSites(IReadOnlyDictionary<string, JObject> features, Area1WildsRules rules, Terrain terrain,
            Material timber, Material stone, Material canvas, GameObject rockLow, Transform root)
        {
            Transform Site(string name, string id, out Vector2 at)
            {
                at = default;
                if (!features.TryGetValue(id, out JObject f) || !Area1BlockoutBuilder.HasPosition(f)) return null;
                at = Area1BlockoutBuilder.Position(f);
                Transform site = Group(name, root);
                site.position = new Vector3(at.x, Area1BlockoutBuilder.Ground(terrain, at), at.y);
                return site;
            }
            Transform Part(string name, Transform site, Material material, Vector3 local, Vector3 size, Vector3 euler = default)
            {
                Transform box = Area1RemoteSites.Local(name, site, material, local, size);
                box.localRotation = Quaternion.Euler(euler);
                return box;
            }
            void FireRing(Transform site, Vector3 centre)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Part($"FireStone_{i}", site, stone, centre + new Vector3(Mathf.Cos(a) * 0.5f, 0.1f, Mathf.Sin(a) * 0.5f), new Vector3(0.3f, 0.25f, 0.3f));
                }
            }

            // The Company's warning at the edge of the safe ground: a gibbet and a board, 5 m off the road.
            Transform gibbet = Site("Gibbet", "wild-gibbet", out _);
            if (gibbet != null)
            {
                Part("Post", gibbet, timber, new Vector3(0f, 2f, 0f), new Vector3(0.3f, 5f, 0.3f));
                Part("Arm", gibbet, timber, new Vector3(0.8f, 4.3f, 0f), new Vector3(1.9f, 0.25f, 0.25f));
                Part("Brace", gibbet, timber, new Vector3(0.45f, 3.8f, 0f), new Vector3(1.2f, 0.15f, 0.15f), new Vector3(0f, 0f, 45f));
                Part("Cage", gibbet, canvas, new Vector3(1.5f, 3.1f, 0f), new Vector3(0.55f, 1.7f, 0.45f));
                Part("BoardPost", gibbet, timber, new Vector3(-1.8f, 0.6f, 1f), new Vector3(0.15f, 2.2f, 0.15f));
                Part("WarningBoard", gibbet, timber, new Vector3(-1.8f, 1.4f, 1.1f), new Vector3(1.2f, 0.7f, 0.08f));
            }

            Transform cart = Site("BrokenCart", "wild-broken-cart", out _);
            if (cart != null)
            {
                Part("Bed", cart, timber, new Vector3(0f, 0.55f, 0f), new Vector3(2.8f, 0.3f, 1.5f), new Vector3(0f, 25f, 14f));
                Part("Wheel", cart, timber, new Vector3(-0.9f, 0.55f, 0.9f), new Vector3(1.1f, 1.1f, 0.15f), new Vector3(0f, 25f, 0f));
                Part("WheelOff", cart, timber, new Vector3(1.8f, 0.1f, -1.4f), new Vector3(1.1f, 0.15f, 1.1f));
                Part("Shaft", cart, timber, new Vector3(-2.4f, 0.3f, -0.6f), new Vector3(2.2f, 0.12f, 0.12f), new Vector3(0f, 25f, -8f));
                Part("Block_0", cart, stone, new Vector3(1.4f, 0.3f, 0.6f), new Vector3(0.9f, 0.6f, 0.6f), new Vector3(0f, 40f, 0f));
                Part("Block_1", cart, stone, new Vector3(2.3f, 0.25f, 1.5f), new Vector3(0.8f, 0.5f, 0.6f), new Vector3(0f, 75f, 0f));
                Part("Block_2", cart, stone, new Vector3(0.6f, 0.9f, 0f), new Vector3(0.8f, 0.5f, 0.6f), new Vector3(0f, 25f, 14f));
            }

            // A worker who ran: cold fire, bedroll, the body, a pack. Out of sight of the road, behind knoll 1.
            Transform hollow = Site("RunawaysHollow", "wild-runaways-hollow", out _);
            if (hollow != null)
            {
                FireRing(hollow, Vector3.zero);
                Part("Bedroll", hollow, canvas, new Vector3(1.6f, 0.08f, 0.4f), new Vector3(1.9f, 0.15f, 0.7f), new Vector3(0f, 20f, 0f));
                Part("Body", hollow, canvas, new Vector3(-1.9f, 0.15f, -1.2f), new Vector3(1.7f, 0.3f, 0.5f), new Vector3(0f, -35f, 0f));
                Part("Pack", hollow, timber, new Vector3(1.2f, 0.2f, -1.1f), new Vector3(0.5f, 0.4f, 0.4f));
                Part("LeanTo", hollow, canvas, new Vector3(2f, 0.9f, 1.3f), new Vector3(2.4f, 0.06f, 1.8f), new Vector3(35f, 20f, 0f));
            }

            Transform meadow = Site("WolfMeadow", "wild-wolf-meadow", out Vector2 meadowAt);
            if (meadow != null)
            {
                Part("Body", meadow, canvas, new Vector3(3f, 0.15f, -2f), new Vector3(1.7f, 0.3f, 0.5f), new Vector3(0f, 60f, 0f));
                Part("Pack", meadow, timber, new Vector3(4.2f, 0.2f, -0.6f), new Vector3(0.5f, 0.4f, 0.4f), new Vector3(0f, 15f, 0f));
                Part("Bones", meadow, stone, new Vector3(-2.5f, 0.1f, 3f), new Vector3(1.2f, 0.2f, 0.8f));
                var at = new Vector3(meadowAt.x - 6f, Area1BlockoutBuilder.Ground(terrain, meadowAt + new Vector2(-6f, 4f)) - 0.4f, meadowAt.y + 4f);
                Area1SitesBuilder.PlaceRock(rockLow, "DenRock", meadow, at, 40f, new Vector3(1.5f, 1.2f, 1.5f));
            }

            // One monolith of the old world (module 1.2 m: 1.2 x 2.4 x 8.4), tilted and sunk at the lake's edge.
            Transform stele = Site("Stele", "wild-stele", out _);
            if (stele != null)
                Part("Monolith", stele, stone, new Vector3(0f, 2.2f, 0f), new Vector3(2.4f, 8.4f, 1.2f), new Vector3(14f, 30f, 9f));

            Transform fishing = Site("FishingSpot", "wild-fishing-spot", out _);
            if (fishing != null)
            {
                FireRing(fishing, new Vector3(0f, 0f, -1.5f));
                Part("LogSeat", fishing, timber, new Vector3(-1.2f, 0.2f, -2.4f), new Vector3(1.8f, 0.4f, 0.4f), new Vector3(0f, 30f, 0f));
                Part("Rod", fishing, timber, new Vector3(0.8f, 0.7f, 0.8f), new Vector3(0.05f, 0.05f, 2.6f), new Vector3(-25f, 10f, 0f));
                Part("Creel", fishing, timber, new Vector3(1.3f, 0.15f, -0.4f), new Vector3(0.4f, 0.3f, 0.3f));
            }

            // The Tooth: ledges winding up its back (east and south, away from the road), a cairn and a cache on top.
            foreach (Area1WildsRules.Crag crag in rules.Crags)
            {
                Transform tooth = Group("Tooth", root);
                float top = Area1BlockoutBuilder.Ground(terrain, crag.At);
                tooth.position = new Vector3(crag.At.x, top, crag.At.y);
                float foot = Area1BlockoutBuilder.Ground(terrain, crag.At + Vector2.right * (crag.Radius + 2f));
                int steps = Mathf.Max(1, Mathf.CeilToInt((top - foot) / LEDGE_STEP) - 1);
                for (int i = 0; i < steps; i++)
                {
                    float t = i / (float)steps;
                    float angle = Mathf.Lerp(-10f, -230f, t) * Mathf.Deg2Rad;   // from the east, round by the south, to the west
                    float radius = Mathf.Lerp(crag.Radius * 0.85f, crag.Radius * 0.38f, t);
                    float y = foot + (i + 1) * LEDGE_STEP;
                    var size = new Vector3(2.6f, 4f, 2.6f);
                    Transform step = Area1BlockoutBuilder.Box($"Ledge_{i:00}", tooth, stone,
                        new Vector3(crag.At.x + Mathf.Cos(angle) * radius, y - size.y * 0.5f, crag.At.y + Mathf.Sin(angle) * radius), size);
                    step.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                }
                Part("Cairn_0", tooth, stone, new Vector3(0.9f, 0.25f, 0.6f), new Vector3(0.9f, 0.5f, 0.9f));
                Part("Cairn_1", tooth, stone, new Vector3(0.9f, 0.7f, 0.6f), new Vector3(0.65f, 0.4f, 0.65f), new Vector3(0f, 30f, 0f));
                Part("Cairn_2", tooth, stone, new Vector3(0.9f, 1.05f, 0.6f), new Vector3(0.4f, 0.3f, 0.4f), new Vector3(0f, 55f, 0f));
                Part("ToothCache", tooth, timber, new Vector3(-0.8f, 0.25f, -0.5f), new Vector3(0.8f, 0.5f, 0.5f), new Vector3(0f, 20f, 0f));
            }
        }

        // --------------------------------------------------------------------------------- helpers

        private static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        private static void Link(Transform root, Vector3 from, Vector3 to, float width)
        {
            NavMeshLink link = root.gameObject.AddComponent<NavMeshLink>();
            link.startPoint = root.InverseTransformPoint(from);
            link.endPoint = root.InverseTransformPoint(to);
            link.width = width;
            link.bidirectional = true;
            link.autoUpdate = false;
        }

        /// <summary>The turn a line makes at point <paramref name="i"/>: -1 left, +1 right, 0 at its ends or when straight.</summary>
        private static int Turn(Vector2[] line, int i)
        {
            if (i <= 0 || i >= line.Length - 1) return 0;
            Vector2 a = line[i] - line[i - 1], b = line[i + 1] - line[i];
            float cross = a.x * b.y - a.y * b.x;
            return Mathf.Abs(cross) < 1e-4f ? 0 : cross > 0f ? -1 : 1;
        }

        private static Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>An axis-aligned block between world bounds.</summary>
        private static void Slab(string name, Transform parent, Material material, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            if (x1 - x0 < 0.05f || y1 - y0 < 0.05f || z1 - z0 < 0.05f) return;
            Area1BlockoutBuilder.Box(name, parent, material, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, y1 - y0, z1 - z0));
        }

        /// <summary>
        /// A passage from floor point <paramref name="a"/> to <paramref name="b"/>: floor, two walls and a roof, pitched with
        /// the slope. The pieces run past each end by the given lengths; the roof stops <paramref name="openEnd"/> short of b.
        /// </summary>
        private static void Tube(string name, Transform parent, Material material, Vector3 a, Vector3 b, float width, float height,
            float before, float after, float openEnd, int turnBefore = 0, int turnAfter = 0, bool roofPastEnds = true)
        {
            Transform tube = Group(name, parent);
            float length = Vector3.Distance(a, b);
            tube.SetPositionAndRotation(a, Quaternion.LookRotation(b - a, Vector3.up));
            float run = length + before + after, mid = (length + after - before) * 0.5f;
            Area1RemoteSites.Local("Floor", tube, material, new Vector3(0f, -WALL * 0.5f, mid), new Vector3(width + WALL * 2f, WALL, run));
            // Where the roof is open the walls would stand out of the ground: they stop with the roof, and upright curbs
            // level with the top end close the sides of the open stretch instead.
            // At a bend only the outer wall runs past the joint: the inner one would stand in the next piece's way.
            // A pitched wall leans back over its own start, into the piece before it: a steep tube
            // begins its walls where their tops clear the joint, and upright jambs close the sides up to there.
            Vector3 dir = (b - a).normalized;
            float pitch = Mathf.Abs(dir.y), leanStart = pitch > 0.2f ? (height + WALL * 0.5f) * pitch / Mathf.Sqrt(1f - pitch * pitch) : 0f;
            if (leanStart > 0f)
            {
                Vector3 level = new Vector3(dir.x, 0f, dir.z).normalized, sideways = new Vector3(level.z, 0f, -level.x);
                float jambRun = leanStart * Mathf.Sqrt(1f - pitch * pitch) + WALL * 0.5f, jambTop = a.y + height + WALL + jambRun * pitch;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 centre = a + level * jambRun * 0.5f + sideways * side * (width + WALL) * 0.5f;
                    centre.y = (a.y - WALL + jambTop) * 0.5f;
                    Transform jamb = Area1BlockoutBuilder.Box(side < 0f ? "Jamb_L" : "Jamb_R", tube, material, centre, new Vector3(WALL, jambTop - a.y + WALL, jambRun));
                    jamb.rotation = Quaternion.LookRotation(level, Vector3.up);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                float back = leanStart > 0f ? -leanStart : turnBefore == 0 || side == -turnBefore ? before : 0f;
                float front = openEnd > 0f ? length - openEnd : length + (turnAfter == 0 || side == -turnAfter ? after : 0f);
                Area1RemoteSites.Local(side < 0 ? "Wall_L" : "Wall_R", tube, material,
                    new Vector3(side * (width + WALL) * 0.5f, height * 0.5f, (front - back) * 0.5f), new Vector3(WALL, height + WALL, front + back));
            }
            if (openEnd > 0f)
            {
                Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z).normalized, across = new Vector3(flat.z, 0f, -flat.x);
                float reach = openEnd + after, low = b.y - reach * Mathf.Abs((b - a).normalized.y) - WALL;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 centre = b - flat * (reach * 0.5f - after * 0.5f) + across * side * (width + WALL) * 0.5f;
                    centre.y = (low + b.y) * 0.5f;
                    Transform curb = Area1BlockoutBuilder.Box(side < 0f ? "Curb_L" : "Curb_R", tube, material, centre, new Vector3(WALL, b.y - low, reach + after));
                    curb.rotation = Quaternion.LookRotation(flat, Vector3.up);
                }
            }
            float roofBack = roofPastEnds ? before : 0f;
            float roofFront = openEnd > 0f ? length - openEnd : length + (roofPastEnds ? after : 0f);
            if (roofFront + roofBack > 0.1f)
                Area1RemoteSites.Local("Roof", tube, material, new Vector3(0f, height + WALL * 0.5f, (roofFront - roofBack) * 0.5f),
                    new Vector3(width + WALL * 2f, WALL, roofFront + roofBack));
        }
    }
}

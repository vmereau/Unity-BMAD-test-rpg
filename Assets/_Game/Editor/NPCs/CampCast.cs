using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Core;
using UnityEngine;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// The men the camp polish pass adds to StartingTown (spec-camp-polish-and-life, part 9 and 10): nameless workers and
    /// guards, the innkeeper and the doctor, with what each wears, carries and does over a day. Data and pure rules only:
    /// <see cref="CampCastAssets"/> makes their assets, <see cref="CampCastScene"/> puts them in the scene, and
    /// <c>CampCastTests</c> holds the rules (a day without a gap, one man per bed, seat and spot, no face twice in a place).
    /// Once a man stands in the scene his own object is the truth: a rerun fills what is missing and never puts a table's
    /// value back over a hand edit.
    /// </summary>
    internal static class CampCast
    {
        internal enum Trade { Worker, Guard, Named }

        /// <summary>One part of a day. Hours as in <see cref="NpcRoutineBlock"/>; which other fields count depends on the activity.</summary>
        internal sealed class Block
        {
            public string Label;
            public int Start, End;
            public NpcActivity Activity;
            public NpcWorkKind Work;
            /// <summary>Stand, Work, Talk: a key of <see cref="Spots"/>.</summary>
            public string Spot;
            /// <summary>Patrol: a key of <see cref="Routes"/>.</summary>
            public string Route;
            /// <summary>Sleep: a key of <see cref="Beds"/>.</summary>
            public string Bed;
            /// <summary>Sit, Eat: the seat's rooted scene path.</summary>
            public string Seat;
            /// <summary>Eat: the holder whose other seats he may take when his own is occupied (the table).</summary>
            public string Table;
        }

        internal sealed class Member
        {
            /// <summary>His object in the scene (<c>CampWorker_Quarry6</c>); his asset is <c>NPC_&lt;Name&gt;</c>.</summary>
            public string Name;
            public string DisplayName;
            public Trade Trade;
            /// <summary>His folder under <c>Data/NPCs</c>, and his group under the scene's <c>NPCs</c>.</summary>
            public string Folder, Group;
            /// <summary>Without <c>Talking</c>; his tone and voice as the assets' last word.</summary>
            public string Head, Tone, Voice;
            public bool Shield;
            public int Purse;
            public bool Torch;
            public (string item, int count, bool deep)[] Carries;
            /// <summary>What he wears instead of his trade's clothes; null = those.</summary>
            public string Wears;
            public Block[] Day;

            public string AssetPath => $"{NPCS}/{Folder}/NPC_{Name}.asset";
            public string ScenePath => $"/NPCs/{Group}/{Name}";
        }

        internal readonly struct Place
        {
            public readonly Vector3 Position;
            public readonly float Yaw;
            /// <summary>Another builder stands this spot: used as it is, never made here.</summary>
            public readonly bool Theirs;
            public Place(float x, float y, float z, float yaw, bool theirs = false)
            {
                Position = new Vector3(x, y, z);
                Yaw = yaw;
                Theirs = theirs;
            }
        }

        internal readonly struct BedPlace
        {
            public readonly string Path;
            /// <summary>Sibling floor beds share a name: the one nearest to this is meant.</summary>
            public readonly Vector3 Near;
            public BedPlace(string path, float x, float y, float z)
            {
                Path = path;
                Near = new Vector3(x, y, z);
            }
        }

        internal const string NPCS = "Assets/_Game/Data/NPCs";
        internal const string HEADS = "Assets/_Game/Data/Characters/Heads";
        private const string TENTS = "/Area1_Blockout/TentCamp", STONES = "/Area1_Blockout/WorkshopYard/Pieces";
        private const string MESS = TENTS + "/Canteen/Cookhouse/Tables", TAVERN = "/Camp/ShortMeasure/Interior";
        private const string BARRACKS = "/Camp/Garrison/Interior/BarracksTable", SICK = "/Camp/TimberYard/Interior";

        /// <summary>Two men of one face are never nearer to each other than this while both are up.</summary>
        internal const float FACE_DISTANCE = 15f;
        /// <summary>NPCs at Talk spots this near each other talk (<c>NpcRoutine</c>'s group): a group stays inside it, groups stay apart.</summary>
        internal const float TALK_DISTANCE = 4f;

        // ----------------------------------------------------------------------------------------------------------------- places

        /// <summary>Under <c>/NpcRoutineSpots</c>, by name. Heights are a start for the NavMesh search.</summary>
        internal static readonly Dictionary<string, Place> Spots = new Dictionary<string, Place>
        {
            ["Spot_CampWorker_Quarry6_Work"] = new Place(220.25f, 25.05f, -103f, 90f),        // the block on the sledge
            ["Spot_Stoneworks_FireSide"] = new Place(36.2f, 0.62f, 3.8f, 185f),          // third man of the masons' fire
            ["Spot_CampWorker_Quarry7_Work"] = new Place(23.4f, 0.51f, -8.1f, 180f),     // the stack behind the rough blocks
            ["Spot_CampWorker_Field6_Garden"] = new Place(-34.05f, 0.65f, -68f, 90f),          // in a furrow, at the row
            ["Spot_CampWorker_Timber6_ChoppingBlock"] = new Place(-14.2f, 0f, 14.2f, 180f),
            ["Spot_CampWorker_Timber6_Evening"] = new Place(-1.5f, 0f, 13f, 47f),
            ["Spot_CampWorker_Timber7_Evening"] = new Place(-0.2f, 0f, 14.2f, -133f),
            ["Spot_CampWorker_Timber7_Shop"] = new Place(-37.2f, 0.55f, -1.5f, 0f),
            ["Spot_CampWorker_Timber7_Porch"] = new Place(-42f, 0.62f, -9f, 180f),
            ["Spot_Ansel_ChoppingBlock"] = new Place(14f, 0.47f, 13.2f, 270f),        // the east court's block
            ["Spot_Doctor_Porch"] = new Place(-42.4f, 0.85f, -11.4f, 10f),
            ["Spot_Doctor_Treatment"] = new Place(-44.9f, 0.85f, -14.35f, 90f),
            ["Spot_Doctor_Ward"] = new Place(-41.8f, 0.85f, -14.5f, 135f),
            ["Spot_Innkeeper_Kitchen"] = new Place(-25.2f, 0.85f, -18.2f, 90f),
            ["Spot_Innkeeper_Bar"] = new Place(-20.64f, 0.85f, -18f, 90f),               // the model's barkeep anchor
            ["Spot_CompanyGuard_Watchman_Yard"] = new Place(-20f, 0.24f, -38f, 45f),
            ["Spot_CompanyGuard_CompanyYard_Yard"] = new Place(-18.6f, 0.19f, -36.6f, -135f),
            // The hunting camp, at the marks of its pieces (HuntingCampBuilder): the skinning table, a stretched hide, the arrow bench, the block.
            ["Spot_HunterSkinner_Table"] = new Place(39.9f, 7.92f, 220.74f, 192f),
            ["Spot_HunterSkinner_Hide"] = new Place(27.66f, 6.72f, 231.7f, 340f),
            ["Spot_HunterFletcher_Bench"] = new Place(37.06f, 7.36f, 224.51f, 120f),
            ["Spot_HunterFletcher_ChoppingBlock"] = new Place(41.7f, 8.38f, 218.35f, 0f),
            ["Spot_Garrison_Watchman"] = new Place(-11.5f, 5.51f, -31.6f, 90f, true),
            ["Spot_Garrison_Sergeant"] = new Place(-12.3f, 0.28f, -31.55f, -90f, true),
        };

        /// <summary>Under <c>/NpcPatrolRoutes/&lt;man&gt;</c>, walked in order and round again.</summary>
        internal static readonly Dictionary<string, (string name, Vector3 at)[]> Routes = new Dictionary<string, (string, Vector3)[]>
        {
            ["CampWorker_Dock1"] = new[]
            {
                ("WP_0_FisheryYard", new Vector3(-27f, 1.74f, 59f)), ("WP_1_ShedDoors", new Vector3(-20f, 0.59f, 57.5f)),
                ("WP_2_Shelf", new Vector3(-8f, -0.17f, 58.5f)), ("WP_3_RampFoot", new Vector3(3f, 1.77f, 57.5f)),
                ("WP_4_Shelf", new Vector3(-8f, -0.17f, 57.5f)),
            },
            ["CompanyGuard_Sergeant"] = new[]
            {
                ("WP_0_Well", new Vector3(-30f, 0.62f, -32.5f)), ("WP_1_YardGate", new Vector3(-20.5f, 0.52f, -31f)),
                ("WP_2_Barracks", new Vector3(-24.5f, 0.6f, -38f)), ("WP_3_WestYard", new Vector3(-36f, 0.62f, -33.5f)),
            },
            ["CompanyGuard_FortRoad"] = new[]
            {
                ("WP_0_ForgeCourt", new Vector3(-17f, 0.14f, 4f)), ("WP_1_StoreFront", new Vector3(-14f, 0.23f, -9f)),
                ("WP_2_Yard", new Vector3(8f, 0f, -10f)), ("WP_3_TavernRoad", new Vector3(-2f, 0.2f, -20f)),
                ("WP_4_FortRoad", new Vector3(-9.5f, 0.14f, -34.5f)), ("WP_5_YardWest", new Vector3(-8f, 0f, -8f)),
            },
            ["CompanyGuard_CompanyYard"] = new[]
            {
                ("WP_0_StoreFront", new Vector3(-14f, 0.23f, -9f)), ("WP_1_ForgeCourt", new Vector3(-28f, 0.38f, 5f)),
                ("WP_2_InnerFence", new Vector3(-6f, 0f, 4f)), ("WP_3_Stoneworks", new Vector3(15f, 0.43f, -0.7f)),
                ("WP_4_YardEast", new Vector3(10.2f, 0.33f, -12.4f)), ("WP_5_TavernRoad", new Vector3(-10f, 0.14f, -29f)),
            },
        };

        internal static readonly Dictionary<string, BedPlace> Beds = new Dictionary<string, BedPlace>
        {
            ["Stoneworks2"] = new BedPlace(STONES + "/Hut_2/FloorBed", 33f, 0.89f, 7.63f),
            ["Stoneworks3"] = new BedPlace(STONES + "/Hut_3/FloorBed", 38f, 0.89f, 7.63f),
            ["Shelves1"] = new BedPlace(TENTS + "/WretchesCorner/Shelves/Pieces/Hovel_1/Goods/FloorBed", -12.26f, 0.05f, 30.4f),
            ["Shelves4"] = new BedPlace(TENTS + "/WretchesCorner/Shelves/Pieces/Hovel_4/Goods/FloorBed", -23.86f, 1.36f, 34.9f),
            ["ShelvesLeanTo"] = new BedPlace(TENTS + "/WretchesCorner/Shelves/Pieces/LeanTo/Goods/FloorBed", -9.2f, 0.6f, 42.5f),
            ["ShelvesAlcove2"] = new BedPlace(TENTS + "/WretchesCorner/Shelves/Pieces/Alcove_2/Goods/FloorBed", -26.6f, 0.6f, 45.1f),
            ["WarrenShed"] = new BedPlace(TENTS + "/Warren/Pieces/SleepingShed/Goods/FloorBed", -31.91f, 0.44f, 10.65f),
            ["WarrenStilt"] = new BedPlace(TENTS + "/Warren/Pieces/StiltHut/Goods/FloorBed", -32.4f, 0.5f, 21.02f),
            ["SergeantsCot"] = new BedPlace("/Camp/Garrison/Interior/SergeantsCot/Bed_SickCot_0", -12f, 0.28f, -30.62f),
            ["ClerksBed"] = new BedPlace("/Camp/Garrison/Interior/ClerksBed/Bed_Good_Rust_0", -36.76f, 1.12f, -21.2f),
            ["SideEntranceBunk"] = new BedPlace("/Camp/Garrison/GuardBed_SideEntrance", -23.35f, 0.77f, -43.16f),
            ["KeepersBed"] = new BedPlace(TAVERN + "/KeeperRoom/Bed_Good_Rust_0", -26.7f, 4.05f, -27.6f),
            ["BunkhouseDoor"] = new BedPlace("/Camp/EastCourt/Interior/Bunkhouse/Bed_WorkerPallet_4", 10.9f, 0.47f, 15.32f),
            ["HuntersLodge1"] = new BedPlace("/Camp/HuntingCamp/HunterBed_1", 39.9f, 7.04f, 231.32f),
            ["HuntersLodge2"] = new BedPlace("/Camp/HuntingCamp/HunterBed_2", 38.55f, 6.99f, 232.66f),
            ["DoctorsBed"] = new BedPlace(SICK + "/DoctorsBed/Bed_Good_0", -44.5f, 0.85f, -13.06f),
        };

        // ------------------------------------------------------------------------------------------------------------------- cast

        internal static readonly Member[] Members =
        {
            Worker("CampWorker_Quarry6", "WorkerE", "Deep", "Male1_Wyatt", 7, new[] { ("Item_Bread", 1, false) },
                Sleep(22, 6, "Stoneworks2"), Work(6, 18, NpcWorkKind.Mine, "Spot_CampWorker_Quarry6_Work"),
                Eat("Supper", 18, 20, MESS + "/Table_0/Bench_0S/Seat_A", MESS + "/Table_0"), Talk("Evening", 20, 22, "Spot_Stoneworks_FireSide")),
            Worker("CampWorker_Quarry7", "WorkerF", "Fair", "Male2_Sawyer", 10, new[] { ("Item_SaltPork", 1, false), ("Item_ClayPipe", 1, false) },
                Sleep(22, 6, "Stoneworks3"), Work(6, 12, NpcWorkKind.Mine, "Spot_CampWorker_Quarry7_Work"), Talk("Noon", 12, 13, "Spot_Stoneworks_FireSide"),
                Work(13, 19, NpcWorkKind.Mine, "Spot_CampWorker_Quarry7_Work"),
                Eat("Tavern", 19, 22, TAVERN + "/Table_Window/Seat_TableBench_0/Seat_A", TAVERN + "/Table_Window")),
            Worker("CampWorker_Field6", "WorkerG", "Weathered", "Male3_Philip", 4, new[] { ("Item_Onion", 2, false) },
                Sleep(21, 5, "Shelves4"), Work(5, 12, NpcWorkKind.Harvest, "Spot_CampWorker_Field6_Garden"),
                Eat("Noon", 12, 14, MESS + "/Table_1/Bench_1S/Seat_A", MESS + "/Table_1"),
                Work(14, 18, NpcWorkKind.Harvest, "Spot_CampWorker_Field6_Garden"),
                Eat("Tavern", 18, 21, TAVERN + "/Table_Stair/Seat_TableBench_0/Seat_B", TAVERN + "/Table_Stair")),
            Worker("CampWorker_Timber6", "WorkerF", "Fair", "Male3_Philip", 5, new[] { ("Item_Apple", 1, false) },
                Sleep(22, 6, "WarrenShed"), Work(6, 12, NpcWorkKind.Chop, "Spot_CampWorker_Timber6_ChoppingBlock"),
                Eat("Noon", 12, 13, MESS + "/Table_1/Bench_1N/Seat_C", MESS + "/Table_1"),
                Work(13, 19, NpcWorkKind.Chop, "Spot_CampWorker_Timber6_ChoppingBlock"),
                Eat("Supper", 19, 20, MESS + "/Table_4/Bench_4S/Seat_A", MESS + "/Table_4"), Talk("Evening", 20, 22, "Spot_CampWorker_Timber6_Evening")),
            As(Worker("CampWorker_Timber7", "WorkerG", "Weathered", "Male1_Wyatt", 13, new[] { ("Item_WhittledFigure", 1, false), ("Item_Bread", 1, false) },
                Sleep(22, 6, "WarrenStilt"), Work(6, 12, NpcWorkKind.Chop, "Spot_CampWorker_Timber7_Shop"), Talk("Noon", 12, 13, "Spot_CampWorker_Timber7_Porch"),
                Work(13, 19, NpcWorkKind.Chop, "Spot_CampWorker_Timber7_Shop"),
                Eat("Supper", 19, 20, MESS + "/Table_4/Bench_4N/Seat_C", MESS + "/Table_4"), Talk("Evening", 20, 22, "Spot_CampWorker_Timber7_Evening")), "Carpenter", "Marten"),
            As(Worker("CampWorker_Dock1", "WorkerE", "Deep", "Male2_Sawyer", 8, new[] { ("Item_Beer", 1, false), ("Item_BoneDice", 1, false) },
                Sleep(22, 5, "Shelves1"), Patrol("Rounds", 5, 11, "CampWorker_Dock1"),
                Eat("Noon", 11, 12, MESS + "/Table_5/Bench_5S/Seat_A", MESS + "/Table_5"), Patrol("Rounds", 12, 19, "CampWorker_Dock1"),
                Eat("Tavern", 19, 22, TAVERN + "/Table_Window/Seat_TableBench_0/Seat_C", TAVERN + "/Table_Window")), "Colm", "Jordi"),

            Guard("CompanyGuard_Sergeant", "GuardC", "Fair", "Male1_Wyatt", true, 39, false, new[] { ("Item_Bread", 1, false), ("Item_ClayPipe", 1, false) },
                Sleep(21, 6, "SergeantsCot"), Stand("Gate", 6, 8, "Spot_Garrison_Sergeant"), Patrol("Rounds", 8, 12, "CompanyGuard_Sergeant"),
                Eat("Noon", 12, 13, BARRACKS + "/Seat_TableBench_0/Seat_B", BARRACKS), Stand("Gate", 13, 18, "Spot_Garrison_Sergeant"),
                Eat("Tavern", 18, 21, TAVERN + "/Table_Guards/Seat_TableBench_0/Seat_B", TAVERN + "/Table_Guards")),
            Guard("CompanyGuard_FortRoad", "DockGuard", "Fair", "Male2_Sawyer", true, 33, false, new[] { ("Item_SaltPork", 1, false) },
                Sleep(22, 6, "ClerksBed"), Patrol("Rounds", 6, 12, "CompanyGuard_FortRoad"),
                Eat("Noon", 12, 13, BARRACKS + "/Seat_TableBench_Wall_0/Seat_C", BARRACKS), Patrol("Rounds", 13, 18, "CompanyGuard_FortRoad"),
                Eat("Tavern", 18, 22, TAVERN + "/Table_Guards/Seat_TableBench_1/Seat_B", TAVERN + "/Table_Guards")),
            Guard("CompanyGuard_Watchman", "GuardD", "Olive", "Male3_Philip", false, 27, true, new[] { ("Item_Beer", 1, false), ("Item_Bread", 1, false) },
                Sleep(8, 15, "SideEntranceBunk"), Stand("Tower", 20, 6, "Spot_Garrison_Watchman"),
                Eat("Breakfast", 6, 8, BARRACKS + "/Seat_TableBench_0/Seat_A", BARRACKS), Talk("Yard", 15, 18, "Spot_CompanyGuard_Watchman_Yard"),
                Eat("Supper", 18, 20, BARRACKS + "/Seat_TableBench_0/Seat_A", BARRACKS)),
            Guard("CompanyGuard_CompanyYard", "GuardLeft", "Fair", "Male1_Wyatt", false, 24, true, new[] { ("Item_SaltPork", 1, false), ("Item_BoneDice", 1, false) },
                Sleep(8, 15, "ClerksBed"), Patrol("Rounds", 20, 6, "CompanyGuard_CompanyYard"),
                Eat("Breakfast", 6, 8, MESS + "/Table_5/Bench_5N/Seat_B", MESS + "/Table_5"), Talk("Yard", 15, 18, "Spot_CompanyGuard_CompanyYard_Yard"),
                Eat("Supper", 18, 20, BARRACKS + "/Seat_TableBench_Wall_0/Seat_B", BARRACKS)),

            Named("Innkeeper", "Gaspard Bonnet", "Workers", "Fair", "Male2_Sawyer", 38, new[] { ("Item_Bread", 1, false), ("Item_TallowCandle", 1, false) },
                Sleep(0, 7, "KeepersBed"), Stand("Kitchen", 7, 9, "Spot_Innkeeper_Kitchen"), Stand("Bar", 9, 14, "Spot_Innkeeper_Bar"),
                Eat("Meal", 14, 15, TAVERN + "/Table_Bar/Seat_TableBench_0/Seat_B", TAVERN + "/Table_Bar"), Stand("Bar", 15, 0, "Spot_Innkeeper_Bar")),
            Named("Doctor", "Lambert Sorel", "Company", "Fair", "Male3_Philip", 21, new[] { ("Item_Apple", 1, false), ("Item_Health_Potion", 1, true) },
                Sleep(22, 6, "DoctorsBed"), Stand("Treatment", 6, 8, "Spot_Doctor_Treatment"), Stand("Ward", 8, 12, "Spot_Doctor_Ward"),
                Talk("Noon", 12, 13, "Spot_Doctor_Porch"), Stand("Ward", 13, 19, "Spot_Doctor_Ward"),
                Sit("Evening", 19, 22, SICK + "/DoctorsStool/Seat_KitStool_0/Seat")),

            // The free worker path (docs/World/Areas/area-001/free-worker-path.md).
            As(Named("Wat", "Walter", "Workers", "Weathered", "Male3_Philip", 3, new[] { ("Item_Bread", 1, false) },
                Sleep(22, 6, "ShelvesLeanTo"), Sit("Fire", 6, 22, "/Camp/WretchesShelves/Seats/Seat_Fire_Wat")), "Wat", "Walter", "WorkerD"),
            As(Named("Jory", "Pascal", "Workers", "Fair", "Male2_Sawyer", 2, new[] { ("Item_Onion", 1, false) },
                Sleep(22, 6, "ShelvesAlcove2"), Sit("Fire", 6, 22, "/Camp/WretchesShelves/Seats/Seat_Fire_Jory")), "Jory", "Pascal", "WorkerF"),
            As(Named("Ansel", "Ansel", "Workers", "Olive", "Male3_Philip", 6, new[] { ("Item_WorkersSandwich", 1, false) },
                Sleep(22, 7, "BunkhouseDoor"), Work(7, 12, NpcWorkKind.Chop, "Spot_Ansel_ChoppingBlock"), Sit("Noon", 12, 13, "/Camp/EastCourt/Seats/Seat_Fire_Ansel"),
                Work(13, 19, NpcWorkKind.Chop, "Spot_Ansel_ChoppingBlock"), Sit("Fire", 19, 22, "/Camp/EastCourt/Seats/Seat_Fire_Ansel")), "Ansel", "Ansel", "WorkerC"),

            // Esteban Ibarra's two men at the hunting camp (spec-company-hunting-camp).
            Hunter("HunterSkinner", "WorkerE", "Deep", "Male2_Sawyer", 9, new[] { ("Item_SaltPork", 1, false), ("Item_BoneDice", 1, false) },
                Sleep(22, 5, "HuntersLodge1"), Stand("Hides", 5, 8, "Spot_HunterSkinner_Hide"), Stand("Skinning", 8, 12, "Spot_HunterSkinner_Table"),
                Sit("Noon", 12, 13, "/Camp/HuntingCamp/FireSeat_1/Seat_A"), Stand("Skinning", 13, 18, "Spot_HunterSkinner_Table"),
                Sit("Fire", 18, 22, "/Camp/HuntingCamp/FireSeat_1/Seat_A")),
            Hunter("HunterFletcher", "WorkerB", "Weathered", "Male1_Wyatt", 12, new[] { ("Item_Bread", 1, false), ("Item_ClayPipe", 1, false) },
                Sleep(23, 6, "HuntersLodge2"), Work(6, 9, NpcWorkKind.Chop, "Spot_HunterFletcher_ChoppingBlock"), Stand("Arrows", 9, 12, "Spot_HunterFletcher_Bench"),
                Sit("Noon", 12, 13, "/Camp/HuntingCamp/FireSeat_0/Seat_A"), Stand("Arrows", 13, 18, "Spot_HunterFletcher_Bench"),
                Sit("Fire", 18, 23, "/Camp/HuntingCamp/FireSeat_0/Seat_A")),
        };

        /// <summary>The Company's areas a Neutral man of the cast works in: he must be one of the owners, or he is put out of his own room.</summary>
        internal static readonly (string area, string member)[] Owners =
        {
            ("/RestrictedAreas/RA_ShortMeasure", "Innkeeper"), ("/RestrictedAreas/RA_ShortMeasureGuards", "Innkeeper"),
            ("/RestrictedAreas/RA_SickHouseTreatment", "Doctor"),
        };

        /// <summary>Heads made for this cast, each with its talking version (<see cref="CampCastHeads"/>).</summary>
        internal static readonly string[] NewHeads = { "Innkeeper", "Doctor", "WorkerE", "WorkerF", "WorkerG", "GuardC", "GuardD" };

        private static Member Worker(string name, string head, string tone, string voice, int purse, (string, int, bool)[] carries, params Block[] day) => new Member
        {
            Name = name, DisplayName = "Worker", Trade = Trade.Worker, Folder = "CampWorker", Group = "Workers", Head = head, Tone = tone, Voice = voice,
            Purse = purse, Carries = carries, Day = day,
        };

        private static Member Hunter(string name, string head, string tone, string voice, int purse, (string, int, bool)[] carries, params Block[] day)
        {
            Member man = Worker(name, head, tone, voice, purse, carries, day);
            man.DisplayName = "Hunter";
            man.Folder = name;
            man.Wears = "Armor_CompanyHunterClothes";
            return man;
        }

        private static Member Guard(string name, string head, string tone, string voice, bool shield, int purse, bool torch, (string, int, bool)[] carries, params Block[] day) => new Member
        {
            Name = name, DisplayName = "Company Guard", Trade = Trade.Guard, Folder = "CampGuard", Group = "Company", Head = head, Tone = tone, Voice = voice,
            Shield = shield, Purse = purse, Torch = torch, Day = day,
            Carries = new[] { ("Item_Health_Potion", 1, true) }.Concat(carries).ToArray(),
        };

        private static Member Named(string name, string displayName, string group, string tone, string voice, int purse, (string, int, bool)[] carries, params Block[] day) => new Member
        {
            Name = name, DisplayName = displayName, Trade = Trade.Named, Folder = name, Group = group, Head = name, Tone = tone, Voice = voice,
            Purse = purse, Carries = carries, Day = day,
        };

        /// <summary>A man who got a name and a sheet of his own (a quest's), or a named one who borrows a face: his object in the scene and his asset keep
        /// their names.</summary>
        private static Member As(Member man, string folder, string displayName, string head = null)
        {
            man.Folder = folder;
            man.DisplayName = displayName;
            if (head != null) man.Head = head;
            return man;
        }

        private static Block Sleep(int start, int end, string bed) => new Block { Label = "Sleep", Start = start, End = end, Activity = NpcActivity.Sleep, Bed = bed };
        private static Block Work(int start, int end, NpcWorkKind kind, string spot) => new Block { Label = "Work", Start = start, End = end, Activity = NpcActivity.Work, Work = kind, Spot = spot };
        private static Block Stand(string label, int start, int end, string spot) => new Block { Label = label, Start = start, End = end, Activity = NpcActivity.Stand, Spot = spot };
        private static Block Talk(string label, int start, int end, string spot) => new Block { Label = label, Start = start, End = end, Activity = NpcActivity.Talk, Spot = spot };
        private static Block Patrol(string label, int start, int end, string route) => new Block { Label = label, Start = start, End = end, Activity = NpcActivity.Patrol, Route = route };
        private static Block Sit(string label, int start, int end, string seat) => new Block { Label = label, Start = start, End = end, Activity = NpcActivity.Sit, Seat = seat };
        private static Block Eat(string label, int start, int end, string seat, string table) => new Block { Label = label, Start = start, End = end, Activity = NpcActivity.Eat, Seat = seat, Table = table };

        // ------------------------------------------------------------------------------------------------------------ rules (pure)

        /// <summary>The block a man is in at that hour; null when his day has a gap there.</summary>
        internal static Block At(Member member, int hour) => member.Day.FirstOrDefault(b => GameTime.IsHourInWindow(b.Start, b.End, hour));

        /// <summary>What only one man can use at a time in this block: his bed, his seat or his spot. Null for a round.</summary>
        internal static string Holds(Block block) => block.Bed ?? block.Seat ?? block.Spot;

        /// <summary>Hours no block or more than one covers, unknown places, places a block of its kind needs and lacks.</summary>
        internal static List<string> CheckDay(Member member)
        {
            var wrong = new List<string>();
            for (int hour = 0; hour < 24; hour++)
            {
                int covering = member.Day.Count(b => GameTime.IsHourInWindow(b.Start, b.End, hour));
                if (covering != 1) wrong.Add($"{member.Name}: {covering} blocks at {hour}:00");
            }
            foreach (Block block in member.Day)
            {
                string at = $"{member.Name}, {block.Label} {block.Start}-{block.End}";
                switch (block.Activity)
                {
                    case NpcActivity.Sleep: if (block.Bed == null || !Beds.ContainsKey(block.Bed)) wrong.Add($"{at}: no bed '{block.Bed}'"); break;
                    case NpcActivity.Patrol: if (block.Route == null || !Routes.ContainsKey(block.Route)) wrong.Add($"{at}: no route '{block.Route}'"); break;
                    case NpcActivity.Sit: if (block.Seat == null) wrong.Add($"{at}: no seat"); break;
                    case NpcActivity.Eat: if (block.Seat == null || block.Table == null || !block.Seat.StartsWith(block.Table + "/")) wrong.Add($"{at}: no seat at a table"); break;
                    default: if (block.Spot == null || !Spots.ContainsKey(block.Spot)) wrong.Add($"{at}: no spot '{block.Spot}'"); break;
                }
            }
            return wrong;
        }

        /// <summary>Two men in one bed, on one seat or at one spot at the same hour.</summary>
        internal static List<string> CheckBookings(IReadOnlyList<Member> members)
        {
            var wrong = new List<string>();
            for (int hour = 0; hour < 24; hour++)
                foreach (IGrouping<string, Member> group in members.Where(m => At(m, hour) != null && Holds(At(m, hour)) != null).GroupBy(m => Holds(At(m, hour))))
                    if (group.Count() > 1) wrong.Add($"{hour}:00 {group.Key}: {string.Join(", ", group.Select(m => m.Name))}");
            return wrong;
        }
    }
}

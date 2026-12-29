using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.World
{
    /// <summary>
    /// Places the daylight of the camp's furnished buildings (<see cref="InteriorDaylight"/>): one look volume a building and
    /// a cool light just inside each door and window, turned in and down. Under <c>Environment/LookVolumes</c>, which is
    /// hand-owned: a building that already has its daylight is left as it stands (delete it to have it placed again).
    /// </summary>
    internal static class InteriorDaylightBuilder
    {
        private const string TAG = "[InteriorDaylightBuilder]";
        internal const string LOOKS = "/Environment/LookVolumes";
        internal const string ROOT = "CampInteriors";
        internal const string LOOK_PATH = "Assets/_Game/Data/Look/Look_CampInterior.asset";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset";
        private const float BLEND = 3f, PRIORITY = 1f;
        // BLEND is what lets the look fade out behind a player who runs outside; InteriorDaylight keeps it off until the camera is in.
        private const float ANGLE = 130f, INNER_ANGLE = 30f, NEAR_PLANE = 0.1f;
        private const float HUT_INTENSITY = 3f, UPPER_INTENSITY = 5f, HUT_RANGE = 4f;
        private static readonly Color Sky = new Color(0.86f, 0.92f, 1f);

        // The look at full weight, by day: every value the region's own grade sets, since a local volume replaces it.
        private const float EXPOSURE = 1f, CONTRAST = 9f, SATURATION = -18f;

        internal struct Place
        {
            public string Name;
            public Vector3 Centre, Size;
            public float Yaw;
            /// <summary>Rooted path of what the place is measured from: its points are in that object's frame. Null: world points.</summary>
            public string Stands;
            /// <summary>A hut or a closet: its light reaches no further than the room, so it needs no shadow (many can be in view at once).</summary>
            public bool Small;
            /// <summary>Where the light stands, what it looks at.</summary>
            public (string name, Vector3 at, Vector3 towards, float intensity, float range)[] Openings;
        }

        internal static readonly Place[] Places =
        {
            new Place
            {
                Name = "ShortMeasure", Centre = new Vector3(-19.5f, 4.9f, -21.25f), Size = new Vector3(15.2f, 8.6f, 14.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("Hall_Door", new Vector3(-11.82f, 2f, -19.6f), new Vector3(-14.82f, 0.35f, -19.6f), 9f, 9f),
                    ("Hall_Window", new Vector3(-11.82f, 2.38f, -15.85f), new Vector3(-14.82f, 0.72f, -15.85f), 8f, 9f),
                    ("Hall_GalleryWindow", new Vector3(-11.82f, 5.42f, -18.15f), new Vector3(-14.82f, 4.38f, -18.15f), 12f, 12f),
                    ("Hall_NorthWindow", new Vector3(-20.35f, 5.4f, -13.82f), new Vector3(-20.35f, 3.9f, -16.82f), 8f, 10f),
                    ("Kitchen_Door", new Vector3(-27.18f, 1.98f, -20.15f), new Vector3(-24.18f, 0.33f, -20.15f), 9f, 7f),
                    ("Kitchen_Window", new Vector3(-25.7f, 2.3f, -13.82f), new Vector3(-25.7f, 0.65f, -16.82f), 7f, 7f),
                    ("Guards_Door", new Vector3(-15.05f, 1.98f, -28.68f), new Vector3(-15.05f, 0.33f, -25.68f), 7f, 8f),
                    ("Guards_Window", new Vector3(-11.82f, 2.35f, -23.35f), new Vector3(-14.82f, 0.7f, -23.35f), 5f, 7f),
                    ("Room_1", new Vector3(-20.7f, 5.33f, -28.68f), new Vector3(-20.7f, 3.67f, -25.68f), 8f, 7f),
                    ("Room_2", new Vector3(-16.95f, 5.38f, -28.68f), new Vector3(-16.95f, 3.73f, -25.68f), 8f, 7f),
                    ("Room_3", new Vector3(-11.82f, 5.33f, -24.1f), new Vector3(-14.82f, 3.67f, -24.1f), 8f, 7f),
                    ("Keeper", new Vector3(-27.18f, 5.38f, -25.7f), new Vector3(-24.18f, 3.73f, -25.7f), 9f, 7f),
                    ("Dormitory", new Vector3(-25.4f, 5.35f, -13.82f), new Vector3(-25.4f, 3.7f, -16.82f), 9f, 8f),
                },
            },
            new Place
            {
                Name = "SickHouse", Centre = new Vector3(-42.5f, 2.6f, -15.3f), Size = new Vector3(7.6f, 4.6f, 5.7f), Yaw = 0f,
                Openings = new[]
                {
                    ("Ward_Window", new Vector3(-40.1f, 2.2f, -12.47f), new Vector3(-40.1f, 0.55f, -15.47f), 7f, 8f),
                    ("Ward_Door", new Vector3(-42f, 1.98f, -12.47f), new Vector3(-42f, 0.33f, -15.47f), 6f, 8f),
                    ("Treatment_Door", new Vector3(-46.33f, 1.98f, -17.15f), new Vector3(-43.33f, 0.33f, -17.15f), 8f, 7f),
                },
            },
            new Place
            {
                Name = "Barracks", Centre = new Vector3(-23.1f, 2.67f, -41.67f), Size = new Vector3(14.2f, 4.4f, 4.9f), Yaw = 17.2f,
                Openings = new[]
                {
                    ("Barracks_Door", new Vector3(-27.62f, 2.07f, -37.7f), new Vector3(-28.5f, 0.47f, -40.52f), 7f, 8f),
                    ("Barracks_WindowA", new Vector3(-24.57f, 2.32f, -38.65f), new Vector3(-25.44f, 0.72f, -41.47f), 6f, 7f),
                    ("Barracks_WindowB", new Vector3(-21.32f, 2.32f, -39.66f), new Vector3(-22.19f, 0.72f, -42.47f), 6f, 7f),
                    ("Armoury_Door", new Vector3(-17.07f, 2.07f, -40.97f), new Vector3(-17.94f, 0.47f, -43.79f), 8f, 7f),
                },
            },
            new Place
            {
                Name = "StaffHouse", Centre = new Vector3(-39f, 3.02f, -22.62f), Size = new Vector3(11.5f, 4.4f, 4.9f), Yaw = 180.7f,
                Openings = new[]
                {
                    ("Hall_Door", new Vector3(-37.03f, 2.42f, -25.09f), new Vector3(-36.99f, 0.82f, -22.14f), 6f, 7f),
                    ("Office_Window", new Vector3(-34.48f, 2.62f, -25.12f), new Vector3(-34.44f, 1.02f, -22.18f), 5f, 7f),
                    ("Hall_Window", new Vector3(-39.88f, 2.62f, -25.06f), new Vector3(-39.84f, 1.02f, -22.11f), 5f, 7f),
                    ("Ledger_Window", new Vector3(-42.98f, 2.62f, -25.02f), new Vector3(-42.94f, 1.02f, -22.07f), 6f, 7f),
                },
            },
            new Place
            {
                Name = "GateTower", Centre = new Vector3(-12.4f, 1.86f, -31.6f), Size = new Vector3(2.7f, 3.6f, 2.7f), Yaw = 0f,
                Openings = new[]
                {
                    ("Tower_Window", new Vector3(-11.05f, 2.16f, -31.65f), new Vector3(-13.2f, 0.76f, -31.65f), 6f, 5f),
                },
            },
            new Place
            {
                Name = "ForgeStore", Centre = new Vector3(-11.5f, 2.9f, -1.3f), Size = new Vector3(10.5f, 5.4f, 5.2f), Yaw = 0f,
                Openings = new[]
                {
                    ("Shop_Door", new Vector3(-6.35f, 1.5f, -1.2f), new Vector3(-9.5f, 0.4f, -1.2f), 8f, 9f),
                    ("Shop_Hatch", new Vector3(-10.55f, 1.75f, -3.8f), new Vector3(-10.3f, 0.4f, -0.8f), 7f, 8f),
                    ("Back_Loft", new Vector3(-16.55f, 4.3f, -1.3f), new Vector3(-14f, 1f, -1.3f), 9f, 8f),
                    ("Back_Window", new Vector3(-12.3f, 1.7f, 1.2f), new Vector3(-13.5f, 0.5f, -1.5f), 6f, 6f),
                },
            },
            new Place
            {
                Name = "EdricRoom", Centre = new Vector3(-23.98f, 1.75f, -0.25f), Size = new Vector3(6.2f, 2.9f, 2.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("Edric_Door", new Vector3(-21.4f, 1.6f, -1.6f), new Vector3(-23.1f, 0.6f, 0.4f), 5f, 7f),
                },
            },
            // The forge's workshop is open to the south: no window, but its roof keeps the sun out all the same.
            new Place
            {
                Name = "Forge", Centre = new Vector3(-23.8f, 2f, -4.8f), Size = new Vector3(8.4f, 4.6f, 5.6f), Yaw = 0f,
                Openings = new[]
                {
                    ("Yard_West", new Vector3(-25.6f, 2.3f, -7.3f), new Vector3(-25f, 0.7f, -3.5f), 8f, 8f),
                    ("Yard_East", new Vector3(-21.6f, 2.3f, -7.3f), new Vector3(-22.4f, 0.7f, -3.5f), 8f, 8f),
                },
            },
            new Place
            {
                Name = "WarehouseHall", Stands = "/Area1_Blockout/Warehouse",
                Centre = new Vector3(-0.05f, 2.9f, 0f), Size = new Vector3(11.3f, 5.8f, 7.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Camp_Door", new Vector3(2.3f, 2.6f, -3.5f), new Vector3(-1.5f, 0.3f, 0.5f), 14f, 14f),
                    ("River_Door", new Vector3(2.4f, 2.6f, 3.45f), new Vector3(-1.5f, 0.3f, -0.5f), 12f, 14f),
                },
            },
            new Place
            {
                Name = "TallyRoom", Stands = "/Area1_Blockout/Warehouse",
                Centre = new Vector3(7.7f, 1.85f, 2.8f), Size = new Vector3(3.4f, 3.7f, 5.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("Tally_Gable", new Vector3(7.5f, 2.7f, 5.2f), new Vector3(7.7f, 0.4f, 2.4f), 8f, 8f),
                },
            },
            new Place
            {
                Name = "GangLongRoom", Stands = "/Area1_Blockout/TentCamp/MafiaZone/GangCorner/Pieces/LongRoom",
                Centre = new Vector3(0f, 1.65f, 0f), Size = new Vector3(6f, 3.3f, 7.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("East_Door", new Vector3(2.75f, 1.9f, 0.5f), new Vector3(-0.8f, 0.3f, -0.6f), 9f, 9f),
                    ("South_Vent", new Vector3(0f, 2.7f, 3.4f), new Vector3(-0.3f, 0.4f, 0.6f), 6f, 7f),
                },
            },
            new Place
            {
                Name = "SmokeDen", Stands = "/Area1_Blockout/TentCamp/MafiaZone/GangCorner/Pieces/Den", Small = true,
                Centre = new Vector3(0f, 1.15f, 0f), Size = new Vector3(4.3f, 2.3f, 5.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("North_Side", new Vector3(-1f, 1.7f, 2.4f), new Vector3(0.2f, 0.3f, 0.4f), 4f, 4.3f),
                    ("West_Gap", new Vector3(-1.9f, 1.7f, 1.6f), new Vector3(0.6f, 0.3f, -1f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "EastSleepingShed", Stands = "/Area1_Blockout/TentCamp/PlayersZone/EastCourt/Pieces/SleepingShed", Small = true,
                Centre = new Vector3(0f, 1.2f, 0f), Size = new Vector3(5.5f, 2.4f, 2.5f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front_West", new Vector3(-1.4f, 1.8f, 1.3f), new Vector3(-1.3f, 0.2f, -0.5f), 3f, 4f),
                    ("Front_East", new Vector3(1.4f, 1.8f, 1.3f), new Vector3(1.3f, 0.2f, -0.5f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "WarrenDen", Stands = "/Area1_Blockout/TentCamp/Warren/Pieces/Den", Small = true,
                Centre = new Vector3(0f, 1.3f, 0f), Size = new Vector3(6f, 2.6f, 3.2f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front_West", new Vector3(-1.5f, 2f, 1.6f), new Vector3(-1.4f, 0.2f, -0.6f), 3f, 4f),
                    ("Front_East", new Vector3(1.5f, 2f, 1.6f), new Vector3(1.4f, 0.2f, -0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "WarrenSleepingShed", Stands = "/Area1_Blockout/TentCamp/Warren/Pieces/SleepingShed", Small = true,
                Centre = new Vector3(0f, 1.2f, 0f), Size = new Vector3(7f, 2.4f, 2.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front_West", new Vector3(-1.8f, 1.8f, 1.3f), new Vector3(-1.7f, 0.2f, -0.5f), 3f, 4f),
                    ("Front_East", new Vector3(1.8f, 1.8f, 1.3f), new Vector3(1.7f, 0.2f, -0.5f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "KetchRoom", Stands = "/Area1_Blockout/TentCamp/MafiaZone/GangCorner/Pieces/KetchRoom", Small = true,
                Centre = new Vector3(0f, 1.3f, 0f), Size = new Vector3(2.9f, 2.7f, 3.1f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(0.5f, 1.9f, -1.4f), new Vector3(0f, 0.4f, 0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "GangTwinHut", Stands = "/Area1_Blockout/TentCamp/MafiaZone/GangCorner/Pieces/TwinHut", Small = true,
                Centre = new Vector3(0f, 1.35f, 0f), Size = new Vector3(6.2f, 2.7f, 3.5f), Yaw = 0f,
                Openings = new[]
                {
                    ("West_Door", new Vector3(-1.6f, 1.9f, -1.55f), new Vector3(-1.6f, 0.4f, 0.8f), 3f, 4f),
                    ("East_Door", new Vector3(1.6f, 1.9f, -1.55f), new Vector3(1.6f, 0.4f, 0.8f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "GangHouse", Stands = "/Area1_Blockout/GangHouse",
                Centre = new Vector3(0f, 1.7f, 0f), Size = new Vector3(8.5f, 3.4f, 5.5f), Yaw = 0f,
                Openings = new[]
                {
                    ("Camp_Door", new Vector3(-2f, 1.95f, 2.5f), new Vector3(-0.6f, 0.3f, -0.6f), 9f, 9f),
                    ("Lake_Door", new Vector3(1.2f, 1.95f, -2.5f), new Vector3(0.6f, 0.3f, 0.6f), 9f, 9f),
                },
            },
            new Place
            {
                Name = "TitheBarn", Stands = "/Area1_Blockout/Farm/Barn/Pieces/TitheBarn",
                Centre = new Vector3(0f, 3.4f, 0f), Size = new Vector3(15.6f, 6.8f, 7.6f), Yaw = 0f,
                Openings = new[]
                {
                    ("Cart_Door", new Vector3(0f, 3.2f, -3.7f), new Vector3(0f, 0.2f, 0.6f), 16f, 14f),
                    ("East_Boards", new Vector3(2.6f, 4.3f, -3f), new Vector3(6f, 1.8f, 1.2f), 9f, 10f),
                    ("West_Boards", new Vector3(-2.6f, 4.3f, -3f), new Vector3(-6.2f, 0.6f, 1.2f), 9f, 10f),
                },
            },
            new Place
            {
                Name = "TailorHouse", Stands = "/Area1_Blockout/CompanyYard/Pieces/TailorHouse", Small = true,
                Centre = new Vector3(0f, 2.45f, 0f), Size = new Vector3(6f, 4.9f, 5.2f), Yaw = 0f,
                Openings = new[]
                {
                    ("Shop_Window", new Vector3(-2.85f, 1.6f, -0.85f), new Vector3(-0.8f, 0.4f, -0.8f), 4f, 4.5f),
                    ("Front_Door", new Vector3(-2.85f, 1.9f, 1.55f), new Vector3(-0.8f, 0.3f, 1.1f), 3f, 4.5f),
                    ("Back_Door", new Vector3(-1.55f, 1.9f, -2.45f), new Vector3(-1.2f, 0.3f, -0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "ManagersHouse", Stands = "/Area1_Blockout/Farm/House/Pieces/ManagersHouse",
                Centre = new Vector3(0f, 2.1f, 0f), Size = new Vector3(8.7f, 4.2f, 5.7f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front_Door", new Vector3(-2f, 1.9f, 1.6f), new Vector3(-1.2f, 0.2f, -1f), 5f, 8f),
                    ("Hall_Window", new Vector3(0.5f, 1.6f, 2.75f), new Vector3(-0.4f, 0.4f, -1f), 7f, 6f),
                    ("Chamber_Window", new Vector3(4.25f, 1.6f, 0.7f), new Vector3(2.4f, 0.4f, -0.6f), 7f, 6f),
                },
            },
            new Place
            {
                Name = "GuardPost", Stands = "/Area1_Blockout/GuardPost/Pieces/House",
                Centre = new Vector3(0f, 1.5f, 0f), Size = new Vector3(3.3f, 3f, 6f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(-1.6f, 1.9f, -1.75f), new Vector3(0.3f, 0.3f, 0.4f), 8f, 8f),
                },
            },
            new Place
            {
                Name = "KeepWatch", Stands = "/Area1_Blockout/Fort",
                Centre = new Vector3(-24.2f, 13.1f, 21f), Size = new Vector3(6f, 3.4f, 6f), Yaw = 0f,
                Openings = new[]
                {
                    ("West_Window", new Vector3(-26.9f, 13.3f, 21f), new Vector3(-24.2f, 11.5f, 21f), 8f, 8f),
                    ("East_Window", new Vector3(-21.5f, 13.3f, 21.2f), new Vector3(-24.2f, 11.5f, 21f), 7f, 8f),
                },
            },
            new Place
            {
                Name = "KeepUpper", Stands = "/Area1_Blockout/Fort",
                Centre = new Vector3(-24.2f, 9.65f, 21f), Size = new Vector3(6f, 3.4f, 6f), Yaw = 0f,
                Openings = new[]
                {
                    ("West_Window", new Vector3(-26.9f, 9.9f, 21f), new Vector3(-24.2f, 8.1f, 21f), 9f, 9f),
                },
            },
            new Place
            {
                Name = "Bunkhouse", Stands = "/Area1_Blockout/TentCamp/PlayersZone/EastCourt/Pieces/Bunkhouse",
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(4.1f, 2.8f, 6.7f), Yaw = 0f,
                Openings = new[]
                {
                    ("East_Door", new Vector3(1.85f, 1.9f, -0.2f), new Vector3(-0.9f, 0.3f, -1.4f), 8f, 8f),
                    ("North_Door", new Vector3(0f, 1.9f, 3.1f), new Vector3(-0.2f, 0.3f, 0.6f), 7f, 7f),
                },
            },
            new Place
            {
                Name = "EastTwinHut", Stands = "/Area1_Blockout/TentCamp/PlayersZone/EastCourt/Pieces/TwinHut", Small = true,
                Centre = new Vector3(0f, 1.3f, 0f), Size = new Vector3(5.8f, 2.7f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("West_Door", new Vector3(-1.6f, 1.85f, -1.45f), new Vector3(-1.5f, 0.3f, 0.8f), 3f, 4f),
                    ("East_Door", new Vector3(1.6f, 1.85f, 1.45f), new Vector3(1.5f, 0.3f, -0.8f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "EastLongHut", Stands = "/Area1_Blockout/TentCamp/PlayersZone/EastCourt/Pieces/LongHut", Small = true,
                Centre = new Vector3(0f, 1.3f, 0f), Size = new Vector3(2.7f, 2.7f, 3.6f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(-1.15f, 1.85f, -0.8f), new Vector3(0.5f, 0.3f, 0.3f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "WarrenLoftHouse", Stands = "/Area1_Blockout/TentCamp/Warren/Pieces/LoftHouse",
                Centre = new Vector3(0f, 2.7f, 0f), Size = new Vector3(4.2f, 5.4f, 5.1f), Yaw = 0f,
                Openings = new[]
                {
                    ("Court_Door", new Vector3(0.6f, 1.85f, -2.35f), new Vector3(-0.4f, 0.2f, 0.4f), 7f, 7f),
                    ("Loft_East", new Vector3(1.9f, 4.6f, -0.5f), new Vector3(-0.7f, 2.8f, 0.2f), 7f, 7f),
                    ("Loft_West", new Vector3(-1.9f, 4.4f, 0.7f), new Vector3(0.7f, 2.8f, -0.3f), 5f, 6f),
                },
            },
            new Place
            {
                Name = "WarrenStiltHut", Stands = "/Area1_Blockout/TentCamp/Warren/Pieces/StiltHut", Small = true,
                Centre = new Vector3(0f, 4f, 0f), Size = new Vector3(2.4f, 2.8f, 5.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("South_Door", new Vector3(-1.1f, 4.5f, -1.9f), new Vector3(0.4f, 2.9f, -1.4f), 3f, 4f),
                    ("North_Door", new Vector3(-1.1f, 4.5f, 2.1f), new Vector3(0.4f, 2.9f, 1.5f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "WarrenGallery", Stands = "/Area1_Blockout/TentCamp/Warren/Pieces/BankRow", Small = true,
                Centre = new Vector3(-0.7f, 3.95f, -0.5f), Size = new Vector3(2.2f, 2.7f, 9.2f), Yaw = 0f,
                Openings = new[]
                {
                    ("Hut_1", new Vector3(0.25f, 4.5f, -3.1f), new Vector3(-1.1f, 2.9f, -3.7f), 3f, 4f),
                    ("Hut_2", new Vector3(0.25f, 4.5f, -1.2f), new Vector3(-1.1f, 2.9f, -0.5f), 3f, 4f),
                    ("Hut_3", new Vector3(0.25f, 4.5f, 3.1f), new Vector3(-1.1f, 2.9f, 2.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "MasonsLodge", Stands = "/Area1_Blockout/WorkshopYard/Pieces/Lodge",
                Centre = new Vector3(-3.1f, 1.95f, 0f), Size = new Vector3(4.8f, 3.9f, 7f), Yaw = 0f,
                Openings = new[]
                {
                    ("West_Door", new Vector3(-5.3f, 1.9f, 2.1f), new Vector3(-3f, 0.3f, -0.4f), 8f, 8f),
                    ("Bay_Door", new Vector3(-0.95f, 1.9f, 1.8f), new Vector3(-3.4f, 0.3f, -0.9f), 8f, 8f),
                },
            },
            new Place
            {
                Name = "MasonHut_0", Stands = "/Area1_Blockout/WorkshopYard/Pieces/Hut_0", Small = true,
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(3.8f, 2.4f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(-0.3f, 1.9f, -1.45f), new Vector3(0f, 0.6f, 0.7f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "MasonHut_1", Stands = "/Area1_Blockout/WorkshopYard/Pieces/Hut_1", Small = true,
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(3.8f, 2.4f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(0.3f, 1.9f, -1.45f), new Vector3(0f, 0.6f, 0.7f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "MasonHut_2", Stands = "/Area1_Blockout/WorkshopYard/Pieces/Hut_2", Small = true,
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(3.8f, 2.4f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(-0.3f, 1.9f, -1.45f), new Vector3(0f, 0.6f, 0.7f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "MasonHut_3", Stands = "/Area1_Blockout/WorkshopYard/Pieces/Hut_3", Small = true,
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(3.8f, 2.4f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(0.3f, 1.9f, -1.45f), new Vector3(0f, 0.6f, 0.7f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "MasonHut_4", Stands = "/Area1_Blockout/WorkshopYard/Pieces/Hut_4", Small = true,
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(3.8f, 2.4f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(-0.3f, 1.9f, -1.45f), new Vector3(0f, 0.6f, 0.7f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "TallyHut", Stands = "/Area1_Blockout/WorkshopYard/Pieces/TallyHut", Small = true,
                Centre = new Vector3(0f, 1.4f, 0f), Size = new Vector3(3.8f, 2.4f, 3.3f), Yaw = 0f,
                Openings = new[]
                {
                    ("Door", new Vector3(-0.3f, 1.9f, -1.45f), new Vector3(0f, 0.6f, 0.7f), 3f, 4.3f),
                },
            },
            new Place
            {
                Name = "ShelfRoom_1", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/ShelfRoom_1", Small = true,
                Centre = new Vector3(0f, 1.2f, -1.2f), Size = new Vector3(2.4f, 2.4f, 2.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.8f, 0.05f), new Vector3(0f, 0.3f, -1.4f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "ShelfRoom_2", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/ShelfRoom_2", Small = true,
                Centre = new Vector3(0f, 1.2f, -1.2f), Size = new Vector3(2.4f, 2.4f, 2.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.8f, 0.05f), new Vector3(0f, 0.3f, -1.4f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "ShelfRoom_3", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/ShelfRoom_3", Small = true,
                Centre = new Vector3(0f, 1.2f, -1.2f), Size = new Vector3(2.4f, 2.4f, 2.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.8f, 0.05f), new Vector3(0f, 0.3f, -1.4f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "ShelfRoom_4", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/ShelfRoom_4", Small = true,
                Centre = new Vector3(0f, 1.2f, -1.2f), Size = new Vector3(2.4f, 2.4f, 2.4f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.8f, 0.05f), new Vector3(0f, 0.3f, -1.4f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "Hovel_1", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/Hovel_1", Small = true,
                Centre = new Vector3(0f, 1f, 0f), Size = new Vector3(2.6f, 2.2f, 2.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.6f, 1.2f), new Vector3(0f, 0.2f, -0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "Hovel_2", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/Hovel_2", Small = true,
                Centre = new Vector3(0f, 1f, 0f), Size = new Vector3(2.6f, 2.2f, 2.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.6f, 1.2f), new Vector3(0f, 0.2f, -0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "Hovel_3", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/Hovel_3", Small = true,
                Centre = new Vector3(0f, 1f, 0f), Size = new Vector3(2.6f, 2.2f, 2.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.6f, 1.2f), new Vector3(0f, 0.2f, -0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "Hovel_4", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/Hovel_4", Small = true,
                Centre = new Vector3(0f, 1f, 0f), Size = new Vector3(2.6f, 2.2f, 2.8f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0f, 1.6f, 1.2f), new Vector3(0f, 0.2f, -0.6f), 3f, 4f),
                },
            },
            new Place
            {
                Name = "Burrow", Stands = "/Area1_Blockout/TentCamp/WretchesCorner/Shelves/Pieces/Burrow", Small = true,
                Centre = new Vector3(0.5f, 0.95f, 1f), Size = new Vector3(5.9f, 1.9f, 2f), Yaw = 0f,
                Openings = new[]
                {
                    ("Front", new Vector3(0.5f, 1.4f, 0.05f), new Vector3(0.5f, 0.2f, 1.6f), 3f, 4f),
                },
            },
        };

        /// <summary>The workers' huts of <see cref="SiteInteriors.WorkerHuts"/>: one light in each doorway, one in the window of a room upstairs.</summary>
        internal static Place[] HutPlaces() => GuardPostBuilder.ReadParts(WorkerHutKitBuilder.INTERIORS_PATH)?["pieces"].Select(hut =>
        {
            var door = (float)hut["door"];
            float upper = (float?)hut["upper"] ?? 0f;   // the floor of the room upstairs
            var openings = new List<(string, Vector3, Vector3, float, float)> { ("Door", new Vector3(door, 1.85f, 1.2f), new Vector3(-door * 0.4f, 0.3f, -0.6f), HUT_INTENSITY, HUT_RANGE) };
            if (upper > 0f) openings.Add(("Window_Up", new Vector3(door, upper + 1.5f, 1.2f), new Vector3(-door * 0.4f, upper + 0.2f, -0.6f), UPPER_INTENSITY, HUT_RANGE));
            return new Place
            {
                Name = "Hut " + hut["name"], Stands = (string)hut["stands"], Small = true,
                Centre = new Vector3(0f, upper > 0f ? 2.25f : 1.2f, 0f), Size = new Vector3(2.5f, upper > 0f ? 4.6f : 2.5f, 2.6f), Openings = openings.ToArray(),
            };
        }).ToArray() ?? Array.Empty<Place>();

        [MenuItem("Tools/World/Place Interior Daylight")]
        private static void PlaceMenu() => PlaceAll();

        /// <summary>Adds the daylight of the buildings that have none. Returns what it did.</summary>
        internal static string PlaceAll()
        {
            GameObject looks = GameObject.Find(LOOKS);
            var config = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            if (looks == null || config == null)
            {
                string problem = $"needs {LOOKS} in the open scene and {DAY_NIGHT}";
                GameLog.Error(TAG, problem);
                return problem;
            }
            VolumeProfile look = Look();
            Transform root = looks.transform.Find(ROOT);
            if (root == null)
            {
                root = new GameObject(ROOT).transform;
                root.SetParent(looks.transform, false);
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Place Interior Daylight");
            }
            int added = 0;
            var gone = new List<string>();
            Place[] places = Places.Concat(HutPlaces()).ToArray();
            foreach (Place place in places)
            {
                if (root.Find(place.Name) != null) continue;
                GameObject stood = place.Stands == null ? null : GameObject.Find(place.Stands);
                if (place.Stands != null && stood == null)
                {
                    gone.Add(place.Stands);
                    continue;
                }
                GameObject built = Build(root, place, config, stood == null ? null : stood.transform);
                built.GetComponent<Volume>().sharedProfile = look;
                Undo.RegisterCreatedObjectUndo(built, "Place Interior Daylight");
                added++;
            }
            if (added > 0) EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            if (gone.Count > 0) GameLog.Warn(TAG, $"gone or switched off, left without daylight: {string.Join(", ", gone)}");
            string done = $"{added} buildings given their daylight, {places.Length - added - gone.Count} left as they stand";
            GameLog.Info(TAG, done);
            return done;
        }

        internal static GameObject Build(Transform root, Place place, DayNightConfigSO config, Transform stands = null)
        {
            float lift = stands == null ? 0f : DistrictHutBuilder.Lift(stands.gameObject);   // a hut on stilts: its floor is over its origin
            Vector3 World(Vector3 point) => stands == null ? point : stands.TransformPoint(point) + stands.up * lift;
            var holder = new GameObject(place.Name);
            holder.transform.SetParent(root, false);
            holder.transform.SetPositionAndRotation(World(place.Centre), (stands == null ? Quaternion.identity : stands.rotation) * Quaternion.Euler(0f, place.Yaw, 0f));
            var box = holder.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = place.Size;
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = BLEND;
            volume.priority = PRIORITY;

            var day = new SerializedObject(holder.AddComponent<InteriorDaylight>());
            day.FindProperty("_config").objectReferenceValue = config;
            day.FindProperty("_volume").objectReferenceValue = volume;
            SerializedProperty lights = day.FindProperty("_lights");
            lights.arraySize = place.Openings.Length;
            for (int i = 0; i < place.Openings.Length; i++)
            {
                (string opening, Vector3 at, Vector3 towards, float intensity, float range) = place.Openings[i];
                lights.GetArrayElementAtIndex(i).objectReferenceValue = Opening(holder.transform, (opening, World(at), World(towards), intensity, range), !place.Small);
            }
            day.ApplyModifiedPropertiesWithoutUndo();
            return holder;
        }

        private static Light Opening(Transform holder, (string name, Vector3 at, Vector3 towards, float intensity, float range) opening, bool shadows)
        {
            var point = new GameObject(opening.name);
            point.transform.SetParent(holder, false);
            point.transform.SetPositionAndRotation(opening.at, Quaternion.LookRotation(opening.towards - opening.at));
            var light = point.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = Sky;
            light.intensity = opening.intensity;
            light.range = opening.range;
            light.spotAngle = ANGLE;
            light.innerSpotAngle = INNER_ANGLE;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (shadows)
            {
                light.shadowNearPlane = NEAR_PLANE;
                SiteLights.UseSiteShadowTier(light);
            }
            light.enabled = false;   // InteriorDaylight switches it on by day
            return light;
        }

        /// <summary>The shared look, made once; hand-owned from then on.</summary>
        private static VolumeProfile Look()
        {
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LOOK_PATH);
            if (look != null) return look;
            look = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(look, LOOK_PATH);
            var grade = look.Add<ColorAdjustments>();
            grade.postExposure.Override(EXPOSURE);
            grade.contrast.Override(CONTRAST);
            grade.saturation.Override(SATURATION);
            grade.colorFilter.Override(Color.white);
            grade.name = nameof(ColorAdjustments);
            grade.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(grade, look);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            return look;
        }
    }
}

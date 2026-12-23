using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// What stands loose in the four finished buildings, as their parts files list it (<see cref="SiteInteriors"/>): goods and
    /// chests. The parts files and the assets they name, not the scene, where a good may have been moved by hand.
    /// </summary>
    public class SiteInteriorsTests
    {
        private static IEnumerable<string> SiteNames => SiteInteriors.Sites.Select(s => s.Name);

        private static SiteInteriors.Site Site(string name) => SiteInteriors.Sites.First(s => s.Name == name);

        private static JObject Parts(string site) => JObject.Parse(File.ReadAllText(Site(site).Parts));

        private static List<SiteInteriors.Chest> Chests(JObject parts)
        {
            Assert.IsTrue(SiteInteriors.TryReadChests(parts, out List<SiteInteriors.Chest> chests, out string problem), problem);
            return chests;
        }

        [TestCaseSource(nameof(SiteNames))]
        public void PartsFile_Reads_AndEveryPieceHasMeshesOrGoods(string site)
        {
            JObject parts = Parts(site);
            Assert.IsTrue(GuardPostBuilder.TryReadPieces(parts, out _, out string problem), problem);
            Assert.IsNotEmpty(Chests(parts));
            Assert.IsTrue(parts["pieces"].Any(p => !p["meshes"].HasValues), "furniture has pieces of its own, movable by hand");
        }

        [TestCaseSource(nameof(SiteNames))]
        public void Goods_NameAPrefabThatExists_AndAPackPropStandsOnItsBase(string site)
        {
            foreach (JToken piece in Parts(site)["pieces"])
                foreach (JToken good in piece["goods"])
                {
                    string kit = $"{piece["name"]}/{good["kit"]}";
                    var prefab = (string)good["prefab"];
                    // The packs' pivots are anywhere, so their props are placed by the middle of the underside.
                    Assert.AreEqual(prefab == null ? SiteInteriors.PIVOT : SiteInteriors.BASE, (string)good["by"], kit);
                    Assert.IsFalse((bool)good["solid"], kit + ": what blocks the way has its box in the parts file, or on its own prefab");
                    if (prefab == null)
                    {
                        Assert.IsNotNull(SiteGoods.Path((string)good["kit"]), kit + " is no prefab of the game (Tools/World/Build Interior Kit, Build Seat And Tool Prefabs)");
                        Assert.AreEqual(1f, (float)good["scale"], kit + ": seats, beds and tables keep their size");
                    }
                    else Assert.IsTrue(File.Exists(prefab), $"{kit}: no {prefab}");
                }
        }

        [TestCaseSource(nameof(SiteNames))]
        public void Goods_HaveTheirAssets(string site)
        {
            foreach (string path in Parts(site)["pieces"].SelectMany(p => p["goods"]).Select(SiteInteriors.GoodPath).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
        }

        [TestCaseSource(nameof(SiteNames))]
        public void GoodNames_AreUniqueInTheirPiece_AndApproachesNameOneOfThem(string site)
        {
            var names = new HashSet<string>();
            foreach (JToken piece in Parts(site)["pieces"])
                foreach (string name in SiteInteriors.GoodNames(piece)) Assert.IsTrue(names.Add($"{piece["name"]}/{name}"), $"{piece["name"]}/{name} twice");
            foreach ((string piece, string good, SeatSide _) in Site(site).Approaches)
            {
                Assert.IsTrue(names.Contains($"{piece}/{good}"), $"{piece}/{good} is not in the parts file any more: its approach side is stale");
                Assert.IsTrue(good.StartsWith("Seat_") || good.StartsWith("Bed_"), good);
            }
        }

        [TestCaseSource(nameof(SiteNames))]
        public void Chests_StandInTheirRooms_WithItemsThatExist(string site)
        {
            JObject parts = Parts(site);
            List<SiteInteriors.Chest> chests = Chests(parts);
            Assert.IsEmpty(SiteInteriors.MissingItems(chests), "items without an asset");
            foreach (SiteInteriors.Chest chest in chests)
            {
                string pieceName = Site(site).Rooms.FirstOrDefault(r => r.room == chest.Room).piece;
                JToken piece = parts["pieces"].FirstOrDefault(p => (string)p["name"] == pieceName);
                Assert.IsNotNull(piece, $"{chest.Name}: {chest.Room} belongs to a piece");
                Vector3 local = Quaternion.Euler(0f, -(float)piece["yaw"], 0f) * (chest.Position - new Vector3((float)piece["position"][0], (float)piece["position"][1], (float)piece["position"][2]));
                float[] room = parts["anchors"][chest.Room].Select(v => (float)v).ToArray();
                Assert.IsTrue(local.x > room[0] && local.x < room[1] && local.y > room[2] - 0.05f && local.y < room[3] && local.z > room[4] && local.z < room[5], $"{chest.Name} is inside {chest.Room}: {local}");
            }
        }

        [Test]
        public void OwnedChests_HaveAnOwner_AndAFactOfTheirOwn()
        {
            var facts = new HashSet<string>();
            var waiting = new SortedSet<string>();   // the place command leaves their chests out
            foreach (SiteInteriors.Site site in SiteInteriors.Sites)
                foreach (SiteInteriors.Chest chest in Chests(Parts(site.Name)))
                {
                    if (chest.Owner == null) continue;
                    string owner = SiteInteriors.OwnerPath(chest.Owner);
                    if (owner == null) waiting.Add(chest.Owner);
                    else Assert.IsTrue(facts.Add(SiteInteriors.FactPath(owner, chest.Name)), chest.Name + ": its KilledFact is another chest's");
                }
            Assert.IsEmpty(waiting, "owners without an entity asset");
        }

        [Test]
        public void ChestNames_AreUniqueOverTheSites()
        {
            string[] names = SiteInteriors.Sites.SelectMany(s => Chests(Parts(s.Name))).Select(c => c.Name).ToArray();
            CollectionAssert.AllItemsAreUnique(names, "a KilledFact is called after its chest");
        }

        [TestCase("Table_Trestle", null, true)]
        [TestCase("Seat_Chair", null, true)]
        [TestCase("Bed_SickCot", null, true)]
        [TestCase("CookingStation_BreadOven", null, true)]
        [TestCase("Screen_Sick", null, true)]
        [TestCase("WashStand", null, true)]
        [TestCase("Meal_Bowl", null, false)]
        [TestCase("Candle_Dish", null, false)]
        [TestCase("PegRail", null, false)]
        [TestCase("Table_Wooden_02", "Assets/Pack/Table_Wooden_02.prefab", false)]
        public void OnlyTheGamesFurniture_ClosesTheFloor(string kit, string prefab, bool closes)
        {
            var good = new JObject { ["kit"] = kit };
            if (prefab != null) good["prefab"] = prefab;
            Assert.AreEqual(closes, SiteInteriors.ClosesFloor(good));
        }

        [Test]
        public void BrokenContainers_AreRefused_NamingTheChest()
        {
            foreach ((string what, Action<JObject> spoil) in new (string, Action<JObject>)[]
            {
                ("the list", p => p.Remove("containers")),
                ("a chest without items", p => ((JObject)p["containers"][0]).Remove("items")),
                ("a flat position", p => p["containers"][0]["position"] = new JArray(1, 2)),
                ("an unknown kind", p => p["containers"][0]["kind"] = "Container_Barrel"),
                ("an unknown room", p => p["containers"][0]["room"] = "roomNowhere"),
                ("an unknown lock", p => p["containers"][0]["lock"] = "Master"),
                ("a lock by number", p => p["containers"][0]["lock"] = "7"),
                ("an owner that is no name", p => p["containers"][0]["owner"] = 3),
                ("an item without a count", p => ((JObject)p["containers"][0]["items"][0]).Remove("count")),
                ("a count of none", p => p["containers"][0]["items"][0]["count"] = 0),
                ("two chests of one name", p => ((JArray)p["containers"]).Add(p["containers"][0].DeepClone())),
            })
            {
                JObject parts = Parts(SiteInteriors.TimberYard.Name);
                spoil(parts);
                Assert.IsFalse(SiteInteriors.TryReadChests(parts, out _, out string problem), what);
                Assert.IsNotEmpty(problem, what);
            }
        }

        [Test]
        public void BrokenGoods_AreRefused()
        {
            foreach ((string what, Action<JObject, JToken> spoil) in new (string, Action<JObject, JToken>)[]
            {
                ("no meshes and no goods", (p, piece) => ((JArray)piece["goods"]).Clear()),
                ("no scale", (p, piece) => piece["goods"][0]["scale"] = 0),
                ("placed by its top", (p, piece) => piece["goods"][0]["by"] = "top"),
                ("a prefab that is no path", (p, piece) => piece["goods"][0]["prefab"] = 4),
            })
            {
                JObject parts = Parts(SiteInteriors.TimberYard.Name);
                spoil(parts, parts["pieces"].First(p => !p["meshes"].HasValues));
                Assert.IsFalse(GuardPostBuilder.TryReadPieces(parts, out _, out string problem), what);
                Assert.IsNotEmpty(problem, what);
            }
        }

        [Test]
        public void InsideSlots_AreInEverySite_AndHaveTheirMaterials()
        {
            foreach ((string slot, string material) in SiteInteriors.InsideSlots)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(material), $"{slot}: {material} is missing (run Tools/World/Build Interior Kit)");
                Assert.IsTrue(SiteInteriors.IsCampOrKit(Path.GetFileNameWithoutExtension(material)), material);
                foreach (var slots in new[] { ShortMeasureBuilder.Slots, TimberYardBuilder.Slots, GarrisonBuilder.Slots, ForgeStoreBuilder.Slots })
                    CollectionAssert.Contains(slots, (slot, material));
            }
        }
    }
}

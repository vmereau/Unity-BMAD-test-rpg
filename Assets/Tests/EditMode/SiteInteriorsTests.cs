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
    /// What stands loose in the finished buildings and huts, as their parts files list it (<see cref="SiteInteriors"/>): goods and
    /// chests. The parts files and the assets they name, not the scene, where a good may have been moved by hand.
    /// </summary>
    public class SiteInteriorsTests
    {
        private static IEnumerable<string> SiteNames => SiteInteriors.Sites.Select(s => s.Name);

        private static SiteInteriors.Site Site(string name) => SiteInteriors.Sites.First(s => s.Name == name);

        private static JObject Parts(string site) => SiteInteriors.AsPieces(JObject.Parse(File.ReadAllText(Site(site).Parts)));

        private static List<SiteInteriors.Piece> Pieces(string site) => SiteInteriors.PiecesOf(Site(site), Parts(site));

        private static List<SiteInteriors.Chest> Chests(JObject parts)
        {
            Assert.IsTrue(SiteInteriors.TryReadChests(parts, out List<SiteInteriors.Chest> chests, out string problem), problem);
            return chests;
        }

        [TestCaseSource(nameof(SiteNames))]
        public void PartsFile_Reads_AndHasGoodsOfOurs(string site)
        {
            JObject parts = Parts(site);
            Assert.IsTrue(GuardPostBuilder.TryReadPieces(parts, out _, out string problem, site == SiteInteriors.CompanyYard.Name), problem);
            Assert.IsNotEmpty(Pieces(site).SelectMany(p => p.Goods));
            if (site == SiteInteriors.Farm.Name) Assert.IsEmpty(Chests(parts), "the manager's house holds no loot yet (spec-area-1-farm-yard-house-fields)");
            else if (site == SiteInteriors.CompanyYard.Name) Assert.IsEmpty(Chests(parts), "nobody lives at the tailor's yet (spec-area-1-company-yard)");
            else if (site == SiteInteriors.WretchesShelves.Name) Assert.IsEmpty(Chests(parts), "the wretches own no box");
            else if (site == SiteInteriors.FortDungeon.Name) Assert.IsEmpty(Chests(parts), "loot comes with the dungeon's quests (spec-area-1-fort-dungeon)");
            else Assert.IsNotEmpty(Chests(parts));
        }

        [Test]
        public void TheFirstFourSites_KeepTheirFurnitureInPiecesOfItsOwn()
        {
            foreach (SiteInteriors.Site site in new[] { SiteInteriors.ShortMeasure, SiteInteriors.TimberYard, SiteInteriors.Garrison, SiteInteriors.ForgeStore })
                Assert.IsTrue(Parts(site.Name)["pieces"].Any(p => !p["meshes"].HasValues), site.Name + ": movable by hand");
        }

        [Test]
        public void OlderGoods_StayTheirOwnBuilders()
        {
            var piece = new JObject { ["goods"] = new JArray(new JObject { ["kit"] = "SM_Mug" }, new JObject { ["kit"] = "Meal_Mug", ["by"] = "pivot" }) };
            Assert.AreEqual("SM_Mug", (string)SiteInteriors.NotOurs(piece).Single()["kit"]);
            foreach (string site in SiteNames)
                foreach (SiteInteriors.Piece ours in Pieces(site))
                    foreach (JToken good in ours.Goods) Assert.IsNotNull(good["by"], $"{site}/{ours.Name}");
        }

        [Test]
        public void ModelsInOnePiece_ReadAsPieces_ThatStandWhereTheirPrefabDoes()
        {
            CollectionAssert.AreEqual(new[] { "Hall", "Tally", "Cellar" }, Pieces(SiteInteriors.Warehouse.Name).Select(p => p.Name));
            CollectionAssert.AreEqual(new[] { "House" }, Pieces(SiteInteriors.GangHouse.Name).Select(p => p.Name));
            foreach (SiteInteriors.Site site in new[] { SiteInteriors.Warehouse, SiteInteriors.GangHouse })
                foreach (SiteInteriors.Piece piece in Pieces(site.Name))
                {
                    Assert.AreEqual(site.Seated, piece.Stands);
                    Assert.IsTrue(piece.Walls);
                }
        }

        [Test]
        public void EveryWorkerHut_NamesItsPlace_AndNoTwoShareOne()
        {
            List<SiteInteriors.Piece> huts = Pieces(SiteInteriors.WorkerHuts.Name);
            CollectionAssert.AllItemsAreUnique(huts.Select(h => h.Stands));
            CollectionAssert.AllItemsAreUnique(huts.Select(h => h.Name));
            foreach (SiteInteriors.Piece hut in huts) StringAssert.StartsWith("/Area1_Blockout/TentCamp/", hut.Stands);
            int cloaks = huts.SelectMany(h => h.Goods).Count(g => (string)g["kit"] == "Cloak_Hung");
            Assert.That(cloaks, Is.InRange(1, huts.Count / 2), "a cloak in every hut reads as copies");
        }

        [Test]
        public void CloakTones_AreMaterialsOfTheKit_AndDiffer()
        {
            CollectionAssert.AllItemsAreUnique(SiteInteriors.CloakTones);
            foreach (string tone in SiteInteriors.CloakTones) Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(InteriorKitBuilder.MaterialPath(tone)), tone);
        }

        [TestCaseSource(nameof(SiteNames))]
        public void Goods_NameAPrefabThatExists_AndAPackPropStandsOnItsBase(string site)
        {
            foreach (SiteInteriors.Piece piece in Pieces(site))
                foreach (JToken good in piece.Goods)
                {
                    string kit = $"{piece.Name}/{good["kit"]}";
                    var prefab = (string)good["prefab"];
                    // The packs' pivots are anywhere, so their props are placed by the middle of the underside.
                    bool pack = prefab != null && !prefab.StartsWith("Assets/_Game/");
                    Assert.AreEqual(pack ? SiteInteriors.BASE : SiteInteriors.PIVOT, (string)good["by"], kit);
                    if (site != SiteInteriors.WorkerHuts.Name)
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
            foreach (string path in Pieces(site).SelectMany(p => p.Goods).Select(SiteInteriors.GoodPath).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
        }

        [TestCaseSource(nameof(SiteNames))]
        public void GoodNames_AreUniqueInTheirPiece_AndApproachesNameOneOfThem(string site)
        {
            var names = new HashSet<string>();
            foreach (SiteInteriors.Piece piece in Pieces(site))
                foreach (string name in SiteInteriors.GoodNames(piece.Goods)) Assert.IsTrue(names.Add($"{piece.Name}/{name}"), $"{piece.Name}/{name} twice");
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
            List<SiteInteriors.Piece> pieces = Pieces(site);
            Assert.IsEmpty(SiteInteriors.MissingItems(chests), "items without an asset");
            foreach (SiteInteriors.Chest chest in chests)
            {
                SiteInteriors.Piece piece = SiteInteriors.PieceOf(Site(site), pieces, chest.Room);
                Assert.IsNotNull(piece, $"{chest.Name}: {chest.Room} belongs to a piece");
                if (!(parts["anchors"]?[chest.Room] is JArray box)) continue;   // the older sites' rooms have no box in the file
                Vector3 local = Quaternion.Euler(0f, -piece.Yaw, 0f) * (chest.Position - piece.Built);
                float[] room = box.Select(v => (float)v).ToArray();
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
        [TestCase("SM_Crate_B_01", "Assets/Pack/SM_Crate_B_01.prefab", true, true)]
        public void OnlyTheGamesFurniture_ClosesTheFloor(string kit, string prefab, bool closes, bool solid = false)
        {
            var good = new JObject { ["kit"] = kit, ["solid"] = solid };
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
                ("a room that is no box", p => p["anchors"][(string)p["containers"][0]["room"]] = new JArray(1, 2)),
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
        public void ARoomNobodyKnows_BelongsToNoPiece() =>
            Assert.IsNull(SiteInteriors.PieceOf(SiteInteriors.TimberYard, Pieces(SiteInteriors.TimberYard.Name), "roomNowhere"), "the place command names it and stops");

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
        public void SeatWithItsApproachInAWall_IsApproachedFromAFreeSide_AndAFreeOneIsLeftAlone()
        {
            var stool = AssetDatabase.LoadAssetAtPath<GameObject>(SeatAndToolPrefabBuilder.SEAT_FOLDER + "/Seat_KitStool.prefab");
            Assert.IsNotNull(stool, "the kit's stool");
            var interior = new GameObject("Interior");
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                interior.transform.position = new Vector3(0f, 500f, 0f);   // away from whatever scene is open
                var holder = new GameObject("Room").transform;
                holder.SetParent(interior.transform, false);
                var good = (GameObject)PrefabUtility.InstantiatePrefab(stool, holder);
                var seat = good.GetComponentInChildren<Seat>(true);
                Vector3 usual = seat.Approach.position;
                wall.transform.position = usual + Vector3.up;
                wall.transform.localScale = new Vector3(3f, 3f, 0.3f);

                Assert.AreEqual(1, SiteInteriors.ClearApproaches("Test", interior.transform));
                Assert.Greater(Vector3.Distance(usual, seat.Approach.position), 0.4f, "it left the wall");
                Vector3 free = seat.Approach.position;
                Assert.AreEqual(0, SiteInteriors.ClearApproaches("Test", interior.transform), "a second run");
                Assert.AreEqual(free, seat.Approach.position);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(interior);
                UnityEngine.Object.DestroyImmediate(wall);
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

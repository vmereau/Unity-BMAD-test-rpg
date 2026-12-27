using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class SaveDataSerializationTests
    {
        private static SaveData BuildFull() => new SaveData
        {
            version = GameConstants.SAVE_FORMAT_VERSION,
            meta = new SaveMeta { slotId = "slot_1", savedAtUtc = "2026-10-07T12:34:56.0000000Z", region = "StartingTown", regionName = "Altenau Camp", playerLevel = 3, playtimeSeconds = 123.5f, thumbnail = "AAEC" },
            region = "StartingTown",
            worldFacts = new Dictionary<string, bool> { { "Killed.abc", true }, { "World.gate", false } },
            recipeCrafts = new Dictionary<string, int> { { "Recipe.Known.Sandwich", 2 } },
            worldTimeSeconds = 2 * 86400d + 6 * 3600d,
            factions = new FactionStateSaveData
            {
                records = new List<FactionRecordSaveData>
                {
                    new FactionRecordSaveData { factionId = "company", baseStanding = "Neutral", earnedShunned = true, rankId = "runner" }
                }
            },
            fight = new FightSaveData
            {
                fighters = new List<FighterSaveData>
                {
                    new FighterSaveData { key = "gorm-guid", position = SVector3.From(new Vector3(4f, 0f, 5f)), rotation = SQuaternion.From(Quaternion.identity), health = 37f, fists = true, solo = true }
                },
                arena = new ArenaMatchSaveData { fight = "ArenaFight_Gorm", phase = "Fighting" }
            },
            player = new PlayerSaveData
            {
                position = SVector3.From(new Vector3(1f, 2f, 3f)),
                rotation = SQuaternion.From(Quaternion.Euler(0f, 90f, 0f)),
                health = 42f,
                baseStrength = 11, baseDexterity = 12, baseEndurance = 13, baseIntelligence = 14,
                xp = 300, totalKills = 4, level = 3, learningPoints = 2,
                skills = new List<string> { "lockpick" },
                inventory = new List<ItemStackSaveData> { new ItemStackSaveData { itemId = "potion", count = 3 } },
                equipped = new Dictionary<string, string> { { "Weapon", "sword" } },
                actionBar = new List<ActionBarSlotSaveData> { new ActionBarSlotSaveData { slotIndex = 0, inventoryIndex = 0, itemId = "potion" } },
                gold = 77
            },
            objects = new Dictionary<string, ObjectSaveData>
            {
                { "chest", new ObjectSaveData { inventory = new List<ItemStackSaveData>(), isLocked = false } },
                { "door", new ObjectSaveData { isOpen = true } },
                { "wolf", new ObjectSaveData { hasTransform = true, position = SVector3.From(Vector3.one), gold = 5 } },
                { "guard", new ObjectSaveData { equipped = new Dictionary<string, string> { { "Armor", "grunt_armor" } }, droppedWeaponId = "sword" } }
            },
            consumedObjects = new List<string> { "pickup1" },
            droppedItems = new List<DroppedItemSaveData> { new DroppedItemSaveData { region = "StartingTown", itemId = "potion", position = SVector3.From(Vector3.up) } }
        };

        [Test]
        public void RoundTrip_PreservesEveryField()
        {
            var original = BuildFull();
            string json = JsonConvert.SerializeObject(original, Formatting.Indented);
            var copy = JsonConvert.DeserializeObject<SaveData>(json);

            Assert.AreEqual(json, JsonConvert.SerializeObject(copy, Formatting.Indented));
            Assert.AreEqual(original.meta.savedAtUtc, copy.meta.savedAtUtc);
            Assert.AreEqual(true, copy.worldFacts["Killed.abc"]);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), copy.player.position.To());
            Assert.AreEqual(77, copy.player.gold);
            Assert.AreEqual("sword", copy.player.equipped["Weapon"]);
            Assert.AreEqual(2, copy.recipeCrafts["Recipe.Known.Sandwich"]);
            Assert.AreEqual(2 * 86400d + 6 * 3600d, copy.worldTimeSeconds);
            Assert.AreEqual("grunt_armor", copy.objects["guard"].equipped["Armor"]);
            Assert.AreEqual("sword", copy.objects["guard"].droppedWeaponId);
            Assert.AreEqual("company", copy.factions.records[0].factionId);
            Assert.AreEqual("Neutral", copy.factions.records[0].baseStanding);
            Assert.AreEqual("runner", copy.factions.records[0].rankId);
            Assert.IsTrue(copy.factions.records[0].earnedShunned);
            Assert.AreEqual("gorm-guid", copy.fight.fighters[0].key);
            Assert.AreEqual(new Vector3(4f, 0f, 5f), copy.fight.fighters[0].position.To());
            Assert.AreEqual(37f, copy.fight.fighters[0].health);
            Assert.IsTrue(copy.fight.fighters[0].fists);
            Assert.IsTrue(copy.fight.fighters[0].solo);
            Assert.AreEqual("ArenaFight_Gorm", copy.fight.arena.fight);
            Assert.AreEqual("Fighting", copy.fight.arena.phase);
        }

        [Test]
        public void OlderSave_WithoutFight_LoadsNull()
        {
            var obj = JObject.FromObject(BuildFull());
            Assert.IsTrue(obj.Remove("fight"));

            var copy = JsonConvert.DeserializeObject<SaveData>(obj.ToString());

            Assert.IsNull(copy.fight);
            Assert.AreEqual(42f, copy.player.health);
        }

        [Test]
        public void Fight_RoundTrips_ThePendingMurder()
        {
            var data = BuildFull();
            data.fight.murder = new MurderSaveData
            {
                victims = new List<MurderVictimSaveData>
                {
                    new MurderVictimSaveData { key = "worker-guid", factionIds = new List<string> { "company" }, displayName = "Tonio", lawFactionId = "company" }
                },
                witnesses = new List<MurderWitnessSaveData>
                {
                    new MurderWitnessSaveData { key = "guard-guid", role = "Fight" },
                    new MurderWitnessSaveData { key = "digger-guid", role = "Flee", hunting = true, position = SVector3.From(new Vector3(7f, 0f, 8f)), rotation = SQuaternion.From(Quaternion.identity), health = 55f }
                }
            };

            var copy = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(data));

            Assert.AreEqual(1, copy.fight.murder.victims.Count);
            Assert.AreEqual("worker-guid", copy.fight.murder.victims[0].key);
            CollectionAssert.AreEqual(new[] { "company" }, copy.fight.murder.victims[0].factionIds);
            Assert.AreEqual("Tonio", copy.fight.murder.victims[0].displayName);
            Assert.AreEqual("company", copy.fight.murder.victims[0].lawFactionId);
            Assert.AreEqual(2, copy.fight.murder.witnesses.Count);
            Assert.AreEqual("Fight", copy.fight.murder.witnesses[0].role);
            Assert.IsFalse(copy.fight.murder.witnesses[0].hunting);
            MurderWitnessSaveData fleer = copy.fight.murder.witnesses[1];
            Assert.AreEqual("Flee", fleer.role);
            Assert.IsTrue(fleer.hunting);
            Assert.AreEqual(new Vector3(7f, 0f, 8f), fleer.position.To());
            Assert.AreEqual(55f, fleer.health);
        }

        [Test]
        public void Factions_RoundTrip_FineRecords_AndOlderSaveReadsNull()
        {
            var data = BuildFull();
            data.factions.fineRecords = new List<FineRecordSaveData>
            {
                new FineRecordSaveData { victimName = "Ketch", ownerIds = new List<string> { "gang", "company" } },
                new FineRecordSaveData { victimName = null, ownerIds = new List<string> { "company" } }
            };

            var copy = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(data));
            Assert.AreEqual(2, copy.factions.fineRecords.Count);
            Assert.AreEqual("Ketch", copy.factions.fineRecords[0].victimName);
            CollectionAssert.AreEqual(new[] { "gang", "company" }, copy.factions.fineRecords[0].ownerIds);
            Assert.IsNull(copy.factions.fineRecords[1].victimName);

            // A save written before fine records has no list: it must read as null (the migration's signal).
            var obj = JObject.FromObject(data);
            Assert.IsTrue(((JObject)obj["factions"]).Remove("fineRecords"));
            var older = JsonConvert.DeserializeObject<SaveData>(obj.ToString());
            Assert.IsNull(older.factions.fineRecords);
        }

        [Test]
        public void Fight_WithoutArena_KeepsArenaNull()
        {
            var data = BuildFull();
            data.fight = new FightSaveData();

            var copy = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(data));

            Assert.IsNull(copy.fight.arena);
            Assert.IsNull(copy.fight.murder);
            Assert.AreEqual(0, copy.fight.fighters.Count);
        }

        [Test]
        public void OlderSave_WithoutFactions_LoadsNull()
        {
            var obj = JObject.FromObject(BuildFull());
            Assert.IsTrue(obj.Remove("factions"));

            var copy = JsonConvert.DeserializeObject<SaveData>(obj.ToString());

            Assert.IsNull(copy.factions);
            Assert.AreEqual(true, copy.worldFacts["Killed.abc"]);
        }

        [Test]
        public void OlderSave_WithoutRegionNameAndThumbnail_LoadsNull()
        {
            var obj = JObject.FromObject(BuildFull());
            var meta = (JObject)obj["meta"];
            Assert.IsTrue(meta.Remove("regionName"));
            Assert.IsTrue(meta.Remove("thumbnail"));

            var copy = JsonConvert.DeserializeObject<SaveData>(obj.ToString());

            Assert.IsNull(copy.meta.regionName);
            Assert.IsNull(copy.meta.thumbnail);
            Assert.AreEqual("StartingTown", copy.meta.region);
        }

        [Test]
        public void OlderSave_WithoutRecipeCrafts_LoadsNull()
        {
            var obj = JObject.FromObject(BuildFull());
            Assert.IsTrue(obj.Remove("recipeCrafts"));
            string json = obj.ToString();

            var copy = JsonConvert.DeserializeObject<SaveData>(json);

            Assert.IsNull(copy.recipeCrafts);
            Assert.AreEqual(true, copy.worldFacts["Killed.abc"]);
        }

        [Test]
        public void OlderSave_WithoutWorldTime_LoadsNull()
        {
            var obj = JObject.FromObject(BuildFull());
            Assert.IsTrue(obj.Remove("worldTimeSeconds"));

            var copy = JsonConvert.DeserializeObject<SaveData>(obj.ToString());

            Assert.IsNull(copy.worldTimeSeconds);
            Assert.AreEqual(true, copy.worldFacts["Killed.abc"]);
        }

        [Test]
        public void RoundTrip_NullableFieldsStayNullWhenAbsent()
        {
            var copy = JsonConvert.DeserializeObject<SaveData>(JsonConvert.SerializeObject(BuildFull()));

            var door = copy.objects["door"];
            Assert.IsNull(door.inventory);
            Assert.IsNull(door.gold);
            Assert.IsNull(door.isLocked);
            Assert.AreEqual(true, door.isOpen);
            Assert.AreEqual(false, copy.objects["chest"].isLocked);
            Assert.AreEqual(5, copy.objects["wolf"].gold);
            Assert.IsNull(door.equipped); // no NpcArmament / older save → loadout granted fresh
            Assert.IsNull(door.droppedWeaponId);
        }

        [Test]
        public void Json_ContainsNoUnityTypes()
        {
            string json = JsonConvert.SerializeObject(BuildFull());
            StringAssert.DoesNotContain("normalized", json);
            StringAssert.DoesNotContain("magnitude", json);
            StringAssert.DoesNotContain("eulerAngles", json);
        }
    }
}

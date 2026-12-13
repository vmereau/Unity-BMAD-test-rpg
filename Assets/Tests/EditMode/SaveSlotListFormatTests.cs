using System;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class SaveSlotListFormatTests
    {
        [Test]
        public void FormatSlotLabel_NamesQuickAutoAndManualSlots()
        {
            Assert.AreEqual("Quicksave", SaveSlotListUI.FormatSlotLabel(GameConstants.SAVE_SLOT_QUICK));
            Assert.AreEqual("Autosave", SaveSlotListUI.FormatSlotLabel(GameConstants.SAVE_SLOT_AUTO));
            Assert.AreEqual("Slot 3", SaveSlotListUI.FormatSlotLabel(GameConstants.SAVE_MANUAL_SLOT_PREFIX + "3"));
        }

        [Test]
        public void FormatDetails_MissingFile_IsEmpty()
        {
            var slot = new SlotInfo { slotId = "slot_1", exists = false };
            Assert.AreEqual("Empty", SaveSlotListUI.FormatDetails(slot, null));
        }

        [Test]
        public void FormatDetails_InvalidFile_ShowsCorruptedWithError()
        {
            var slot = new SlotInfo { slotId = "slot_1", exists = true, isValid = false, error = SaveFileStore.ERROR_CORRUPTED };
            Assert.AreEqual($"Corrupted — {SaveFileStore.ERROR_CORRUPTED}", SaveSlotListUI.FormatDetails(slot, null));
        }

        [Test]
        public void FormatDetails_ValidFile_ShowsRegionLevelDateAndPlaytime()
        {
            var savedAt = new DateTime(2026, 10, 8, 12, 30, 0, DateTimeKind.Utc);
            var slot = new SlotInfo
            {
                slotId = "slot_1",
                exists = true,
                isValid = true,
                meta = new SaveMeta
                {
                    slotId = "slot_1",
                    region = "StartingTown",
                    regionName = "Alderath Camp",
                    playerLevel = 4,
                    savedAtUtc = savedAt.ToString("o"),
                    playtimeSeconds = 3725f
                }
            };

            string expected = $"Alderath Camp · Level 4 · {SaveSlotListUI.FormatTimestamp(savedAt.ToString("o"))} · played 1:02";
            Assert.AreEqual(expected, SaveSlotListUI.FormatDetails(slot, null));
        }

        [Test]
        public void RegionName_OldSaveWithoutName_UsesTheCatalog()
        {
            var catalog = Catalog();
            try
            {
                var meta = new SaveMeta { region = "StartingTown" };
                Assert.AreEqual("Alderath Camp", SaveSlotListUI.RegionName(meta, catalog));
            }
            finally { UnityEngine.Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void RegionName_UnknownSceneOrNoCatalog_IsUnknownPlace()
        {
            var catalog = Catalog();
            try
            {
                Assert.AreEqual(RegionCatalogSO.UNKNOWN_PLACE, SaveSlotListUI.RegionName(new SaveMeta { region = "Nowhere" }, catalog));
                Assert.AreEqual(RegionCatalogSO.UNKNOWN_PLACE, SaveSlotListUI.RegionName(new SaveMeta { region = "StartingTown" }, null));
                Assert.AreEqual(RegionCatalogSO.UNKNOWN_PLACE, SaveSlotListUI.RegionName(null, catalog));
            }
            finally { UnityEngine.Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void StoredRegionName_SceneMissingFromTheCatalog_IsNull()
        {
            var catalog = Catalog();
            try
            {
                Assert.AreEqual("Alderath Camp", SaveSystem.StoredRegionName(catalog, "StartingTown"));
                Assert.IsNull(SaveSystem.StoredRegionName(catalog, "Nowhere"), "a later catalog row must still name it");
                Assert.IsNull(SaveSystem.StoredRegionName(null, "StartingTown"));
            }
            finally { UnityEngine.Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void RegionName_StoredUnknownPlace_UsesTheCatalog()
        {
            var catalog = Catalog();
            try
            {
                var meta = new SaveMeta { region = "StartingTown", regionName = RegionCatalogSO.UNKNOWN_PLACE };
                Assert.AreEqual("Alderath Camp", SaveSlotListUI.RegionName(meta, catalog));
            }
            finally { UnityEngine.Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void RegionName_StoredName_WinsOverTheCatalog()
        {
            var meta = new SaveMeta { region = "StartingTown", regionName = "Old Name" };
            Assert.AreEqual("Old Name", SaveSlotListUI.RegionName(meta, null));
        }

        private static RegionCatalogSO Catalog()
        {
            var catalog = UnityEngine.ScriptableObject.CreateInstance<RegionCatalogSO>();
            catalog.SetRegions(new[] { new RegionCatalogSO.Entry { sceneName = "StartingTown", displayName = "Alderath Camp" } });
            return catalog;
        }

        [Test]
        public void FormatTimestamp_ConvertsUtcToLocalTime()
        {
            var savedAt = new DateTime(2026, 10, 8, 12, 30, 0, DateTimeKind.Utc);
            Assert.AreEqual(savedAt.ToLocalTime().ToString("g"), SaveSlotListUI.FormatTimestamp(savedAt.ToString("o")));
        }

        [Test]
        public void FormatTimestamp_Unparseable_ReturnsPlaceholder()
        {
            Assert.AreEqual("?", SaveSlotListUI.FormatTimestamp("not a date"));
        }

        [TestCase(0f, "0:00")]
        [TestCase(59f, "0:00")]
        [TestCase(60f, "0:01")]
        [TestCase(3725f, "1:02")]
        [TestCase(-5f, "0:00")]
        public void FormatPlaytime_FormatsHoursAndMinutes(float seconds, string expected)
        {
            Assert.AreEqual(expected, SaveSlotListUI.FormatPlaytime(seconds));
        }
    }
}

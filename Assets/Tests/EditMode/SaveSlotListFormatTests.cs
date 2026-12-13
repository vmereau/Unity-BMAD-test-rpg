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

        // Death screen "Last save" line (spec-death-main-menu-origin-sleep-loading-slate-and-bone).
        private static readonly DateTime Now = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

        [TestCase(20d, "just now")]
        [TestCase(-300d, "just now")] // a clock set back
        [TestCase(60d, "1 minute ago")]
        [TestCase(240d, "4 minutes ago")]
        [TestCase(7200d, "2 hours ago")]
        [TestCase(86400d, "1 day ago")]
        [TestCase(259200d, "3 days ago")]
        public void FormatAge_SaysHowLongAgo(double secondsAgo, string expected)
        {
            Assert.AreEqual(expected, SaveSlotListUI.FormatAge(Now.AddSeconds(-secondsAgo).ToString("o"), Now));
        }

        [Test]
        public void FormatAge_TimestampWithoutZone_IsReadAsUtc()
        {
            string noZone = Now.AddMinutes(-4).ToString("yyyy-MM-ddTHH:mm:ss");
            Assert.AreEqual("4 minutes ago", SaveSlotListUI.FormatAge(noZone, Now));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("not a date")]
        public void FormatAge_BadTimestamp_IsNull(string savedAt)
        {
            Assert.IsNull(SaveSlotListUI.FormatAge(savedAt, Now));
        }

        [Test]
        public void FormatLastSave_ValidSave_NamesSlotRegionAndAge()
        {
            var slot = ValidSlot(Now.AddMinutes(-4).ToString("o"));
            Assert.AreEqual("Last save: Slot 1 · Alderath Camp · 4 minutes ago", SaveSlotListUI.FormatLastSave(slot, null, Now));
        }

        [Test]
        public void FormatLastSave_BadTimestamp_LeavesTheAgeOut()
        {
            Assert.AreEqual("Last save: Slot 1 · Alderath Camp", SaveSlotListUI.FormatLastSave(ValidSlot("garbage"), null, Now));
        }

        [Test]
        public void FormatLastSave_NoValidSave_SaysNoSavedGame()
        {
            Assert.AreEqual(SaveSlotListUI.NO_SAVE_LINE, SaveSlotListUI.FormatLastSave(null, null, Now));
            var broken = new SlotInfo { slotId = "slot_1", exists = true, isValid = false, error = SaveFileStore.ERROR_CORRUPTED };
            Assert.AreEqual(SaveSlotListUI.NO_SAVE_LINE, SaveSlotListUI.FormatLastSave(broken, null, Now));
            Assert.AreEqual("No saved game", SaveSlotListUI.NO_SAVE_LINE);
        }

        private static SlotInfo ValidSlot(string savedAt) => new()
        {
            slotId = GameConstants.SAVE_MANUAL_SLOT_PREFIX + "1",
            exists = true,
            isValid = true,
            meta = new SaveMeta { slotId = "slot_1", region = "StartingTown", regionName = "Alderath Camp", playerLevel = 4, savedAtUtc = savedAt },
        };
    }
}

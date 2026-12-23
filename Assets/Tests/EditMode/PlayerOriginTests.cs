using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    /// <summary>
    /// New-game origins (spec-player-origins): catalog lookup, silent stat / skill grants, GameSession hand-off and
    /// the pick-screen detail text. Edit Mode: Awake doesn't run on AddComponent, so fields are wired by reflection.
    /// </summary>
    public class PlayerOriginTests
    {
        private GameObject _go;
        private readonly List<Object> _cleanup = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            GameSession.Reset();
            _go = new GameObject("TestPlayer");
            _cleanup.Add(_go);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Reset();
            foreach (var o in _cleanup) if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private T SO<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(so);
            return so;
        }

        private SkillSO Skill(string id, string name)
        {
            var skill = SO<SkillSO>();
            Set(skill, "_skillId", id);
            Set(skill, "_displayName", name);
            return skill;
        }

        private T Item<T>(string name) where T : ItemSO
        {
            var item = SO<T>();
            item.itemName = name;
            return item;
        }

        private OriginCatalogSO Catalog(out OriginSO smith, out OriginSO wretch)
        {
            smith = SO<OriginSO>().Init("Blacksmith", "Blacksmith's Apprentice");
            wretch = SO<OriginSO>().Init("Wretch", "Wretch");
            var catalog = SO<OriginCatalogSO>();
            catalog.Init(new List<OriginSO> { smith, null, wretch }, wretch);
            return catalog;
        }

        // ── Catalog ───────────────────────────────────────────────────────────

        [Test]
        public void Find_KnownId_ReturnsOrigin()
        {
            var catalog = Catalog(out var smith, out _);
            Assert.AreSame(smith, catalog.Find("Blacksmith"));
        }

        [Test]
        public void Find_NullOrEmpty_ReturnsDefault()
        {
            var catalog = Catalog(out _, out var wretch);
            Assert.AreSame(wretch, catalog.Find(null));
            Assert.AreSame(wretch, catalog.Find(string.Empty));
        }

        [Test]
        public void Find_UnknownId_WarnsAndReturnsDefault()
        {
            var catalog = Catalog(out _, out var wretch);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Unknown origin 'Poacher'"));
            Assert.AreSame(wretch, catalog.Find("Poacher"));
        }

        [Test]
        public void Find_NoDefault_FallsBackToFirstOrigin()
        {
            var smith = SO<OriginSO>().Init("Blacksmith", "Blacksmith's Apprentice");
            var catalog = SO<OriginCatalogSO>();
            catalog.Init(new List<OriginSO> { null, smith }, null);
            Assert.AreSame(smith, catalog.Find(null));
        }

        [Test]
        public void FormatBonus_SkipsBonusesThatAreNeverApplied()
        {
            var origin = SO<OriginSO>().Init("Odd", "Odd", new List<OriginSO.StatBonus>
            {
                new OriginSO.StatBonus { stat = StatType.Defense, points = 2 },
                new OriginSO.StatBonus { stat = StatType.Strength, points = 0 }
            });
            Assert.AreEqual(OriginPickUI.NONE, OriginPickUI.FormatBonus(origin));
        }

        [Test]
        public void Picked_IsTheOriginWhoseFactIsTrue()
        {
            var smithFact = SO<WorldFact>();
            var wretchFact = SO<WorldFact>();
            var smith = SO<OriginSO>().Init("Blacksmith", "Smith", originFact: smithFact);
            var wretch = SO<OriginSO>().Init("Wretch", "Wretch", originFact: wretchFact);
            var catalog = SO<OriginCatalogSO>();
            catalog.Init(new List<OriginSO> { null, smith, wretch }, wretch);
            Assert.AreSame(smith, catalog.Picked(f => ReferenceEquals(f, smithFact)));
            Assert.IsNull(catalog.Picked(_ => false));
        }

        // ── The game's origins ────────────────────────────────────────────────

        private static List<OriginSO> Shipped() =>
            AssetDatabase.LoadAssetAtPath<OriginCatalogSO>("Assets/_Game/Data/Origins/OriginCatalog.asset").origins.ToList();

        [Test]
        public void Shipped_IdsFactsAndArtworks_AreTheirOwn_AndTheWretchIsLast()
        {
            var origins = Shipped();
            CollectionAssert.AreEqual(new[] { "Blacksmith", "Joiner", "Pickpocket", "PitFighter", "Wretch" }, origins.Select(o => o.originId));
            Assert.That(origins.Select(o => o.originFact), Is.Unique.And.All.Not.Null);
            Assert.That(origins.Select(o => o.artwork), Is.Unique.And.All.Not.Null);
            foreach (var origin in origins) Assert.AreEqual("Origin_" + origin.originId, origin.originFact.name.Replace("WorldFact_", ""));
        }

        [Test]
        public void Shipped_EveryOriginButTheWretch_HasTenPoints_ASkill_AndBelongings()
        {
            foreach (var origin in Shipped())
            {
                bool wretch = origin.originId == "Wretch";
                Assert.AreEqual(wretch ? 0 : 10, origin.statBonuses.Sum(b => b.points), origin.originId);
                Assert.AreEqual(wretch, origin.skill == null, origin.originId);
                Assert.AreEqual(!wretch, origin.hasBelongings, origin.originId);
                Assert.AreEqual(wretch, origin.belongings.Count == 0, origin.originId);
            }
        }

        [Test]
        public void Shipped_Belongings_AreRealItems_NoEquipment()
        {
            foreach (var origin in Shipped())
                foreach (var belonging in origin.belongings)
                {
                    Assert.IsNotNull(belonging.item, origin.originId);
                    Assert.Greater(belonging.count, 0, origin.originId);
                    Assert.IsFalse(belonging.item is EquipableItemSO, $"{origin.originId}: {belonging.item.name}");
                }
        }

        // ── Silent grants ─────────────────────────────────────────────────────

        [Test]
        public void AddBaseStat_RaisesBaseStat_OneStatsChanged_IgnoresNonPositive()
        {
            var stats = _go.AddComponent<PlayerStats>();
            var changed = SO<GameEventSO_Void>();
            Set(stats, "_onStatsChanged", changed);
            int raises = 0;
            changed.AddListener(_ => raises++);
            stats.RestoreBaseStats(10, 10, 10, 10);
            raises = 0;

            stats.AddBaseStat(StatType.Dexterity, 2);
            stats.AddBaseStat(StatType.Strength, 0);

            Assert.AreEqual(12, stats.GetBaseStat(StatType.Dexterity));
            Assert.AreEqual(10, stats.GetBaseStat(StatType.Strength));
            Assert.AreEqual(1, raises);
        }

        [Test]
        public void GrantSkillSilently_AddsOnce_NoEvent_NoLPSpent()
        {
            var lp = _go.AddComponent<LearningPointSystem>();
            var skills = _go.AddComponent<PlayerSkills>();
            var learned = SO<GameEventSO_String>();
            Set(skills, "_onSkillLearned", learned);
            Set(skills, "_lpSystem", lp);
            lp.RestoreLP(3);
            int raises = 0;
            learned.AddListener(_ => raises++);
            var smithing = Skill("smithing", "Smithing");

            Assert.IsTrue(skills.GrantSkillSilently(smithing));
            Assert.IsFalse(skills.GrantSkillSilently(smithing));
            Assert.IsFalse(skills.GrantSkillSilently(null));

            Assert.IsTrue(skills.HasSkill("smithing"));
            Assert.AreEqual(1, skills.GetLearnedSkillIds().Count);
            Assert.AreEqual(0, raises);
            Assert.AreEqual(3, lp.CurrentLP);
        }

        // ── GameSession ───────────────────────────────────────────────────────

        [Test]
        public void Origin_SetThenTake_ReturnsOnce()
        {
            Assert.IsNull(GameSession.TakeOriginId());
            GameSession.SetOrigin("Joiner");
            Assert.AreEqual("Joiner", GameSession.TakeOriginId());
            Assert.IsNull(GameSession.TakeOriginId());
        }

        [Test]
        public void Origin_EmptyOrReset_Clears()
        {
            GameSession.SetOrigin("Joiner");
            GameSession.SetOrigin(string.Empty);
            Assert.IsNull(GameSession.TakeOriginId());

            GameSession.SetOrigin("Joiner");
            GameSession.Reset();
            Assert.IsNull(GameSession.TakeOriginId());
        }

        // ── Pick-screen text ──────────────────────────────────────────────────

        [Test]
        public void PageText_WithBelongings_ListsBonusSkillItemsAndGold()
        {
            var origin = SO<OriginSO>().Init("Blacksmith", "Blacksmith's Apprentice",
                new List<OriginSO.StatBonus>
                {
                    new OriginSO.StatBonus { stat = StatType.Strength, points = 1 },
                    new OriginSO.StatBonus { stat = StatType.Endurance, points = 1 }
                },
                Skill("smithing", "Smithing"), true, new List<OriginSO.Belonging>
                {
                    new OriginSO.Belonging { item = Item<ItemSO>("Iron Ingot"), count = 2 },
                    new OriginSO.Belonging { item = Item<ItemSO>("Tin Mug"), count = 1 },
                    new OriginSO.Belonging { item = null, count = 1 },
                    new OriginSO.Belonging { item = Item<GoldItemSO>("Gold"), count = 30 },
                });

            Assert.AreEqual("Strength +1, Endurance +1", OriginPickUI.FormatBonus(origin));
            Assert.AreEqual("Smithing", OriginPickUI.FormatSkill(origin));
            CollectionAssert.AreEqual(new[] { "Iron Ingot ×2", "Tin Mug", "30 gold" }, OriginPickUI.BelongingLines(origin));
        }

        [Test]
        public void PageText_NoBelongings_SaysNone()
        {
            var origin = SO<OriginSO>().Init("Wretch", "Wretch");

            Assert.AreEqual(OriginPickUI.NONE, OriginPickUI.FormatBonus(origin));
            Assert.AreEqual(OriginPickUI.NONE, OriginPickUI.FormatSkill(origin));
            Assert.IsEmpty(OriginPickUI.BelongingLines(origin));
            Assert.AreEqual(string.Empty, OriginPickUI.FormatBonus(null));
            Assert.AreEqual(string.Empty, OriginPickUI.FormatSkill(null));
            Assert.IsEmpty(OriginPickUI.BelongingLines(null));
        }

        [Test]
        public void Init_Artwork_RoundTripsAndDefaultsToNull()
        {
            var sprite = MakeSprite();

            Assert.AreSame(sprite, SO<OriginSO>().Init("Smith", "Smith", artwork: sprite).artwork);
            Assert.IsNull(SO<OriginSO>().Init("Wretch", "Wretch").artwork);
        }

        [Test]
        public void Select_ShowsOriginArtwork_AndHidesItWhenMissing()
        {
            var pick = _go.AddComponent<OriginPickUI>();
            var imageGo = new GameObject("Artwork", typeof(RectTransform));
            _cleanup.Add(imageGo);
            var image = imageGo.AddComponent<UnityEngine.UI.Image>();
            Set(pick, "_artworkImage", image);
            var sprite = MakeSprite();
            var select = typeof(OriginPickUI).GetMethod("Select", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(select, "OriginPickUI.Select not found");

            select.Invoke(pick, new object[] { SO<OriginSO>().Init("Wretch", "Wretch") });
            Assert.IsNull(image.sprite);
            Assert.IsFalse(imageGo.activeSelf);

            // Hidden → shown: a later pick with art must re-activate the image.
            select.Invoke(pick, new object[] { SO<OriginSO>().Init("Smith", "Smith", artwork: sprite) });
            Assert.AreSame(sprite, image.sprite);
            Assert.IsTrue(imageGo.activeSelf);

            select.Invoke(pick, new object[] { null });
            Assert.IsFalse(imageGo.activeSelf);
        }

        private Sprite MakeSprite()
        {
            var tex = new Texture2D(3, 4);
            _cleanup.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 3, 4), Vector2.one * 0.5f);
            _cleanup.Add(sprite);
            return sprite;
        }
    }
}

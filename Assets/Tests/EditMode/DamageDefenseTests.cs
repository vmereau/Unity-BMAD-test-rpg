using _Game.ScriptableObjects.Entities;
using Game.Combat;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>spec-damage-type-defense: per-type defence, the defence a blow meets, display, migrated assets.</summary>
    public class DamageDefenseTests
    {
        private const float FLOOR = 0.1f;
        private static readonly DamageDefense _mixed = new(slash: 10, blunt: 2, pierce: 5);

        [TestCase(DamageType.Slash, 10)]
        [TestCase(DamageType.Blunt, 2)]
        [TestCase(DamageType.Pierce, 5)]
        public void Get_ReturnsValueForType(DamageType type, int expected) => Assert.AreEqual(expected, _mixed.Get(type));

        [Test] public void Lowest_IsSmallestValue() => Assert.AreEqual(2, _mixed.Lowest);

        [Test]
        public void Uniform_SetsAllThree() =>
            Assert.AreEqual(new DamageDefense(slash: 7, blunt: 7, pierce: 7), DamageDefense.Uniform(7));

        [Test]
        public void Add_SumsPerType() =>
            Assert.AreEqual(new DamageDefense(slash: 11, blunt: 5, pierce: 5), _mixed + new DamageDefense(1, 3, 0));

        [Test]
        public void Default_IsZero()
        {
            Assert.IsTrue(default(DamageDefense).IsZero);
            Assert.IsFalse(_mixed.IsZero);
        }

        [Test] public void DefenseAgainst_Typed_UsesThatType() => Assert.AreEqual(5f, DamageMath.DefenseAgainst(_mixed, DamageType.Pierce));

        [Test] public void DefenseAgainst_Untyped_UsesLowest() => Assert.AreEqual(2f, DamageMath.DefenseAgainst(_mixed, null));

        // I/O matrix: NPC with Entity defence 10 holding a kite shield (6) takes a 30 Blunt hit → 14; in a fists fight → 20.
        [Test]
        public void EntityPlusShield_BluntHit_MitigatedBySum()
        {
            DamageDefense entity = DamageDefense.Uniform(10), shield = DamageDefense.Uniform(6);
            Assert.AreEqual(14f, DamageMath.Mitigate(30f, DamageMath.DefenseAgainst(entity + shield, DamageType.Blunt), FLOOR), 0.001f);
            Assert.AreEqual(20f, DamageMath.Mitigate(30f, DamageMath.DefenseAgainst(entity + default(DamageDefense), DamageType.Blunt), FLOOR), 0.001f);
        }

        // I/O matrix: an arrow (Pierce) on an NPC with pierce 5 → 15.
        [Test]
        public void Arrow_UsesPierceDefense() =>
            Assert.AreEqual(15f, DamageMath.Mitigate(20f, DamageMath.DefenseAgainst(_mixed, DamageType.Pierce), FLOOR), 0.001f);

        [Test]
        public void StatsScreen_FormatsAllThreeOnOneLine() =>
            Assert.AreEqual("DEF: S8 B3 P0", CharacterStatsUI.FormatDefense(new DamageDefense(slash: 8, blunt: 3, pierce: 0)));

        // Migration kept every old single value in all three types (balance unchanged).
        [TestCase("Assets/_Game/Data/Items/Armor_CompanyGrunt.asset", 8)]
        [TestCase("Assets/_Game/Data/Items/Armor_TestArmor.asset", 15)]
        [TestCase("Assets/_Game/Data/Items/Armor_TestHelmet.asset", 5)]
        [TestCase("Assets/_Game/Data/Items/Quest/Armor_Odo_Ring.asset", 1)]
        [TestCase("Assets/_Game/Data/Items/Shields/Shield_KiteWoodShield.asset", 6)]
        [TestCase("Assets/_Game/Data/Items/Shields/Shield_RoundWoodShield.asset", 3)]
        public void MigratedItem_HasOldValueInEveryType(string path, int value)
        {
            var item = AssetDatabase.LoadAssetAtPath<EquipableItemSO>(path);
            Assert.IsNotNull(item, path);
            Assert.AreEqual(DamageDefense.Uniform(value), item.defense);
        }

        [TestCase("Assets/_Game/Data/NPCs/Cook/NPC_Cook.asset", 10)]
        public void MigratedEntity_HasOldValueInEveryType(string path, int value)
        {
            var entity = AssetDatabase.LoadAssetAtPath<Entity>(path);
            Assert.IsNotNull(entity, path);
            Assert.AreEqual(DamageDefense.Uniform(value), entity.Defense);
        }
    }
}

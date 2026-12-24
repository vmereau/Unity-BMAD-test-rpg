using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>spec-item-card-comparison: the card's comparison with the worn item (UX 33A).</summary>
    public class ItemComparisonTests
    {
        private readonly List<Object> _created = new();
        private readonly Dictionary<EquipmentSlot, ItemSO> _worn = new();
        private readonly List<ItemSO> _compared = new();
        private readonly List<ItemStatLine> _lines = new();
        private readonly List<ItemStatLine> _comparedLines = new();
        private readonly List<ItemStatLine> _scratch = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
            _worn.Clear();
        }

        private T Create<T>(string name) where T : ItemSO
        {
            var item = ScriptableObject.CreateInstance<T>();
            item.itemName = name;
            _created.Add(item);
            return item;
        }

        private SwordSO Sword(string name, float damage, StatType scaling = StatType.Strength, bool twoHanded = false)
        {
            var sword = Create<SwordSO>(name);
            sword.damageBonus = damage;
            sword.scalingStat = scaling;
            if (twoHanded)
            {
                var archetype = ScriptableObject.CreateInstance<WeaponArchetypeSO>();
                archetype.twoHandedGrip = true;
                _created.Add(archetype);
                sword.archetype = archetype;
            }
            return sword;
        }

        private ShieldSO Shield(string name, float blockCost, int slashDefense = 0)
        {
            var shield = Create<ShieldSO>(name);
            shield.blockStaminaCost = blockCost;
            shield.defense.slash = slashDefense;
            return shield;
        }

        private ArmorSO Armor(string name, EquipmentSlot slot, int dexterity = 0)
        {
            var armor = Create<ArmorSO>(name);
            armor.slot = slot;
            armor.dexterityBonus = dexterity;
            return armor;
        }

        // What the panel does: compared items, the line, then the stat rows with their differences.
        private string Compare(ItemSO item)
        {
            ItemComparison.ComparedItems(item, _worn, _compared);
            ItemDetailFormatter.BuildStatLines(item, _lines);
            _comparedLines.Clear();
            foreach (var worn in _compared)
            {
                ItemDetailFormatter.BuildStatLines(worn, _scratch);
                _comparedLines.AddRange(_scratch);
            }
            if (_compared.Count > 0) ItemComparison.Apply(_lines, _comparedLines); // as ItemDetailPanelUI.PaintStats
            return ItemComparison.Line(_compared);
        }

        private ItemStatLine Row(string label)
        {
            foreach (var line in _lines)
                if (line.Label == label) return line;
            Assert.Fail($"No row '{label}'");
            return default;
        }

        [Test]
        public void BetterWeapon_ShowsLineAndPositiveDamageDifference()
        {
            _worn[EquipmentSlot.Weapon] = Sword("Woodcutter's Axe", 18);
            string line = Compare(Sword("Sword", 22));
            Assert.AreEqual("Compared with Woodcutter's Axe (equipped)", line);
            var damage = Row("Damage");
            Assert.AreEqual("22", damage.Value, "the item's own stat carries no sign");
            Assert.AreEqual(StatPolarity.Neutral, damage.Polarity);
            Assert.AreEqual("+4", damage.Diff);
            Assert.AreEqual(StatPolarity.Positive, damage.DiffPolarity);
        }

        [Test]
        public void WorseWeapon_UsesTheMinusSignAndNegative()
        {
            _worn[EquipmentSlot.Weapon] = Sword("Axe", 18);
            Compare(Sword("Club", 16));
            Assert.AreEqual("−2", Row("Damage").Diff);
            Assert.AreEqual(StatPolarity.Negative, Row("Damage").DiffPolarity);
        }

        [Test]
        public void EmptySlot_NoLineNoDifferences()
        {
            string line = Compare(Armor("Helmet", EquipmentSlot.Helmet, dexterity: 2));
            Assert.IsNull(line);
            Assert.IsNull(Row("Dexterity").Diff);
        }

        [Test]
        public void NoWornDictionary_NothingCompared()
        {
            ItemComparison.ComparedItems(Sword("Sword", 22), null, _compared);
            Assert.AreEqual(0, _compared.Count);
        }

        [Test]
        public void TwoHander_ComparesWithWeaponAndShield_ShieldStatsLost()
        {
            _worn[EquipmentSlot.Weapon] = Sword("Axe", 18);
            _worn[EquipmentSlot.Offhand] = Shield("Oak Shield", 10f, slashDefense: 3);
            string line = Compare(Sword("Greatsword", 30, twoHanded: true));
            Assert.AreEqual("Compared with Axe and Oak Shield (equipped)", line);
            Assert.AreEqual("+12", Row("Damage").Diff);
            var defense = Row("Slash Defense");
            Assert.AreEqual(ItemComparison.LOST_VALUE, defense.Value);
            Assert.AreEqual("−3", defense.Diff);
            Assert.AreEqual(StatPolarity.Negative, defense.DiffPolarity);
        }

        [Test]
        public void Rings_BothTaken_ComparesWithRing1()
        {
            _worn[EquipmentSlot.Ring1] = Armor("Copper Ring", EquipmentSlot.Ring1, dexterity: 1);
            _worn[EquipmentSlot.Ring2] = Armor("Silver Ring", EquipmentSlot.Ring1, dexterity: 5);
            string line = Compare(Armor("Gold Ring", EquipmentSlot.Ring1, dexterity: 3));
            Assert.AreEqual("Compared with Copper Ring (equipped)", line);
            Assert.AreEqual("+2", Row("Dexterity").Diff);
        }

        [Test]
        public void ChangedWord_ShowsWasInNeutral()
        {
            _worn[EquipmentSlot.Weapon] = Sword("Axe", 18, StatType.Strength);
            Compare(Sword("Rapier", 18, StatType.Dexterity));
            var scales = Row("Scales with");
            Assert.AreEqual("was " + SkillDetailFormatter.GetStatLabel(StatType.Strength), scales.Diff);
            Assert.AreEqual(StatPolarity.Neutral, scales.DiffPolarity);
            Assert.IsNull(Row("Damage").Diff, "a difference of 0 shows nothing");
        }

        [Test]
        public void LowerIsBetter_SmallerBlockStaminaIsPositiveWithMinus()
        {
            _worn[EquipmentSlot.Offhand] = Shield("Oak Shield", 10f);
            Compare(Shield("Iron Shield", 8f));
            var block = Row("Block Stamina");
            Assert.AreEqual("−2", block.Diff);
            Assert.AreEqual(StatPolarity.Positive, block.DiffPolarity);
        }

        [Test]
        public void SameItem_LineShownNoDifferences()
        {
            var sword = Sword("Sword", 22);
            _worn[EquipmentSlot.Weapon] = sword;
            string line = Compare(sword);
            Assert.AreEqual("Compared with Sword (equipped)", line);
            foreach (var row in _lines) Assert.IsNull(row.Diff, row.Label);
        }

        [Test]
        public void TorchOverShield_ShieldRowsLost_PerfectBlockKeepsUnit()
        {
            _worn[EquipmentSlot.Offhand] = Shield("Oak Shield", 10f);
            string line = Compare(Create<TorchSO>("Torch"));
            Assert.AreEqual("Compared with Oak Shield (equipped)", line);
            var perfect = Row("Perfect Block");
            Assert.AreEqual(ItemComparison.LOST_VALUE, perfect.Value);
            Assert.AreEqual("−0.25 s", perfect.Diff);
            Assert.AreEqual("−10", Row("Block Stamina").Diff);
            Assert.AreEqual(StatPolarity.Negative, Row("Block Stamina").DiffPolarity, "losing a stat is never good news");
        }

        [Test]
        public void ShieldOverTwoHander_ComparesWithTheTwoHander()
        {
            _worn[EquipmentSlot.Weapon] = Sword("Greatsword", 30, twoHanded: true);
            string line = Compare(Shield("Oak Shield", 10f));
            Assert.AreEqual("Compared with Greatsword (equipped)", line);
            Assert.AreEqual("−30", Row("Damage").Diff);
        }

        [Test]
        public void ShieldOverTorch_GainedBlockStaminaIsGoodNews()
        {
            _worn[EquipmentSlot.Offhand] = Create<TorchSO>("Torch");
            Compare(Shield("Oak Shield", 10f));
            var block = Row("Block Stamina");
            Assert.AreEqual("+10", block.Diff);
            Assert.AreEqual(StatPolarity.Positive, block.DiffPolarity, "gaining the ability to block is not a loss");
        }

        [Test]
        public void LostPenalty_IsGoodNews_GainedPenalty_IsBadNews()
        {
            _worn[EquipmentSlot.Armor] = Armor("Plate", EquipmentSlot.Armor, dexterity: -2);
            Compare(Armor("Tunic", EquipmentSlot.Armor));
            Assert.AreEqual("+2", Row("Dexterity").Diff);
            Assert.AreEqual(StatPolarity.Positive, Row("Dexterity").DiffPolarity);

            _worn[EquipmentSlot.Armor] = Armor("Tunic", EquipmentSlot.Armor);
            Compare(Armor("Plate", EquipmentSlot.Armor, dexterity: -2));
            Assert.AreEqual("−2", Row("Dexterity").Diff);
            Assert.AreEqual(StatPolarity.Negative, Row("Dexterity").DiffPolarity);
        }

        [Test]
        public void DefaultLine_IsAWordRow()
        {
            Assert.IsFalse(default(ItemStatLine).IsNumeric);
            Assert.IsFalse(new ItemStatLine("Scales with", "Strength").IsNumeric);
        }

        [Test]
        public void NoComparison_RowsUnchanged()
        {
            ItemDetailFormatter.BuildStatLines(Sword("Sword", 22), _lines);
            var before = new List<ItemStatLine>(_lines);
            ItemComparison.Apply(_lines, null);
            Assert.AreEqual(before.Count, _lines.Count);
            for (int i = 0; i < before.Count; i++)
            {
                Assert.AreEqual(before[i].Value, _lines[i].Value);
                Assert.IsNull(_lines[i].Diff);
            }
        }

        [Test]
        public void FormatDiff_DecimalsAndUnit()
        {
            Assert.AreEqual("+0.05 s", ItemComparison.FormatDiff(0.05f, 2, " s"));
            Assert.AreEqual("−4", ItemComparison.FormatDiff(-4f, 0, null));
        }
    }
}

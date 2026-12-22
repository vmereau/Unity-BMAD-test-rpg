using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tests.EditMode
{
    /// <summary>
    /// Stats tab rules (spec-stats-skills-factions-slate-and-bone, UX pick 18B): row values, the attribute card's value
    /// lines, what-it-does text and "Asked for by".
    /// </summary>
    public class StatsScreenModelTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        private SkillSO Skill(string id, string name, StatType stat, int value)
        {
            var skill = Make<SkillSO>();
            var so = new SerializedObject(skill);
            so.FindProperty("_skillId").stringValue = id;
            so.FindProperty("_displayName").stringValue = name;
            var reqs = so.FindProperty("_statsRequirements");
            reqs.arraySize = 1;
            reqs.GetArrayElementAtIndex(0).FindPropertyRelative("statType").enumValueIndex = (int)stat;
            reqs.GetArrayElementAtIndex(0).FindPropertyRelative("value").intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return skill;
        }

        private T Weapon<T>(string name, StatType stat) where T : WeaponSO
        {
            var weapon = Make<T>();
            weapon.itemName = name;
            weapon.scalingStat = stat;
            return weapon;
        }

        private static StatsSnapshot Snapshot()
        {
            var s = new StatsSnapshot { staminaPerEndurance = 5f, defense = new DamageDefense(slash: 8, blunt: 6, pierce: 4) };
            s.trained[StatType.Dexterity] = 18;
            s.fromEquipment[StatType.Dexterity] = 0;
            s.trained[StatType.Strength] = 20;
            s.fromEquipment[StatType.Strength] = 4;
            return s;
        }

        [Test]
        public void Experience_ThousandsSeparator_AndMaxAtTheLastLevel()
        {
            Assert.AreEqual("1,240 / 1,500", StatsScreenModel.Experience(1240, 1500));
            Assert.AreEqual("1,240 / MAX", StatsScreenModel.Experience(1240, null));
            Assert.AreEqual("96 / 120", StatsScreenModel.Pair(95.6f, 120f));
        }

        [Test]
        public void RowValue_TrainedPlusEquipment_DefenseHasNone()
        {
            var s = Snapshot();
            Assert.AreEqual(24, StatsScreenModel.Total(s, StatType.Strength));
            Assert.AreEqual("24", StatsScreenModel.RowValue(s, StatType.Strength));
            Assert.IsNull(StatsScreenModel.RowValue(s, StatType.Defense));
        }

        [Test]
        public void DefenseLines_SlashBluntPierce_RefilledEachTime()
        {
            var lines = new List<ItemStatLine> { new ItemStatLine("old", "1") };
            StatsScreenModel.DefenseLines(Snapshot(), lines);
            CollectionAssert.AreEqual(new[] { "Slash", "Blunt", "Pierce" }, lines.Select(l => l.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "8", "6", "4" }, lines.Select(l => l.Value).ToArray());
        }

        [Test]
        public void DexterityCard_TrainedEquipmentTotal_SkillThenCarriedWeapon()
        {
            var s = Snapshot();
            var lockpicking = Skill("expert_lockpicking", "Expert Lockpicking", StatType.Dexterity, 30);
            var learned = Skill("beginner_lockpicking", "Beginner Lockpicking", StatType.Dexterity, 15);
            var strengthSkill = Skill("brawl", "Brawl", StatType.Strength, 10);
            s.skills = new[] { learned, lockpicking, strengthSkill };
            s.hasSkill = id => id == "beginner_lockpicking";
            var bow = Weapon<BowSO>("Hunting Bow", StatType.Dexterity);
            s.items.Add(bow);
            s.items.Add(bow); // a second stack / the worn one: listed once
            s.items.Add(Weapon<SwordSO>("Sword", StatType.Strength));

            var card = StatsScreenModel.Card(s, StatType.Dexterity);

            Assert.AreEqual("Dexterity", card.title);
            Assert.AreEqual(StatsScreenModel.DOES_DEXTERITY, card.does);
            CollectionAssert.AreEqual(new[] { "Trained", "From equipment", "Total" }, card.values.Select(l => l.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "18", "0", "18" }, card.values.Select(l => l.Value).ToArray());
            CollectionAssert.AreEqual(new[] { "Expert Lockpicking", "Hunting Bow" }, card.askedFor.Select(l => l.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "needs 30", StatsScreenModel.WEAPON_GROWS }, card.askedFor.Select(l => l.Value).ToArray());
        }

        [Test]
        public void DefenseCard_TrainedZero_ThenThePerTypeValues()
        {
            var card = StatsScreenModel.Card(Snapshot(), StatType.Defense);
            CollectionAssert.AreEqual(new[] { "Trained", "Slash", "Blunt", "Pierce" }, card.values.Select(l => l.Label).ToArray());
            CollectionAssert.AreEqual(new[] { "0", "8", "6", "4" }, card.values.Select(l => l.Value).ToArray());
            Assert.IsEmpty(card.askedFor);
        }

        [Test]
        public void Does_EnduranceReadsTheConfigValue_IntelligenceSaysNothingUsesIt()
        {
            Assert.AreEqual("Raises maximum stamina: +5 for each point.", StatsScreenModel.Does(StatType.Endurance, 5f));
            Assert.AreEqual("Nothing uses it yet.", StatsScreenModel.Does(StatType.Intelligence, 5f));
        }

        [Test]
        public void AskedFor_NothingWhenNoSkillOrWeapon_NullListsSafe()
        {
            var lines = new List<ItemStatLine> { new("stale", "row") };
            StatsScreenModel.AskedFor(StatType.Intelligence, null, null, null, lines);
            Assert.IsEmpty(lines);
            Assert.DoesNotThrow(() => StatsScreenModel.AskedFor(StatType.Intelligence, null, null, null, null));
        }
    }
}

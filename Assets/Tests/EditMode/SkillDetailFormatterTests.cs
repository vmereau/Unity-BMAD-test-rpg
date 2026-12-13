using System;
using System.Collections.Generic;
using Game.Player;
using Game.Progression;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Tests.EditMode
{
    public class SkillDetailFormatterTests
    {
        private readonly List<Object> _created = new();
        private readonly List<ItemStatLine> _lines = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
            _lines.Clear();
        }

        private T Create<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        private static void SetSerialized(Object target, string field, Action<SerializedProperty> assign)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            Assert.IsNotNull(prop, $"Serialized field '{field}' not found on {target.GetType().Name}");
            assign(prop);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private SkillSO CreateSkill(string id, string name, int lpCost, string description = "", string effect = "")
        {
            var skill = Create<SkillSO>();
            SetSerialized(skill, "_skillId", p => p.stringValue = id);
            SetSerialized(skill, "_displayName", p => p.stringValue = name);
            SetSerialized(skill, "_lpCost", p => p.intValue = lpCost);
            SetSerialized(skill, "_description", p => p.stringValue = description);
            SetSerialized(skill, "_effectDescription", p => p.stringValue = effect);
            return skill;
        }

        private static void AddStatRequirement(SkillSO skill, StatType stat, int value)
        {
            SetSerialized(skill, "_statsRequirements", p =>
            {
                int i = p.arraySize;
                p.arraySize = i + 1;
                var element = p.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("statType").enumValueIndex = (int)stat;
                element.FindPropertyRelative("value").intValue = value;
            });
        }

        private static void AddPrerequisite(SkillSO skill, SkillSO prereq)
        {
            SetSerialized(skill, "_skillRequirements", p =>
            {
                int i = p.arraySize;
                p.arraySize = i + 1;
                p.GetArrayElementAtIndex(i).objectReferenceValue = prereq;
            });
        }

        private static Func<StatType, int> Stats(int str = 0, int dex = 0, int end = 0) => stat => stat switch
        {
            StatType.Strength => str,
            StatType.Dexterity => dex,
            StatType.Endurance => end,
            _ => 0
        };

        private static void AssertLine(ItemStatLine line, string label, string value, StatPolarity polarity)
        {
            Assert.AreEqual(label, line.Label);
            Assert.AreEqual(value, line.Value);
            Assert.AreEqual(polarity, line.Polarity);
        }

        // ---------- Text ----------
        // AC 7
        [Test]
        public void GetDescriptionAndEffect_ReturnTrimmedText()
        {
            var skill = CreateSkill("power_strike", "Power Strike", 2, "  A strong swing. ", "+10 damage on all melee attacks.\n");

            Assert.AreEqual("A strong swing.", SkillDetailFormatter.GetDescription(skill));
            Assert.AreEqual("+10 damage on all melee attacks.", SkillDetailFormatter.GetEffect(skill));
        }

        // AC 11
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\n\t")]
        public void GetDescriptionAndEffect_BlankText_ReturnsNull(string blank)
        {
            var skill = CreateSkill("s", "S", 1, blank, blank);

            Assert.IsNull(SkillDetailFormatter.GetDescription(skill));
            Assert.IsNull(SkillDetailFormatter.GetEffect(skill));
        }

        [Test]
        public void GetDescriptionAndEffect_NullSkill_ReturnsNull()
        {
            Assert.IsNull(SkillDetailFormatter.GetDescription(null));
            Assert.IsNull(SkillDetailFormatter.GetEffect(null));
        }

        [Test]
        public void GetStatLabel_MapsEveryStat()
        {
            Assert.AreEqual("Strength", SkillDetailFormatter.GetStatLabel(StatType.Strength));
            Assert.AreEqual("Dexterity", SkillDetailFormatter.GetStatLabel(StatType.Dexterity));
            Assert.AreEqual("Endurance", SkillDetailFormatter.GetStatLabel(StatType.Endurance));
            Assert.AreEqual("Intelligence", SkillDetailFormatter.GetStatLabel(StatType.Intelligence));
            Assert.AreEqual("Defense", SkillDetailFormatter.GetStatLabel(StatType.Defense));
        }

        private static void SetLine(SkillSO skill, string line) => SetSerialized(skill, "_line", p => p.stringValue = line);

        // ---------- Groups / row word (UX pick 19A) ----------

        [Test]
        public void Groups_ByLine_FirstSeenOrder_CatalogOrderInside_BlankIsOther()
        {
            var a = CreateSkill("a", "A", 1); SetLine(a, "Thievery");
            var b = CreateSkill("b", "B", 1); SetLine(b, "Crafting");
            var c = CreateSkill("c", "C", 1); SetLine(c, " Thievery ");
            var d = CreateSkill("d", "D", 1); SetLine(d, "  ");
            var groups = new List<SkillGroup>();

            SkillDetailFormatter.Groups(new[] { a, null, b, c, d }, groups);

            Assert.AreEqual(3, groups.Count);
            Assert.AreEqual("Thievery", groups[0].line);
            CollectionAssert.AreEqual(new[] { a, c }, groups[0].skills);
            Assert.AreEqual("Crafting", groups[1].line);
            Assert.AreEqual(SkillDetailFormatter.DEFAULT_LINE, groups[2].line);
            CollectionAssert.AreEqual(new[] { d }, groups[2].skills);
        }

        [Test]
        public void CategoryLine_LineAndCost()
        {
            var skill = CreateSkill("expert_lockpicking", "Expert Lockpicking", 15);
            SetLine(skill, "Thievery");
            Assert.AreEqual("Thievery · 15 LP", SkillDetailFormatter.CategoryLine(skill));
        }

        [Test]
        public void State_LearnedFirst_ThenUnmetStatOrSkill_IsOutOfReach_ElseLpWord()
        {
            var beginner = CreateSkill("beginner_lockpicking", "Beginner Lockpicking", 10);
            var expert = CreateSkill("expert_lockpicking", "Expert Lockpicking", 15);
            AddStatRequirement(expert, StatType.Dexterity, 30);
            AddPrerequisite(expert, beginner);

            Assert.AreEqual(SkillRowState.OutOfReach, SkillDetailFormatter.State(expert, Stats(dex: 18), id => id == "beginner_lockpicking"));
            Assert.AreEqual(SkillRowState.OutOfReach, SkillDetailFormatter.State(expert, Stats(dex: 30), _ => false));
            Assert.AreEqual(SkillRowState.Learnable, SkillDetailFormatter.State(expert, Stats(dex: 30), id => id == "beginner_lockpicking"));
            Assert.AreEqual(SkillRowState.Learned, SkillDetailFormatter.State(expert, Stats(dex: 0), _ => true));
            Assert.AreEqual(SkillRowState.Learnable, SkillDetailFormatter.State(expert, null, null),
                "null delegates never block (a stat and a skill requirement)");

            Assert.AreEqual("Learned", SkillDetailFormatter.RowWord(expert, SkillRowState.Learned));
            Assert.AreEqual("Out of reach", SkillDetailFormatter.RowWord(expert, SkillRowState.OutOfReach));
            Assert.AreEqual("15 LP", SkillDetailFormatter.RowWord(expert, SkillRowState.Learnable));
        }

        // ---------- BuildNeedLines ----------

        [Test]
        public void NeedLines_OutOfReach_YouHave_AndMet()
        {
            var beginner = CreateSkill("beginner_lockpicking", "Beginner Lockpicking", 10);
            var expert = CreateSkill("expert_lockpicking", "Expert Lockpicking", 15);
            AddStatRequirement(expert, StatType.Dexterity, 30);
            AddPrerequisite(expert, beginner);

            SkillDetailFormatter.BuildNeedLines(expert, false, Stats(dex: 18), id => id == "beginner_lockpicking", _lines);

            Assert.AreEqual(2, _lines.Count);
            AssertLine(_lines[0], "Dexterity 30", "you have 18", StatPolarity.Negative);
            AssertLine(_lines[1], "Beginner Lockpicking", "met", StatPolarity.Positive);
        }

        [Test]
        public void NeedLines_EqualValueMeets_UnlearnedPrerequisiteSaysSo()
        {
            var beginner = CreateSkill("beginner_lockpicking", "Beginner Lockpicking", 10);
            var expert = CreateSkill("expert_lockpicking", "Expert Lockpicking", 15);
            AddStatRequirement(expert, StatType.Dexterity, 30);
            AddPrerequisite(expert, null);
            AddPrerequisite(expert, beginner);

            SkillDetailFormatter.BuildNeedLines(expert, false, Stats(dex: 30), _ => false, _lines);

            Assert.AreEqual(2, _lines.Count);
            AssertLine(_lines[0], "Dexterity 30", "met", StatPolarity.Positive);
            AssertLine(_lines[1], "Beginner Lockpicking", "not learned", StatPolarity.Negative);
        }

        [Test]
        public void NeedLines_Learned_AllMetInGrey()
        {
            var beginner = CreateSkill("beginner_lockpicking", "Beginner Lockpicking", 10);
            var expert = CreateSkill("expert_lockpicking", "Expert Lockpicking", 15);
            AddStatRequirement(expert, StatType.Dexterity, 30);
            AddPrerequisite(expert, beginner);

            SkillDetailFormatter.BuildNeedLines(expert, true, Stats(dex: 0), _ => false, _lines);

            AssertLine(_lines[0], "Dexterity 30", "met", StatPolarity.Muted);
            AssertLine(_lines[1], "Beginner Lockpicking", "met", StatPolarity.Muted);
        }

        [Test]
        public void NeedLines_NullDelegates_EmptyValues()
        {
            var beginner = CreateSkill("beginner_lockpicking", "Beginner Lockpicking", 10);
            var expert = CreateSkill("expert_lockpicking", "Expert Lockpicking", 15);
            AddStatRequirement(expert, StatType.Dexterity, 30);
            AddPrerequisite(expert, beginner);

            SkillDetailFormatter.BuildNeedLines(expert, false, null, null, _lines);

            AssertLine(_lines[0], "Dexterity 30", "", StatPolarity.Neutral);
            AssertLine(_lines[1], "Beginner Lockpicking", "", StatPolarity.Neutral);
        }

        [Test]
        public void NeedLines_NoRequirement_OrNullSkill_Empty()
        {
            _lines.Add(new ItemStatLine("stale", "row"));
            SkillDetailFormatter.BuildNeedLines(CreateSkill("smithing", "Smithing", 10), false, Stats(), _ => false, _lines);
            Assert.AreEqual(0, _lines.Count);

            _lines.Add(new ItemStatLine("stale", "row"));
            SkillDetailFormatter.BuildNeedLines(null, false, Stats(), _ => false, _lines);
            Assert.AreEqual(0, _lines.Count);
        }

        [Test]
        public void NeedLines_NullList_WarnsAndDoesNotThrow()
        {
            var skill = CreateSkill("s", "S", 1);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("target list is null"));

            Assert.DoesNotThrow(() => SkillDetailFormatter.BuildNeedLines(skill, false, Stats(), _ => false, null));
        }
    }
}

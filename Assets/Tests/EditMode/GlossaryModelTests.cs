using System.Collections.Generic;
using Game.Core;
using Game.Glossary;
using Game.NPC;
using Game.Quest;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-glossary-tab: who the Glossary lists (met / found / introduced), the heading order, the row word, the page
    /// line, the later note and the "Appears in" filter, read through a plain fact set (no WorldStateManager).
    /// </summary>
    public class GlossaryModelTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private readonly HashSet<Fact> _true = new HashSet<Fact>();
        private readonly List<GlossaryGroup> _groups = new List<GlossaryGroup>();
        private readonly List<string> _paragraphs = new List<string>();
        private readonly List<QuestSO> _quests = new List<QuestSO>();

        private bool GetFact(Fact fact) => fact != null && _true.Contains(fact);

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _cleanup)
                if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
            _true.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(so);
            return so;
        }

        private WorldFact Fact(string key) => Track(ScriptableObject.CreateInstance<WorldFact>().Init(key));

        private T Track<T>(T obj) where T : Object
        {
            _cleanup.Add(obj);
            return obj;
        }

        private NPCEntity Npc(string name, out WorldFact met, out KilledFact killed)
        {
            var npc = Make<NPCEntity>();
            met = Fact("Met_" + name);
            killed = Track(ScriptableObject.CreateInstance<KilledFact>().Init(name));
            var so = new SerializedObject(npc);
            so.FindProperty("_metFact").objectReferenceValue = met;
            so.FindProperty("_killedFact").objectReferenceValue = killed;
            so.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        private GlossaryEntrySO Person(string name, string group, NPCEntity npc, string role = "role",
            Fact laterFact = null, Fact introducedBy = null, params QuestSO[] quests)
        {
            var entry = Make<GlossaryEntrySO>();
            var so = new SerializedObject(entry);
            so.FindProperty("_kind").enumValueIndex = (int)GlossaryKind.Person;
            so.FindProperty("_displayName").stringValue = name;
            so.FindProperty("_group").stringValue = group;
            so.FindProperty("_role").stringValue = role;
            so.FindProperty("_npc").objectReferenceValue = npc;
            so.FindProperty("_note").stringValue = "First note.";
            if (laterFact != null)
            {
                so.FindProperty("_laterNote").stringValue = "Later note.";
                so.FindProperty("_laterNoteFact").objectReferenceValue = laterFact;
            }
            var intro = so.FindProperty("_introducedBy");
            intro.arraySize = introducedBy != null ? 1 : 0;
            if (introducedBy != null) intro.GetArrayElementAtIndex(0).objectReferenceValue = introducedBy;
            var appears = so.FindProperty("_appearsIn");
            appears.arraySize = quests.Length;
            for (int i = 0; i < quests.Length; i++) appears.GetArrayElementAtIndex(i).objectReferenceValue = quests[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return entry;
        }

        private GlossaryEntrySO Place(string name, string group, WorldFact found)
        {
            var entry = Make<GlossaryEntrySO>();
            var so = new SerializedObject(entry);
            so.FindProperty("_kind").enumValueIndex = (int)GlossaryKind.Place;
            so.FindProperty("_displayName").stringValue = name;
            so.FindProperty("_group").stringValue = group;
            so.FindProperty("_foundFact").objectReferenceValue = found;
            so.FindProperty("_note").stringValue = "A place.";
            so.ApplyModifiedPropertiesWithoutUndo();
            return entry;
        }

        [Test]
        public void Person_IsListedOnlyOnceMet()
        {
            var pell = Person("Reeve Tellier", "The Company", Npc("Tellier", out var met, out _));
            Assert.IsFalse(GlossaryModel.IsKnown(pell, GetFact));
            _true.Add(met);
            Assert.IsTrue(GlossaryModel.IsKnown(pell, GetFact));
        }

        [Test]
        public void Person_IntroducedByFact_IsListedWithoutMeeting()
        {
            var arrival = Fact("Arrival_Done");
            var voss = Person("Warden Brossard", "The Company", Npc("Brossard", out _, out _), introducedBy: arrival);
            Assert.IsFalse(GlossaryModel.IsKnown(voss, GetFact));
            _true.Add(arrival);
            Assert.IsTrue(GlossaryModel.IsKnown(voss, GetFact));
        }

        [Test]
        public void Place_IsListedOnceFound_AndItsLineIsItsHeading()
        {
            var found = Fact("Found_Docks");
            var docks = Place("Docks", "The camp", found);
            Assert.IsFalse(GlossaryModel.IsKnown(docks, GetFact));
            _true.Add(found);
            Assert.IsTrue(GlossaryModel.IsKnown(docks, GetFact));
            Assert.AreEqual("The camp", GlossaryModel.PageLine(docks, false));
        }

        [Test]
        public void Entry_WithAProblem_IsNeverListed()
        {
            var noNpc = Person("Nobody", "The camp", null);
            Assert.IsNotNull(noNpc.Problem());
            Assert.IsFalse(GlossaryModel.IsKnown(noNpc, _ => true));
        }

        [Test]
        public void Groups_KeepCatalogHeadingOrder_AndSkipEmptyHeadings()
        {
            var voss = Person("Brossard", "The Company", Npc("Brossard", out var vossMet, out _));
            var brann = Person("Rocco", "Rocco's Crew", Npc("Rocco", out _, out _));
            var hobb = Person("Hobb", "The camp", Npc("Hobb", out var hobbMet, out _));
            var pell = Person("Tellier", "The Company", Npc("Tellier", out var pellMet, out _));
            _true.Add(hobbMet);
            _true.Add(pellMet);
            _true.Add(vossMet);

            GlossaryModel.Groups(new[] { voss, brann, hobb, pell }, GetFact, _groups);

            Assert.AreEqual(2, _groups.Count, "Rocco's Crew has no known entry");
            Assert.AreEqual("The Company", _groups[0].Heading);
            CollectionAssert.AreEqual(new[] { voss, pell }, _groups[0].Entries);
            Assert.AreEqual("The camp", _groups[1].Heading);
            CollectionAssert.AreEqual(new[] { hobb }, _groups[1].Entries);
        }

        [Test]
        public void Groups_HeadingDoesNotMove_WhenAnEarlierEntryBecomesKnown()
        {
            var voss = Person("Brossard", "The Company", Npc("Brossard", out var vossMet, out _));
            var hobb = Person("Hobb", "The camp", Npc("Hobb", out var hobbMet, out _));
            var pell = Person("Tellier", "The Company", Npc("Tellier", out var pellMet, out _));
            _true.Add(hobbMet);
            _true.Add(pellMet);
            GlossaryModel.Groups(new[] { voss, hobb, pell }, GetFact, _groups);
            Assert.AreEqual("The Company", _groups[0].Heading, "first appearance in the catalog, known or not");
            _true.Add(vossMet);
            GlossaryModel.Groups(new[] { voss, hobb, pell }, GetFact, _groups);
            Assert.AreEqual("The Company", _groups[0].Heading);
        }

        [Test]
        public void RowWord_DeadWins_ThenTrainerAndTrader()
        {
            Assert.AreEqual("Dead", GlossaryModel.RowWord(true, true, true));
            Assert.AreEqual("Trainer · Trader", GlossaryModel.RowWord(false, true, true));
            Assert.AreEqual("Trainer", GlossaryModel.RowWord(false, true, false));
            Assert.AreEqual("Trader", GlossaryModel.RowWord(false, false, true));
            Assert.AreEqual(string.Empty, GlossaryModel.RowWord(false, false, false));
        }

        [Test]
        public void Dead_ReadsTheNpcKilledFact_AndAddsDeadToThePageLine()
        {
            var venn = Person("Otto Vogel", "The Company", Npc("Vogel", out _, out var killed), "guard on the fields gate");
            Assert.IsFalse(GlossaryModel.IsDead(venn, GetFact));
            Assert.AreEqual("The Company · guard on the fields gate", GlossaryModel.PageLine(venn, false));
            _true.Add(killed);
            Assert.IsTrue(GlossaryModel.IsDead(venn, GetFact));
            Assert.AreEqual("The Company · guard on the fields gate · dead",
                GlossaryModel.PageLine(venn, GlossaryModel.IsDead(venn, GetFact)));
        }

        [Test]
        public void LaterNote_IsASecondParagraph_OnceItsFactIsTrue()
        {
            var caught = Fact("TitheBarn_ThiefCaught");
            var venn = Person("Otto Vogel", "The Company", Npc("Vogel", out _, out _), laterFact: caught);
            GlossaryModel.NoteParagraphs(venn, GetFact, _paragraphs);
            CollectionAssert.AreEqual(new[] { "First note." }, _paragraphs);
            _true.Add(caught);
            GlossaryModel.NoteParagraphs(venn, GetFact, _paragraphs);
            CollectionAssert.AreEqual(new[] { "First note.", "Later note." }, _paragraphs);
        }

        [Test]
        public void AppearsIn_ShowsOnlyQuestsTheJournalLists()
        {
            var countedTwice = Make<QuestSO>();
            var notStarted = Make<QuestSO>();
            var pell = Person("Reeve Tellier", "The Company", Npc("Tellier", out _, out _), quests: new[] { countedTwice, notStarted, countedTwice });

            GlossaryModel.VisibleQuests(pell, q => q == countedTwice, _quests);

            CollectionAssert.AreEqual(new[] { countedTwice }, _quests, "filtered and de-duplicated");
        }

        [Test]
        public void AppearsIn_IsEmptyForPlaces()
        {
            var docks = Place("Docks", "The camp", Fact("Found_Docks"));
            GlossaryModel.VisibleQuests(docks, _ => true, _quests);
            Assert.IsEmpty(_quests);
        }

        [Test]
        public void EmptyLine_PerWord()
        {
            Assert.AreEqual("I know no one yet.", GlossaryModel.EmptyLine(GlossaryKind.Person));
            Assert.AreEqual("I have found nothing yet.", GlossaryModel.EmptyLine(GlossaryKind.Place));
        }

        [Test]
        public void Catalog_EveryEntryIsValid_AndEveryPersonHasAMetFact()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GlossaryCatalogSO>("Assets/_Game/Data/Glossary/GlossaryCatalog.asset");
            Assert.IsNotNull(catalog, "Data/Glossary/GlossaryCatalog.asset");
            // No fixed counts: /NPC:create adds entries for new NPCs.
            Assert.IsNotEmpty(catalog.Entries(GlossaryKind.Person));
            Assert.IsNotEmpty(catalog.Entries(GlossaryKind.Place));
            foreach (var kind in new[] { GlossaryKind.Person, GlossaryKind.Place })
                foreach (var entry in catalog.Entries(kind))
                {
                    Assert.IsNotNull(entry);
                    Assert.IsNull(entry.Problem(), $"{entry.name}: {entry.Problem()}");
                    Assert.AreEqual(kind, entry.Kind, entry.name);
                }
        }
    }
}

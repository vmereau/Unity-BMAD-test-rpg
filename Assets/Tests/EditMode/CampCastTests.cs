using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Dialogue;
using Game.Editor.NPCs;
using Game.Inventory;
using Game.NPC;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The men of the camp polish pass (spec-camp-polish-and-life, part 9 and 10): the table every asset and scene object of theirs
    /// is made from, and, once the commands have run, the assets. The scene's own beds are <see cref="NpcBedDataTests"/>'s.
    /// </summary>
    public class CampCastTests
    {
        private static IEnumerable<CampCast.Member> Men => CampCast.Members;

        [Test]
        public void EveryDay_CoversTheTwentyFourHoursOnce_AndHasItsPlaces() =>
            Assert.IsEmpty(Men.SelectMany(CampCast.CheckDay).ToArray());

        [Test]
        public void NoBedSeatOrSpot_IsUsedByTwoMenAtOnce() => Assert.IsEmpty(CampCast.CheckBookings(CampCast.Members));

        [Test]
        public void CheckDay_NamesAGapAnOverlapAndAnUnknownPlace()
        {
            var man = new CampCast.Member { Name = "Test", Day = new[]
            {
                new CampCast.Block { Label = "Sleep", Start = 22, End = 6, Activity = NpcActivity.Sleep, Bed = "NoSuchBed" },
                new CampCast.Block { Label = "Gate", Start = 5, End = 21, Activity = NpcActivity.Stand, Spot = "Spot_Innkeeper_Bar" },
            } };
            string[] wrong = CampCast.CheckDay(man).ToArray();
            Assert.AreEqual(3, wrong.Length, string.Join("\n", wrong));
            StringAssert.Contains("2 blocks at 5:00", wrong[0]);
            StringAssert.Contains("0 blocks at 21:00", wrong[1]);
            StringAssert.Contains("NoSuchBed", wrong[2]);
            Assert.AreEqual(1, CampCast.CheckBookings(new[] { man, new CampCast.Member { Name = "Other", Day = new[] { new CampCast.Block { Start = 23, End = 0, Activity = NpcActivity.Sleep, Bed = "NoSuchBed" } } } }).Count);
        }

        // The mess eaters of the canteen (Data/NPCs/CampWorker/CLAUDE.md) hold these tables at noon and at supper.
        [Test]
        public void TheMessEatersTables_AreLeftToThem() =>
            Assert.IsEmpty(Men.SelectMany(m => m.Day).Where(b => b.Table != null && (b.Table.EndsWith("/Table_2") || b.Table.EndsWith("/Table_3"))).ToArray());

        [Test]
        public void MenOfOneFace_NeverShareATableAHomeOrAPlace()
        {
            foreach (IGrouping<string, CampCast.Member> face in Men.GroupBy(m => m.Head))
                foreach (CampCast.Member a in face)
                    foreach (CampCast.Member b in face.Where(o => string.CompareOrdinal(o.Name, a.Name) > 0))
                    {
                        Assert.AreNotEqual(Home(a), Home(b), $"{a.Name} and {b.Name} sleep in one site");
                        for (int hour = 0; hour < 24; hour++)
                        {
                            CampCast.Block one = CampCast.At(a, hour), other = CampCast.At(b, hour);
                            if (one.Table != null) Assert.AreNotEqual(one.Table, other.Table, $"{a.Name} and {b.Name} at {hour}:00");
                            foreach (Vector3 here in Places(one))
                                foreach (Vector3 there in Places(other))
                                    Assert.Greater(Vector3.Distance(here, there), CampCast.FACE_DISTANCE, $"{a.Name} and {b.Name} at {hour}:00");
                        }
                    }
        }

        private static string Home(CampCast.Member man)
        {
            string path = CampCast.Beds[man.Day.First(b => b.Activity == NpcActivity.Sleep).Bed].Path;
            return string.Join("/", path.Split('/').Take(4));
        }

        // Beds are left out (a sleeper's face is not seen) and seats too (their places are the scene's).
        private static IEnumerable<Vector3> Places(CampCast.Block block) => block.Spot != null ? new[] { CampCast.Spots[block.Spot].Position }
            : block.Route != null ? CampCast.Routes[block.Route].Select(p => p.at) : Enumerable.Empty<Vector3>();

        [Test]
        public void TalkSpots_StandInGroupsAndFaceEachOther()
        {
            for (int hour = 0; hour < 24; hour++)
            {
                (string name, CampCast.Place at)[] talkers = Men.Where(m => CampCast.At(m, hour).Activity == NpcActivity.Talk)
                    .Select(m => (m.Name, CampCast.Spots[CampCast.At(m, hour).Spot])).ToArray();
                foreach ((string name, CampCast.Place at) in talkers)
                {
                    // The masons' fire has its own two men (Quarry4, Quarry5).
                    if (CampCast.At(Men.First(m => m.Name == name), hour).Spot == "Spot_Stoneworks_FireSide") continue;
                    var near = talkers.Where(t => t.name != name && Vector3.Distance(t.at.Position, at.Position) <= CampCast.TALK_DISTANCE).ToArray();
                    Assert.AreEqual(1, near.Length, $"{name} at {hour}:00 has {near.Length} men to talk to");
                    Vector3 toward = near[0].at.Position - at.Position;
                    float bearing = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
                    float off = ((at.Yaw - bearing) % 360f + 540f) % 360f - 180f;
                    Assert.Less(Mathf.Abs(off), 30f, $"{name} looks past {near[0].name}");
                }
            }
        }

        [Test]
        public void NightHasAWatch_AndTheTavernHasItsKeeperAndEveningDrinkers()
        {
            for (int hour = 0; hour < 24; hour++)
                if (hour >= 20 || hour < 6)
                    Assert.AreEqual(2, Men.Count(m => m.Torch && CampCast.At(m, hour).Activity != NpcActivity.Sleep), $"the watch at {hour}:00");
            Assert.AreEqual("Spot_Innkeeper_Bar", CampCast.At(Men.First(m => m.Name == "Innkeeper"), 20).Spot);
            Assert.GreaterOrEqual(Men.Count(m => CampCast.At(m, 20).Seat?.Contains("/ShortMeasure/") == true), 4);
        }

        [Test]
        public void EveryMan_HasWhatAnNpcNeeds()
        {
            CollectionAssert.AllItemsAreUnique(Men.Select(m => m.Name).ToArray());
            foreach (CampCast.Member man in Men)
            {
                bool guard = man.Trade == CampCast.Trade.Guard;
                if (man.Trade != CampCast.Trade.Named) Assert.That(man.Purse, guard ? Is.InRange(22, 41) : Is.InRange(2, 15), man.Name);
                Assert.IsNotEmpty(man.Carries, man.Name);
                Assert.AreEqual(man.Carries.Length, man.Carries.Select(c => c.item).Distinct().Count(), man.Name);
                foreach ((string item, int count, bool deep) in man.Carries)
                {
                    Assert.Greater(count, 0, man.Name);
                    Assert.AreEqual(item == "Item_Health_Potion", deep, $"{man.Name}: {item}");
                }
                CollectionAssert.Contains(new[] { "Fair", "Deep", "Olive", "Weathered" }, man.Tone, man.Name);
            }
            foreach (string used in CampCast.Spots.Keys) Assert.IsTrue(Men.Any(m => m.Day.Any(b => b.Spot == used)), $"{used} is nobody's");
            foreach (string used in CampCast.Beds.Keys) Assert.IsTrue(Men.Any(m => m.Day.Any(b => b.Bed == used)), $"{used} is nobody's");
            foreach (string head in CampCast.NewHeads) Assert.IsTrue(Men.Any(m => m.Head == head), $"nobody wears {head}");
            foreach ((_, string member) in CampCast.Owners) Assert.IsTrue(Men.Any(m => m.Name == member), member);
        }

        [Test]
        public void Dialogues_AreWholeAndPlain()
        {
            CollectionAssert.AllItemsAreUnique(CampCastDialogues.Topics.Select(t => t.Base).ToArray());
            foreach (CampCastDialogues.Topic topic in CampCastDialogues.Topics)
            {
                Assert.IsNotEmpty(topic.Opening, topic.Base);
                Assert.GreaterOrEqual(topic.Choices.Length, 2, topic.Base);
                CollectionAssert.AllItemsAreUnique(topic.Choices.Select(c => c.Key).ToArray(), topic.Base);
                IEnumerable<string> lines = topic.Opening.Concat(topic.Choices.SelectMany(c => c.Reply)).Select(l => l.Text)
                    .Concat(topic.Choices.Select(c => c.Says)).Append(topic.Start);
                foreach (string line in lines)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(line), topic.Base);
                    Assert.IsFalse(line.Contains('\u2014') || line.Contains('\u2013'), $"{topic.Base}: a dash in \"{line}\"");
                }
                foreach (CampCastDialogues.Choice choice in topic.Choices) Assert.IsNotEmpty(choice.Reply, $"{topic.Base}_{choice.Key}");
            }
        }

        // ------------------------------------------------------------------------------- the assets (Tools/NPCs/2. Create Camp Cast Assets)

        [Test]
        public void Assets_ExistWithTheirFactAndTheirClothes()
        {
            var facts = new HashSet<string>();
            foreach (CampCast.Member man in Men)
            {
                var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>(man.AssetPath);
                Assert.IsNotNull(npc, $"{man.AssetPath}: run Tools/NPCs/2. Create Camp Cast Assets");
                Assert.IsNotNull(npc.KilledFact, man.Name);
                Assert.IsTrue(facts.Add(npc.KilledFact.EntityGuid), $"{man.Name}: another man's KilledFact");
                Assert.IsNotEmpty(npc.KilledFact.EntityGuid, man.Name);
                Assert.IsNotNull(npc.Voice, man.Name);
                Assert.IsNotNull(npc.WitnessProfile, man.Name);
                Assert.IsTrue(npc.StartingEquipment.Any(i => i is ArmorSO), $"{man.Name}: nobody of the cast goes about in the bare body");
                Assert.AreEqual(man.Trade != CampCast.Trade.Guard ? 1 : man.Shield ? 3 : 2,
                    npc.StartingEquipment.Count, $"{man.Name}: kit");
            }
        }

        [Test]
        public void DialogueAssets_AreLinkedFromStartToAnswers()
        {
            foreach (CampCastDialogues.Topic topic in CampCastDialogues.Topics)
            {
                var memory = AssetDatabase.LoadAssetAtPath<NPCMemoryEntrySO>(topic.MemoryPath);
                Assert.IsNotNull(memory, topic.MemoryPath);
                StartDialogueNode start = memory.effects.startdialog;
                Assert.IsNotNull(start, topic.Base);
                Assert.AreEqual(topic.OnceFact != null, start.dialogueFact != null, $"{topic.Base}: once");
                if (topic.OnceFact != null) CollectionAssert.Contains(memory.invalidationConditions, start.dialogueFact, topic.Base);
                DialogueNode node = start.nextNode;
                while (node is TextDialogueNode) node = node.nextNode;
                Assert.IsInstanceOf<ChoiceDialogueNode>(node, topic.Base);
                foreach (ChoiceOption option in ((ChoiceDialogueNode)node).choices) Assert.IsNotNull(option.nextNode, $"{topic.Base}: \"{option.text}\"");
                Assert.IsTrue(AssetDatabase.FindAssets("t:NPCEntity", new[] { $"{CampCast.NPCS}/{topic.Folder}" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<NPCEntity>(AssetDatabase.GUIDToAssetPath(g))).Any(n => n.memories.Contains(memory)),
                    $"{topic.Base}: its memory is in nobody's list (Game/Dev/Sync All NPC Memories)");
            }
        }
    }
}

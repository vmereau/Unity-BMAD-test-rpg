using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Audio;
using Game.Dialogue;
using Game.Editor.Audio;
using Game.Factions;
using Game.NPC;
using NUnit.Framework;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="VoiceLineCatalog"/>, <see cref="VoiceReport"/>, <see cref="VoiceReleaseCheck"/>
    /// and <see cref="VoicesListFile"/>, plus the shipped voices (spec-voice-clip-tools).</summary>
    public class VoiceReportTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>(string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            _created.Add(asset);
            return asset;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private static void Set(Type declaring, object target, string field, object value) =>
            declaring.GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private BarkSetSO Barks(string name, params string[] lines)
        {
            var set = Make<BarkSetSO>(name);
            Set(set, "_entries", lines.Select((t, i) => new BarkLine { id = i + 1, text = t }).ToArray());
            return set;
        }

        private NPCEntity Npc(string name, NpcVoiceSO voice, bool temporary)
        {
            var npc = Make<NPCEntity>(name);
            Set(npc, "_voice", voice);
            Set(npc, "_voiceIsTemporary", temporary);
            return npc;
        }

        private VoiceClip Take(BarkSetSO set, int id, string recorded, VoicePlan plan = VoicePlan.Paid, string review = "")
        {
            AudioClip clip = AudioClip.Create($"{set.name}_{id}", 10, 1, 44100, false);
            _created.Add(clip);
            return new VoiceClip
            {
                source = set, lineId = id, clip = clip, recordedText = recorded,
                recording = new VoiceRecording { plan = plan, review = review },
            };
        }

        private static VoiceLineRow Row(VoiceReport report, string text) => report.Rows.Single(r => r.Line.Text == text);

        private VoiceLineCatalog Catalog(params BarkSetSO[] shared)
        {
            var catalog = new VoiceLineCatalog();
            catalog.SharedSets.AddRange(shared);
            return catalog;
        }

        // ── Line states ─────────────────────────────────────────────────────

        [Test]
        public void Report_TellsEachLineApart()
        {
            BarkSetSO set = Barks("Barks_A", "Thief!", "Stop there!", "Hey, you.", "Get out.", "Odd one.");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "Thief!"));
            voice.SetClip(Take(set, 2, "Stop here!"));
            voice.SetClip(Take(set, 3, "Hey you!"));
            voice.SetClip(Take(set, 5, "Odd one.", review: "heard \"old one\""));

            VoiceReport report = VoiceReport.Build(voice, Catalog(set));
            Assert.AreEqual(VoiceLineState.Ok, Row(report, "Thief!").State);
            Assert.AreEqual(VoiceLineState.Outdated, Row(report, "Stop there!").State);
            Assert.AreEqual(VoiceLineState.Review, Row(report, "Hey, you.").State);
            StringAssert.Contains("punctuation", Row(report, "Hey, you.").Reason);
            Assert.AreEqual(VoiceLineState.Missing, Row(report, "Get out.").State);
            Assert.AreEqual(VoiceLineState.Review, Row(report, "Odd one.").State);
            StringAssert.Contains("old one", report.ToText());
        }

        [Test]
        public void StateAndPlayback_AlwaysAgree()
        {
            BarkSetSO set = Barks("Barks_A", "Stop there!");
            foreach (string recorded in new[] { "Stop there!", "stop there", "Stop here!" })
            {
                var voice = Make<NpcVoiceSO>("Voice_A");
                voice.SetClip(Take(set, 1, recorded));
                bool plays = voice.Find(set.GetLine(0), out _) == VoiceClipStatus.Found;
                Assert.AreEqual(plays, VoiceReport.RowFor(voice, set.GetLine(0)).Plays, recorded);
            }
        }

        [Test]
        public void Keep_ClearsTheReview_UntilSomethingChangesAgain()
        {
            BarkSetSO set = Barks("Barks_A", "Hey, you.");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "Hey you!", review: "heard \"hay you\""));
            voice.Clips[0].recording.delivery = BarkDelivery.Whisper;
            VoiceLineRow row = VoiceReport.RowFor(voice, set.GetLine(0));
            StringAssert.Contains("recorded as whisper", row.Reason);

            VoiceReport.Keep(voice, row);
            Assert.AreEqual(VoiceLineState.Ok, VoiceReport.RowFor(voice, set.GetLine(0)).State);
            Set(set, "_entries", new[] { new BarkLine { id = 1, text = "Hey, you!" } });
            Assert.AreEqual(VoiceLineState.Review, VoiceReport.RowFor(voice, set.GetLine(0)).State);
        }

        [Test]
        public void Keep_NeverAcceptsAnOutdatedClip()
        {
            BarkSetSO set = Barks("Barks_A", "Stop there!");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "Stop here!"));
            VoiceReport.Keep(voice, VoiceReport.RowFor(voice, set.GetLine(0)));
            Assert.AreEqual("Stop here!", voice.Clips[0].recordedText);
        }

        [Test]
        public void ClipOfADeletedLine_IsAnOrphan()
        {
            BarkSetSO set = Barks("Barks_A", "Thief!");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 7, "Gone."));
            Assert.AreEqual(1, VoiceReport.Build(voice, Catalog(set)).Orphans.Count);
        }

        [Test]
        public void SetClip_ReplacesTheTakeOfTheSameLineOnly()
        {
            BarkSetSO set = Barks("Barks_A", "Thief!", "Stop!");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "old"));
            voice.SetClip(Take(set, 2, "Stop!"));
            voice.SetClip(Take(set, 1, "Thief!"));
            CollectionAssert.AreEqual(new[] { "Thief!", "Stop!" }, voice.Clips.Select(c => c.recordedText));
        }

        [Test]
        public void Script_HoldsMissingAndOutdated_AndFreeOrPickedLinesOnDemand()
        {
            BarkSetSO set = Barks("Barks_A", "Free one.", "Paid one.", "Missing.", "Outdated.");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "Free one.", VoicePlan.Free));
            voice.SetClip(Take(set, 2, "Paid one."));
            voice.SetClip(Take(set, 4, "Old."));
            VoiceReport report = VoiceReport.Build(voice, Catalog(set));
            IEnumerable<string> Lines(bool free, Func<SpokenLine, bool> again = null) =>
                VoiceScript.LinesToRecord(report, free, again).Select(l => l.Text);
            CollectionAssert.AreEqual(new[] { "Missing.", "Outdated." }, Lines(false));
            CollectionAssert.AreEqual(new[] { "Free one.", "Missing.", "Outdated." }, Lines(true));
            CollectionAssert.AreEqual(new[] { "Paid one.", "Missing.", "Outdated." }, Lines(false, l => l.Text == "Paid one."));
        }

        // ── Which lines a voice needs ───────────────────────────────────────

        [Test]
        public void Voice_NeedsSharedLines_AndThoseOfTheNpcsThatKeepIt_NotOfTemporaryOnes()
        {
            BarkSetSO shared = Barks("Barks_Shared", "Thief!"), guard = Barks("Barks_Guard", "Keep up."), warden = Barks("Barks_Warden", "Enough.");
            var voice = Make<NpcVoiceSO>("Voice_Pool");
            VoiceLineCatalog catalog = Catalog(shared);
            NPCEntity left = Npc("Guard", voice, false), boss = Npc("Warden", voice, true);
            catalog.Npcs.AddRange(new[] { left, boss });
            catalog.AddOwn(left, guard);
            catalog.AddOwn(boss, warden);
            CollectionAssert.AreEquivalent(new[] { "Thief!", "Keep up." }, catalog.NeededLines(voice).Select(l => l.Text));
            VoiceReport report = VoiceReport.Build(voice, catalog);
            CollectionAssert.AreEqual(new[] { "Guard", "Warden" }, report.Users.Select(u => u.npc.name));
            StringAssert.Contains("Guard: 1 own line, 1 to record", report.ToText());
            StringAssert.Contains("Warden: for now: its 1 own line will be recorded with another voice", report.ToText());
            voice.SetClip(Take(guard, 1, "Keep up."));
            StringAssert.Contains("Guard: 1 own line, all recorded", VoiceReport.Build(voice, catalog).ToText());
        }

        [Test]
        public void SharedVoice_NeedsWhatAnyOfItsNpcsCanSay()
        {
            BarkSetSO sneak = Barks("Barks_Sneak", "I see you."), theft = Barks("Barks_Theft", "Thief!"),
                ownTheft = Barks("Barks_Own_Theft", "Put it back, lad.");
            var voice = Make<NpcVoiceSO>("Voice_OldMan");
            NPCEntity hobb = Npc("Hobb", voice, false), other = Npc("OtherOldMan", null, false);
            Set(hobb, "_ownBarks", new List<NPCEntity.OwnBarks> { new() { kind = BarkKind.TheftAlert, barks = ownTheft } });
            VoiceLineCatalog catalog = Catalog(sneak, theft);
            catalog.SharedFor = (_, kind) => kind == BarkKind.TheftAlert ? theft : kind == BarkKind.SneakWarning ? sneak : null;
            catalog.Npcs.AddRange(new[] { hobb, other });
            catalog.AddOwn(hobb, ownTheft);
            CollectionAssert.AreEquivalent(new[] { "I see you.", "Put it back, lad." }, catalog.NeededLines(voice).Select(l => l.Text));

            Set(other, "_voice", voice);
            CollectionAssert.AreEquivalent(new[] { "I see you.", "Put it back, lad.", "Thief!" }, catalog.NeededLines(voice).Select(l => l.Text));
            StringAssert.Contains("OtherOldMan: shared lines only", VoiceReport.Build(voice, catalog).ToText());
        }

        [Test]
        public void NpcNotLinkedYet_KnowsWhatTheVoiceStillHasToRecordForIt()
        {
            BarkSetSO shared = Barks("Barks_Shared", "Thief!", "Stop!"), own = Barks("Barks_Own", "Mine.");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(shared, 1, "Thief!"));
            NPCEntity npc = Npc("Npc", Make<NpcVoiceSO>("Voice_ForNow"), true);
            VoiceLineCatalog catalog = Catalog(shared);
            catalog.Npcs.Add(npc);
            catalog.AddOwn(npc, own);
            CollectionAssert.AreEqual(new[] { "Stop!", "Mine." }, VoiceCasting.LinesToRecord(voice, npc, catalog).Select(l => l.Text));
        }

        [Test]
        public void ShippedVoices_SayWhoTheySoundLike()
        {
            foreach (NpcVoiceSO voice in VoiceLineCatalog.AllVoices()) Assert.IsNotEmpty(voice.SoundsLike, voice.name);
        }

        [Test]
        public void VoiceWithoutNpc_NeedsEverySharedLine()
        {
            var voice = Make<NpcVoiceSO>("Voice_New");
            VoiceReport report = VoiceReport.Build(voice, Catalog(Barks("Barks_A", "Thief!"), Barks("Barks_B", "Stop!")));
            Assert.AreEqual(2, report.Rows.Count);
            StringAssert.Contains(VoiceReport.NO_USER, report.ToText());
        }

        [Test]
        public void Voice_IsNotAskedForSharedLinesItsNpcReplaces()
        {
            BarkSetSO theft = Barks("Barks_Theft", "Thief!"), sneak = Barks("Barks_Sneak", "I see you."),
                brushOff = Barks("Barks_BrushOff", "Go away."), ownTheft = Barks("Barks_Own_Theft", "That goes on your debt."),
                ownBrushOff = Barks("Barks_Own_BrushOff", "The door is shut.");
            var cast = Make<NpcVoiceSO>("Voice_Cast");
            NPCEntity boss = Npc("Warden", cast, false);
            Set(boss, "_ownBarks", new List<NPCEntity.OwnBarks> { new() { kind = BarkKind.TheftAlert, barks = ownTheft } });
            Set(boss, "_brushOffBarks", ownBrushOff);
            VoiceLineCatalog catalog = Catalog(theft, sneak, brushOff);
            catalog.BrushOffSets.Add(brushOff);
            catalog.SharedFor = (_, kind) => kind == BarkKind.TheftAlert ? theft : kind == BarkKind.SneakWarning ? sneak : null;
            catalog.Npcs.Add(boss);
            catalog.AddOwn(boss, ownTheft);
            catalog.AddOwn(boss, ownBrushOff);

            CollectionAssert.AreEquivalent(new[] { "I see you.", "That goes on your debt.", "The door is shut." },
                catalog.NeededLines(cast).Select(l => l.Text));
        }

        [Test]
        public void Voice_IsNotAskedForLinesItsNpcCanNeverSay()
        {
            BarkSetSO company = Barks("Barks_Company", "Company says no."), gang = Barks("Barks_Gang", "Brann says no."),
                defend = Barks("Barks_Defend", "Touch one of us!");
            FactionSO loner = Make<FactionSO>("Loner"), companyFaction = Make<FactionSO>("Company").InitForTest(null, defendMembers: true);
            Set(companyFaction, "_brushOffBarks", company);
            var cast = Make<NpcVoiceSO>("Voice_Cast");
            NPCEntity npc = Npc("Npc", cast, false);
            VoiceLineCatalog catalog = Catalog(company, gang, defend);
            catalog.Npcs.Add(npc);
            catalog.BrushOffSets.Add(company);
            catalog.BrushOffSets.Add(gang);
            catalog.SharedFor = (_, kind) => kind == BarkKind.MemberDefend ? defend : null;

            Set(typeof(_Game.ScriptableObjects.Entities.Entity), npc, "_faction", loner);
            CollectionAssert.IsEmpty(catalog.NeededLines(cast));
            Set(npc, "_serviceFaction", companyFaction);
            CollectionAssert.AreEqual(new[] { "Company says no." }, catalog.NeededLines(cast).Select(l => l.Text));
            Set(typeof(_Game.ScriptableObjects.Entities.Entity), npc, "_faction", companyFaction);
            CollectionAssert.AreEquivalent(new[] { "Company says no.", "Touch one of us!" }, catalog.NeededLines(cast).Select(l => l.Text));
        }

        [Test]
        public void SharedSetUsedInTwoSituations_StaysNeeded_WhenOnlyOneIsReplaced()
        {
            BarkSetSO theft = Barks("Barks_Theft", "Thief!"), own = Barks("Barks_Own", "Mine.");
            var cast = Make<NpcVoiceSO>("Voice_Cast");
            NPCEntity npc = Npc("Npc", cast, false);
            Set(npc, "_ownBarks", new List<NPCEntity.OwnBarks> { new() { kind = BarkKind.TheftAlert, barks = own } });
            VoiceLineCatalog catalog = Catalog(theft);
            catalog.Npcs.Add(npc);
            catalog.SharedFor = (_, kind) => kind is BarkKind.TheftAlert or BarkKind.TrespassAlert ? theft : null;
            Assert.IsTrue(catalog.NeededLines(cast).Any(l => l.Text == "Thief!"));
        }

        [Test]
        public void VoicedNodeInAnNpcsFolder_IsItsOwnLine()
        {
            var node = Make<TextDialogueNode>("Text_Own");
            node.text = "Mine to say.";
            Set(typeof(DialogueNode), node, "_voiced", true);
            var cast = Make<NpcVoiceSO>("Voice_Cast");
            NPCEntity npc = Npc("Npc", cast, false);
            var catalog = new VoiceLineCatalog();
            catalog.Npcs.Add(npc);
            catalog.AddOwn(npc, node);
            CollectionAssert.AreEqual(new[] { "Mine to say." }, catalog.NeededLines(cast).Select(l => l.Text));
        }

        // ── Importing again ─────────────────────────────────────────────────

        private const string OLD = "Tools/Voices/recordings/Voice_A/2026-12-15_0900/recording.mp3";
        private const string NEW = "Tools/Voices/recordings/Voice_A/2026-12-15_1400/recording.mp3";

        [TestCase(OLD, VoicePlan.Free, NEW, VoicePlan.Free, true, TestName = "Newer recording replaces")]
        [TestCase(OLD, VoicePlan.Free, OLD, VoicePlan.Free, true, TestName = "Same recording replaces")]
        [TestCase(NEW, VoicePlan.Free, OLD, VoicePlan.Free, false, TestName = "Older recording never replaces a newer take")]
        [TestCase(OLD, VoicePlan.Paid, NEW, VoicePlan.Free, false, TestName = "Free never replaces Paid")]
        [TestCase("Assets/Test.mp3", VoicePlan.Free, OLD, VoicePlan.Free, true, TestName = "Any recording replaces a clip from elsewhere")]
        public void OldTake_IsReplacedOnlyByABetterOne(string oldFile, VoicePlan oldPlan, string file, VoicePlan plan, bool stored)
        {
            BarkSetSO set = Barks("Barks_A", "Thief!");
            VoiceClip old = Take(set, 1, "Thief!", oldPlan);
            old.recording.sourceFile = oldFile;
            string why = VoiceRecordingImporter.WhyNotStored(new VoiceScript.Entry { text = "Thief!" }, set.GetLine(0), old, plan, file);
            Assert.AreEqual(stored, why == null, why);
        }

        [Test]
        public void LineChangedSinceTheScript_IsStored_UnlessItsClipAlreadyFits()
        {
            BarkSetSO set = Barks("Barks_A", "New words!");
            var entry = new VoiceScript.Entry { text = "Old words!", sourceName = "Barks_A" };
            Assert.IsNull(VoiceRecordingImporter.WhyNotStored(entry, set.GetLine(0), null, VoicePlan.Free, NEW));
            StringAssert.Contains("text changed",
                VoiceRecordingImporter.WhyNotStored(entry, set.GetLine(0), Take(set, 1, "New words!"), VoicePlan.Paid, NEW));
            StringAssert.Contains("no longer", VoiceRecordingImporter.WhyNotStored(entry, default, null, VoicePlan.Free, NEW));
        }

        [Test]
        public void CuttingTheSameRecordingAgain_DoesNotAskForAnAcceptedReviewAgain()
        {
            BarkSetSO set = Barks("Barks_A", "Hey, you.");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "Hey you!", review: "heard \"hay you\""));
            VoiceReport.Keep(voice, VoiceReport.RowFor(voice, set.GetLine(0)));
            VoiceClip again = Take(set, 1, "Hey you!", review: "heard \"hay you\"");
            VoiceRecordingImporter.KeepDecisions(voice.Clips[0], again);
            voice.SetClip(again);
            Assert.AreEqual(VoiceLineState.Ok, VoiceReport.RowFor(voice, set.GetLine(0)).State);

            VoiceClip other = Take(set, 1, "Hey you!", review: "a new problem");
            VoiceRecordingImporter.KeepDecisions(again, other);
            Assert.AreEqual("a new problem", other.recording.review);
        }

        [Test]
        public void Script_RemembersItsVoiceAndThePlanOfEachRecording()
        {
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.Origin.vendorVoiceId = "first";
            VoiceScript script = VoiceScript.Create(voice, new List<SpokenLine>(), DateTime.Now);
            voice.Origin.vendorVoiceId = "second";
            Assert.AreEqual("first", script.origin.vendorVoiceId);

            script.SetPlan("recording.mp3", VoicePlan.Free);
            script.SetPlan("recording_2.mp3", VoicePlan.Paid);
            VoiceScript loaded = JsonUtility.FromJson<VoiceScript>(JsonUtility.ToJson(script));
            Assert.AreEqual(VoicePlan.Free, loaded.PlanOf("recording.mp3"));
            Assert.AreEqual(VoicePlan.Paid, loaded.PlanOf("recording_2.mp3"));
            Assert.AreEqual(VoicePlan.Unknown, loaded.PlanOf("recording_3.mp3"));
        }

        [Test]
        public void ClipOfALineNoLongerRequested_IsListed_NotLost()
        {
            BarkSetSO shared = Barks("Barks_A", "Thief!"), other = Barks("Barks_B", "Enough.");
            var voice = Make<NpcVoiceSO>("Voice_A");
            VoiceClip take = Take(other, 1, "Enough.");
            voice.SetClip(take);
            VoiceReport report = VoiceReport.Build(voice, Catalog(shared));
            CollectionAssert.AreEqual(new[] { take }, report.NotRequested);
            Assert.IsEmpty(report.Orphans);
            voice.RemoveClip(take);
            Assert.AreEqual(0, voice.Clips.Count);
        }

        // ── Release check ───────────────────────────────────────────────────

        [TestCase(VoicePlan.Free, false)]
        [TestCase(VoicePlan.Unknown, false)]
        [TestCase(VoicePlan.Paid, true)]
        public void ReleaseBuild_AcceptsPaidClipsOnly_DevelopmentBuildAcceptsAll(VoicePlan plan, bool ships)
        {
            BarkSetSO set = Barks("Barks_A", "Thief!");
            var voice = Make<NpcVoiceSO>("Voice_A");
            voice.SetClip(Take(set, 1, "Thief!", plan));
            var voices = new List<NpcVoiceSO> { voice };
            Assert.DoesNotThrow(() => VoiceReleaseCheck.Check(voices, developmentBuild: true));
            if (ships) Assert.DoesNotThrow(() => VoiceReleaseCheck.Check(voices, developmentBuild: false));
            else
            {
                var error = Assert.Throws<BuildFailedException>(() => VoiceReleaseCheck.Check(voices, developmentBuild: false));
                StringAssert.Contains("Barks_A_1", error.Message);
            }
        }

        [Test]
        public void Import_IsRefused_WithoutAPlanOrAnOrigin()
        {
            var voice = Make<NpcVoiceSO>("Voice_A");
            var error = Assert.Throws<InvalidOperationException>(() => VoiceRecordingImporter.Import(voice, "x", "y.mp3", VoicePlan.Unknown));
            StringAssert.Contains("plan", error.Message);
            error = Assert.Throws<InvalidOperationException>(() => VoiceRecordingImporter.Import(voice, "x", "y.mp3", VoicePlan.Free));
            StringAssert.Contains("Origin", error.Message);
        }

        // ── Shipped data ────────────────────────────────────────────────────

        [Test]
        public void EveryVoice_SaysWhereItComesFrom()
        {
            foreach (NpcVoiceSO voice in VoiceLineCatalog.AllVoices())
            {
                if (voice.Clips.Count > 0) Assert.IsTrue(voice.Origin.IsKnown, voice.name); // before that, still being cast
                foreach (VoiceClip take in voice.Clips)
                {
                    Assert.AreNotEqual(VoicePlan.Unknown, take.recording.plan, $"{voice.name}: {take.clip.name}");
                    Assert.IsNotEmpty(take.recording.vendorVoiceId, $"{voice.name}: {take.clip.name}");
                    FileAssert.Exists(take.recording.sourceFile, $"{voice.name}: {take.clip.name}");
                }
            }
        }

        [Test]
        public void EveryBarkSet_IsSharedOrBelongsToAnNpc() =>
            CollectionAssert.IsEmpty(VoiceLineCatalog.Load().Unowned.Select(s => s.name));

        [Test]
        public void EveryVoice_ListsItsNpcs_AndNeedsTheOwnLinesOfThoseThatKeepIt()
        {
            VoiceLineCatalog catalog = VoiceLineCatalog.Load();
            int users = 0;
            foreach (NpcVoiceSO voice in VoiceLineCatalog.AllVoices())
            {
                VoiceReport report = VoiceReport.Build(voice, catalog);
                ScriptableObject[] sources = report.Rows.Select(r => r.Line.Source).Distinct().ToArray();
                Assert.IsTrue(sources.Any(s => s.name == "Choice_TheftReturn"), voice.name);
                foreach ((NPCEntity npc, List<SpokenLine> ownLines) in report.Users)
                    foreach (SpokenLine line in ownLines)
                        Assert.AreEqual(!npc.VoiceIsTemporary, sources.Contains(line.Source), $"{voice.name}, {npc.name}: {line.Source.name}");
                Assert.IsEmpty(report.Orphans, voice.name);
                users += report.Users.Count;
            }
            Assert.AreEqual(catalog.Npcs.Count(n => n.Voice != null), users);
        }

        [Test]
        public void GivingVossHisOwnVoice_KeepsHisLines_AndDropsTheSharedOnesHeReplaces()
        {
            VoiceLineCatalog catalog = VoiceLineCatalog.Load();
            var cast = Make<NpcVoiceSO>("Voice_Voss");
            // A copy: the real asset must not change.
            NPCEntity real = catalog.Npcs.Single(n => n.name == "NPC_Warden"), voss = Object.Instantiate(real);
            _created.Add(voss);
            Set(voss, "_voice", cast);
            Set(voss, "_voiceIsTemporary", false);
            catalog.Npcs.Add(voss);
            catalog.OwnSources[voss] = catalog.OwnSources[real];
            string[] sets = catalog.NeededLines(cast).Select(l => l.Source.name).Distinct().ToArray();
            CollectionAssert.IsSupersetOf(sets, new[] { "Barks_Warden_TheftAlert", "Barks_Warden_BrushOff", "Barks_SneakWarning", "Choice_TheftReturn" });
            CollectionAssert.IsNotSubsetOf(new[] { "Barks_TheftAlert" }, sets);
            CollectionAssert.IsNotSubsetOf(new[] { "Barks_Company_BrushOff" }, sets);
        }

        [Test]
        public void HobbsVoice_NeedsHisDialogues_AndOnlyTheBarksHeCanSay()
        {
            NpcVoiceSO voice = VoiceLineCatalog.AllVoices().Single(v => v.name == "Voice_OldMale1_Finley");
            VoiceLineCatalog catalog = VoiceLineCatalog.Load();
            NPCEntity hobb = catalog.Npcs.Single(n => n.name == "NPC_TentMate");
            Assert.AreEqual(voice, hobb.Voice);
            Assert.IsFalse(hobb.VoiceIsTemporary);
            catalog.Npcs.RemoveAll(n => n != hobb); // other NPCs may share his voice
            string[] sources = catalog.NeededLines(voice).Select(l => l.Source.name).Distinct().ToArray();
            string[] dialogues = VoiceLineCatalog.All<TextDialogueNode>("Assets/_Game/Data/NPCs/TentMate").Select(n => n.name).ToArray();
            CollectionAssert.IsNotEmpty(dialogues);
            CollectionAssert.IsSubsetOf(dialogues, sources, "a line of his dialogues isn't ticked Voiced");
            CollectionAssert.IsSubsetOf(new[] { "Barks_TentMate_ArrivalCall", "Barks_Woken", "Choice_TheftReturn" }, sources);
            CollectionAssert.IsEmpty(sources.Intersect(new[] { "Barks_Company_BrushOff", "Barks_Gang_BrushOff" }));
        }

        [Test]
        public void VoicesList_IsUpToDate_AndNamesEveryVoicedNpcOnce()
        {
            VoiceLineCatalog catalog = VoiceLineCatalog.Load();
            string text = VoicesListFile.Text(VoiceLineCatalog.AllVoices(), catalog);
            foreach (NPCEntity npc in catalog.Npcs.Where(n => n.Voice != null))
            {
                string name = VoicesListFile.NpcName(npc);
                int count = text.Split('|').SelectMany(cell => cell.Split(',')).Count(c => c.Trim() == name);
                Assert.AreEqual(1, count, name);
            }
            Assert.AreEqual(text, File.ReadAllText(VoicesListFile.FILE_PATH).Replace("\r\n", "\n"),
                "VOICES.md is out of date: Tools/Audio/NPC Voices > Update VOICES.md");
        }
    }
}

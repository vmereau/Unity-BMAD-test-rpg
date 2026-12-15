using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Audio;
using Game.Dialogue;
using Game.NPC;

namespace Game.Editor.Audio
{
    public enum VoiceLineState
    {
        Ok,
        /// <summary>Plays, but someone should listen to it.</summary>
        Review,
        Missing,
        /// <summary>A word changed since the recording: muted.</summary>
        Outdated,
    }

    /// <summary>One line a voice must record, and how far it is.</summary>
    public class VoiceLineRow
    {
        public SpokenLine Line;
        public VoiceClip Take;
        public VoiceLineState State;
        /// <summary>Why it is in review.</summary>
        public string Reason;

        public bool Plays => State is VoiceLineState.Ok or VoiceLineState.Review;
        public bool CannotShip => Take != null && Take.recording.plan != VoicePlan.Paid;
    }

    /// <summary>
    /// The state of every line of one voice (spec-voice-clip-tools): the list to record next, and what is left to check.
    /// MCP: <c>return Game.Editor.Audio.VoiceReport.Everything();</c>
    /// </summary>
    public class VoiceReport
    {
        public NpcVoiceSO Voice;
        public readonly List<VoiceLineRow> Rows = new();
        /// <summary>Clips whose line no longer exists.</summary>
        public readonly List<VoiceClip> Orphans = new();
        /// <summary>Clips of existing lines this voice isn't asked for (any more).</summary>
        public readonly List<VoiceClip> NotRequested = new();
        /// <summary>NPCs speaking with this voice until theirs is recorded.</summary>
        public List<NPCEntity> Borrowers;
        /// <summary>Their own lines: not requested from this voice.</summary>
        public readonly List<(NPCEntity npc, List<SpokenLine> lines)> BorrowersOwnLines = new();
        /// <summary>Every clip of the voice that may not ship, needed or not.</summary>
        public List<VoiceClip> NotShippable;
        /// <summary>The NPC this voice is cast for can stop borrowing: every line it needs plays.</summary>
        public bool ReadyToSwitch;

        public int Count(VoiceLineState state) => Rows.Count(r => r.State == state);

        public static VoiceReport Build(NpcVoiceSO voice, VoiceLineCatalog catalog)
        {
            var report = new VoiceReport
            {
                Voice = voice,
                Borrowers = catalog.Borrowers(voice).ToList(),
                NotShippable = VoiceReleaseCheck.NotShippable(voice).ToList(),
            };
            foreach (SpokenLine line in catalog.NeededLines(voice)) report.Rows.Add(RowFor(voice, line));
            foreach (NPCEntity borrower in report.Borrowers)
            {
                List<SpokenLine> own = catalog.OwnLines(borrower);
                if (own.Count > 0) report.BorrowersOwnLines.Add((borrower, own));
            }
            foreach (VoiceClip take in voice.Clips.Where(c => c != null))
            {
                if (!VoiceLineCatalog.FindLine(take.source, take.lineId).HasText) report.Orphans.Add(take);
                else if (!report.Rows.Any(r => r.Line.Source == take.source && r.Line.Id == take.lineId)) report.NotRequested.Add(take);
            }

            NPCEntity npc = voice.CastFor;
            report.ReadyToSwitch = npc != null && report.Rows.Count > 0 && report.Rows.All(r => r.Plays) &&
                                   (npc.Voice != voice || npc.VoiceIsTemporary);
            return report;
        }

        public static VoiceLineRow RowFor(NpcVoiceSO voice, SpokenLine line)
        {
            var row = new VoiceLineRow { Line = line, State = VoiceLineState.Missing };
            foreach (VoiceClip take in voice.Clips)
            {
                if (take == null || take.clip == null || take.source != line.Source || take.lineId != line.Id) continue;
                SpokenTextChange change = SpokenTextRules.Compare(take.recordedText, line.Text);
                // Same choice as NpcVoiceSO.Find: the first take whose words still fit, else an outdated one.
                if (change == SpokenTextChange.Words)
                {
                    row.Take ??= take;
                    row.State = VoiceLineState.Outdated;
                    continue;
                }
                row.Take = take;
                row.Reason = ReviewReason(take, line, change);
                row.State = row.Reason == null ? VoiceLineState.Ok : VoiceLineState.Review;
                break;
            }
            return row;
        }

        private static string ReviewReason(VoiceClip take, SpokenLine line, SpokenTextChange change)
        {
            var reasons = new List<string>();
            if (change == SpokenTextChange.PunctuationOnly) reasons.Add($"punctuation changed, recorded as \"{take.recordedText}\"");
            if (take.recording.delivery != line.Delivery)
                reasons.Add($"delivery changed, recorded as {take.recording.delivery.ToString().ToLowerInvariant()}");
            if (!string.IsNullOrWhiteSpace(take.recording.review)) reasons.Add(take.recording.review);
            return reasons.Count == 0 ? null : string.Join("; ", reasons);
        }

        /// <summary>The clip was listened to and fits: clears its review until something changes again.</summary>
        public static void Keep(NpcVoiceSO voice, VoiceLineRow row)
        {
            if (row.State != VoiceLineState.Review) return;
            VoiceRecording recording = row.Take.recording;
            if (recording.delivery != row.Line.Delivery) VoiceRecordingImporter.Relevel(row.Take.clip, row.Line.Delivery);
            row.Take.recordedText = row.Line.Text; // same words
            recording.delivery = row.Line.Delivery;
            if (!string.IsNullOrEmpty(recording.review)) recording.keptReview = recording.review;
            recording.review = string.Empty;
            UnityEditor.EditorUtility.SetDirty(voice);
        }

        public string Summary()
        {
            int recorded = Count(VoiceLineState.Ok) + Count(VoiceLineState.Review);
            return $"{Rows.Count} lines needed: {recorded} recorded ({Count(VoiceLineState.Review)} to review), " +
                   $"{Count(VoiceLineState.Outdated)} outdated, {Count(VoiceLineState.Missing)} missing. " +
                   $"{NotShippable.Count} clips can't ship (Free or no plan), {Orphans.Count} orphans, {NotRequested.Count} not requested.";
        }

        public string ToText()
        {
            var text = new StringBuilder();
            text.AppendLine($"## {Voice.name}" + (Voice.CastFor != null ? $" (cast for {Voice.CastFor.name})" : " (pool voice)"));
            text.AppendLine(Summary());
            if (ReadyToSwitch)
                text.AppendLine($"READY TO SWITCH: {Voice.CastFor.name} can use this voice now (set Voice, untick Voice Is Temporary).");
            if (Borrowers.Count > 0)
                text.AppendLine($"Borrowed by {Borrowers.Count}: {string.Join(", ", Borrowers.Select(VoicesListFile.NpcName))}");
            foreach (VoiceLineState state in new[] { VoiceLineState.Outdated, VoiceLineState.Review, VoiceLineState.Missing })
            {
                if (Count(state) == 0) continue;
                text.AppendLine($"{state}:");
                foreach (VoiceLineRow row in Rows.Where(r => r.State == state))
                    text.AppendLine($"  {row.Line.Source.name} #{row.Line.Id}: \"{row.Line.Text}\"" + state switch
                    {
                        VoiceLineState.Outdated => $" (clip says \"{row.Take.recordedText}\")",
                        VoiceLineState.Review => $" ({row.Reason})",
                        _ => string.Empty,
                    });
            }
            AppendClips("Orphans (their line is gone; remove them in the window)", Orphans);
            AppendClips("Not requested from this voice (removable in the window)", NotRequested);
            if (NotShippable.Count > 0)
            {
                text.AppendLine("Can't ship (Free or no plan):");
                foreach (VoiceClip take in NotShippable) text.AppendLine($"  {VoiceReleaseCheck.Describe(take)}");
            }
            foreach ((NPCEntity npc, List<SpokenLine> lines) in BorrowersOwnLines)
            {
                text.AppendLine($"Waiting for {VoicesListFile.NpcName(npc)}'s own voice, not requested here ({lines.Count}):");
                foreach (SpokenLine line in lines) text.AppendLine($"  {line.Source.name} #{line.Id}: \"{line.Text}\"");
            }
            return text.ToString();

            void AppendClips(string title, List<VoiceClip> clips)
            {
                if (clips.Count == 0) return;
                text.AppendLine(title + ":");
                foreach (VoiceClip take in clips)
                    text.AppendLine($"  {(take.clip != null ? take.clip.name : "no clip")}: \"{take.recordedText}\"");
            }
        }

        /// <summary>The report of every voice of the project.</summary>
        public static string Everything()
        {
            VoiceLineCatalog catalog = VoiceLineCatalog.Load();
            var text = new StringBuilder();
            foreach (NpcVoiceSO voice in VoiceLineCatalog.AllVoices()) text.AppendLine(Build(voice, catalog).ToText());
            if (catalog.Unowned.Count > 0)
                text.AppendLine("Spoken lines in no NPC's folder, never requested: " +
                                string.Join(", ", catalog.Unowned.Select(s => s.name)));
            return text.ToString();
        }
    }
}

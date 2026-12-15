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
        public const string NO_USER = "Used by no NPC yet: every shared line is requested. Set it in the Voice field of an NPC.";

        public NpcVoiceSO Voice;
        public readonly List<VoiceLineRow> Rows = new();
        /// <summary>Clips whose line no longer exists.</summary>
        public readonly List<VoiceClip> Orphans = new();
        /// <summary>Clips of existing lines this voice isn't asked for (any more).</summary>
        public readonly List<VoiceClip> NotRequested = new();
        /// <summary>Every NPC speaking with this voice, with its own lines. They are requested from this voice unless the NPC
        /// only has it for now (<c>VoiceIsTemporary</c>).</summary>
        public List<(NPCEntity npc, List<SpokenLine> ownLines)> Users;
        /// <summary>Every clip of the voice that may not ship, needed or not.</summary>
        public List<VoiceClip> NotShippable;

        public int Count(VoiceLineState state) => Rows.Count(r => r.State == state);

        public static VoiceReport Build(NpcVoiceSO voice, VoiceLineCatalog catalog)
        {
            var report = new VoiceReport
            {
                Voice = voice,
                Users = catalog.Users(voice).Select(n => (n, catalog.OwnLines(n)))
                    .OrderBy(u => u.n.VoiceIsTemporary).ThenBy(u => VoicesListFile.NpcName(u.n), System.StringComparer.Ordinal).ToList(),
                NotShippable = VoiceReleaseCheck.NotShippable(voice).ToList(),
            };
            foreach (SpokenLine line in catalog.NeededLines(voice)) report.Rows.Add(RowFor(voice, line));
            foreach (VoiceClip take in voice.Clips.Where(c => c != null))
            {
                if (!VoiceLineCatalog.FindLine(take.source, take.lineId).HasText) report.Orphans.Add(take);
                else if (!report.Rows.Any(r => r.Line.Source == take.source && r.Line.Id == take.lineId)) report.NotRequested.Add(take);
            }
            return report;
        }

        /// <summary>"7 own lines, 2 don't play yet": how far an NPC's own lines are in this voice.</summary>
        public string OwnLinesState(NPCEntity npc, List<SpokenLine> ownLines)
        {
            if (ownLines.Count == 0) return npc.VoiceIsTemporary ? "for now, shared lines only" : "shared lines only";
            string count = ownLines.Count == 1 ? "1 own line" : $"{ownLines.Count} own lines";
            if (npc.VoiceIsTemporary) return $"for now: its {count} will be recorded with another voice";
            int silent = ownLines.Count(l => !RowFor(Voice, l).Plays);
            return silent == 0 ? $"{count}, all recorded" : $"{count}, {silent} to record";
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
            text.AppendLine($"## {Voice.name}");
            text.AppendLine(Summary());
            text.AppendLine(Users.Count == 0 ? NO_USER : $"Used by {Users.Count}:");
            foreach ((NPCEntity npc, List<SpokenLine> ownLines) in Users)
                text.AppendLine($"  {VoicesListFile.NpcName(npc)}: {OwnLinesState(npc, ownLines)}");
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
            AppendClips("Not needed: no NPC of this voice says them (removable in the window)", NotRequested);
            if (NotShippable.Count > 0)
            {
                text.AppendLine("Can't ship (Free or no plan):");
                foreach (VoiceClip take in NotShippable) text.AppendLine($"  {VoiceReleaseCheck.Describe(take)}");
            }
            foreach ((NPCEntity npc, List<SpokenLine> lines) in Users.Where(u => u.npc.VoiceIsTemporary && u.ownLines.Count > 0))
            {
                text.AppendLine($"Waiting for {VoicesListFile.NpcName(npc)}'s next voice, not requested here ({lines.Count}):");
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

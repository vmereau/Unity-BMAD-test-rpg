using System;
using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using Game.Combat;
using Game.Dialogue;
using Game.Factions;
using Game.NPC;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor.Audio
{
    /// <summary>
    /// Every line NPCs say out loud, and which ones each voice must record (spec-voice-clip-tools). Shared lines: the sets of
    /// <c>Data/NPCs/Barks/</c> and the voiced nodes of <c>Data/NPCs/Shared/</c>. A set or voiced node in an NPC's own folder
    /// belongs to the NPCs of that folder. <see cref="Load"/> reads the project; tests fill the lists by hand.
    /// </summary>
    public class VoiceLineCatalog
    {
        private const string NPC_FOLDER = "Assets/_Game/Data/NPCs";
        private const string SHARED_SETS = NPC_FOLDER + "/Barks";
        private const string SHARED_NODES = NPC_FOLDER + "/Shared";

        private static readonly BarkKind[] KINDS = (BarkKind[])Enum.GetValues(typeof(BarkKind));

        public readonly List<BarkSetSO> SharedSets = new();
        public readonly List<DialogueNode> SharedNodes = new();
        public readonly List<NPCEntity> Npcs = new();
        /// <summary>Bark sets and voiced nodes only these NPCs say.</summary>
        public readonly Dictionary<NPCEntity, List<ScriptableObject>> OwnSources = new();
        /// <summary>The shared set an NPC falls back to in one situation.</summary>
        public Func<NPCEntity, BarkKind, BarkSetSO> SharedFor = (_, _) => null;
        public readonly HashSet<BarkSetSO> BrushOffSets = new();
        /// <summary>Sets and voiced nodes in no NPC's folder: nobody would ever record them.</summary>
        public readonly List<ScriptableObject> Unowned = new();

        public static VoiceLineCatalog Load()
        {
            var catalog = new VoiceLineCatalog();
            catalog.Npcs.AddRange(All<NPCEntity>(NPC_FOLDER));
            foreach (FactionSO faction in All<FactionSO>("Assets/_Game/Data"))
                if (faction.BrushOffBarks != null) catalog.BrushOffSets.Add(faction.BrushOffBarks);

            foreach (BarkSetSO set in All<BarkSetSO>("Assets/_Game/Data"))
            {
                if (AssetDatabase.GetAssetPath(set).StartsWith(SHARED_SETS + "/")) catalog.SharedSets.Add(set);
                else catalog.AddToFolderOwners(set);
            }
            foreach (DialogueNode node in All<DialogueNode>("Assets/_Game/Data").Where(n => n.Spoken.IsVoiced))
            {
                if (AssetDatabase.GetAssetPath(node).StartsWith(SHARED_NODES + "/")) catalog.SharedNodes.Add(node);
                else catalog.AddToFolderOwners(node);
            }
            foreach (NPCEntity npc in catalog.Npcs)
            {
                foreach (NPCEntity.OwnBarks own in npc.OwnBarkSets) catalog.AddOwn(npc, own.barks);
                catalog.AddOwn(npc, npc.BrushOffBarks);
            }

            CombatConfigSO combat = All<CombatConfigSO>("Assets/_Game/Data/Config").FirstOrDefault(c => c.name == "CombatConfig");
            catalog.SharedFor = (npc, kind) => SharedBarks(npc.WitnessProfile, combat, kind);
            return catalog;
        }

        private void AddToFolderOwners(ScriptableObject source)
        {
            string folder = NpcFolder(AssetDatabase.GetAssetPath(source));
            var owners = Npcs.Where(n => folder != null && NpcFolder(AssetDatabase.GetAssetPath(n)) == folder).ToList();
            if (owners.Count == 0) Unowned.Add(source);
            foreach (NPCEntity npc in owners) AddOwn(npc, source);
        }

        public void AddOwn(NPCEntity npc, ScriptableObject source)
        {
            if (source == null || (source is BarkSetSO set && SharedSets.Contains(set))) return;
            if (!OwnSources.TryGetValue(npc, out List<ScriptableObject> sources)) OwnSources[npc] = sources = new List<ScriptableObject>();
            if (!sources.Contains(source)) sources.Add(source);
        }

        /// <summary>The lines <paramref name="voice"/> must record: a pool voice, every shared line and the own lines of the
        /// NPCs that keep it; a voice cast for one NPC, its own lines and the shared ones it doesn't replace.</summary>
        public List<SpokenLine> NeededLines(NpcVoiceSO voice)
        {
            NPCEntity castFor = voice.CastFor;
            var sources = SharedSets.Where(s => castFor == null || !Replaces(castFor, s)).Cast<ScriptableObject>().ToList();
            foreach (NPCEntity npc in Npcs.Where(n => n == castFor || (n.Voice == voice && !n.VoiceIsTemporary)))
                sources.AddRange(Own(npc));
            return LinesOf(sources.Concat(SharedNodes)).ToList();
        }

        /// <summary>Own lines of an NPC. While it only borrows a voice they are never requested: they are recorded later, in
        /// its own voice.</summary>
        public List<SpokenLine> OwnLines(NPCEntity npc) => LinesOf(Own(npc)).ToList();

        public IEnumerable<NPCEntity> Borrowers(NpcVoiceSO voice) => Npcs.Where(n => n.Voice == voice && n.VoiceIsTemporary);

        public IEnumerable<NPCEntity> Owners(NpcVoiceSO voice) => Npcs.Where(n => n.Voice == voice && !n.VoiceIsTemporary);

        // A shared set the NPC never says: it has its own set in every situation that uses it.
        private bool Replaces(NPCEntity npc, BarkSetSO shared)
        {
            if (BrushOffSets.Contains(shared)) return npc.BrushOffBarks != null && npc.BrushOffBarks.Count > 0;
            bool replaced = false;
            foreach (BarkKind kind in KINDS)
            {
                if (SharedFor(npc, kind) != shared) continue;
                if (NPCEntity.ResolveBarks(npc, kind, shared) == shared) return false;
                replaced = true;
            }
            return replaced;
        }

        private IEnumerable<ScriptableObject> Own(NPCEntity npc) =>
            OwnSources.TryGetValue(npc, out List<ScriptableObject> sources) ? sources : Enumerable.Empty<ScriptableObject>();

        private static IEnumerable<SpokenLine> LinesOf(IEnumerable<ScriptableObject> sources) =>
            sources.Distinct().SelectMany(LinesOf).Where(l => l.HasText);

        private static IEnumerable<SpokenLine> LinesOf(ScriptableObject source) => source switch
        {
            BarkSetSO set => Enumerable.Range(0, set.Count).Select(set.GetLine),
            DialogueNode node when node.Spoken.IsVoiced => new[] { node.Spoken },
            _ => Enumerable.Empty<SpokenLine>(),
        };

        /// <summary>The line as it is now; no text when it no longer exists.</summary>
        public static SpokenLine FindLine(ScriptableObject source, int lineId) => LinesOf(source).FirstOrDefault(l => l.Id == lineId);

        /// <summary>Mirrors the call sites of <c>EntityBrain</c>.</summary>
        private static BarkSetSO SharedBarks(WitnessProfileSO witness, CombatConfigSO combat, BarkKind kind) => kind switch
        {
            BarkKind.KnockoutTaunt => combat != null ? combat.knockoutLootTauntBarks : null,
            BarkKind.KnockoutThanks => combat != null ? combat.knockoutLootThanksBarks : null,
            BarkKind.KnockoutPoor => combat != null ? combat.knockoutLootPoorBarks : null,
            BarkKind.HostileSight => combat != null ? combat.hostileSightBarks : null,
            BarkKind.FriendlyAssist => combat != null ? combat.friendlyAssistBarks : null,
            BarkKind.FriendlyWarn => combat != null ? combat.friendlyWarnBarks : null,
            BarkKind.FriendlyDisappointed => combat != null ? combat.friendlyDisappointedBarks : null,
            BarkKind.MemberDefend => combat != null ? combat.memberDefendBarks : null,
            _ when witness == null => null,
            BarkKind.SneakWarning => witness.Barks,
            BarkKind.TheftAlert => witness.TheftAlertBarks,
            BarkKind.TheftScold => witness.TheftScoldBarks,
            BarkKind.ItemTheftScold => witness.ItemTheftScoldBarks,
            BarkKind.PickpocketScold => witness.PickpocketScoldBarks,
            BarkKind.TrespassAlert => witness.TrespassAlertBarks,
            BarkKind.TrespassScold => witness.TrespassScoldBarks,
            BarkKind.TrespassFled => witness.TrespassFledBarks,
            BarkKind.TrespassPunish => witness.TrespassPunishBarks,
            BarkKind.TrespassWatch => witness.TrespassWatchBarks,
            BarkKind.Woken => witness.WokenBarks,
            _ => null,
        };

        /// <summary>"Warden" for anything under <c>Data/NPCs/Warden/</c>; null outside.</summary>
        private static string NpcFolder(string path)
        {
            if (!path.StartsWith(NPC_FOLDER + "/")) return null;
            string rest = path.Substring(NPC_FOLDER.Length + 1);
            int slash = rest.IndexOf('/');
            return slash < 0 ? null : rest.Substring(0, slash);
        }

        /// <summary>Every asset of a type under a folder, in path order.</summary>
        public static IEnumerable<T> All<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<T>).Where(a => a != null);

        public static List<NpcVoiceSO> AllVoices() => All<NpcVoiceSO>("Assets/_Game").ToList();
    }
}

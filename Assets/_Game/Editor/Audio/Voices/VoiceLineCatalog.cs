using System;
using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using Game.Combat;
using Game.Dialogue;
using Game.Factions;
using Game.NPC;
using Game.World;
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

            // A fixed crowd's lines (the arena) belong to its spectators, wherever the sets live (spec-arena-fights-7-crowd);
            // a brawl crowd has no list: its sets live with the shared ones and any NPC may say them (spec-camp-brawl-response).
            var crowdSets = new HashSet<BarkSetSO>();
            foreach (CrowdSO crowd in All<CrowdSO>("Assets/_Game/Data"))
                foreach (BarkSetSO set in (crowd.reactions ?? Array.Empty<CrowdSO.Reaction>()).Where(r => r != null && r.barks != null).Select(r => r.barks).Distinct())
                {
                    crowdSets.Add(set);
                    foreach (NPCEntity npc in (crowd.spectators ?? Array.Empty<NPCEntity>()).Where(n => n != null).Distinct()) catalog.AddOwn(npc, set);
                }

            foreach (BarkSetSO set in All<BarkSetSO>("Assets/_Game/Data"))
            {
                if (AssetDatabase.GetAssetPath(set).StartsWith(SHARED_SETS + "/")) catalog.SharedSets.Add(set);
                else if (!crowdSets.Contains(set)) catalog.AddToFolderOwners(set);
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

        /// <summary>The lines <paramref name="voice"/> must record: the shared ones its NPCs can say, and the own lines of those
        /// that keep it. Every shared line while no NPC uses it, so that it can be recorded first.</summary>
        public List<SpokenLine> NeededLines(NpcVoiceSO voice)
        {
            List<NPCEntity> users = Users(voice).ToList();
            var sources = SharedSets.Where(s => users.Count == 0 || users.Any(n => CanSay(n, s))).Cast<ScriptableObject>().ToList();
            foreach (NPCEntity npc in users.Where(n => !n.VoiceIsTemporary)) sources.AddRange(Own(npc));
            return LinesOf(sources.Concat(SharedNodes)).ToList();
        }

        /// <summary>Everything one NPC can say, whatever its voice.</summary>
        public List<SpokenLine> LinesOfNpc(NPCEntity npc) =>
            LinesOf(SharedSets.Where(s => CanSay(npc, s)).Cast<ScriptableObject>().Concat(SharedNodes).Concat(Own(npc))).ToList();

        /// <summary>Own lines of an NPC. Never requested from a voice it only has for now: they are recorded later, with the
        /// one it gets.</summary>
        public List<SpokenLine> OwnLines(NPCEntity npc) => LinesOf(Own(npc)).ToList();

        /// <summary>Every NPC speaking with this voice, for good or for now (<c>VoiceIsTemporary</c>).</summary>
        public IEnumerable<NPCEntity> Users(NpcVoiceSO voice) => Npcs.Where(n => n.Voice == voice);

        // False for a shared set the NPC never says: it has its own set in every situation that uses it, or it never gets
        // into one. A set used by no known situation stays needed.
        private bool CanSay(NPCEntity npc, BarkSetSO shared)
        {
            if (BrushOffSets.Contains(shared))
                return ShunnedRules.BrushOffBarks(npc, npc.ServiceFaction) == shared || ShunnedRules.BrushOffBarks(npc, npc.Faction) == shared;
            bool used = false;
            foreach (BarkKind kind in KINDS)
            {
                if (SharedFor(npc, kind) != shared) continue;
                if (GetsInto(npc, kind) && NPCEntity.ResolveBarks(npc, kind, shared) == shared) return true;
                used = true;
            }
            return !used;
        }

        // Only an NPC with someone to defend says the member lines (FactionSO.Defends).
        private static bool GetsInto(NPCEntity npc, BarkKind kind) =>
            kind != BarkKind.MemberDefend || npc.AidGroup != null || (npc.Faction != null && npc.Faction.MembersDefendEachOther);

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
            BarkKind.MurderAlert => combat != null ? combat.murderAlertBarks : null,
            BarkKind.MurderFlee => combat != null ? combat.murderFleeBarks : null,
            BarkKind.MurderExecute => combat != null ? combat.murderExecuteBarks : null,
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

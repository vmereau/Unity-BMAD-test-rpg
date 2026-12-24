using System;
using System.Linq;
using System.Reflection;
using System.Text;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using Game.Economy;
using Game.Inventory;
using Game.Progression;
using Game.World;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// Play mode only: talks to an NPC through the real <see cref="DialogueSystem"/>, picking topics and answers by their text, and logs the topics on
    /// offer, each line and what the talk changed (gold, XP, bag). To check a quest from MCP <c>execute_code</c>:
    /// <c>return DialogueWalk.Talk("Wat", "I have a sack of grain.", "It's from Gerrit. It's for all of you.", "Eat well.");</c>
    /// A pick that isn't on offer is logged as MISSING and ends the talk; so an answer that must be hidden can be checked the same way. The player
    /// isn't moved: distance, sleep and the NPC's own doings aren't tested.
    /// </summary>
    public static class DialogueWalk
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int MAX_NODES = 60;

        public static string Talk(string npcName, params string[] picks)
        {
            if (!EditorApplication.isPlaying) return "Not in Play mode";
            var log = new StringBuilder();
            try
            {
                NPCPresence npc = UnityEngine.Object.FindObjectsByType<NPCPresence>(FindObjectsInactive.Exclude).FirstOrDefault(n => n.name == npcName);
                var talk = UnityEngine.Object.FindFirstObjectByType<DialogueSystem>();
                if (npc == null || talk == null) return $"{npcName}: {(npc == null ? "no such NPC in the scene" : "no dialogue system")}";
                string before = Carried();
                npc.Interact();
                if (!talk.IsOpen) return $"{npcName}: doesn't talk";
                int pick = 0;
                var opener = Read<StartDialogueNode>(talk, "_currentStartNode");
                if (opener != null)
                {
                    log.AppendLine($"  opens with [{opener.name}]");
                    Walk(talk, opener.nextNode, picks, ref pick, log);
                }
                while (talk.IsOpen)
                {
                    StartDialogueNode[] topics = talk.GetCurrentStartNodes();
                    log.AppendLine("  topics: " + string.Join(" | ", topics.Select(t => t.text)));
                    if (pick >= picks.Length) break;
                    StartDialogueNode topic = topics.FirstOrDefault(t => t.text == picks[pick]);
                    if (topic == null)
                    {
                        log.AppendLine($"  MISSING topic \"{picks[pick]}\"");
                        break;
                    }
                    log.AppendLine("  > " + picks[pick++]);
                    talk.StartTopic(topic);
                    if (!Walk(talk, topic.nextNode, picks, ref pick, log)) break;
                }
                if (talk.IsOpen) talk.Close();
                string after = Carried();
                return $"{npcName}\n{log}  {before}{(before == after ? " (unchanged)" : " -> " + after)}\n";
            }
            catch (Exception e)
            {
                return $"{npcName}\n{log}{e}";
            }
        }

        /// <summary>Gold, XP and everything in the player's bag.</summary>
        public static string Carried()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return "no player";
            var bag = player.GetComponentInChildren<InventorySystem>();
            var gold = player.GetComponentInChildren<GoldSystem>();
            var xp = player.GetComponentInChildren<XPSystem>();
            string items = string.Join(", ", AssetDatabase.FindAssets("t:ItemSO", new[] { "Assets/_Game/Data/Items" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(i => i != null && bag != null && bag.CountOf(i) > 0).Select(i => $"{i.name} x{bag.CountOf(i)}"));
            return $"[{(gold != null ? gold.Gold : 0)} gold, {(xp != null ? xp.CurrentXP : 0)} XP, {items}]";
        }

        // One chain, to its end. False = an answer was missing.
        private static bool Walk(DialogueSystem talk, DialogueNode node, string[] picks, ref int pick, StringBuilder log)
        {
            for (int i = 0; i < MAX_NODES && node != null && talk.IsOpen; i++)
            {
                log.AppendLine("    " + node.text);
                if (node is ChoiceDialogueNode choice)
                {
                    ChoiceOption[] offered = Offered(talk, choice);
                    string wanted = pick < picks.Length ? picks[pick] : null;
                    ChoiceOption answer = offered.FirstOrDefault(o => o.text == wanted);
                    log.AppendLine("    answers: " + string.Join(" | ", offered.Select(o => o.text)));
                    if (answer == null)
                    {
                        log.AppendLine($"    MISSING answer \"{wanted}\"");
                        return false;
                    }
                    log.AppendLine("    > " + wanted);
                    pick++;
                    if (!talk.SelectChoice(answer, choice))
                    {
                        log.AppendLine("    REFUSED");
                        return false;
                    }
                    if (answer.nextNode == null) return true;   // SelectChoice ended the topic
                    node = answer.nextNode;
                    continue;
                }
                if (node.nextNode == null) talk.NotifyTopicCompleted();
                else talk.AdvanceToNode(node.nextNode);
                node = node.nextNode;
            }
            return true;
        }

        private static ChoiceOption[] Offered(DialogueSystem talk, ChoiceDialogueNode node)
        {
            object graph = typeof(DialogueSystem).GetField("_currentGraph", PRIVATE)?.GetValue(talk);
            object memory = typeof(DialogueSystem).GetField("_currentNPCMemory", PRIVATE)?.GetValue(talk);
            var available = graph?.GetType().GetMethod("GetAvailableChoices")?.Invoke(graph, new[] { node, memory }) as ChoiceOption[] ?? node.choices;
            return typeof(DialogueSystem).GetMethod("FilterMissingGoodsChoices", PRIVATE)?.Invoke(talk, new object[] { available }) as ChoiceOption[] ?? available;
        }

        private static T Read<T>(object from, string field) where T : class => from.GetType().GetField(field, PRIVATE)?.GetValue(from) as T;
    }
}

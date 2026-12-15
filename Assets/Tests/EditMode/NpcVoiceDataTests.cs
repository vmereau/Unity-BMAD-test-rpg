using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using Game.Dialogue;
using Game.NPC;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Checks the shipped bark sets, voices and NPC assets (spec-npc-voice-system).</summary>
    public class NpcVoiceDataTests
    {
        private static IEnumerable<T> All<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(a => a != null);

        private static NPCEntity Npc(string path) =>
            AssetDatabase.LoadAssetAtPath<NPCEntity>($"Assets/_Game/Data/NPCs/{path}.asset");

        [Test]
        public void EveryBarkLine_HasTextAndAUniqueId()
        {
            BarkSetSO[] sets = All<BarkSetSO>("Assets/_Game/Data").ToArray();
            Assert.GreaterOrEqual(sets.Length, 50);
            foreach (BarkSetSO set in sets)
            {
                var ids = new HashSet<int>();
                Assert.Greater(set.Count, 0, set.name);
                for (int i = 0; i < set.Count; i++)
                {
                    SpokenLine line = set.GetLine(i);
                    Assert.IsTrue(line.HasText, $"{set.name} line {i}");
                    Assert.Greater(line.Id, 0, $"{set.name} line {i}");
                    Assert.IsTrue(ids.Add(line.Id), $"{set.name}: id {line.Id} used twice");
                }
            }
        }

        [Test]
        public void EveryNpcOutsideTheSandbox_HasAVoice()
        {
            foreach (NPCEntity npc in All<NPCEntity>("Assets/_Game/Data/NPCs"))
                Assert.AreEqual(npc.name.Contains("Sandbox"), npc.Voice == null, npc.name);
        }

        [Test]
        public void OnlyNamelessNpcs_KeepTheirPoolVoice()
        {
            string[] permanent = All<NPCEntity>("Assets/_Game/Data/NPCs").Where(n => n.Voice != null && !n.VoiceIsTemporary)
                .Select(n => n.name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { "NPC_Bandit", "NPC_CompanyGuard_ArrivalLeft", "NPC_CompanyGuard_ArrivalRight" }, permanent);
        }

        [TestCase("Barks_TheftAlert", 0, BarkDelivery.Shout)]
        [TestCase("Barks_SneakWarning", 0, BarkDelivery.Plain)]
        [TestCase("Barks_SneakWarning", 2, BarkDelivery.Threat)]
        [TestCase("Barks_Company_BrushOff", 0, BarkDelivery.Plain)]
        public void SharedLines_KeepTheirApprovedDelivery(string set, int index, BarkDelivery expected) =>
            Assert.AreEqual(expected,
                AssetDatabase.LoadAssetAtPath<BarkSetSO>($"Assets/_Game/Data/NPCs/Barks/{set}.asset").GetLine(index).Delivery);

        [Test]
        public void Deliveries_GoFromShoutToWhisper_InVolumeAndRange()
        {
            var config = AssetDatabase.LoadAssetAtPath<NpcVoiceConfigSO>("Assets/_Game/Data/Config/NpcVoiceConfig.asset");
            var order = new[] { BarkDelivery.Shout, BarkDelivery.Plain, BarkDelivery.Threat, BarkDelivery.Whisper };
            Assert.LessOrEqual(config.For(BarkDelivery.Shout).maxDistance, 25f, "a shout is never heard past the subtitles");
            for (int i = 1; i < order.Length; i++)
            {
                Assert.Less(config.For(order[i]).volume, config.For(order[i - 1]).volume, order[i].ToString());
                Assert.Less(config.For(order[i]).maxDistance, config.For(order[i - 1]).maxDistance, order[i].ToString());
            }
        }

        [TestCase("Warden/NPC_Warden", 9)]
        [TestCase("GangDoorman/NPC_GangDoorman", 13)]
        public void OwnSets_AreFilled_OnePerKind(string path, int count)
        {
            NPCEntity npc = Npc(path);
            Assert.AreEqual(count, npc.OwnBarkSets.Count);
            Assert.AreEqual(count, npc.OwnBarkSets.Select(o => o.kind).Distinct().Count(), "a kind is listed twice");
            foreach (NPCEntity.OwnBarks own in npc.OwnBarkSets)
            {
                Assert.IsNotNull(own.barks, own.kind.ToString());
                StringAssert.EndsWith(own.kind.ToString(), own.barks.name);
            }
        }

        [Test]
        public void Voss_HasHisOwnBrushOff_KetchKeepsTheGangs()
        {
            Assert.AreEqual("Barks_Warden_BrushOff", Npc("Warden/NPC_Warden").BrushOffBarks.name);
            Assert.IsNull(Npc("GangDoorman/NPC_GangDoorman").BrushOffBarks);
        }

        [Test]
        public void EveryVoiceClip_PointsAtALine()
        {
            foreach (NpcVoiceSO voice in All<NpcVoiceSO>("Assets/_Game/Data/Audio"))
                foreach (VoiceClip entry in voice.Clips)
                {
                    Assert.IsNotNull(entry.clip, voice.name);
                    Assert.IsNotNull(entry.source, $"{voice.name}: {entry.clip.name}");
                    Assert.IsNotEmpty(entry.recordedText, $"{voice.name}: {entry.clip.name}");
                    if (entry.source is BarkSetSO set)
                        Assert.IsTrue(Enumerable.Range(0, set.Count).Any(i => set.GetLine(i).Id == entry.lineId),
                            $"{voice.name}: {entry.clip.name} points at a line {set.name} no longer has");
                }
        }

        [Test]
        public void TheftReturnLines_AreVoiced()
        {
            foreach (string node in new[] { "Choice_TheftReturn", "Text_TheftReturn_Given", "Text_TheftReturn_Refused" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<DialogueNode>($"Assets/_Game/Data/NPCs/Shared/Dialogues/TheftReturn/{node}.asset");
                Assert.IsTrue(asset.Spoken.IsVoiced, node);
                Assert.AreEqual(BarkDelivery.Threat, asset.Spoken.Delivery, node);
            }
        }
    }
}

using System.Collections.Generic;
using System.Reflection;
using Game.Audio;
using Game.Dialogue;
using Game.NPC;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for the clip lookup (<see cref="NpcVoiceSO.Find"/>) and <see cref="NPCEntity.ResolveBarks"/>.</summary>
    public class NpcVoiceTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private BarkSetSO Barks(params BarkLine[] lines)
        {
            var set = Make<BarkSetSO>();
            Set(set, "_entries", lines);
            return set;
        }

        private AudioClip Clip(string name)
        {
            AudioClip clip = AudioClip.Create(name, 10, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }

        private NpcVoiceSO Voice(params VoiceClip[] clips)
        {
            var voice = Make<NpcVoiceSO>();
            Set(voice, "_clips", new List<VoiceClip>(clips));
            return voice;
        }

        [Test]
        public void Find_FollowsTheLineId_NotItsPosition()
        {
            var thief = new BarkLine { id = 1, text = "Thief!" };
            var stop = new BarkLine { id = 2, text = "Stop!" };
            BarkSetSO set = Barks(thief, stop);
            AudioClip clip = Clip("thief");
            NpcVoiceSO voice = Voice(new VoiceClip { source = set, lineId = 1, clip = clip, recordedText = "Thief!" });
            Assert.AreEqual(VoiceClipStatus.Found, voice.Find(set.GetLine(0), out AudioClip found));
            Assert.AreSame(clip, found);

            Set(set, "_entries", new[] { stop, thief }); // reordered
            Assert.AreEqual(VoiceClipStatus.Missing, voice.Find(set.GetLine(0), out found));
            Assert.IsNull(found);
            Assert.AreEqual(VoiceClipStatus.Found, voice.Find(set.GetLine(1), out _));
        }

        [Test]
        public void Find_ChangedWords_IsOutdated_AndGivesNoClip()
        {
            BarkSetSO set = Barks(new BarkLine { id = 3, text = "Come back here and you'll be sorry for it." });
            var old = new VoiceClip { source = set, lineId = 3, clip = Clip("old"), recordedText = "I see you here again, you'll regret it." };
            Assert.AreEqual(VoiceClipStatus.Outdated, Voice(old).Find(set.GetLine(0), out AudioClip found));
            Assert.IsNull(found);

            var newer = new VoiceClip { source = set, lineId = 3, clip = Clip("new"), recordedText = "Come back here, and you'll be sorry for it!" };
            Assert.AreEqual(VoiceClipStatus.Found, Voice(old, newer).Find(set.GetLine(0), out found));
            Assert.AreSame(newer.clip, found);
        }

        [Test]
        public void Find_OtherSet_EmptySlot_OrUnvoicedLine_IsMissing()
        {
            BarkSetSO set = Barks(new BarkLine { id = 1, text = "Thief!" }), copy = Barks(new BarkLine { id = 1, text = "Thief!" });
            NpcVoiceSO voice = Voice(new VoiceClip { source = set, lineId = 1, recordedText = "Thief!" },
                new VoiceClip { source = copy, lineId = 1, clip = Clip("copy"), recordedText = "Thief!" });
            Assert.AreEqual(VoiceClipStatus.Missing, voice.Find(set.GetLine(0), out _));
            Assert.AreEqual(VoiceClipStatus.Missing, voice.Find(SpokenLine.Unvoiced("Thief!"), out _));
        }

        [Test]
        public void ResolveBarks_OwnSetWins_OnlyForItsKind_AndOnlyWithLines()
        {
            BarkSetSO shared = Barks(new BarkLine { id = 1, text = "Shared" }), own = Barks(new BarkLine { id = 1, text = "Own" });
            var npc = Make<NPCEntity>();
            Set(npc, "_ownBarks", new List<NPCEntity.OwnBarks>
            {
                new() { kind = BarkKind.TheftAlert, barks = own },
                new() { kind = BarkKind.Woken, barks = Barks() },
                new() { kind = BarkKind.TrespassAlert, barks = null },
            });
            Assert.AreSame(own, NPCEntity.ResolveBarks(npc, BarkKind.TheftAlert, shared));
            Assert.AreSame(shared, NPCEntity.ResolveBarks(npc, BarkKind.KnockoutTaunt, shared));
            Assert.AreSame(shared, NPCEntity.ResolveBarks(npc, BarkKind.Woken, shared));
            Assert.AreSame(shared, NPCEntity.ResolveBarks(npc, BarkKind.TrespassAlert, shared));
            Assert.AreSame(shared, NPCEntity.ResolveBarks(null, BarkKind.TheftAlert, shared));
        }
    }
}

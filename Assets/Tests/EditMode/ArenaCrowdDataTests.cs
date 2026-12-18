using System;
using System.Linq;
using Game.NPC;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-7-crowd: the shipped Area 1 crowd. Every event has lines, every clip has its <c>Crowd_</c> state on
    /// the humanoid controller's UpperBody, every spectator is a man with a routine evening near the pit. Reads the real assets.
    /// </summary>
    public class ArenaCrowdDataTests
    {
        private const string CROWD = "Assets/_Game/Data/Arena/ArenaCrowd_Area1.asset";
        private const string CONTROLLER = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";

        private static ArenaCrowdSO Crowd()
        {
            var crowd = AssetDatabase.LoadAssetAtPath<ArenaCrowdSO>(CROWD);
            Assert.IsTrue(crowd != null, $"Missing {CROWD}");
            return crowd;
        }

        [Test]
        public void Crowd_HasNoProblem() => Assert.IsNull(Crowd().Problem());

        [Test]
        public void Crowd_HoldsTheLadderMenAndTheThreeCampWorkers()
        {
            string[] names = Crowd().spectators.Select(s => s.name).ToArray();
            CollectionAssert.AreEquivalent(new[]
            {
                "NPC_Ebb", "NPC_Gorm", "NPC_Jean", "NPC_Cassius",
                "NPC_CampWorker_Quarry", "NPC_CampWorker_Timber", "NPC_CampWorker_Field",
            }, names);
        }

        [Test]
        public void EveryEvent_HasLines()
        {
            ArenaCrowdSO crowd = Crowd();
            foreach (ArenaCrowdEvent e in (ArenaCrowdEvent[])Enum.GetValues(typeof(ArenaCrowdEvent)))
            {
                ArenaCrowdSO.Reaction reaction = crowd.Find(e);
                Assert.IsNotNull(reaction, $"no reaction for {e}");
                Assert.IsTrue(reaction.barks != null && reaction.barks.Count >= 4, $"{e} needs at least 4 lines");
            }
        }

        [Test]
        public void EveryClip_HasItsCrowdState()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            var states = controller.layers.First(l => l.name == "UpperBody").stateMachine.states.Select(s => s.state).ToArray();
            ArenaCrowdSO crowd = Crowd();
            var clips = crowd.watchClips.Concat(crowd.reactions.SelectMany(r => r.clips)).Distinct();
            foreach (AnimationClip clip in clips)
            {
                Assert.IsTrue(clip != null, "empty clip slot");
                AnimatorState state = states.FirstOrDefault(s => s.name == ArenaCrowdSO.STATE_PREFIX + clip.name);
                Assert.IsNotNull(state, $"no {ArenaCrowdSO.STATE_PREFIX}{clip.name} state");
                Assert.AreSame(clip, state.motion, $"{state.name} plays another clip");
                Assert.AreEqual(Game.Animations.UpperBodyWeight.GESTURE_TAG, state.tag, $"{state.name} must be tagged as a gesture");
            }
        }

        [Test]
        public void CampWorkers_AreNamelessUntrainedMen()
        {
            foreach (string key in new[] { "Quarry", "Timber", "Field" })
            {
                var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>($"Assets/_Game/Data/NPCs/CampWorker/NPC_CampWorker_{key}.asset");
                Assert.IsTrue(npc != null, $"Missing NPC_CampWorker_{key}");
                var so = new SerializedObject(npc);
                Assert.IsTrue(so.FindProperty("_metFact").objectReferenceValue == null, $"{npc.name} is nameless: no met fact");
                Assert.AreEqual(0, so.FindProperty("memories").arraySize, $"{npc.name} is nameless: no topics");
                Assert.IsTrue(so.FindProperty("_killedFact").objectReferenceValue != null, $"{npc.name} needs a KilledFact");
            }
        }
    }
}

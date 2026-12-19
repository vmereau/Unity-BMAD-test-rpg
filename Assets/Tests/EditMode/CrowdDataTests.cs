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
    /// spec-arena-fights-7-crowd / spec-camp-brawl-response: the shipped Area 1 crowds. Arena: every event has lines, every
    /// clip has its <c>Crowd_</c> state on the humanoid controller's UpperBody, every spectator is a man with a routine
    /// evening near the pit. Camp brawl: no list, shared lines, the StartingTown wiring. Reads the real assets.
    /// </summary>
    public class CrowdDataTests
    {
        private const string CROWD = "Assets/_Game/Data/Arena/ArenaCrowd_Area1.asset";
        private const string CONTROLLER = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";

        private const string BRAWL = "Assets/_Game/Data/Crowds/Crowd_CampBrawl.asset";
        private const string SCENE = "Assets/_Game/Scenes/StartingTown.unity";

        private static CrowdSO Brawl()
        {
            var crowd = AssetDatabase.LoadAssetAtPath<CrowdSO>(BRAWL);
            Assert.IsTrue(crowd != null, $"Missing {BRAWL}");
            return crowd;
        }

        private static CrowdSO Crowd()
        {
            var crowd = AssetDatabase.LoadAssetAtPath<CrowdSO>(CROWD);
            Assert.IsTrue(crowd != null, $"Missing {CROWD}");
            return crowd;
        }

        [Test]
        public void Crowd_HasNoProblem() => Assert.IsNull(Crowd().Problem(needsSpectators: true));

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
            CrowdSO crowd = Crowd();
            foreach (CrowdEvent e in (CrowdEvent[])Enum.GetValues(typeof(CrowdEvent)))
            {
                CrowdSO.Reaction reaction = crowd.Find(e);
                Assert.IsNotNull(reaction, $"no reaction for {e}");
                Assert.IsTrue(reaction.barks != null && reaction.barks.Count >= 4, $"{e} needs at least 4 lines");
            }
        }

        [Test]
        public void EveryClip_HasItsCrowdState()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            var states = controller.layers.First(l => l.name == "UpperBody").stateMachine.states.Select(s => s.state).ToArray();
            CrowdSO crowd = Crowd();
            var clips = crowd.watchClips.Concat(crowd.reactions.SelectMany(r => r.clips)).Distinct();
            foreach (AnimationClip clip in clips)
            {
                Assert.IsTrue(clip != null, "empty clip slot");
                AnimatorState state = states.FirstOrDefault(s => s.name == CrowdSO.STATE_PREFIX + clip.name);
                Assert.IsNotNull(state, $"no {CrowdSO.STATE_PREFIX}{clip.name} state");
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

        // --- Camp brawl crowd (spec-camp-brawl-response) ---

        [Test]
        public void Brawl_HasNoProblemAndNoFixedList()
        {
            Assert.IsNull(Brawl().Problem(needsSpectators: false));
            Assert.AreEqual(0, Brawl().spectators.Length, "a brawl crowd picks its spectators around the fight");
        }

        [Test]
        public void Brawl_EveryEventButForfeit_HasSharedLines()
        {
            CrowdSO crowd = Brawl();
            foreach (CrowdEvent e in (CrowdEvent[])Enum.GetValues(typeof(CrowdEvent)))
            {
                CrowdSO.Reaction reaction = crowd.Find(e);
                if (e == CrowdEvent.Forfeit) { Assert.IsNull(reaction, "a brawl has no forfeit"); continue; }
                Assert.IsNotNull(reaction, $"no reaction for {e}");
                Assert.IsTrue(reaction.barks != null && reaction.barks.Count >= 4, $"{e} needs at least 4 lines");
                StringAssert.StartsWith("Assets/_Game/Data/NPCs/Barks/", AssetDatabase.GetAssetPath(reaction.barks),
                    $"{e}: any NPC may say a brawl line, so it lives with the shared sets");
            }
        }

        [Test]
        public void Brawl_EveryClip_HasItsCrowdState()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            var names = controller.layers.First(l => l.name == "UpperBody").stateMachine.states.Select(s => s.state.name).ToArray();
            CrowdSO crowd = Brawl();
            foreach (AnimationClip clip in crowd.watchClips.Concat(crowd.reactions.SelectMany(r => r.clips)).Distinct())
            {
                Assert.IsTrue(clip != null, "empty clip slot");
                CollectionAssert.Contains(names, CrowdSO.STATE_PREFIX + clip.name);
            }
        }

        [Test]
        public void StartingTown_HasItsLawAndBrawlCrowd()
        {
            string yaml = System.IO.File.ReadAllText(SCENE);
            string company = AssetDatabase.AssetPathToGUID("Assets/_Game/Data/Factions/Faction_Company.asset");
            string brawl = AssetDatabase.AssetPathToGUID(BRAWL);
            StringAssert.Contains("m_Name: AreaRules", yaml);
            StringAssert.Contains($"_lawFaction: {{fileID: 11400000, guid: {company}, type: 2}}", yaml);
            StringAssert.Contains($"_crowd: {{fileID: 11400000, guid: {brawl}, type: 2}}", yaml);
        }
    }
}

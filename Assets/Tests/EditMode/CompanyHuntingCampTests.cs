using System.Linq;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using Game.Inventory;
using Game.Quest;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The Company hunting camp, its two quests and the giant rat (spec-company-hunting-camp, spec-giant-rat-monster): what the assets promise
    /// each other. The snare's own rules are in <see cref="SnareCheckTests"/>.
    /// </summary>
    public class CompanyHuntingCampTests
    {
        private const string CAMP = "Assets/_Game/Prefabs/World/HuntingCamp/HuntingCamp.prefab";
        private const string RAT = "Assets/_Game/Prefabs/Entities/Monsters/Monster_GiantRat Variant.prefab";
        private const string QUESTS = "Assets/_Game/Data/Quests/", DIALOGUES = "Assets/_Game/Data/NPCs/LeadHunter/Dialogues/";
        private const float STEP = 0.3f;   // the player's stepOffset

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        [Test]
        public void Camp_EveryPieceCanBeMovedByHand_AndOnlyThreeLightsBurn()
        {
            var camp = Load<GameObject>(CAMP);
            Transform pieces = camp.transform.Find("Pieces");
            Assert.IsNotNull(pieces);
            foreach (string name in new[] { "Lodge", "Fire", "MeatPole", "SkinningTable", "ChoppingBlock", "SmokeRack", "ArrowBench", "SpareSnares" })
                Assert.IsNotNull(pieces.Find(name), name);
            foreach (Transform piece in pieces)
            {
                Assert.IsNotNull(piece.GetComponentInChildren<Renderer>(), piece.name);
                Assert.IsNull(piece.GetComponentInChildren<Rigidbody>(), piece.name);
            }
            Assert.AreEqual(3, camp.GetComponentsInChildren<Light>(true).Length);
        }

        [Test]
        public void Rat_BodyIsTallerThanAStep_AndGoesWithItsLife()
        {
            var rat = Load<GameObject>(RAT);
            Transform blocker = rat.transform.Find("BodyBlocker");
            Assert.IsNotNull(blocker);
            var box = blocker.GetComponent<BoxCollider>();
            Assert.IsNotNull(box);
            Assert.IsFalse(box.isTrigger);
            // A low body slid under the player on a slope and lifted them out of the bite's reach.
            Assert.Greater(box.center.y + box.size.y / 2f, 2f * STEP);
            Assert.IsNotNull(blocker.GetComponent<LivingBodyBlocker>(), "over a corpse it would be an unseen wall");
        }

        [Test]
        public void SnareLine_HasSixSnares_AndTheReportTakesThreeHares()
        {
            var quest = Load<QuestSO>(QUESTS + "SnareLine/Quest_SnareLine.asset");
            Assert.AreEqual(6, Parts(quest));
            var report = Load<ChoiceDialogueNode>(DIALOGUES + "SnaresReport/Choice_LeadHunter_SnaresReport.asset");
            ChoiceOption hand = report.choices.Single(c => c.requiredItem != null);
            Assert.AreEqual("Item_Hare", hand.requiredItem.name);
            Assert.AreEqual(3, hand.RequiredCount);
            Assert.IsNotNull(hand.requiredMemory, "only once the whole line is walked");
        }

        [Test]
        public void ShoreRats_CountsFiveRats_WhoKeepTheirKills()
        {
            Assert.AreEqual(5, Parts(Load<QuestSO>(QUESTS + "ShoreRats/Quest_ShoreRats.asset")));
            foreach (string letter in new[] { "A", "B", "C", "D", "E" })
                Load<Fact>($"Assets/_Game/Data/Enemies/StartingTown/Generic/KilledFact_Monster_GiantRat_Shore_{letter}.asset");
        }

        [Test]
        public void Reports_StayOpenToAShunnedPlayer_WhileTheirQuestRuns()
        {
            foreach ((string topic, string quest) in new[] { ("SnaresReport", "SnareLine"), ("RatsReport", "ShoreRats") })
            {
                var start = Load<StartDialogueNode>($"{DIALOGUES}{topic}/Start_LeadHunter_{topic}.asset");
                Assert.AreEqual(ShunnedAccess.QuestInProgress, start.shunnedAccess, topic);
                Assert.AreEqual($"Quest_{quest}", start.shunnedQuest.name);
            }
        }

        [Test]
        public void RatMeat_CanBeRoasted()
        {
            var recipe = Load<Game.Crafting.RecipeSO>("Assets/_Game/Data/Recipes/Recipe_RoastedRatMeat.asset");
            Assert.AreEqual("Item_RawRatMeat", recipe.ingredients.Single().name);
            Assert.AreEqual("Item_RoastedRatMeat", recipe.output.name);
            Assert.AreNotEqual(Load<ItemSO>("Assets/_Game/Data/Items/monsters/fantasy_wolf/Item_RoastedWolfMeat.asset").itemId, recipe.output.itemId);
            Assert.AreEqual("RecipeFact_RoastedRatMeat", recipe.knownFact.name);
            StringAssert.Contains(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(recipe)),
                System.IO.File.ReadAllText("Assets/_Game/Prefabs/World/CookingStations/CookingStation_Base.prefab"));
        }

        private static int Parts(QuestSO quest)
        {
            SerializedProperty steps = new SerializedObject(quest).FindProperty("steps");
            Assert.AreEqual(2, steps.arraySize, "the work, then telling Esteban");
            return steps.GetArrayElementAtIndex(0).FindPropertyRelative("parts").arraySize;
        }
    }
}

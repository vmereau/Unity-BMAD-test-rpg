using System.Collections.Generic;
using Game.AI;
using Game.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>NPC post-fight recovery plan (spec-npc-post-fight-recovery): what is still missing and which item comes next.</summary>
    public class RecoveryRulesTests
    {
        private const float MARGIN = 1f;
        private const int MAX_ITEMS = 8;
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
        }

        [Test]
        public void StillMissing_SubtractsQueuedHeal_NeverNegative()
        {
            Assert.AreEqual(70f, RecoveryRules.StillMissing(30f, 100f, 0f));
            Assert.AreEqual(45f, RecoveryRules.StillMissing(30f, 100f, 25f));
            Assert.AreEqual(0f, RecoveryRules.StillMissing(90f, 100f, 25f));
            Assert.AreEqual(70f, RecoveryRules.StillMissing(30f, 100f, -5f));
        }

        [Test]
        public void PotionNpc_DrinksGivenPotions_UntilHealed()
        {
            // Guard at 40/100 with its own potion: given potions only (its own stays for combat), 50 HP each → two.
            float health = 40f;
            int used = 0;
            while (RecoveryRules.Next(RecoveryRules.StillMissing(health, 100f, 0f), MARGIN, potionNpc: true,
                       hasCarriedFood: false, hasGivenPotion: true, hasGivenFood: true, used, MAX_ITEMS) == RecoveryStep.DrinkGivenPotion)
            {
                health = Mathf.Min(100f, health + 50f);
                used++;
            }
            Assert.AreEqual(2, used);
            Assert.AreEqual(100f, health);
        }

        [Test]
        public void PotionNpc_NeverEatsCarriedFood_NorTakesGivenFood()
        {
            Assert.AreEqual(RecoveryStep.None, RecoveryRules.Next(50f, MARGIN, potionNpc: true, hasCarriedFood: true,
                hasGivenPotion: false, hasGivenFood: true, 0, MAX_ITEMS));
        }

        [Test]
        public void FoodNpc_EatsCarriedFoodFirst_ThenGivenFood()
        {
            Assert.AreEqual(RecoveryStep.EatCarriedFood, RecoveryRules.Next(70f, MARGIN, potionNpc: false, hasCarriedFood: true,
                hasGivenPotion: true, hasGivenFood: true, 0, MAX_ITEMS));
            Assert.AreEqual(RecoveryStep.EatGivenFood, RecoveryRules.Next(60f, MARGIN, potionNpc: false, hasCarriedFood: false,
                hasGivenPotion: true, hasGivenFood: true, 1, MAX_ITEMS));
        }

        [Test]
        public void KnockedDownWorker_BreadThenGivenFood_UntilQueuedCoversMissing()
        {
            // Gets up at 30/100 carrying one Bread (10): eats it, then given sandwiches (25) until queued ≥ 70.
            float pending = 0f;
            bool hasBread = true;
            int used = 0, given = 0;
            RecoveryStep step;
            while ((step = RecoveryRules.Next(RecoveryRules.StillMissing(30f, 100f, pending), MARGIN, false, hasBread, true, true,
                       used, MAX_ITEMS)) != RecoveryStep.None)
            {
                if (step == RecoveryStep.EatCarriedFood) { pending += 10f; hasBread = false; }
                else { Assert.AreEqual(RecoveryStep.EatGivenFood, step); pending += 25f; given++; }
                used++;
            }
            Assert.AreEqual(3, given);
            Assert.GreaterOrEqual(pending, 70f);
        }

        [Test]
        public void FullHealth_OrWithinMargin_ConsumesNothing()
        {
            Assert.AreEqual(RecoveryStep.None, RecoveryRules.Next(0f, MARGIN, false, true, true, true, 0, MAX_ITEMS));
            Assert.AreEqual(RecoveryStep.None, RecoveryRules.Next(0.8f, MARGIN, true, false, true, true, 0, MAX_ITEMS));
        }

        [Test]
        public void ItemCap_EndsTheRecovery()
        {
            Assert.AreEqual(RecoveryStep.None, RecoveryRules.Next(50f, MARGIN, false, true, true, true, MAX_ITEMS, MAX_ITEMS));
        }

        [Test]
        public void MissingConfig_NoGift_CarriedFoodStillEaten()
        {
            Assert.AreEqual(RecoveryStep.None, RecoveryRules.Next(50f, MARGIN, potionNpc: true, false, hasGivenPotion: false, true, 0, MAX_ITEMS));
            Assert.AreEqual(RecoveryStep.EatCarriedFood, RecoveryRules.Next(50f, MARGIN, false, true, true, hasGivenFood: false, 0, MAX_ITEMS));
            Assert.AreEqual(RecoveryStep.None, RecoveryRules.Next(50f, MARGIN, false, false, true, hasGivenFood: false, 0, MAX_ITEMS));
        }

        [Test]
        public void IsPotionNpc_FollowsDrinkThreshold()
        {
            Assert.IsFalse(RecoveryRules.IsPotionNpc(0f));   // Untrained
            Assert.IsTrue(RecoveryRules.IsPotionNpc(0.35f)); // Trained
        }

        [Test]
        public void NpcRecoveryFood_ReadyFoodAndMeals_NotRawFoodPotionsOrDrinks()
        {
            Assert.IsTrue(Make(ConsumableKind.Potion, 10f, ready: true, ingredient: true).IsNpcRecoveryFood);   // bread
            Assert.IsTrue(Make(ConsumableKind.Meal, 25f, ready: false, ingredient: false).IsNpcRecoveryFood);   // sandwich
            Assert.IsFalse(Make(ConsumableKind.Potion, 4f, ready: false, ingredient: true).IsNpcRecoveryFood);  // onion
            Assert.IsFalse(Make(ConsumableKind.Potion, 50f, ready: false, ingredient: false).IsNpcRecoveryFood); // potion
            Assert.IsFalse(Make(ConsumableKind.Drink, 8f, ready: true, ingredient: false).IsNpcRecoveryFood);   // beer
            Assert.IsFalse(Make(ConsumableKind.Meal, 0f, ready: false, ingredient: false).IsNpcRecoveryFood);   // heals nothing
            Assert.IsFalse(Make(ConsumableKind.Drink, 8f, ready: true, ingredient: true).IsNpcRecoveryFood);    // a drink kept as an ingredient
        }

        private PotionItemSO Make(ConsumableKind kind, float heal, bool ready, bool ingredient)
        {
            var item = ScriptableObject.CreateInstance<PotionItemSO>();
            _created.Add(item);
            item.isIngredient = ingredient;
            var so = new SerializedObject(item);
            so.FindProperty("_kind").enumValueIndex = (int)kind;
            so.FindProperty("_healAmount").floatValue = heal;
            so.FindProperty("_readyToEat").boolValue = ready;
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        // ── NPCEntity.RunsShop (traders never eat their stock) ──────────────

        [Test]
        public void RunsShop_TopicLeadingToShopNode_True()
        {
            var shop = ScriptableObject.CreateInstance<Game.Dialogue.ShopDialogueNode>();
            Assert.IsTrue(MakeNpc(shop).RunsShop);
        }

        [Test]
        public void RunsShop_NoShopNode_False()
        {
            Assert.IsFalse(MakeNpc(null).RunsShop);
            Assert.IsFalse(ScriptableObject.CreateInstance<Game.NPC.NPCEntity>().RunsShop); // no memories
        }

        private static Game.NPC.NPCEntity MakeNpc(Game.Dialogue.DialogueNode afterStart)
        {
            var start = ScriptableObject.CreateInstance<Game.Dialogue.StartDialogueNode>();
            start.nextNode = afterStart;
            var memory = ScriptableObject.CreateInstance<Game.NPC.NPCMemoryEntrySO>();
            memory.effects.startdialog = start;
            var npc = ScriptableObject.CreateInstance<Game.NPC.NPCEntity>();
            npc.memories = new List<Game.NPC.NPCMemoryEntrySO> { memory };
            return npc;
        }
    }
}

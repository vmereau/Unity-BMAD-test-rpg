using System.Linq;
using Game.Combat;
using Game.Core;
using Game.Dialogue;
using Game.Inventory;
using Game.NPC;
using Game.Player;
using Game.Progression;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// The three starter weapons (spec-starter-weapons): their numbers and wiring, the two topics that lead to them, where they
    /// lie in StartingTown, and the Company store that sells no weapon to a worker. Reads the shipped assets.
    /// </summary>
    public class StarterWeaponTests
    {
        private const string GAME = "Assets/_Game/";
        private const string WEAPONS = GAME + "Data/Items/Weapons/";
        private const string CLUB = WEAPONS + "OneHandedClub/Weapon_WoodenClub.asset";
        private const string KNIFE = WEAPONS + "OneHandedSword/Weapon_ButchersKnife.asset";
        private const string HATCHET = WEAPONS + "OneHandedAxe/Weapon_Hatchet.asset";
        private const string BOW = WEAPONS + "Bow/Weapon_HuntingBow.asset";
        private const string FLAMBERGE = WEAPONS + "TwoHanded/Weapon_Flamberge.asset";
        private const string ARROW = GAME + "Data/Items/Item_Arrow.asset";
        private const string COMPANY_MEMBER = GAME + "Data/Facts/Factions/FactionMemberFact_Company.asset";
        private const string COMPANY_JOINED = GAME + "Data/Facts/DialogueFact_Warden_Audience_Joined.asset";
        private const string STOCK_DONE = GAME + "Data/Facts/WorldFact_Storekeeper_WeaponStock_Added.asset";
        private const string NOTICE_DELIVERED = GAME + "Data/Facts/DialogueFact_TimberBoss_NoticeDelivered.asset";
        private const string HATCHET_GIVEN = GAME + "Data/Facts/DialogueFact_TimberBoss_HatchetGiven.asset";
        private const string HATCHET_REWARD = GAME + "Data/Rewards/PlayerReward_TimberBoss_Hatchet.asset";
        private const string HOBB_MEMORY = GAME + "Data/NPCs/TentMate/Memories/Mem_TentMate_Weapon.asset";
        private const string HOLL_MEMORY = GAME + "Data/NPCs/TimberBoss/Memories/Mem_TimberBoss_Hatchet.asset";
        private const string HOBB = GAME + "Data/NPCs/TentMate/NPC_TentMate.asset";
        private const string HOLL = GAME + "Data/NPCs/TimberBoss/NPC_TimberBoss.asset";
        private const string KEEL = GAME + "Data/NPCs/Storekeeper/NPC_Storekeeper.asset";
        private const string KEEL_MEMORY = GAME + "Data/NPCs/Storekeeper/Memories/Mem_Storekeeper_Weapons.asset";
        private const string PLAYER = GAME + "Prefabs/Player/Player.prefab";
        private const string KITCHEN_HAND = GAME + "Data/NPCs/KitchenHand/NPC_KitchenHand.asset";
        private const string SCENE = GAME + "Scenes/StartingTown.unity";
        private const int START_STRENGTH = 10;

        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene() => _scene = EditorSceneManager.OpenPreviewScene(SCENE);

        [OneTimeTearDown]
        public void CloseScene()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        private T[] InScene<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static Object Ref(Object target, string field) => new SerializedObject(target).FindProperty(field).objectReferenceValue;

        // ── Numbers ──

        private static CombatConfigSO Config => Load<CombatConfigSO>(GAME + "Data/Config/CombatConfig.asset");

        [TestCase(CLUB, new[] { 18f, 27f })]
        [TestCase(KNIFE, new[] { 19f, 19f, 28.5f })]
        [TestCase(HATCHET, new[] { 20f, 30f })]
        public void Weapon_RawDamagePerBlow_AtStartingStrength(string path, float[] expected)
        {
            var weapon = Load<WeaponSO>(path);
            Assert.AreEqual(expected.Length, weapon.ResolvedComboSteps, "blows in the combo");
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], DamageMath.WeaponBlow(weapon.damageBonus, START_STRENGTH, i == expected.Length - 1,
                    Config.weaponFinisherDamageMultiplier), 0.001f, $"blow {i + 1}");
        }

        /// <summary>Blow for blow and at any Strength: a new player never does better by putting the weapon away.</summary>
        [Test]
        public void UntrainedFists_HitSofterThanAnyMeleeWeapon([Values(START_STRENGTH, 30, 80)] int strength)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponSO", new[] { GAME + "Data/Items/Weapons" }))
            {
                var weapon = Load<WeaponSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (weapon.scalingStat != StatType.Strength) continue;
                for (int i = 0; i < weapon.ResolvedComboSteps; i++)
                {
                    float fist = DamageMath.WeaponRaw(Config.unarmedDamage, strength) * Config.unarmedAttacks[i].damageMultiplier
                        * FistfightingRules.DamageMultiplier(Config, FistTier.None);
                    Assert.Less(fist, DamageMath.WeaponBlow(weapon.damageBonus, strength, i == weapon.ResolvedComboSteps - 1,
                        Config.weaponFinisherDamageMultiplier), $"{weapon.name}, blow {i + 1}");
                }
            }
        }

        [Test]
        public void Club_StrikesWithTheSwordsClips_AndTheirTravel()
        {
            var club = Load<WeaponArchetypeSO>(WEAPONS + "Archetypes/Archetype_OneHandedClub.asset");
            var sword = Load<WeaponArchetypeSO>(WEAPONS + "Archetypes/Archetype_OneHandedSword.asset");
            Assert.AreSame(sword.animatorOverrideController, club.animatorOverrideController);
            Assert.IsTrue(club.fullBodyCombatLocomotion);
            for (int i = 0; i < club.defaultComboSteps; i++)
            {
                Assert.IsTrue(club.attackSteps[i].UsesRootMotion, "the clip moves the body");
                Assert.AreEqual(sword.attackSteps[i].distance, club.attackSteps[i].distance, "the step an NPC takes");
            }
        }

        [TestCase(CLUB, 8f, 35f, true, DamageType.Blunt)]
        [TestCase(KNIFE, 9f, 15f, false, DamageType.Slash)]
        [TestCase(HATCHET, 10f, 35f, true, DamageType.Slash)]
        public void Weapon_HasItsNumbers(string path, float damage, float stance, bool knockDown, DamageType type)
        {
            var weapon = Load<WeaponSO>(path);
            Assert.AreEqual(damage, weapon.damageBonus);
            Assert.AreEqual(stance, weapon.ResolvedStanceDamage);
            Assert.AreEqual(knockDown, weapon.ResolvedCanKnockDown);
            Assert.AreEqual(type, weapon.archetype.damageType);
            Assert.IsFalse(weapon.OccupiesOffhand, "a one-handed weapon leaves the shield hand free");
        }

        // ── Wiring ──

        [Test]
        public void Weapon_IsWired([Values(CLUB, KNIFE, HATCHET)] string path)
        {
            var weapon = Load<WeaponSO>(path);
            Assert.IsNotNull(weapon.icon, "icon");
            Assert.IsNotEmpty(weapon.description, "description");
            Assert.Greater(weapon.buyValue, weapon.sellValue, "sold for less than it is bought");
            Assert.IsTrue(Load<ItemCatalogSO>(GAME + "Data/Items/ItemCatalog.asset").Items.Contains(weapon), "in the catalog: a save finds it again");

            GameObject world = weapon.worldItemPrefab;
            Assert.AreSame(weapon, world.GetComponent<ItemPickup>().Item);
            Assert.AreEqual(LayerMask.NameToLayer("Interactable"), world.layer);
            Assert.IsTrue(world.TryGetComponent(out InteractionHighlight _), "outline");
            Assert.IsTrue(world.TryGetComponent(out Rigidbody _));

            Transform visual = weapon.equipVisualPrefab.transform;
            Assert.IsNotNull(visual.Find("Sheathed"));
            Transform drawn = visual.Find("Drawn");
            Assert.IsTrue(drawn.TryGetComponent(out WeaponHitbox _));
            var box = drawn.GetComponent<BoxCollider>();
            Assert.IsFalse(box.enabled, "a shape for the sweeps, not a collider");
            Assert.Greater(box.center.y - box.size.y * 0.5f, 0.04f, "the hit box covers what strikes, not the hand");
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
                CollectionAssert.AllItemsAreNotNull(r.sharedMaterials, r.name);
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true).Concat(world.GetComponentsInChildren<Transform>(true)))
                Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject), $"{t.name}: a weapon moves");
        }

        [Test]
        public void Builder_RefusesANameAlreadyTaken()
        {
            var club = Load<WeaponSO>(CLUB);
            var request = new Game.Editor.WeaponAssetBuilder.Request
            {
                weaponName = "Wooden Club", assetName = "WoodenClub", model = club.worldItemPrefab, archetype = club.archetype,
                blade = SignedAxis.PosY, edge = SignedAxis.PosZ,
            };
            StringAssert.Contains("already exists", Game.Editor.WeaponAssetBuilder.Validate(request));
            request.assetName = "WoodenClub_NotBuiltYet";
            Assert.IsNull(Game.Editor.WeaponAssetBuilder.Validate(request));
        }

        // ── Topics ──

        [Test]
        public void Hobb_TellsTheRule_UntilThePlayerJoinsTheCompany()
        {
            var memory = Load<NPCMemoryEntrySO>(HOBB_MEMORY);
            Assert.IsEmpty(memory.unlockConditions);
            // The stored join too: leaving the Company must not bring the topic back, Conti's weapons stay on sale.
            CollectionAssert.AreEqual(new[] { Load<Fact>(COMPANY_MEMBER), Load<Fact>(COMPANY_JOINED) }, memory.invalidationConditions);
            StartDialogueNode start = memory.effects.startdialog;
            Assert.IsNull(start.dialogueFact, "he can be asked again");

            string said = "";
            for (DialogueNode node = start.nextNode; node != null; node = node.nextNode) said += node.text + " ";
            foreach (string named in new[] { "aren't allowed weapons", "club", "branch leaning by the fire" })
                StringAssert.Contains(named, said);
            foreach (string found in new[] { "Tonio", "knife", "Holtz", "hatchet" })
                StringAssert.DoesNotContain(found, said, "the player finds these himself");
            CollectionAssert.Contains(Load<NPCEntity>(HOBB).memories, memory, "on his list, or the topic never shows");
        }

        [Test]
        public void Keel_RefusesWorkersInGeneral_UntilThePlayerJoinsTheCompany()
        {
            var memory = Load<NPCMemoryEntrySO>(KEEL_MEMORY);
            Assert.IsEmpty(memory.unlockConditions);
            CollectionAssert.AreEqual(new[] { Load<Fact>(COMPANY_MEMBER), Load<Fact>(COMPANY_JOINED) }, memory.invalidationConditions);
            string said = memory.effects.startdialog.nextNode.text;
            StringAssert.Contains("No weapons are sold to workers here", said);
            foreach (string detail in new[] { "bow", "arrow", "sword", "Flamberge", "join" })
                StringAssert.DoesNotContain(detail, said, "he states the rule, no list and no way round it");
            CollectionAssert.Contains(Load<NPCEntity>(KEEL).memories, memory, "on his list, or the topic never shows");
        }

        [Test]
        public void Holl_GivesOneHatchet_OnceTheNoticeIsDelivered()
        {
            var given = Load<DialogueFact>(HATCHET_GIVEN);
            var memory = Load<NPCMemoryEntrySO>(HOLL_MEMORY);
            CollectionAssert.AreEqual(new[] { Load<Fact>(NOTICE_DELIVERED) }, memory.unlockConditions);
            CollectionAssert.AreEqual(new[] { given }, memory.invalidationConditions);
            Assert.AreSame(given, memory.effects.startdialog.dialogueFact);
            CollectionAssert.Contains(Load<NPCEntity>(HOLL).memories, memory, "on his list, or the topic never shows");

            var reward = Load<PlayerRewardSO>(HATCHET_REWARD);
            Assert.AreEqual(RewardFactType.Dialogue, reward.FactType);
            Assert.AreSame(given, Ref(reward, "_dialogueFact"));
            SerializedProperty items = new SerializedObject(reward).FindProperty("_itemRewards");
            Assert.AreEqual(1, items.arraySize);
            Assert.AreSame(Load<WeaponSO>(HATCHET), items.GetArrayElementAtIndex(0).FindPropertyRelative("item").objectReferenceValue);
            Assert.AreEqual(1, items.GetArrayElementAtIndex(0).FindPropertyRelative("count").intValue);

            var rewards = Load<GameObject>(PLAYER).GetComponentInChildren<PlayerRewards>(true);
            SerializedProperty paid = new SerializedObject(rewards).FindProperty("_rewards");
            Assert.IsTrue(Enumerable.Range(0, paid.arraySize).Any(i => paid.GetArrayElementAtIndex(i).objectReferenceValue == reward),
                "on the player's list, or nothing is given");
        }

        // ── StartingTown ──

        [Test]
        public void Club_LiesUnowned_AndIsSaved()
        {
            ItemPickup club = InScene<ItemPickup>().Single(p => p.Item == Load<WeaponSO>(CLUB));
            Assert.IsFalse(club.TryGetComponent(out Ownership _), "free to take");
            AssertSavedPickup(club);
        }

        [Test]
        public void Knife_IsTobs_UntilHeIsDead()
        {
            ItemPickup knife = InScene<ItemPickup>().Single(p => p.Item == Load<WeaponSO>(KNIFE));
            var tob = Load<NPCEntity>(KITCHEN_HAND);
            Assert.AreSame(tob, knife.GetComponent<Ownership>().Owner);
            Assert.IsNotNull(Ref(tob, "_killedFact"), "a dead owner's things are free");
            AssertSavedPickup(knife);
        }

        private void AssertSavedPickup(ItemPickup pickup)
        {
            string id = pickup.GetComponent<SaveableObject>().SaveId;
            Assert.IsNotEmpty(id);
            Assert.AreEqual(1, InScene<SaveableObject>().Count(s => s.SaveId == id), "save id used once");
            Assert.IsTrue(pickup.GetComponent<Rigidbody>().isKinematic, "stays where it was put");
            Assert.IsNull(pickup.GetComponentsInParent<Transform>(true).FirstOrDefault(t => t.name == "HomeYardDressing"),
                "not under a root a tool rebuilds");
        }

        [Test]
        public void ChoppingBlock_HasNoAxeThatCantBeTaken()
        {
            Transform corner = InScene<Transform>().Single(t => t.name == "WoodCorner" && t.parent != null && t.parent.name == "HomeYardDressing");
            Assert.IsNotNull(corner.Find("ChoppingBlock"));
            Assert.IsNull(corner.Find("Axe"));
        }

        [Test]
        public void Keel_SellsNoWeaponToAWorker_AndStocksThemOnceForACompanyMember()
        {
            FactStock stock = InScene<FactStock>().Single(s => Ref(s, "_doneFact") == Load<WorldFact>(STOCK_DONE));
            var so = new SerializedObject(stock);
            SerializedProperty facts = so.FindProperty("_facts");
            Assert.AreEqual(1, facts.arraySize);
            Assert.AreSame(Load<Fact>(COMPANY_MEMBER), facts.GetArrayElementAtIndex(0).objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("_onFactChanged").objectReferenceValue);

            var keel = (InventorySystem)so.FindProperty("_inventory").objectReferenceValue;
            Assert.AreEqual("Storekeeper", keel.name);
            var sold = Stock(new SerializedObject(keel).FindProperty("_startingItems"));
            Assert.IsFalse(sold.Any(s => s.item is WeaponSO || s.item == Load<ItemSO>(ARROW)), "no weapon or arrow for a worker");
            Assert.IsTrue(sold.Any(s => s.item is ShieldSO) && sold.Any(s => s.item.name == "Item_Torch"), "the rest stays");

            CollectionAssert.AreEquivalent(
                new[] { (Load<ItemSO>(BOW), 1), (Load<ItemSO>(ARROW), 50), (Load<ItemSO>(FLAMBERGE), 1) },
                Stock(so.FindProperty("_items")));
        }

        private static (ItemSO item, int count)[] Stock(SerializedProperty list) =>
            Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i))
                .Select(e => ((ItemSO)e.FindPropertyRelative("item").objectReferenceValue, e.FindPropertyRelative("count").intValue)).ToArray();
    }
}

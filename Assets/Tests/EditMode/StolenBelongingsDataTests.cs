using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Player;
using Game.Quest;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// The quest StolenBelongings (spec-stolen-belongings-quest): starts at the camp's gate for every origin but the Wretch, ends on opening
    /// the crate, whose content is the picked origin's belongings. Also: no container is named after its owner or the
    /// Company (spec-camp-playtest-fixes).
    /// </summary>
    public class StolenBelongingsDataTests
    {
        private const string SCENE = "Assets/_Game/Scenes/StartingTown.unity";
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
            var asset = AssetDatabase.LoadAssetAtPath<T>("Assets/_Game/" + path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static Object Ref(Object target, string field) => new SerializedObject(target).FindProperty(field).objectReferenceValue;

        [Test]
        public void Quest_StartsAtTheCampsGate_AndEndsOnTheCrate()
        {
            var quest = Load<QuestSO>("Data/Quests/StolenBelongings/Quest_StolenBelongings.asset");
            var unloaded = (CountFact)quest.startPart.fact;
            Assert.AreEqual(2, unloaded.Needed, "both: he had belongings, and the road over the pass is behind him");
            CollectionAssert.AreEquivalent(new[] { "WorldFact_Origin_HadBelongings", "WorldFact_Pass_Done" }, unloaded.Facts.Select(f => f.name));
            Assert.AreEqual("WorldFact_Belongings_Found", quest.completedParts.Single().fact.name);
            Assert.IsEmpty(quest.failedParts);
            Assert.AreEqual("DialogueFact_Warden_Belongings", quest.notes.Single().fact.name);
        }

        [Test]
        public void Crate_IsUnlockedUnowned_FilledFromTheOrigin_AndGoneForTheWretch()
        {
            ContainerInteractable crate = InScene<ContainerInteractable>().Single(c => c.name == "BelongingsCrate");
            Assert.IsFalse(crate.GetComponent<Lockable>().IsLocked);
            Assert.IsNull(crate.GetComponent<Ownership>().Owner);
            Assert.AreEqual("WorldFact_Belongings_Found", Ref(crate.GetComponent<ContainerOpenFact>(), "_fact").name);
            Assert.AreEqual("WorldFact_Origin_HadBelongings", Ref(crate.GetComponent<ContainerOpenFact>(), "_requiredFact").name,
                "a save older than the origins has an empty crate: opening it is no find");

            var stock = crate.transform.parent.GetComponent<FactStock>();
            Assert.AreSame(crate.GetComponent<Game.Inventory.InventorySystem>(), Ref(stock, "_inventory"));
            Assert.AreSame(Load<OriginCatalogSO>("Data/Origins/OriginCatalog.asset"), Ref(stock, "_pickedOriginBelongings"));
            Assert.AreEqual("WorldFact_Belongings_CrateFilled", Ref(stock, "_doneFact").name);

            var gone = crate.transform.parent.GetComponent<FactRemovedObject>();
            Assert.AreEqual("WorldFact_Origin_Wretch", Ref(gone, "_fact").name);
            Assert.AreSame(crate.gameObject, Ref(gone, "_target"));
        }

        [Test]
        public void Voss_GivesHisExcuse_AndTheTopicClosesOnceTheyAreFound()
        {
            var memory = Load<NPCMemoryEntrySO>("Data/NPCs/Warden/Memories/Mem_Warden_Belongings.asset");
            CollectionAssert.Contains(memory.unlockConditions.Select(f => f.name), "WorldFact_Origin_HadBelongings");
            CollectionAssert.AreEquivalent(new[] { "DialogueFact_Warden_Belongings", "WorldFact_Belongings_Found" },
                memory.invalidationConditions.Select(f => f.name));
            var first = Load<TextDialogueNode>("Data/NPCs/Warden/Dialogues/Belongings/Text_Warden_Belongings.asset");
            Object excuse = Ref(first, "nextNode");
            Assert.AreEqual("Text_Warden_Belongings_Excuse", excuse.name);
            Assert.AreEqual("Text_Warden_Belongings_2", Ref(excuse, "nextNode").name);
        }

        [Test]
        public void NoTextOfTheRoadOrTheQuest_SaysTheBelongingsWentAhead()
        {
            string[] folders = { "Hartmann", "Viktor", "Lorenz", "Theo", "Warden" };
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueNode", folders.Select(f => "Assets/_Game/Data/NPCs/" + f).ToArray()))
            {
                var node = AssetDatabase.LoadAssetAtPath<DialogueNode>(AssetDatabase.GUIDToAssetPath(guid));
                StringAssert.DoesNotContain("baggage cart", node.text, node.name);
            }
            var quest = Load<QuestSO>("Data/Quests/StolenBelongings/Quest_StolenBelongings.asset");
            foreach (string text in new[] { quest.title, quest.description, quest.startPart.entry, quest.notes.Single().entry })
            {
                StringAssert.DoesNotContain("ahead", text);
                StringAssert.DoesNotContain("baggage cart", text);
            }
        }

        [Test]
        public void Viktor_ReactsToHisBeer_WhenItIsAlreadyGone()
        {
            var thanks = Load<NPCMemoryEntrySO>("Data/NPCs/Viktor/Memories/Mem_Viktor_Thanks.asset");
            var gone = Load<NPCMemoryEntrySO>("Data/NPCs/Viktor/Memories/Mem_Viktor_BeerGone.asset");
            CollectionAssert.Contains(thanks.invalidationConditions.Select(f => f.name), "NpcLacksItemFact_Viktor_Beer", "he can't hand over what he lost");
            CollectionAssert.AreEquivalent(new[] { "WorldFact_Pass_Won", "NpcLacksItemFact_Viktor_Beer" }, gone.unlockConditions.Select(f => f.name));
            CollectionAssert.AreEquivalent(new[] { "DialogueFact_Viktor_Beer", "DialogueFact_Viktor_BeerGone" }, gone.invalidationConditions.Select(f => f.name));
            var lacks = Load<NpcLacksItemFact>("Data/Facts/NpcLacksItemFact_Viktor_Beer.asset");
            Assert.AreEqual("NPC_Viktor", lacks.Npc.name);
            Assert.AreEqual("Item_Beer", lacks.Item.name);
        }

        [Test]
        public void Containers_AreNamedForWhatTheyAre_NotForWhoOwnsThem()
        {
            foreach (ContainerInteractable container in InScene<ContainerInteractable>())
            {
                string tag = container.NameTag;
                Assert.IsFalse(tag.Contains("'s ") || tag.Contains("’s ") || tag.Contains("Company"), $"{container.name}: \"{tag}\"");
            }
        }

        [Test]
        public void NoStrayGoods_AtTheRootOfTheRebuiltSites()
        {
            foreach (Transform t in InScene<Transform>())
                if (t.name == "GangCorner" || t.name == "WretchesShelves")
                    Assert.IsNull(t.Find("Goods"), $"{t.name}/Goods: left over from an older build, its props float");
        }
    }
}

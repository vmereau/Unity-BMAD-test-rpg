using Game.AI;
using Game.Combat;
using Game.Inventory;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The data the combat hit effects rely on (spec-combat-hit-effects): archetype damage types, blood and bite overrides
    /// on the prefabs (variant overrides are easy to lose), the effect set's six prefabs and the raise channel on every
    /// attacker prefab.
    /// </summary>
    public class HitEffectAssetsTests
    {
        private const string ARCHETYPES = "Assets/_Game/Data/Items/Weapons/Archetypes/";
        private const string SPIDER = "Assets/_Game/Prefabs/Entities/Monsters/Monster_DarknessSpider Variant.prefab";
        private const string NPC = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
        private const string PLAYER = "Assets/_Game/Prefabs/Player/Player.prefab";
        private const string SET = "Assets/_Game/Data/VFX/HitEffectSet.asset";

        [TestCase("Archetype_OneHandedSword", DamageType.Slash)]
        [TestCase("Archetype_OneHandedAxe", DamageType.Slash)]
        [TestCase("Archetype_TwoHanded", DamageType.Slash)]
        [TestCase("Archetype_Bow", DamageType.Pierce)]
        public void Archetype_DamageType(string asset, DamageType expected)
        {
            var archetype = AssetDatabase.LoadAssetAtPath<WeaponArchetypeSO>($"{ARCHETYPES}{asset}.asset");
            Assert.IsNotNull(archetype, asset);
            Assert.AreEqual(expected, archetype.damageType);
        }

        [Test]
        public void Spider_BleedsIchor_BitesPierce()
        {
            GameObject spider = Load(SPIDER);
            Assert.AreEqual("Blood_SpiderIchor", spider.GetComponent<EntityHealth>().Blood?.name);
            bool foundBite = false;
            foreach (WeaponHitbox hitbox in spider.GetComponentsInChildren<WeaponHitbox>(true))
            {
                if (!hitbox.name.Contains("Bite")) continue;
                foundBite = true;
                Assert.AreEqual(DamageType.Pierce, hitbox.DamageType, hitbox.name);
            }
            Assert.IsTrue(foundBite, "no Bite hitbox on the spider");
        }

        [Test]
        public void Humans_BleedRed()
        {
            Assert.AreEqual("Blood_Human", Load(NPC).GetComponent<EntityHealth>().Blood?.name);
            Assert.AreEqual("Blood_Human", Load(PLAYER).GetComponent<PlayerHealth>().Blood?.name);
        }

        [TestCase(SPIDER)]
        [TestCase(NPC)]
        public void EntityAttackers_RaiseHitEffects(string path)
        {
            AssertChannel(Load(path).GetComponent<EntityMeleeAttacker>());
        }

        [Test]
        public void Player_RaisesHitEffects()
        {
            AssertChannel(Load(PLAYER).GetComponent<PlayerCombat>());
        }

        [TestCase(HitEffectKind.BluntFlesh)]
        [TestCase(HitEffectKind.SlashFlesh)]
        [TestCase(HitEffectKind.PierceFlesh)]
        [TestCase(HitEffectKind.Sparks)]
        [TestCase(HitEffectKind.PerfectSparks)]
        [TestCase(HitEffectKind.Thud)]
        public void Set_HasPrefab(HitEffectKind kind)
        {
            var set = AssetDatabase.LoadAssetAtPath<HitEffectSetSO>(SET);
            Assert.IsNotNull(set);
            Assert.IsNotNull(set.PrefabFor(kind), kind.ToString());
        }

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            return prefab;
        }

        private static void AssertChannel(Component component)
        {
            Assert.IsNotNull(component);
            SerializedProperty channel = new SerializedObject(component).FindProperty("_onHitEffectRequested");
            Assert.IsNotNull(channel, "field _onHitEffectRequested");
            Assert.IsNotNull(channel.objectReferenceValue, $"{component.name}.{component.GetType().Name} has no OnHitEffectRequested");
        }
    }
}

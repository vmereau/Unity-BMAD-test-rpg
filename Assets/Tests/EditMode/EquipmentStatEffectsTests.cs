using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for Story 7.3: Equipped Item Stat Effects.
    /// Tests PlayerStats split storage, EquipmentSystem bonus recompute, and PlayerHealth defense reduction.
    /// </summary>
    public class EquipmentStatEffectsTests
    {
        private readonly List<Object> _cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _cleanup)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _cleanup.Clear();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private T CreateSO<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(so);
            return so;
        }

        private ProgressionConfigSO CreateProgConfig(int baseStr = 5, int baseDex = 5,
            int baseEnd = 5, int baseInt = 5)
        {
            var cfg = CreateSO<ProgressionConfigSO>();
            cfg.baseStrength     = baseStr;
            cfg.baseDexterity    = baseDex;
            cfg.baseEndurance    = baseEnd;
            cfg.baseIntelligence = baseInt;
            return cfg;
        }

        /// <summary>
        /// Creates a PlayerStats, sets fields, then re-invokes Awake via reflection.
        /// Necessary because AddComponent fires Awake immediately (EditMode behaviour),
        /// so we must reinvoke after wiring to get base fields initialized.
        /// </summary>
        private PlayerStats CreatePlayerStats(ProgressionConfigSO config = null,
            GameEventSO_Void onStatsChanged = null)
        {
            config ??= CreateProgConfig();
            var go = new GameObject("PlayerStats_Test");
            _cleanup.Add(go);
            var ps = go.AddComponent<PlayerStats>(); // Awake fires immediately with null config
            SetPrivate(ps, "_config", config);
            if (onStatsChanged != null)
                SetPrivate(ps, "_onStatsChanged", onStatsChanged);
            ps.enabled = true; // Awake disabled it due to null config
            InvokePrivate(ps, "Awake"); // re-run with config wired
            return ps;
        }

        private CombatConfigSO CreateCombatConfig(float baseHealth = 100f)
        {
            var cfg = CreateSO<CombatConfigSO>();
            cfg.baseHealth = baseHealth;
            return cfg;
        }

        private PlayerHealth CreatePlayerHealth(CombatConfigSO config = null, PlayerStats stats = null)
        {
            config ??= CreateCombatConfig();
            var go = new GameObject("PlayerHealth_Test");
            _cleanup.Add(go);
            var ph = go.AddComponent<PlayerHealth>(); // Awake fires immediately with null config
            SetPrivate(ph, "_config", config);
            if (stats != null)
                SetPrivate(ph, "_playerStats", stats);
            ph.enabled = true;
            InvokePrivate(ph, "Awake"); // re-run with config wired to set CurrentHealth
            return ph;
        }

        private (EquipmentSystem equipment, InventorySystem inventory) CreateEquipmentSystem(
            PlayerStats stats = null)
        {
            var go = new GameObject("Equipment_Test");
            _cleanup.Add(go);
            var inv = go.AddComponent<InventorySystem>();
            var eq  = go.AddComponent<EquipmentSystem>();
            // Set fields after Awake (which disabled eq due to null _inventorySystem)
            SetPrivate(eq, "_inventorySystem", inv);
            if (stats != null)
                SetPrivate(eq, "_playerStats", stats);
            return (eq, inv);
        }

        private WeaponSO CreateWeapon(int strBonus = 0, float damageBonus = 0f)
        {
            var w = CreateSO<SwordSO>();
            w.strengthBonus = strBonus;
            w.damageBonus   = damageBonus;
            return w;
        }

        private ArmorSO CreateArmor(EquipmentSlot slot, int defBonus = 0, int endBonus = 0)
        {
            var a = CreateSO<ArmorSO>();
            a.slot          = slot;
            a.defense       = DamageDefense.Uniform(defBonus);
            a.enduranceBonus = endBonus;
            return a;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance)
                ?.Invoke(target, null);
        }

        // ── Tests ─────────────────────────────────────────────────────────────

        [Test]
        public void ApplyEquipmentBonuses_UpdatesEffectiveStrength()
        {
            var ps = CreatePlayerStats(CreateProgConfig(baseStr: 5));

            ps.ApplyEquipmentBonuses(str: 2, dex: 0, end: 0, intl: 0, def: default);

            Assert.AreEqual(5 + 2, ps.Strength, "Effective Strength should be base + equipment bonus");
        }

        [Test]
        public void ApplyEquipmentBonuses_UpdatesDefense()
        {
            var ps = CreatePlayerStats();

            ps.ApplyEquipmentBonuses(str: 0, dex: 0, end: 0, intl: 0, def: DamageDefense.Uniform(5));

            Assert.AreEqual(DamageDefense.Uniform(5), ps.Defense, "Defense should equal the equipment bonus");
            Assert.AreEqual(5, ps.GetStat(StatType.Defense), "StatType.Defense reads the lowest value");
        }

        [Test]
        public void UpgradeStat_StillIncreasesBaseOnly_EquipmentUnaffected()
        {
            var config = CreateProgConfig(baseStr: 5);
            var ps = CreatePlayerStats(config);
            ps.ApplyEquipmentBonuses(str: 2, dex: 0, end: 0, intl: 0, def: default);

            ps.UpgradeStat(StatType.Strength, 3);

            // base(5) + upgrade(3) + equip(2) = 10
            Assert.AreEqual(5 + 3 + 2, ps.Strength,
                "Strength should stack base upgrade and equipment bonus independently");
        }

        [Test]
        public void ApplyEquipmentBonuses_RaisesOnStatsChanged()
        {
            bool raised = false;
            var evt = CreateSO<GameEventSO_Void>();
            evt.AddListener(_ => raised = true);
            var ps = CreatePlayerStats(onStatsChanged: evt);

            ps.ApplyEquipmentBonuses(0, 0, 0, 0, default);

            Assert.IsTrue(raised, "_onStatsChanged should be raised by ApplyEquipmentBonuses");
        }

        [Test]
        public void TakeDamage_ReducedByDefense()
        {
            var ps = CreatePlayerStats();
            ps.ApplyEquipmentBonuses(str: 0, dex: 0, end: 0, intl: 0, def: DamageDefense.Uniform(4));
            var config = CreateCombatConfig(baseHealth: 100f);
            var ph = CreatePlayerHealth(config, ps);

            ph.TakeDamage(10f);

            Assert.AreEqual(100f - (10f - 4f), ph.CurrentHealth, 0.001f,
                "HP should be reduced by max(raw - defense, raw * floor)");
        }

        // spec-damage-type-defense: a hit is mitigated by the defence against its type.
        [TestCase(DamageType.Slash, 100f - 10f)]  // 20 - 10
        [TestCase(DamageType.Blunt, 100f - 18f)]  // 20 - 2
        [TestCase(DamageType.Pierce, 100f - 20f)] // 20 - 0
        public void TakeDamage_Typed_UsesDefenseForThatType(DamageType type, float expectedHealth)
        {
            var ps = CreatePlayerStats();
            ps.ApplyEquipmentBonuses(str: 0, dex: 0, end: 0, intl: 0, def: new DamageDefense(slash: 10, blunt: 2, pierce: 0));
            var ph = CreatePlayerHealth(CreateCombatConfig(baseHealth: 100f), ps);

            ph.TakeDamage(20f, null, type);

            Assert.AreEqual(expectedHealth, ph.CurrentHealth, 0.001f);
        }

        [Test]
        public void TakeDamage_Untyped_UsesLowestDefense()
        {
            var ps = CreatePlayerStats();
            ps.ApplyEquipmentBonuses(str: 0, dex: 0, end: 0, intl: 0, def: new DamageDefense(slash: 10, blunt: 6, pierce: 4));
            var ph = CreatePlayerHealth(CreateCombatConfig(baseHealth: 100f), ps);

            ph.TakeDamage(20f);

            Assert.AreEqual(100f - 16f, ph.CurrentHealth, 0.001f, "Unknown-type damage meets the weakest defence (pierce 4)");
        }

        [Test]
        public void RecomputeBonuses_SumsDefensePerType()
        {
            var ps = CreatePlayerStats();
            var (eq, inv) = CreateEquipmentSystem(ps);
            var helmet = CreateArmor(EquipmentSlot.Helmet);
            helmet.defense = new DamageDefense(slash: 3, blunt: 1, pierce: 0);
            var body = CreateArmor(EquipmentSlot.Armor);
            body.defense = new DamageDefense(slash: 5, blunt: 2, pierce: 7);
            inv.AddItem(helmet);
            inv.AddItem(body);

            eq.Equip(0);
            eq.Equip(0);

            Assert.AreEqual(new DamageDefense(slash: 8, blunt: 3, pierce: 7), ps.Defense);
            Assert.AreEqual(3, ps.GetStat(StatType.Defense), "StatType.Defense reads the lowest value");
        }

        [Test]
        public void TakeDamage_MinimumOneDamage()
        {
            var ps = CreatePlayerStats();
            ps.ApplyEquipmentBonuses(str: 0, dex: 0, end: 0, intl: 0, def: DamageDefense.Uniform(10));
            var config = CreateCombatConfig(baseHealth: 100f);
            var ph = CreatePlayerHealth(config, ps);

            ph.TakeDamage(3f); // defense(10) > raw(3) → max(-7, 0.3) → absolute minimum 1

            Assert.AreEqual(100f - 1f, ph.CurrentHealth, 0.001f,
                "Minimum 1 damage should always get through regardless of defense");
        }

        [Test]
        public void TakeDamage_NoPlayerStats_UsesZeroDefense()
        {
            var config = CreateCombatConfig(baseHealth: 100f);
            var ph = CreatePlayerHealth(config, stats: null); // no PlayerStats

            Assert.DoesNotThrow(() => ph.TakeDamage(10f));
            Assert.AreEqual(100f - 10f, ph.CurrentHealth, 0.001f,
                "Without PlayerStats, full damage should be applied");
        }

        [Test]
        public void RecomputeBonuses_SumsAllEquippedItems()
        {
            var config = CreateProgConfig(baseStr: 5);
            var ps = CreatePlayerStats(config);
            var (eq, inv) = CreateEquipmentSystem(ps);

            var sword  = CreateWeapon(strBonus: 2);
            var helmet = CreateArmor(EquipmentSlot.Helmet, defBonus: 3);
            inv.AddItem(sword);
            inv.AddItem(helmet);

            eq.Equip(0); // sword
            eq.Equip(0); // helmet (sword now gone from inv, helmet at index 0)

            Assert.AreEqual(5 + 2, ps.Strength, "Strength should include weapon strengthBonus");
            Assert.AreEqual(DamageDefense.Uniform(3), ps.Defense, "Defense should equal the armor's defense");
        }

        [Test]
        public void Unequip_RemovesBonusesFromPlayerStats()
        {
            var config = CreateProgConfig(baseStr: 5);
            var ps = CreatePlayerStats(config);
            var (eq, inv) = CreateEquipmentSystem(ps);

            var sword = CreateWeapon(strBonus: 2);
            inv.AddItem(sword);
            eq.Equip(0);
            Assert.AreEqual(5 + 2, ps.Strength, "Pre-condition: strength should include weapon bonus after equip");

            eq.Unequip(EquipmentSlot.Weapon);

            Assert.AreEqual(5, ps.Strength, "Strength should return to base after unequip");
        }
    }
}

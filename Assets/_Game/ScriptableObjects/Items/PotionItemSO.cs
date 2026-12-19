using System.Collections.Generic;
using Game.Core;
using Game.Player;
using Game.StatusEffects;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>What a <see cref="PotionItemSO"/> is shown as. Raw food is flagged <see cref="ItemSO.isIngredient"/> instead.</summary>
    // Serialized as int: only append new values, never reorder.
    public enum ConsumableKind
    {
        Potion = 0,
        Meal = 1,
        /// <summary>A drink taken as is (beer): drunk with the potion clip, shown as "Drink", never an NPC combat heal.</summary>
        Drink = 2
    }

    /// <summary>
    /// A consumable potion / food that restores player health when used from the inventory: instantly (potions), or
    /// over <see cref="DurationMinutes"/> game minutes through a <see cref="StatusEffectSO"/> on the player's
    /// <see cref="StatusEffectHost"/> (food). Without a host / clock (scene without Core) food heals instantly.
    /// A meal may also list permanent stat bonuses, granted only the first time it is eaten
    /// (claimed through <see cref="WorldStateManager.ClaimMealBonus"/>, so the claim is saved).
    /// Story 4.10: First concrete UsableItemSO subclass that affects player stats.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Potion Item", fileName = "Item_")]
    public class PotionItemSO : UsableItemSO
    {
        private const string TAG = "[Inventory]";

        [Tooltip("Meal = cooked food (never an ingredient). Raw food is flagged isIngredient and shown as Ingredient.")]
        [SerializeField] private ConsumableKind _kind = ConsumableKind.Potion;
        [SerializeField] private float _healAmount = 30f;
        [Tooltip("Eaten as is (apple, bread): accepted by dialogue choices asking for food (GiveItemCategory.ReadyFood). " +
                 "Leave off raw fish, mushrooms, herbs and cooked meals.")]
        [SerializeField] private bool _readyToEat;

        [Header("Heal over time (food)")]
        [Tooltip("Status effect that delivers the heal over time. Empty = instant heal (potions).")]
        [SerializeField] private StatusEffectSO _overTimeEffect;
        [Tooltip("Game minutes over which the heal is delivered (real length: TimeConfig.realMinutesPerGameDay / 24 per game hour). 0 = instant.")]
        [SerializeField, Min(0f)] private float _durationMinutes;

        [Header("First meal bonus")]
        [Tooltip("Permanent stat bonuses granted the first time this item is eaten.")]
        [SerializeField] private List<MealBonus> _permanentBonuses = new List<MealBonus>();
        [Tooltip("Raised with the bonus text (e.g. \"+5 Max HP\") when the first-meal bonus is granted (toast).")]
        [SerializeField] private GameEventSO_String _onMealBonusGained;

        // Runtime only: the missing-host warning is logged once per item.
        [System.NonSerialized] private bool _warnedNoHost;

        public ConsumableKind Kind => _kind;
        public float HealAmount => _healAmount;
        public bool IsReadyToEat => _readyToEat;

        /// <summary>True when the heal is delivered over time instead of instantly.</summary>
        public bool HealsOverTime => _overTimeEffect != null && _durationMinutes > 0f;
        public float DurationMinutes => _durationMinutes;
        public StatusEffectSO OverTimeEffect => _overTimeEffect;

        public IReadOnlyList<MealBonus> PermanentBonuses => _permanentBonuses;

        /// <summary>True when at least one bonus entry has a positive amount.</summary>
        public bool HasPermanentBonus
        {
            get
            {
                if (_permanentBonuses == null) return false;
                foreach (var bonus in _permanentBonuses)
                    if (bonus.amount > 0) return true;
                return false;
            }
        }

        /// <summary>
        /// Played with the drink clip (spec-potion-drink-animation): potions and drinks (beer, spec-item-beer). Meals and
        /// anything flagged <see cref="ItemSO.isIngredient"/> (raw food: apple, bread, trout, healing plant) stay instant.
        /// </summary>
        public bool IsDrunk => !isIngredient && (_kind == ConsumableKind.Potion || _kind == ConsumableKind.Drink);

        /// <summary>
        /// Food an NPC eats after a fight (spec-npc-post-fight-recovery): eaten, heals, and is either eaten as is
        /// (<see cref="IsReadyToEat"/>: apple, bread) or a cooked meal. Raw fish, onions and potions / drinks never are.
        /// </summary>
        public bool IsNpcRecoveryFood => !IsDrunk && _kind != ConsumableKind.Drink && _healAmount > 0f &&
                                         (_readyToEat || _kind == ConsumableKind.Meal);

        /// <summary>An NPC's combat heal (<c>EntityPotionDrinker</c>): real potions only, never a drink such as beer.</summary>
        public bool IsCombatHeal => _kind == ConsumableKind.Potion && !isIngredient && _healAmount > 0f;

        /// <summary>
        /// A potion used by a <see cref="IPotionDrinker"/> (the player) starts a drink: true = started (the caller consumes
        /// the item now), the heal lands at the sip through <see cref="ApplyHeal(GameObject)"/>. Anything else heals now.
        /// </summary>
        public override bool OnUse(GameObject user)
        {
            if (user == null) return false;
            if (IsDrunk && user.TryGetComponent(out IPotionDrinker drinker)) return drinker.TryBeginDrink(this);
            return ApplyHeal(user);
        }

        /// <summary>
        /// Heals an NPC (spec-potion-drink-animation): the full amount at once — NPCs have no <see cref="StatusEffectHost"/>,
        /// so a heal-over-time item is collapsed to an instant heal. No first-meal bonus. False when dead or invalid.
        /// </summary>
        public bool ApplyHeal(Game.AI.EntityHealth health)
        {
            if (health == null || health.IsDead || health.IsUnconscious) return false;
            if (!(_healAmount >= 0f))
            {
                GameLog.Warn(TAG, $"PotionItemSO.ApplyHeal: {name} has an invalid heal amount ({_healAmount})");
                return false;
            }
            health.Heal(_healAmount);
            return true;
        }

        /// <summary>Heals the player now (instant, or over time for food) and grants a first-meal bonus. Story 4.10 behavior.</summary>
        public bool ApplyHeal(GameObject user)
        {
            var health = user.GetComponent<PlayerHealth>();
            if (health == null)
            {
                GameLog.Warn(TAG, $"PotionItemSO.ApplyHeal: no PlayerHealth on {user.name}");
                return false;
            }

            if (health.IsDead)
                return false;
            if (!(_healAmount >= 0f))
            {
                GameLog.Warn(TAG, $"PotionItemSO.OnUse: {name} has an invalid heal amount ({_healAmount})");
                return false;
            }

            if (!TryHealOverTime(user))
                health.Heal(_healAmount);
            TryGrantPermanentBonus(user, health);
            return true;
        }

        // False = heal instantly instead (potion, or food without a host / clock — the host warns about the clock).
        private bool TryHealOverTime(GameObject user)
        {
            if (!HealsOverTime || !(_healAmount > 0f)) return false;
            if (!user.TryGetComponent(out StatusEffectHost host))
            {
                if (!_warnedNoHost) GameLog.Warn(TAG, $"PotionItemSO.OnUse: no StatusEffectHost on {user.name} — {name} heals instantly");
                _warnedNoHost = true;
                return false;
            }
            return host.Apply(_overTimeEffect, _healAmount, _durationMinutes * GameTime.SECONDS_PER_MINUTE);
        }

        private void TryGrantPermanentBonus(GameObject user, PlayerHealth health)
        {
            if (!HasPermanentBonus) return;
            var world = WorldStateManager.Instance;
            if (world == null)
            {
                GameLog.Warn(TAG, $"PotionItemSO.OnUse: no WorldStateManager (Core not loaded?) — {name} first-meal bonus skipped");
                return;
            }
            // No itemId → the claim can't be stored, so the bonus would be granted on every meal.
            if (string.IsNullOrEmpty(itemId))
            {
                GameLog.Warn(TAG, $"PotionItemSO.OnUse: {name} has no itemId — first-meal bonus skipped");
                return;
            }
            if (world.IsMealBonusClaimed(this)) return;

            // Check every target before applying anything: a claim without the bonus would lose it for good.
            if (health.MaxHealth <= 0f)
            {
                GameLog.Warn(TAG, $"PotionItemSO.OnUse: PlayerHealth on {user.name} has no config — {name} first-meal bonus not granted");
                return;
            }
            var stats = user.GetComponent<PlayerStats>();
            if (stats == null && NeedsPlayerStats())
            {
                GameLog.Warn(TAG, $"PotionItemSO.OnUse: no PlayerStats on {user.name} — {name} first-meal bonus not granted");
                return;
            }

            foreach (var bonus in _permanentBonuses)
            {
                if (bonus.amount <= 0) continue;
                if (bonus.stat == MealBonusStat.MaxHealth)
                    health.AddMaxHealthBonus(bonus.amount);
                else if (TryGetStatType(bonus.stat, out var statType))
                    stats.UpgradeStat(statType, bonus.amount);
                else
                    GameLog.Error(TAG, $"PotionItemSO.OnUse: {bonus.stat} has no PlayerStats mapping — bonus skipped");
            }

            world.ClaimMealBonus(this);
            string text = MealBonusText.Format(_permanentBonuses);
            _onMealBonusGained?.Raise(text);
            GameLog.Info(TAG, $"First meal of {name}: permanent {text}");
        }

        private bool NeedsPlayerStats()
        {
            foreach (var bonus in _permanentBonuses)
                if (bonus.amount > 0 && bonus.stat != MealBonusStat.MaxHealth) return true;
            return false;
        }

        // Every non-MaxHealth MealBonusStat must be listed — a new one needs its PlayerStats mapping here.
        private static bool TryGetStatType(MealBonusStat stat, out StatType statType)
        {
            switch (stat)
            {
                case MealBonusStat.Strength: statType = StatType.Strength; return true;
                case MealBonusStat.Dexterity: statType = StatType.Dexterity; return true;
                case MealBonusStat.Endurance: statType = StatType.Endurance; return true;
                case MealBonusStat.Intelligence: statType = StatType.Intelligence; return true;
                default: statType = default; return false;
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (_kind == ConsumableKind.Meal && isIngredient)
                GameLog.Warn(TAG, $"{name}: a Meal is flagged isIngredient — cooked meals shouldn't be cooking ingredients");
            if (_kind == ConsumableKind.Drink && isIngredient)
                GameLog.Warn(TAG, $"{name}: a Drink is flagged isIngredient — it shows as Ingredient and is eaten without the drink clip");
            if (_kind == ConsumableKind.Meal && _readyToEat)
                GameLog.Warn(TAG, $"{name}: a Meal is flagged readyToEat — it counts as a Meal, never as plain food");
            if ((_overTimeEffect != null) != (_durationMinutes > 0f))
                GameLog.Warn(TAG, $"{name}: heal over time needs both an effect and a duration — it heals instantly");
            if (_permanentBonuses == null) return;
            foreach (var bonus in _permanentBonuses)
                if (bonus.amount <= 0)
                    GameLog.Warn(TAG, $"{name}: first-meal bonus {bonus.stat} has amount {bonus.amount} — entry is ignored");
            if (HasPermanentBonus && _onMealBonusGained == null)
                GameLog.Warn(TAG, $"{name}: first-meal bonus has no _onMealBonusGained event — no toast will show");
        }
#endif
    }
}

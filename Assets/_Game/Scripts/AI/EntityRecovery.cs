using System.Collections.Generic;
using Game.Animations;
using Game.Combat;
using Game.Core;
using Game.Inventory;
using Game.NPC;
using Game.StatusEffects;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// An NPC's recovery after a fight (spec-npc-post-fight-recovery). <see cref="EntityBrain"/> calls <see cref="Begin"/>
    /// when it leaves combat alive and conscious, and when it gets up from a knockout; <see cref="Cancel"/> when a fight
    /// starts. A wounded NPC that is free (<see cref="EntityBrain.CanRecoverNow"/>) also starts on its own, checked every
    /// <see cref="CombatConfigSO.recoveryCheckInterval"/> (a load that restored a wound, a fleeing witness hit by the player).
    /// After <see cref="CombatConfigSO.recoveryDelay"/> it consumes one item at a time (<see cref="RecoveryRules"/>) until
    /// the heals it has queued cover the missing health: a potion NPC drinks potions the game gives it (its own stay for
    /// combat); any other NPC eats its own ready food, then food the game gives. Potions and food both play the drink clip
    /// (<c>IsDrinking</c>, <see cref="CombatConfigSO.drinkHealTime"/> / <see cref="CombatConfigSO.drinkDuration"/> — there is
    /// no eating clip). The item leaves the <see cref="InventorySystem"/> at the sip (a given one is added, then consumed):
    /// a clip cut before it (a fight, a hit, the NPC busy) heals nothing and takes nothing. A potion heals at the sip; food
    /// heals over its game-time duration on <see cref="GameClock"/> (instantly without a clock). Not saved.
    /// An NPC that runs a shop (<see cref="NPCEntity.RunsShop"/>) never eats its own food (its stock): given food only.
    /// <see cref="NPCEntity.RecoveryConditions"/> gate the whole recovery (Fabien: only once fed). After a search for an
    /// enemy, items wait <see cref="CombatConfigSO.recoveryAfterSearchDelay"/> (the hunter may find the player again).
    /// </summary>
    public class EntityRecovery : MonoBehaviour
    {
        private const string TAG = "[AI]";

        [SerializeField] private PersistentID _persistentID;
        [Tooltip("Plays the drink clip (IsDrinking) for potions and food. Auto-resolved on the same GO if null.")]
        [SerializeField] private AIAnimationDriver _animationDriver;

        private enum Phase { Idle, Waiting }

        // One food heal paying out over game time (the NPC side of a StatusEffectHost instance).
        private struct FoodHeal
        {
            public double AppliedAt;
            public double ExpiresAt;
            public double TickSeconds;
            public float Total;
            public float Paid;
        }

        // Missing-setup warnings: once per play session, not once per NPC.
        private static bool _warnedNoConfig;
        private static bool _warnedNoPotion;
        private static bool _warnedNoFood;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetWarnings() => _warnedNoConfig = _warnedNoPotion = _warnedNoFood = false;

        private readonly List<FoodHeal> _foodHeals = new List<FoodHeal>();
        private EntityHealth _health;
        private InventorySystem _inventory;
        private EntityBrain _brain;
        private DrinkTimeline _timeline;
        private PotionItemSO _item;
        private bool _itemIsFood;
        private bool _itemIsGiven;
        private Phase _phase;
        private float _nextStepTime;
        private float _nextSelfCheckTime;
        private float _holdUntil;
        private float _lastHealth;
        private int _itemsUsed;
        // The last recovery stopped short (item cap, nothing to give): no self-start until new damage or a new fight.
        private bool _exhausted;

        /// <summary>Waiting for the next item or consuming one.</summary>
        public bool IsRecovering => _phase != Phase.Idle || _timeline.IsActive;

        /// <summary>Food heal queued but not paid yet.</summary>
        public float PendingHeal
        {
            get
            {
                float pending = 0f;
                for (int i = 0; i < _foodHeals.Count; i++) pending += Mathf.Max(0f, _foodHeals[i].Total - _foodHeals[i].Paid);
                return pending;
            }
        }

        private NPCEntity Npc => _persistentID != null ? _persistentID.Entity as NPCEntity : null;

        private CombatStyleSO Style => _persistentID != null && _persistentID.Entity != null ? _persistentID.Entity.CombatStyle : null;

        private void Awake()
        {
            if (_persistentID == null) _persistentID = GetComponent<PersistentID>();
            if (_animationDriver == null) _animationDriver = GetComponent<AIAnimationDriver>();
            _health = GetComponent<EntityHealth>();
            _inventory = GetComponent<InventorySystem>();
            _brain = GetComponent<EntityBrain>();
        }

        private void OnEnable()
        {
            if (_health == null) return;
            _lastHealth = _health.CurrentHealth;
            _health.KnockedOut += HandleKnockedOut;
            _health.HealthChanged += HandleHealthChanged;
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.KnockedOut -= HandleKnockedOut;
                _health.HealthChanged -= HandleHealthChanged;
            }
            Cancel("disabled");
            _foodHeals.Clear();
        }

        /// <summary>
        /// Starts (or restarts) the recovery: the first item comes after the delay. Ignored when dead, down, not set up
        /// (no inventory / no <see cref="CombatConfigSO"/>), or with nothing missing once queued food pays out.
        /// A clip already playing finishes first.
        /// </summary>
        public void Begin(string reason)
        {
            if (_health == null || _inventory == null || _health.IsDead || _health.IsUnconscious) return;
            CombatConfigSO config = _health.CombatConfig;
            if (config == null)
            {
                if (!_warnedNoConfig) GameLog.Warn(TAG, $"{gameObject.name}: no CombatConfigSO on EntityHealth — NPCs never recover");
                _warnedNoConfig = true;
                return;
            }
            _exhausted = false;
            if (!ConditionsMet()) return; // this NPC does not heal itself yet (story)
            if (!_timeline.IsActive &&
                RecoveryRules.StillMissing(_health.CurrentHealth, _health.MaxHealth, PendingHeal) <= config.recoveryHealthMargin)
                return; // unhurt (a warning or a search that ended): nothing to do, nothing to log
            _phase = Phase.Waiting;
            _nextStepTime = Time.time + config.recoveryDelay;
            _itemsUsed = 0;
            GameLog.Info(TAG, $"{gameObject.name} recovery starts ({reason}) — HP {_health.CurrentHealth:F0}/{_health.MaxHealth:F0}");
        }

        /// <summary>
        /// Stops the sequence. A clip cut before its sip heals nothing and takes nothing (the item leaves the inventory at
        /// the sip). Food heals already queued keep paying. Idempotent.
        /// </summary>
        public void Cancel(string reason)
        {
            bool wasRecovering = IsRecovering;
            bool beforeSip = _timeline.Interrupt();
            _phase = Phase.Idle;
            if (_item != null)
                GameLog.Info(TAG, beforeSip
                    ? $"{gameObject.name} recovery cut ({reason}) before the sip — {_item.itemName} not used"
                    : $"{gameObject.name} recovery cut ({reason})");
            else if (wasRecovering)
                GameLog.Info(TAG, $"{gameObject.name} recovery cut ({reason})");
            EndItem();
        }

        /// <summary>
        /// A search for an enemy just ended: no item for <see cref="CombatConfigSO.recoveryAfterSearchDelay"/> — the
        /// player who broke off may be found again, and should find the hunter as worn as he left it.
        /// </summary>
        public void HoldAfterSearch()
        {
            CombatConfigSO config = _health != null ? _health.CombatConfig : null;
            if (config == null) return;
            _holdUntil = Mathf.Max(_holdUntil, Time.time + config.recoveryAfterSearchDelay);
        }

        private void HandleKnockedOut() => Cancel("knocked out");

        // A landed hit cuts the clip (like the combat drink) and lets a stalled recovery start again (new damage).
        private void HandleHealthChanged(float current, float max)
        {
            bool decreased = current < _lastHealth;
            _lastHealth = current;
            if (!decreased) return;
            _exhausted = false;
            if (_timeline.IsActive) Cancel("hit");
        }

        private void Update()
        {
            if (_health == null) return;
            if (_health.IsDead)
            {
                if (IsRecovering) Cancel("dead");
                _foodHeals.Clear();
                return;
            }
            if (_health.IsUnconscious) return; // food owed while down pays out on waking (it is time-based)
            TickFoodHeals();

            if (_timeline.IsActive)
            {
                // Dialogue, bed, a chase: the clip must not play over it. The item was not taken yet.
                if (_brain != null && !_brain.CanRecoverNow) { Cancel("busy"); return; }
                // Re-sent every frame: an NpcArmament controller swap resets every animator parameter.
                SetClip(true);
                DrinkTick tick = _timeline.Tick(Time.deltaTime);
                if (tick == DrinkTick.Sip) ApplyItem();
                else if (tick == DrinkTick.Done) EndItem();
                return;
            }

            if (_phase == Phase.Idle) { TrySelfStart(); return; }
            if (Time.time < _nextStepTime || Time.time < _holdUntil) return;
            if (_brain != null && !_brain.CanRecoverNow) return; // in combat, hunting, asleep, busy or talking: wait
            NextItem();
        }

        // A wound no fight end or wake-up reported (restored by a load, a fleeing witness hit): start when free.
        private void TrySelfStart()
        {
            if (_exhausted || Time.time < _nextSelfCheckTime || Time.time < _holdUntil || _inventory == null) return;
            CombatConfigSO config = _health.CombatConfig;
            if (config == null) return;
            _nextSelfCheckTime = Time.time + config.recoveryCheckInterval;
            if (_brain != null && !_brain.CanRecoverNow) return;
            if (!ConditionsMet()) return;
            if (RecoveryRules.StillMissing(_health.CurrentHealth, _health.MaxHealth, PendingHeal) <= config.recoveryHealthMargin) return;
            Begin("wounded");
        }

        private void NextItem()
        {
            CombatConfigSO config = _health.CombatConfig;
            if (config == null) { _phase = Phase.Idle; return; }

            bool potionNpc = RecoveryRules.IsPotionNpc(Style != null ? Style.drinkHealthThreshold : 0f);
            NPCEntity npc = Npc;
            bool trader = npc != null && npc.RunsShop; // its inventory is its trade stock: never eaten
            PotionItemSO carried = potionNpc || trader ? null : FindCarriedFood();
            PotionItemSO givenPotion = config.recoveryPotion != null && config.recoveryPotion.IsCombatHeal ? config.recoveryPotion : null;
            PotionItemSO givenFood = config.recoveryFood != null && config.recoveryFood.IsNpcRecoveryFood ? config.recoveryFood : null;
            float missing = RecoveryRules.StillMissing(_health.CurrentHealth, _health.MaxHealth, PendingHeal);

            RecoveryStep step = RecoveryRules.Next(missing, config.recoveryHealthMargin, potionNpc, carried != null,
                givenPotion != null, givenFood != null, _itemsUsed, config.recoveryMaxItems);

            switch (step)
            {
                case RecoveryStep.DrinkGivenPotion: StartItem(givenPotion, given: true, food: false, config); break;
                case RecoveryStep.EatCarriedFood:   StartItem(carried, given: false, food: true, config); break;
                case RecoveryStep.EatGivenFood:     StartItem(givenFood, given: true, food: true, config); break;
                default:
                    _phase = Phase.Idle;
                    _exhausted = missing > config.recoveryHealthMargin;
                    if (_exhausted && _itemsUsed < config.recoveryMaxItems) WarnMissingGift(potionNpc);
                    GameLog.Info(TAG, $"{gameObject.name} recovery done — HP {_health.CurrentHealth:F0}/{_health.MaxHealth:F0}, " +
                                      $"{PendingHeal:F0} still to come");
                    break;
            }
        }

        private void StartItem(PotionItemSO item, bool given, bool food, CombatConfigSO config)
        {
            _item = item;
            _itemIsFood = food;
            _itemIsGiven = given;
            _timeline.Begin(config.drinkHealTime, config.drinkDuration);
            SetClip(true);
            GameLog.Info(TAG, $"{gameObject.name} {(food ? "eats" : "drinks")} {(given ? "a given " : "")}{item.itemName} " +
                              $"(HP {_health.CurrentHealth:F0}/{_health.MaxHealth:F0})");
        }

        // The sip: the item leaves the inventory (a given one goes in first, so the inventory ends unchanged), then a
        // potion heals now and food starts paying over its duration (at once without a running clock).
        private void ApplyItem()
        {
            if (_item == null) return;
            if (!TakeItem())
            {
                _phase = Phase.Idle;
                return; // the clip ends normally; nothing was taken, nothing heals
            }
            _itemsUsed++;
            GameClock clock = GameClock.Active;
            if (_itemIsFood && _item.HealsOverTime && clock != null && clock.Rate > 0d)
            {
                double now = clock.Now;
                _foodHeals.Add(new FoodHeal
                {
                    AppliedAt = now,
                    ExpiresAt = now + _item.DurationMinutes * GameTime.SECONDS_PER_MINUTE,
                    TickSeconds = _item.OverTimeEffect.tickIntervalSeconds,
                    Total = _item.HealAmount,
                    Paid = 0f
                });
            }
            else
            {
                _item.ApplyHeal(_health);
            }
        }

        private bool TakeItem()
        {
            if (_itemIsGiven && !_inventory.AddItem(_item))
            {
                GameLog.Warn(TAG, $"{gameObject.name}: inventory refused the given {_item.itemName} — recovery ends");
                return false;
            }
            if (_inventory.TryConsume(_item)) return true;
            // A carried item gone since the clip started (looted, sold): this recovery stops; the next one re-plans.
            GameLog.Info(TAG, $"{gameObject.name}: {_item.itemName} no longer carried — recovery ends");
            return false;
        }

        private void EndItem()
        {
            if (_item != null) SetClip(false);
            _item = null;
            _nextStepTime = Time.time; // the next item follows the clip at once
        }

        // Pays every queued food heal its due share; one Heal per frame. A sleep / wait skip pays out at once.
        private void TickFoodHeals()
        {
            if (_foodHeals.Count == 0) return;
            GameClock clock = GameClock.Active;
            if (clock == null) return;
            double now = clock.Now;
            float due = 0f;
            for (int i = _foodHeals.Count - 1; i >= 0; i--)
            {
                FoodHeal heal = _foodHeals[i];
                float paidBy = StatusEffectMath.PaidBy(heal.AppliedAt, heal.ExpiresAt, heal.Total, heal.TickSeconds, now);
                if (paidBy > heal.Paid)
                {
                    due += paidBy - heal.Paid;
                    heal.Paid = paidBy;
                }
                if (now >= heal.ExpiresAt) _foodHeals.RemoveAt(i);
                else _foodHeals[i] = heal;
            }
            if (due > 0f) _health.Heal(due);
        }

        // Food reuses the potion drink clip (a hand to the mouth): no eating clip exists.
        private void SetClip(bool on)
        {
            if (_animationDriver != null) _animationDriver.SetDrinking(on);
        }

        // NPCEntity.RecoveryConditions: any fact true, or none listed.
        private bool ConditionsMet()
        {
            NPCEntity npc = Npc;
            IReadOnlyList<Fact> conditions = npc != null ? npc.RecoveryConditions : null;
            if (conditions == null || conditions.Count == 0) return true;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return false;
            for (int i = 0; i < conditions.Count; i++)
                if (conditions[i] != null && wsm.GetFact(conditions[i])) return true;
            return false;
        }

        private PotionItemSO FindCarriedFood()
        {
            var items = _inventory.Items;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Item is PotionItemSO food && food.IsNpcRecoveryFood) return food;
            return null;
        }

        private void WarnMissingGift(bool potionNpc)
        {
            if (potionNpc && !_warnedNoPotion)
            {
                _warnedNoPotion = true;
                GameLog.Warn(TAG, $"{gameObject.name}: CombatConfigSO.recoveryPotion missing or not a combat potion — potion NPCs stay hurt");
            }
            else if (!potionNpc && !_warnedNoFood)
            {
                _warnedNoFood = true;
                GameLog.Warn(TAG, $"{gameObject.name}: CombatConfigSO.recoveryFood missing or not NPC food — NPCs stay hurt once their own food runs out");
            }
        }
    }
}

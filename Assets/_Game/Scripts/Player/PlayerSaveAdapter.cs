using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.Progression;
using Game.StatusEffects;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Captures / restores every piece of player state for the save system. Lives on the Player prefab root.
    /// Restore writes state through each system's Restore* API — never through gameplay paths (AddItem,
    /// LearnSkill, GiveExperience, Equip) that would grant LP / XP / rewards or re-stack items.
    /// Unassigned references fall back to a component on this GameObject.
    /// </summary>
    public class PlayerSaveAdapter : MonoBehaviour
    {
        private const string TAG = "[Save]";
        private const int ACTION_BAR_SLOTS = 6;

        [SerializeField] private PlayerStats _stats;
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private StaminaSystem _stamina;
        [SerializeField] private XPSystem _xp;
        [SerializeField] private LevelSystem _level;
        [SerializeField] private LearningPointSystem _learningPoints;
        [SerializeField] private PlayerSkills _skills;
        [SerializeField] private InventorySystem _inventory;
        [SerializeField] private EquipmentSystem _equipment;
        [SerializeField] private ActionBarSystem _actionBar;
        [SerializeField] private GoldSystem _gold;
        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _playerController;
        // Lives on a child of the Player rig — falls back to GetComponentInChildren.
        [SerializeField] private EquipmentVisuals _equipmentVisuals;
        [SerializeField] private StatusEffectHost _statusEffects;
        [SerializeField] private PlayerStance _stance;
        [Tooltip("Optional: while seated the save records the seat's approach point, and a load stands the player up.")]
        [SerializeField] private PlayerSeating _seating;
        [SerializeField] private PlayerClimbing _climbing;
        [Tooltip("Optional: a load under a low roof leaves the player crouched.")]
        [SerializeField] private PlayerCrouchBody _crouchBody;

        [Header("New game")]
        [Tooltip("Worn from the start of every new game, whatever the origin (spec-company-worker-clothes): equipped " +
                 "through the save path, never added to the inventory. Never applied on a load.")]
        [SerializeField] private List<EquipableItemSO> _newGameEquipment = new List<EquipableItemSO>();

        private void Awake()
        {
            Fallback(ref _stats);
            Fallback(ref _health);
            Fallback(ref _stamina);
            Fallback(ref _xp);
            Fallback(ref _level);
            Fallback(ref _learningPoints);
            Fallback(ref _skills);
            Fallback(ref _inventory);
            Fallback(ref _equipment);
            Fallback(ref _actionBar);
            Fallback(ref _gold);
            Fallback(ref _stateManager);
            Fallback(ref _characterController);
            Fallback(ref _playerController);
            Fallback(ref _statusEffects);
            Fallback(ref _stance);
            Fallback(ref _seating);
            Fallback(ref _climbing);
            Fallback(ref _crouchBody);
            if (_equipmentVisuals == null) _equipmentVisuals = GetComponentInChildren<EquipmentVisuals>(true);
            if (_equipmentVisuals == null) GameLog.Warn(TAG, "PlayerSaveAdapter: EquipmentVisuals not found — weapon may stay drawn after a load");
        }

        private void Fallback<T>(ref T field) where T : Component
        {
            if (field == null) field = GetComponent<T>();
            if (field == null) GameLog.Warn(TAG, $"PlayerSaveAdapter: {typeof(T).Name} not found — it will not be saved / restored");
        }

        public PlayerSaveData Capture()
        {
            // Seated (not saved): saved standing at the seat's approach point.
            Vector3 position = transform.position;
            Quaternion rotation = transform.rotation;
            if (_seating != null && _seating.TryGetStandPose(out Vector3 standPosition, out Quaternion standRotation))
            {
                position = standPosition;
                rotation = standRotation;
            }
            // On a ladder (not saved): saved standing at its nearest end.
            if (_climbing != null && _climbing.TryGetStandPose(out standPosition, out standRotation))
            {
                position = standPosition;
                rotation = standRotation;
            }
            var d = new PlayerSaveData
            {
                position = SVector3.From(position),
                rotation = SQuaternion.From(rotation)
            };

            if (_health != null)
            {
                d.health = _health.CurrentHealth;
                d.bonusMaxHealth = _health.BonusMaxHealth;
            }
            if (_stats != null)
            {
                d.baseStrength = _stats.GetBaseStat(StatType.Strength);
                d.baseDexterity = _stats.GetBaseStat(StatType.Dexterity);
                d.baseEndurance = _stats.GetBaseStat(StatType.Endurance);
                d.baseIntelligence = _stats.GetBaseStat(StatType.Intelligence);
            }
            if (_xp != null)
            {
                d.xp = _xp.CurrentXP;
                d.totalKills = _xp.TotalKills;
            }
            if (_level != null) d.level = _level.CurrentLevel;
            if (_learningPoints != null) d.learningPoints = _learningPoints.CurrentLP;
            if (_skills != null) d.skills = _skills.GetLearnedSkillIds();
            if (_inventory != null)
            {
                d.inventory = ItemStackConverter.ToSave(_inventory.Items);
                d.newItems = _inventory.CaptureNewItemIds();
            }
            if (_equipment != null) d.equipped = EquipmentSaveConverter.ToSave(_equipment.Equipped);
            if (_actionBar != null)
            {
                for (int i = 0; i < ACTION_BAR_SLOTS; i++)
                {
                    var slot = _actionBar.GetSlot(i);
                    if (slot == null || slot.Value.Item == null || string.IsNullOrEmpty(slot.Value.Item.itemId)) continue;
                    d.actionBar.Add(new ActionBarSlotSaveData
                    {
                        slotIndex = i,
                        inventoryIndex = slot.Value.InventoryIndex,
                        itemId = slot.Value.Item.itemId
                    });
                }
            }
            if (_gold != null) d.gold = _gold.Gold;
            if (_statusEffects != null) d.statusEffects = _statusEffects.Capture();
            return d;
        }

        /// <summary>Saved "new" item ids → items. Null (older save) → none; unknown ids skipped with a warning.</summary>
        public static List<ItemSO> ResolveNewItems(List<string> ids, ItemCatalogSO catalog)
        {
            var result = new List<ItemSO>();
            if (ids == null || catalog == null) return result;
            foreach (var id in ids)
            {
                var item = catalog.FindById(id);
                if (item == null) GameLog.Warn(TAG, $"Unknown new itemId '{id}' in save — skipped");
                else result.Add(item);
            }
            return result;
        }

        /// <summary>
        /// Order matters: stats before stamina (max depends on Endurance), XP before level (progress bar),
        /// inventory before action bar (slots re-validate against it), health last so the revive happens
        /// once everything else is in place.
        /// </summary>
        public void Restore(PlayerSaveData d, ItemCatalogSO catalog)
        {
            if (d == null)
            {
                GameLog.Error(TAG, "PlayerSaveAdapter.Restore: no player data");
                return;
            }

            _stats?.RestoreBaseStats(d.baseStrength, d.baseDexterity, d.baseEndurance, d.baseIntelligence);
            _skills?.RestoreSkills(d.skills);
            _xp?.RestoreState(d.xp, d.totalKills);
            _level?.RestoreLevel(d.level);
            _learningPoints?.RestoreLP(d.learningPoints);
            _inventory?.RestoreSlots(ItemStackConverter.FromSave(d.inventory, catalog));
            _inventory?.RestoreNewItems(ResolveNewItems(d.newItems, catalog));
            _equipment?.RestoreEquipped(EquipmentSaveConverter.FromSave(d.equipped, catalog));
            _actionBar?.RestoreSlots(ResolveActionBar(d.actionBar, catalog));
            _gold?.RestoreGold(d.gold);
            // Max-health bonus first so the restored health isn't clamped to the base max.
            _health?.RestoreMaxHealthBonus(d.bonusMaxHealth);
            _health?.RestoreHealth(d.health);
            // After the revive: effects resume from the (already restored) clock without re-applying item side effects.
            _statusEffects?.Restore(d.statusEffects);
            _stamina?.RefillToMax();
            _stateManager?.SetDead(false);
            // Stance isn't saved — every load starts at full stance, out of any stagger / knockdown.
            _stance?.ResetStance();
            // Sneak isn't saved — every load starts standing, but where the roof is too low (Teleport).
            _stateManager?.SetSneaking(false);
            // Neither is a seat: off it, the teleport below places the body.
            _seating?.StandUp(false);
            if (_climbing != null) _climbing.LetGo(false);
            // The drawn / sheathed stance isn't saved — every load starts sheathed. A sheathe in flight still has the
            // weapon in hand (IsInCombat already false), so it is forced too.
            if (_stateManager != null && (_stateManager.IsInCombat || _stateManager.IsSwitchingWeapon))
            {
                _stateManager.EndWeaponSwitch();
                _stateManager.SetInCombat(false);
                _equipmentVisuals?.SetCombatState(false);
            }
            Teleport(d.position.To(), d.rotation.To());
        }

        /// <summary>
        /// New-game boot only (called by SaveSystem before the new-game snapshot): stat bonuses, skill and origin facts.
        /// No LP, XP or skill-learned event. Belongings are never granted: the Company has them (<c>FactStock</c> fills their crate).
        /// </summary>
        public void ApplyOrigin(OriginSO origin, WorldFact hadBelongingsFact)
        {
            if (origin == null)
            {
                GameLog.Warn(TAG, "ApplyOrigin: no origin — nothing applied");
                return;
            }

            if (_stats != null)
                foreach (var bonus in origin.statBonuses) _stats.AddBaseStat(bonus.stat, bonus.points);
            // Endurance raises the max: start full, like a Restart (Restore refills too).
            if (_stamina != null) _stamina.RefillToMax();
            if (origin.skill != null && _skills != null) _skills.GrantSkillSilently(origin.skill);

            var wsm = WorldStateManager.Instance;
            if (wsm == null)
                GameLog.Warn(TAG, "ApplyOrigin: no WorldStateManager — origin facts not set");
            else
            {
                if (origin.originFact != null) wsm.SetWorldEvent(origin.originFact, true);
                else GameLog.Warn(TAG, $"Origin '{origin.originId}' has no origin fact");
                if (origin.hasBelongings)
                {
                    if (hadBelongingsFact != null) wsm.SetWorldEvent(hadBelongingsFact, true);
                    else GameLog.Warn(TAG, "ApplyOrigin: HadBelongings fact not assigned");
                }
            }
            GameLog.Info(TAG, $"Origin applied: {origin.displayName}");
        }

        /// <summary>
        /// New-game boot only (called by SaveSystem before the new-game snapshot, so Restart keeps it): puts
        /// <c>_newGameEquipment</c> on through <see cref="EquipmentSystem.RestoreEquipped"/> — no inventory add, no toast,
        /// no "new" mark; visuals and stat bonuses refresh. Null, unwearable or slot-taken entries are skipped with a warning.
        /// Returns the number of items worn.
        /// </summary>
        public int ApplyNewGameEquipment()
        {
            if (_newGameEquipment == null || _newGameEquipment.Count == 0)
            {
                GameLog.Warn(TAG, "ApplyNewGameEquipment: no new-game equipment assigned — the game starts bare");
                return 0;
            }
            if (_equipment == null)
            {
                GameLog.Warn(TAG, "ApplyNewGameEquipment: no EquipmentSystem — the starting clothes are not worn");
                return 0;
            }
            var equipped = new Dictionary<EquipmentSlot, ItemSO>();
            foreach (var pair in _equipment.Equipped) equipped[pair.Key] = pair.Value;
            int worn = 0;
            foreach (var item in _newGameEquipment)
            {
                if (item == null)
                {
                    GameLog.Warn(TAG, "ApplyNewGameEquipment: empty new-game equipment entry — skipped");
                    continue;
                }
                if (!EquipmentRules.TryGetTargetSlot(item, equipped, out EquipmentSlot slot))
                {
                    GameLog.Warn(TAG, $"ApplyNewGameEquipment: {item.itemName} cannot be worn — skipped");
                    continue;
                }
                // RestoreEquipped does not hand a replaced item back to the inventory: never overwrite one.
                if (equipped.TryGetValue(slot, out var current) && current != null)
                {
                    GameLog.Warn(TAG, $"ApplyNewGameEquipment: {slot} already holds {current.itemName} — {item.itemName} skipped");
                    continue;
                }
                // Nor push out the other hand's item (a two-hander next to a shield): it would land in the inventory.
                if (EquipmentRules.TryGetConflictingSlot(item, equipped, out EquipmentSlot conflict))
                {
                    GameLog.Warn(TAG, $"ApplyNewGameEquipment: {item.itemName} conflicts with {conflict} — skipped");
                    continue;
                }
                equipped[slot] = item;
                worn++;
            }
            if (worn > 0) _equipment.RestoreEquipped(equipped);
            return worn;
        }

        private static List<(int slot, int invIndex, ItemSO item)> ResolveActionBar(List<ActionBarSlotSaveData> saved, ItemCatalogSO catalog)
        {
            var result = new List<(int slot, int invIndex, ItemSO item)>();
            if (saved == null || catalog == null) return result;
            foreach (var s in saved)
            {
                if (s == null) continue;
                var item = catalog.FindById(s.itemId);
                if (item == null)
                {
                    GameLog.Warn(TAG, $"Unknown itemId '{s.itemId}' on action bar slot {s.slotIndex + 1} — skipped");
                    continue;
                }
                result.Add((s.slotIndex, s.inventoryIndex, item));
            }
            return result;
        }

        // CharacterController overrides transform writes while enabled — disable around the move.
        private void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = _characterController != null && _characterController.enabled;
            if (wasEnabled) _characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (_crouchBody != null) _crouchBody.FitToPlace(); // before the capsule is back: a standing one would be pushed out of a low passage
            if (wasEnabled) _characterController.enabled = true;
            _playerController?.ResetVerticalVelocity();
        }
    }
}

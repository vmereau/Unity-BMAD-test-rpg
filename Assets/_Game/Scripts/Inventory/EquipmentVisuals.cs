using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Inventory
{
    public class EquipmentVisuals : MonoBehaviour
    {
        private const string TAG = "[Inventory]";

        [SerializeField] private EquipmentSystem _equipmentSystem;
        [SerializeField] private GameEventSO_Void _onEquipmentChanged;
        [SerializeField] private Transform _weaponSocket;
        [SerializeField] private Transform _leftWeaponSocket;
        [SerializeField] private Transform _undrawnWeaponSocket;
        [SerializeField] private Transform _backWeaponSocket;
        [SerializeField] private Transform _helmetSocket;
        [Tooltip("Naked body below the neck — hidden while a skinned armor is worn. The Head SMR is separate and always visible.")]
        [SerializeField] private SkinnedMeshRenderer _bodyRenderer;
        [Tooltip("Skeleton root (mixamorig:Hips) that armor visuals are bound to by bone name.")]
        [SerializeField] private Transform _skeletonRoot;
        [SerializeField] private Animator _animator;
        [SerializeField] private RuntimeAnimatorController _defaultAnimatorController;
        // Story 7.9: raised at the end of Refresh() so listeners see a valid ActiveWeaponGO
        [SerializeField] private GameEventSO_Void _onVisualsRefreshed;

        private GameObject _weaponVisual;
        private Transform _weaponDrawn; // the weapon visual's Drawn child (null without one)
        private float _carryWeight; // drawnPose (0) → carryPose (1) on _weaponDrawn
        private WeaponArchetypeSO _currentArchetype;
        private AnimatorOverrideController _currentWeaponOverride; // equipped weapon's override, applied unless forced default
        private bool _forceDefaultController; // NPC fists with a weapon equipped (ForceDefaultController)
        private bool _backSocketWarned; // warn once per equipped weapon, not on every sheathe
        private bool _leftSocketWarned; // warn once per equipped weapon, not on every draw
        private GameObject _shieldVisual;
        private ShieldSO _shieldVisualItem; // shield the current _shieldVisual was built for — skip rebuilds on unrelated refreshes
        private bool _shieldHeld; // set by PlaceShield only once the shield is parented to the offhand socket
        private bool _shieldOnForearm; // the held shield is on the forearm bone, not in the hand socket
        private bool _shieldSocketWarned; // warn once per equipped shield when a shield socket is missing
        private bool _shieldForearmWarned; // same, for a rig without the forearm bone
        private GameObject _torchVisual;
        private TorchSO _torchVisualItem; // torch the current _torchVisual was built for — skip rebuilds on unrelated refreshes
        private TorchLight _torchLight; // flame + light under the torch visual's Drawn child (null on a placeholder)
        private bool _torchHeld; // set by PlaceTorch once the torch is parented to the left hand
        private bool _torchDoused; // swimming: the held torch stays in hand, unlit (SetTorchDoused)
        private bool _torchSocketWarned; // warn once per equipped torch when a socket is missing
        [Tooltip("Soft shadows from the held torch's light. Off on NPCs (spec-npc-night-torch: several guards carry one at night).")]
        [SerializeField] private bool _torchShadows = true;
        private GameObject _helmetVisual;
        private GameObject _armorVisual;
        private ItemSO _armorVisualItem; // armor the current _armorVisual was built for — skip rebuilds on unrelated refreshes
        private Dictionary<string, Transform> _skeleton;
        private readonly List<string> _missingBones = new List<string>();
        private bool _isInCombat = false;
        private bool _handsFree;

        /// <summary>The currently instantiated armor visual, or null. Polled by NpcSkinTone to tone a newly built armor.</summary>
        public GameObject ArmorVisual => _armorVisual;

        /// <summary>The currently instantiated weapon visual GO. Exposed for PlayerCombat (story 7-9) to locate WeaponHitbox.</summary>
        public GameObject ActiveWeaponGO => _weaponVisual;

        /// <summary>Archetype of the equipped weapon (null when unarmed or no archetype).</summary>
        public WeaponArchetypeSO CurrentArchetype => _currentArchetype;
        /// <summary>True once the weapon visual sits in the hand (set by SetCombatState, i.e. at the draw's WeaponSwap).</summary>
        public bool IsDrawn => _isInCombat;
        /// <summary>Drawn and really in the hand: false while the hands are needed for a ladder (<see cref="SetHandsFree"/>).</summary>
        public bool WeaponInHand => _isInCombat && !_handsFree;
        /// <summary>True while the default controller is forced over the weapon's override (NPC fists with a weapon equipped).</summary>
        public bool IsForcingDefaultController => _forceDefaultController;
        /// <summary>Hand socket the drawn weapon uses for the current archetype (no warning side effect).</summary>
        public Transform DrawnSocket => ResolveDrawnSocket(_currentArchetype, _weaponSocket, _leftWeaponSocket);
        /// <summary>Controller currently on the animator (null without one) — lets NPC callers detect a swap.</summary>
        public RuntimeAnimatorController AppliedController => _animator != null ? _animator.runtimeAnimatorController : null;
        /// <summary>
        /// A shield is held in the offhand (spec-shield-offhand-blocking): a shield equipped and a weapon visual drawn. Fists,
        /// sheathed or no weapon leave it on the back. Blocking (player and NPC) requires this.
        /// </summary>
        public bool ShieldInHand => _shieldHeld && _shieldVisual != null;

        /// <summary>
        /// Pure rule behind <see cref="ShieldInHand"/>: the shield goes to the hand only with a drawn weapon visual that leaves
        /// the offhand free (EquipmentRules already keeps a bow / two-hander and a shield apart — checked again here).
        /// </summary>
        public static bool ShouldHoldShield(bool hasShield, bool isDrawn, bool hasWeaponVisual, WeaponSO weapon) =>
            hasShield && isDrawn && hasWeaponVisual && weapon is not { OccupiesOffhand: true };

        /// <summary>The instantiated shield visual (null without a shield).</summary>
        public GameObject ShieldVisual => _shieldVisual;

        /// <summary>Left-hand socket (mirror of the right one), or null when unassigned.</summary>
        public Transform LeftHandSocket => _leftWeaponSocket;
        /// <summary>The right-hand weapon socket (a routine activity's tool hangs there, spec-npc-activities-seats).</summary>
        public Transform RightHandSocket => _weaponSocket;

        /// <summary>
        /// Left-arm pose the Offhand item asks for (<see cref="EquipableItemSO.offhandArmPose"/>), None without one. Read
        /// every frame by <c>HandPoseDriver</c> for the <c>LeftArm</c> layer (spec-sword-shield-take-combo). A torch asks
        /// only while it is in the hand: stowed (two-hander / bow drawn, hidden) it leaves the clips' arm. A shield asks only on
        /// the forearm: the pose is fitted for that mount, and would turn a shield in the hand socket.
        /// </summary>
        public OffhandArmPose OffhandArmPose =>
            _equipmentSystem != null && _equipmentSystem.GetEquipped(EquipmentSlot.Offhand) is EquipableItemSO item
                ? ResolveOffhandArmPose(item.offhandArmPose, item is TorchSO, TorchInHand, item is ShieldSO, ShieldInHand && _shieldOnForearm)
                : OffhandArmPose.None;

        /// <summary>
        /// Pure rule behind <see cref="OffhandArmPose"/> (tested): a torch's or a shield's pose counts only while it is in the
        /// hand (a shield on the back leaves the clips' arm).
        /// </summary>
        public static OffhandArmPose ResolveOffhandArmPose(OffhandArmPose itemPose, bool isTorch, bool torchHeld,
            bool isShield = false, bool shieldHeld = false) =>
            (isTorch && !torchHeld) || (isShield && !shieldHeld) ? OffhandArmPose.None : itemPose;

        /// <summary>A torch is in the left hand (spec-torch-offhand-item) — lit unless doused (swimming).</summary>
        public bool TorchInHand => _torchHeld && _torchVisual != null;

        /// <summary>The held torch is burning: in hand and not doused.</summary>
        public bool TorchLit => IsTorchLit(TorchInHand, _torchDoused);

        /// <summary>
        /// Pure rule (tested): an equipped torch is held in the left hand except while a weapon that needs both hands (two-hander,
        /// bow) or the left hand itself is drawn — then it is stowed (hidden). Fists, a drawn right-hand one-hander and any
        /// sheathed weapon keep it in hand.
        /// </summary>
        public static bool ShouldHoldTorch(bool hasTorch, bool isDrawn, WeaponSO weapon) =>
            hasTorch && !(isDrawn && (weapon is { OccupiesOffhand: true }
                                      || weapon?.archetype != null && weapon.archetype.drawnHand == WeaponHand.Left));

        /// <summary>Pure rule (tested): the torch burns while held and not doused.</summary>
        public static bool IsTorchLit(bool held, bool doused) => held && !doused;

        /// <summary>The instantiated torch visual (null without a torch).</summary>
        public GameObject TorchVisual => _torchVisual;

        private void Awake()
        {
            if (_equipmentSystem == null)
            {
                GameLog.Error(TAG, "EquipmentVisuals: _equipmentSystem is not assigned");
                enabled = false;
                return;
            }

            if (_bodyRenderer == null)
                GameLog.Warn(TAG, "EquipmentVisuals: _bodyRenderer is not assigned — armor will not hide the body");
            if (_skeletonRoot == null)
                GameLog.Warn(TAG, "EquipmentVisuals: _skeletonRoot is not assigned — skinned armor visuals will be skipped");

            if (_animator == null)
                GameLog.Warn(TAG, "EquipmentVisuals: _animator not assigned — animator override will be skipped");
            if (_defaultAnimatorController == null)
                GameLog.Warn(TAG, "EquipmentVisuals: _defaultAnimatorController not assigned — override restore will set controller to null");
        }

        private void OnEnable()
        {
            _onEquipmentChanged?.AddListener(HandleEquipmentChanged);
            Refresh(); // Ensure visuals match equipment state on (re-)enable, not just on change events
        }

        private void OnDisable()
        {
            if (_onEquipmentChanged == null) return; // Guard: field may be unassigned in Inspector
            _onEquipmentChanged.RemoveListener(HandleEquipmentChanged);
        }

        private void HandleEquipmentChanged(bool _) => Refresh(true);

        /// <summary>
        /// Both hands needed (climbing a ladder): a drawn weapon shows in its sheath, the shield on the back, the torch not at
        /// all. The drawn state itself stays (<see cref="IsDrawn"/>), so everything is back in hand on false.
        /// </summary>
        public void SetHandsFree(bool handsFree)
        {
            if (_handsFree == handsFree) return;
            _handsFree = handsFree;
            SetCombatState(_isInCombat);
        }

        public void SetCombatState(bool isInCombat)
        {
            _isInCombat = isInCombat;
            bool inHand = WeaponInHand;
            PlaceShield(); // follows the weapon: in hand once drawn, on the back otherwise
            PlaceTorch(); // in hand unless a two-hander / bow is now drawn
            if (_weaponVisual == null) return;
            var targetSocket = inHand ? CurrentDrawnSocket() : CurrentSheathSocket();
            if (targetSocket == null)
            {
                GameLog.Warn(TAG, $"SetCombatState({isInCombat}): target socket is null — weapon visual not moved. Check socket assignments on EquipmentVisuals.");
                return;
            }
            _weaponVisual.transform.SetParent(targetSocket, worldPositionStays: false);
            _weaponVisual.transform.localPosition = Vector3.zero;
            _weaponVisual.transform.localRotation = Quaternion.identity;
            ApplyCombatVisibility(_weaponVisual, inHand);
            GameLog.Info(TAG, $"Weapon visual moved to {targetSocket.name}");
        }

        /// <summary>
        /// Rebuilds the weapon / helmet / armor visuals from the equipped items. <paramref name="applyAnimatorController"/>
        /// false keeps the current controller (NPC knocked out / dying: a swap resets every animator parameter and state,
        /// which would stand the body up) — call again with true once that is safe.
        /// </summary>
        public void Refresh(bool applyAnimatorController = true)
        {
            if (_equipmentSystem == null) return;
            RefreshWeapon(applyAnimatorController);
            RefreshShield(); // after the weapon: its hand and drawn state decide where the shield goes
            RefreshTorch(); // after the weapon too: a drawn two-hander / bow stows it
            RefreshHelmet();
            RefreshBody();
            _onVisualsRefreshed?.Raise(false);
        }

        /// <summary>
        /// Rebuilds only the offhand visuals (shield, torch) from the equipped items — no weapon visual, hitbox or controller
        /// change, so it is safe mid-clip (NPC night torch swap, spec-npc-night-torch).
        /// </summary>
        public void RefreshOffhand()
        {
            if (_equipmentSystem == null) return;
            RefreshShield();
            RefreshTorch();
            _onVisualsRefreshed?.Raise(false);
        }

        /// <summary>
        /// Fists while a weapon is equipped (NPC brawl asked with fists): forces the default controller instead of the
        /// weapon's override. Applied at once; the caller re-pushes the animator parameters it needs (IsInCombat).
        /// </summary>
        public void ForceDefaultController(bool force)
        {
            _forceDefaultController = force;
            ApplyAnimatorOverride(_currentWeaponOverride);
        }

        private void RefreshWeapon(bool applyAnimatorController)
        {
            var previousArchetype = _currentArchetype;
            float previousCarryWeight = _carryWeight;
            if (_weaponVisual != null)
                Destroy(_weaponVisual);
            _weaponVisual = null;
            _weaponDrawn = null;
            _carryWeight = 0f; // every path below starts from the aiming seat (placeholder, no weapon, new visual)
            _currentArchetype = null;
            _currentWeaponOverride = null;
            _backSocketWarned = false;
            _leftSocketWarned = false;
            if (applyAnimatorController) ApplyAnimatorOverride(null); // Restore default controller when weapon removed

            var weapon = _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as EquipableItemSO;
            if (weapon == null || _weaponSocket == null) return;

            _currentArchetype = (weapon as WeaponSO)?.archetype;
            var sheathSocket = WeaponInHand ? null : CurrentSheathSocket();
            var targetSocket = sheathSocket != null ? sheathSocket : CurrentDrawnSocket();
            if (weapon.equipVisualPrefab != null)
            {
                _weaponVisual = Instantiate(weapon.equipVisualPrefab, targetSocket);
                _weaponVisual.transform.localPosition = Vector3.zero;
                _weaponVisual.transform.localRotation = Quaternion.identity;
                ApplyArchetypePoses(_weaponVisual, _currentArchetype);
                _weaponDrawn = _weaponVisual.transform.Find("Drawn");
                if (_currentArchetype == previousArchetype) SetCarryWeight(previousCarryWeight); // rebuilt mid-idle: keep the seat
                ApplyCombatVisibility(_weaponVisual, WeaponInHand);
                GameLog.Info(TAG, $"Weapon visual attached (prefab: {weapon.equipVisualPrefab.name})");
            }
            else
            {
                _weaponVisual = CreatePlaceholder(PrimitiveType.Cube, targetSocket, new Vector3(0.07f, 0.07f, 0.5f), Color.yellow);
                GameLog.Info(TAG, "Weapon visual attached (placeholder)");
            }
            _currentWeaponOverride = (weapon as WeaponSO)?.ResolvedAnimatorOverride;
            if (applyAnimatorController) ApplyAnimatorOverride(_currentWeaponOverride);
        }

        private void RefreshShield()
        {
            var shield = _equipmentSystem.EquippedShield;
            if (_shieldVisual != null && shield != null && shield == _shieldVisualItem)
            {
                PlaceShield(); // same shield: only the weapon (hand, drawn state) may have changed
                return;
            }

            if (_shieldVisual != null)
                Destroy(_shieldVisual);
            _shieldVisual = null;
            _shieldVisualItem = null;
            _shieldHeld = false;
            _shieldSocketWarned = false;
            _shieldForearmWarned = false;

            if (shield == null) return;
            _shieldVisualItem = shield;

            if (shield.equipVisualPrefab != null)
            {
                _shieldVisual = Instantiate(shield.equipVisualPrefab, transform);
                var drawn = _shieldVisual.transform.Find("Drawn");
                var sheathed = _shieldVisual.transform.Find("Sheathed");
                if (sheathed != null) shield.backPose.ApplyTo(sheathed);
                if (drawn == null || sheathed == null)
                    GameLog.Warn(TAG, $"Shield '{shield.itemName}': visual lacks a Drawn / Sheathed child — poses partly skipped");
                GameLog.Info(TAG, $"Shield visual attached (prefab: {shield.equipVisualPrefab.name})");
            }
            else
            {
                _shieldVisual = CreatePlaceholder(PrimitiveType.Cylinder, transform, new Vector3(0.5f, 0.02f, 0.5f), Color.gray);
                GameLog.Info(TAG, "Shield visual attached (placeholder)");
            }
            PlaceShield();
        }

        // Shield on the arm opposite the drawn weapon while ShieldInHand (its category picks forearm or hand), else on the back
        // socket (hip fallback, one warning).
        private void PlaceShield()
        {
            _shieldHeld = false;
            _shieldOnForearm = false;
            if (_shieldVisual == null) return;
            bool held = ShouldHoldShield(true, WeaponInHand, _weaponVisual != null,
                _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as WeaponSO);
            Transform socket = held ? ResolveOffhandSocket(DrawnSocket, _weaponSocket, _leftWeaponSocket) : null;
            if (held && socket == null)
            {
                WarnShieldSocketOnce("the offhand socket is not assigned — the shield stays on the back (no block)");
                held = false;
            }
            if (!held)
            {
                if (_backWeaponSocket == null)
                    WarnShieldSocketOnce("_backWeaponSocket is not assigned — the shield sits on the hip socket");
                socket = _backWeaponSocket != null ? _backWeaponSocket : _undrawnWeaponSocket;
            }
            if (socket == null)
            {
                WarnShieldSocketOnce("no shield socket is assigned — shield visual not moved");
                return;
            }
            if (held)
            {
                Transform drawn = _shieldVisual.transform.Find("Drawn"); // posed here: the weapon, so the mount, can change
                Transform forearm = Forearm(_animator, left: socket != _weaponSocket);
                // A visual without a Drawn child (placeholder) can't take the forearm pose: it would sit on the elbow.
                ShieldMount mount = ResolveShieldMount(_shieldVisualItem, _currentArchetype, forearm != null && drawn != null);
                if (mount == ShieldMount.Forearm)
                    socket = forearm;
                else if (forearm == null && ResolveShieldMount(_shieldVisualItem, _currentArchetype, true) == ShieldMount.Forearm)
                    WarnForearmOnce();
                _shieldOnForearm = mount == ShieldMount.Forearm;
                if (drawn != null) _shieldVisualItem.HeldPoseOn(mount).ApplyTo(drawn);
            }
            _shieldHeld = held;
            _shieldVisual.transform.SetParent(socket, worldPositionStays: false);
            _shieldVisual.transform.localPosition = Vector3.zero;
            _shieldVisual.transform.localRotation = Quaternion.identity;
            ApplyCombatVisibility(_shieldVisual, held);
        }

        /// <summary>
        /// What a held shield is fixed to (spec-shield-grip-categories, tested). The forearm pose is solved for the side-on stance
        /// of the weapons with <c>fullBodyCombatLocomotion</c> (the rule <c>ShieldLowReady</c> follows too): over the axe's square
        /// stance the same mount turns the shield 57 degrees outward, so any other weapon keeps it in the hand socket.
        /// </summary>
        public static ShieldMount ResolveShieldMount(ShieldSO shield, WeaponArchetypeSO weapon, bool hasForearm) =>
            shield != null && shield.MountsOnForearm && hasForearm && weapon != null && weapon.fullBodyCombatLocomotion
                ? ShieldMount.Forearm : ShieldMount.Hand;

        /// <summary>The forearm bone of a humanoid Animator, else null.</summary>
        public static Transform Forearm(Animator animator, bool left) =>
            animator != null && animator.isHuman
                ? animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm)
                : null;

        private void WarnForearmOnce()
        {
            if (_shieldForearmWarned) return;
            _shieldForearmWarned = true;
            GameLog.Warn(TAG, $"EquipmentVisuals ({gameObject.name}): no humanoid forearm bone — the shield sits in the hand socket");
        }

        private void WarnShieldSocketOnce(string message)
        {
            if (_shieldSocketWarned) return;
            _shieldSocketWarned = true;
            GameLog.Warn(TAG, $"EquipmentVisuals ({gameObject.name}): {message}");
        }

        /// <summary>
        /// Swimming (or death) douses the torch (spec-torch-offhand-item): it stays in the hand, flame and light off, and burns
        /// again once the player leaves the water / revives. Called by <c>PlayerStateManager</c>.
        /// </summary>
        public void SetTorchDoused(bool doused)
        {
            if (_torchDoused == doused) return;
            _torchDoused = doused;
            ApplyTorchLit();
        }

        private void RefreshTorch()
        {
            var torch = _equipmentSystem.GetEquipped(EquipmentSlot.Offhand) as TorchSO;
            if (_torchVisual != null && torch != null && torch == _torchVisualItem)
            {
                PlaceTorch(); // same torch: only the weapon (drawn state, two hands) may have changed
                return;
            }

            if (_torchVisual != null)
                Destroy(_torchVisual);
            _torchVisual = null;
            _torchVisualItem = null;
            _torchLight = null;
            _torchHeld = false;
            _torchSocketWarned = false;

            if (torch == null) return;
            _torchVisualItem = torch;

            if (torch.equipVisualPrefab != null)
            {
                _torchVisual = Instantiate(torch.equipVisualPrefab, transform);
                var drawn = _torchVisual.transform.Find("Drawn");
                var sheathed = _torchVisual.transform.Find("Sheathed");
                if (drawn != null) torch.heldPose.ApplyTo(drawn);
                if (sheathed != null) torch.stowPose.ApplyTo(sheathed);
                if (drawn == null || sheathed == null)
                    GameLog.Warn(TAG, $"Torch '{torch.itemName}': visual lacks a Drawn / Sheathed child — poses partly skipped");
                _torchLight = _torchVisual.GetComponentInChildren<TorchLight>(true);
                if (_torchLight == null)
                    GameLog.Warn(TAG, $"Torch '{torch.itemName}': visual has no TorchLight — it gives no light");
                else if (!_torchShadows) _torchLight.SetCastShadows(false);
                GameLog.Info(TAG, $"Torch visual attached (prefab: {torch.equipVisualPrefab.name})");
            }
            else
            {
                _torchVisual = CreatePlaceholder(PrimitiveType.Cylinder, transform, new Vector3(0.04f, 0.25f, 0.04f), new Color(0.35f, 0.22f, 0.1f));
                GameLog.Info(TAG, "Torch visual attached (placeholder)");
            }
            PlaceTorch();
        }

        // Torch in the left hand while ShouldHoldTorch. Stowed (two-hander / bow drawn) it is hidden for now (user decision
        // 2026-11-25); it still follows the hip socket so the Sheathed child + TorchSO.stowPose can be shown again later.
        private void PlaceTorch()
        {
            _torchHeld = false;
            if (_torchVisual == null) return;
            bool held = !_handsFree && ShouldHoldTorch(true, _isInCombat, _equipmentSystem.GetEquipped(EquipmentSlot.Weapon) as WeaponSO);
            if (held && _leftWeaponSocket == null)
            {
                WarnTorchSocketOnce("_leftWeaponSocket is not assigned — the torch stays hidden");
                held = false;
            }
            Transform socket = held ? _leftWeaponSocket : _undrawnWeaponSocket;
            _torchHeld = held;
            _torchVisual.SetActive(held); // before the lit switch: particles only play on an active hierarchy
            if (socket != null)
            {
                _torchVisual.transform.SetParent(socket, worldPositionStays: false);
                _torchVisual.transform.localPosition = Vector3.zero;
                _torchVisual.transform.localRotation = Quaternion.identity;
            }
            ApplyCombatVisibility(_torchVisual, held);
            ApplyTorchLit();
        }

        private void ApplyTorchLit()
        {
            if (_torchLight != null) _torchLight.SetLit(TorchLit);
        }

        private void WarnTorchSocketOnce(string message)
        {
            if (_torchSocketWarned) return;
            _torchSocketWarned = true;
            GameLog.Warn(TAG, $"EquipmentVisuals ({gameObject.name}): {message}");
        }

        /// <summary>The hand socket not holding the weapon: right when the weapon is in the left socket, else left (null when unassigned).</summary>
        public static Transform ResolveOffhandSocket(Transform weaponSocket, Transform rightSocket, Transform leftSocket) =>
            weaponSocket != null && weaponSocket == leftSocket ? rightSocket : leftSocket;

        private void RefreshHelmet()
        {
            if (_helmetVisual != null)
                Destroy(_helmetVisual);
            _helmetVisual = null;

            var helmet = _equipmentSystem.GetEquipped(EquipmentSlot.Helmet) as EquipableItemSO;
            if (helmet == null || _helmetSocket == null) return;

            if (helmet.equipVisualPrefab != null)
            {
                _helmetVisual = Object.Instantiate(helmet.equipVisualPrefab, _helmetSocket);
                _helmetVisual.transform.localPosition = Vector3.zero;
                _helmetVisual.transform.localRotation = Quaternion.identity;
                GameLog.Info(TAG, $"Helmet visual attached (prefab: {helmet.equipVisualPrefab.name})");
            }
            else
            {
                _helmetVisual = CreatePlaceholder(PrimitiveType.Sphere, _helmetSocket, new Vector3(0.28f, 0.28f, 0.28f), Color.cyan);
                GameLog.Info(TAG, "Helmet visual attached (placeholder)");
            }
        }

        private void RefreshBody()
        {
            var armor = _equipmentSystem.GetEquipped(EquipmentSlot.Armor) as EquipableItemSO;
            if (_armorVisual != null && armor != null && armor == _armorVisualItem) return; // same armor, still bound

            if (_armorVisual != null)
                Destroy(_armorVisual);
            _armorVisual = null;
            _armorVisualItem = null;

            bool bodyCovered = false;
            if (armor != null)
            {
                if (armor.equipVisualPrefab == null)
                    GameLog.Info(TAG, $"Armor '{armor.itemName}' has no equipVisualPrefab — body stays visible");
                else
                    bodyCovered = TryAttachArmor(armor);
            }

            if (_bodyRenderer != null)
                _bodyRenderer.enabled = !bodyCovered;
        }

        /// <summary>Instantiates the armor's skinned visual next to the body and binds it to the player skeleton by bone name.</summary>
        private bool TryAttachArmor(EquipableItemSO armor)
        {
            if (_skeletonRoot == null) return false;

            var parent = _bodyRenderer != null ? _bodyRenderer.transform.parent : _skeletonRoot.parent;
            var visual = Instantiate(armor.equipVisualPrefab, parent);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            var part = visual.GetComponent<SkinnedBodyPart>();
            if (part == null || part.Renderer == null)
            {
                GameLog.Warn(TAG, $"Armor '{armor.itemName}': equipVisualPrefab has no SkinnedBodyPart with a renderer — body stays visible");
                DiscardVisual(visual);
                return false;
            }

            _skeleton ??= _bodyRenderer != null
                ? SkinnedMeshRebinder.IndexBones(_bodyRenderer.bones, _skeletonRoot)
                : SkinnedMeshRebinder.IndexSkeleton(_skeletonRoot);
            if (!SkinnedMeshRebinder.TryBind(part.Renderer, part.BoneNames, part.RootBoneName, _skeleton, _skeletonRoot, _missingBones))
            {
                GameLog.Warn(TAG, $"Armor '{armor.itemName}': cannot bind to the player skeleton ({string.Join(", ", _missingBones)}) — body stays visible");
                DiscardVisual(visual);
                return false;
            }

            if (_bodyRenderer != null)
            {
                // Render like the body it replaces (layer, outline rendering layer, shadows); bounds = body's grown by the baked armor bounds.
                visual.layer = _bodyRenderer.gameObject.layer;
                part.Renderer.renderingLayerMask = _bodyRenderer.renderingLayerMask;
                part.Renderer.shadowCastingMode = _bodyRenderer.shadowCastingMode;
                part.Renderer.receiveShadows = _bodyRenderer.receiveShadows;
                part.Renderer.updateWhenOffscreen = _bodyRenderer.updateWhenOffscreen;
                var bounds = _bodyRenderer.localBounds;
                bounds.Encapsulate(part.Renderer.localBounds);
                part.Renderer.localBounds = bounds;
            }
            _armorVisual = visual;
            _armorVisualItem = armor;
            GameLog.Info(TAG, $"Armor visual attached (prefab: {armor.equipVisualPrefab.name})");
            return true;
        }

        private static void DiscardVisual(GameObject visual)
        {
            visual.SetActive(false); // Destroy is deferred to end of frame — never render the unbound mesh
            Destroy(visual);
        }

        private void ApplyAnimatorOverride(AnimatorOverrideController overrideController)
        {
            if (_animator == null) return;
            RuntimeAnimatorController target = overrideController != null && !_forceDefaultController
                ? overrideController
                : _defaultAnimatorController;
            if (_animator.runtimeAnimatorController == target) return; // a same-controller assign would still reset params
            _animator.runtimeAnimatorController = target;
        }

        private Transform CurrentDrawnSocket()
        {
            if (!_leftSocketWarned && _currentArchetype != null && _currentArchetype.drawnHand == WeaponHand.Left && _leftWeaponSocket == null)
            {
                _leftSocketWarned = true;
                GameLog.Warn(TAG, $"Archetype '{_currentArchetype.name}' requests the Left hand socket but _leftWeaponSocket is not assigned — falling back to the right hand");
            }
            return ResolveDrawnSocket(_currentArchetype, _weaponSocket, _leftWeaponSocket);
        }

        /// <summary>Left hand socket when the archetype asks for it and it exists; right hand socket otherwise (incl. null archetype).</summary>
        public static Transform ResolveDrawnSocket(WeaponArchetypeSO archetype, Transform rightSocket, Transform leftSocket)
        {
            if (archetype != null && archetype.drawnHand == WeaponHand.Left && leftSocket != null)
                return leftSocket;
            return rightSocket;
        }

        private Transform CurrentSheathSocket()
        {
            if (!_backSocketWarned && _currentArchetype != null && _currentArchetype.sheathSocket == WeaponSheathSocket.Back && _backWeaponSocket == null)
            {
                _backSocketWarned = true;
                GameLog.Warn(TAG, $"Archetype '{_currentArchetype.name}' requests the Back sheath socket but _backWeaponSocket is not assigned — falling back to hip");
            }
            return ResolveSheathSocket(_currentArchetype, _undrawnWeaponSocket, _backWeaponSocket);
        }

        /// <summary>Back socket when the archetype asks for it and it exists; hip socket otherwise (incl. null archetype).</summary>
        public static Transform ResolveSheathSocket(WeaponArchetypeSO archetype, Transform hipSocket, Transform backSocket)
        {
            if (archetype != null && archetype.sheathSocket == WeaponSheathSocket.Back && backSocket != null)
                return backSocket;
            return hipSocket;
        }

        /// <summary>
        /// Bow seat in the hand (spec-bow-idle-compensated-bake): places the weapon's Drawn child between the archetype's
        /// <c>drawnPose</c> (0, aiming) and <c>carryPose</c> (1, idle). Driven every frame by <c>HandPoseDriver</c>; no-op
        /// for an archetype without a carry seat or a visual without a Drawn child.
        /// </summary>
        public void SetCarryWeight(float weight)
        {
            if (_weaponDrawn == null || !UsesCarrySeat(_currentArchetype)) return;
            weight = Mathf.Clamp01(weight);
            if (weight == _carryWeight) return;
            _carryWeight = weight;
            BlendPose(_currentArchetype.drawnPose, _currentArchetype.carryPose, _currentArchetype.carryPivot, weight,
                out var position, out var rotation);
            _weaponDrawn.SetLocalPositionAndRotation(position, rotation);
        }

        /// <summary>
        /// A carry seat applies to a rigid left-hand weapon (bow) only: a right-hand weapon's fingers never follow it and a
        /// two-hand grip re-aims the Drawn child itself (TwoHandGripConstraint).
        /// </summary>
        public static bool UsesCarrySeat(WeaponArchetypeSO archetype) =>
            archetype != null && archetype.hasCarryPose && archetype.drawnHand == WeaponHand.Left && !archetype.twoHandedGrip;

        /// <summary>
        /// Pure blend of two Drawn poses (tested): slerp on the rotation; the position keeps <paramref name="pivot"/> (a
        /// point in the Drawn child's space, e.g. the handle centre) on the straight line between where the two poses put
        /// it. Two poses that share the pivot point therefore turn about it: lerping the origin instead would swing the
        /// handle off the palm mid-blend (28 mm for the bow's 95° roll).
        /// </summary>
        public static void BlendPose(WeaponPose from, WeaponPose to, Vector3 pivot, float t, out Vector3 position, out Quaternion rotation)
        {
            t = Mathf.Clamp01(t);
            Quaternion fromRotation = Quaternion.Euler(from.localEulerAngles), toRotation = Quaternion.Euler(to.localEulerAngles);
            rotation = Quaternion.Slerp(fromRotation, toRotation, t);
            Vector3 pivotPoint = Vector3.Lerp(from.localPosition + fromRotation * pivot, to.localPosition + toRotation * pivot, t);
            position = pivotPoint - rotation * pivot;
        }

        /// <summary>
        /// Applies the archetype's Drawn / Sheathed poses to the matching children of a weapon visual.
        /// No-op when either argument is null (weapons without an archetype keep their prefab poses);
        /// missing children are skipped silently, consistent with ApplyCombatVisibility.
        /// </summary>
        public static void ApplyArchetypePoses(GameObject weaponVisual, WeaponArchetypeSO archetype)
        {
            if (weaponVisual == null || archetype == null) return;
            var drawn = weaponVisual.transform.Find("Drawn");
            var sheathed = weaponVisual.transform.Find("Sheathed");
            if (drawn != null) archetype.drawnPose.ApplyTo(drawn);
            if (sheathed != null) archetype.sheathedPose.ApplyTo(sheathed);
        }

        /// <summary>
        /// Shows the "Drawn" child and hides "Sheathed" (or vice versa) on weapon visual prefabs
        /// that use the Drawn/Sheathed child convention. No-ops silently if children are absent
        /// (e.g. placeholder cube, or weapons that haven't adopted the convention yet).
        /// </summary>
        private static void ApplyCombatVisibility(GameObject weaponVisual, bool isInCombat)
        {
            var drawn   = weaponVisual.transform.Find("Drawn");
            var sheathed = weaponVisual.transform.Find("Sheathed");
            if (drawn   != null) drawn.gameObject.SetActive(isInCombat);
            if (sheathed != null) sheathed.gameObject.SetActive(!isInCombat);
        }

        private static GameObject CreatePlaceholder(PrimitiveType type, Transform socket, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = $"Placeholder_{type}";
            go.transform.SetParent(socket, worldPositionStays: false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().material.color = color;
            return go;
        }
    }
}

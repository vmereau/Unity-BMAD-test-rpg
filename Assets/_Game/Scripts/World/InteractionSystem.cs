using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Inventory;
using Game.Player;
using Game.UI;

namespace Game.World
{
    public class InteractionSystem : MonoBehaviour
    {
        private const string TAG = "[Interaction]";

        [SerializeField] private InteractionConfigSO _config;
        [SerializeField] private Image _crosshairImage;
        [SerializeField] private Color _defaultColor = Color.white;
        [SerializeField] private Color _highlightColor = Color.yellow;

        [SerializeField] private LayerMask _raycastMask;
        [Tooltip("Layers that hide an interactable behind them (walls, floors, terrain).")]
        [SerializeField] private LayerMask _occlusionMask = 1; // Default
        [Tooltip("Reach is measured from the point of the screen-centre ray closest to this (the player's CameraTarget), " +
                 "not from the orbit camera. Null → measured from the camera.")]
        [SerializeField] private Transform _reachOrigin;

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_InteractionFocus _onFocusChanged;
        [Tooltip("Raised before an illegal interaction (owned object, owner alive) — NPC witnesses listen to it.")]
        [SerializeField] private GameEventSO_TheftCommitted _onTheftCommitted;

        private static readonly int OutlineColorId =
            Shader.PropertyToID(GameConstants.INTERACTION_OUTLINE_COLOR_PROPERTY);

        private Camera _mainCamera;
        private PlayerStateManager _playerState;
        private PlayerWalkUp _walkUp;

        // Dead, or staggered / knocked down (stance reaction): no focus, no interaction.
        private bool IsPlayerUnable => _playerState != null && (_playerState.IsDead || _playerState.IsIncapacitated || _playerState.IsScriptedHold
                                                                  || _playerState.IsExecuting || _playerState.IsSeated
                                                                  || _playerState.IsClimbing);
        private IInteractable _previousInteractable;
        private InputSystem_Actions _input;
        private float _scanTimer;
        private RaycastHit[] _sphereHitBuffer = new RaycastHit[16];

        private RaycastHit[] _nameTagHitBuffer = new RaycastHit[16];
        private readonly RaycastHit[] _doorProbeBuffer = new RaycastHit[16];
        private readonly HashSet<IInteractable> _nameTagSeen = new HashSet<IInteractable>();
        private readonly List<EntityUI> _activeUIs = new List<EntityUI>();
        private readonly HashSet<EntityUI> _uiToHide = new HashSet<EntityUI>();

        private InteractionHighlight _focusedHighlight;
        private string _focusedVerb = "";
        private string _focusedName = "";
        private uint _outlineBits;
        private Ownership _focusedOwnership;
        private bool _focusedIllegal;
        private string _focusedReason = "";

        // Occlusion probe stops this short of the hit point (target resting on a floor).
        private const float OCCLUSION_BACKOFF = 0.05f;

        public IInteractable CurrentInteractable { get; private set; }

        private void OnEnable()
        {
            _input = new InputSystem_Actions();
            _input.Player.Enable();
        }

        private void OnDisable()
        {
            // Before the _input guard: a focused target must lose its outline even if Awake disabled us.
            ClearFocus();

            if (_input == null) return;
            _input.Player.Disable();
            _input.Dispose();
            
            // Cleanup: Hide all active UIs
            foreach (var ui in _activeUIs)
            {
                if (ui != null) ui.Show(false);
            }
            _activeUIs.Clear();
        }

        private void Awake()
        {
            // Same Player rig; null-safe (no state manager → only the cursor gates interaction).
            _playerState = GetComponentInParent<PlayerStateManager>();
            _walkUp = GetComponentInParent<PlayerWalkUp>();
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                GameLog.Error(TAG, "Camera.main not found — InteractionSystem disabled");
                enabled = false;
                return;
            }

            if (_config == null)
            {
                GameLog.Error(TAG, "_config is null — InteractionSystem disabled");
                enabled = false;
                return;
            }

            if (_crosshairImage == null)
            {
                GameLog.Error(TAG, "_crosshairImage is null — InteractionSystem disabled");
                enabled = false;
                return;
            }

            if (_raycastMask == 0)
                GameLog.Warn(TAG, "_raycastMask is 0 (Nothing) — no interactables will be detected. Assign the Interactable layer in Inspector.");

            if (_occlusionMask == 0)
                GameLog.Warn(TAG, "_occlusionMask is 0 (Nothing) — interactables can be reached through walls");

            if (_reachOrigin == null)
                GameLog.Warn(TAG, "_reachOrigin is null — reach measured from the camera (floor items may be out of range)");

            if (_onFocusChanged == null)
                GameLog.Warn(TAG, "_onFocusChanged is null — outline still works but no prompt card will be shown");

            if (_onTheftCommitted == null)
                GameLog.Warn(TAG, "_onTheftCommitted is null — thefts go unnoticed by NPCs");

            _outlineBits = _config.outlineRenderingLayer.value;
            if (_outlineBits == 0)
                GameLog.Warn(TAG, "InteractionConfig.outlineRenderingLayer is Nothing — outline disabled");
        }

        private void Update()
        {
            // Menus show the world behind them (Slate & Bone screens): no name labels while the cursor is free. Every
            // frame, not throttled — the scan timer runs on scaled time, which pausing menus stop.
            bool cursorLocked = CursorManager.IsLocked;
            if (!cursorLocked) HideNameTags();

            _scanTimer += Time.deltaTime;
            if (_scanTimer < _config.scanInterval) return;
            _scanTimer = 0f;

            Ray ray = _mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Ray reachRay = ReachRay(ray);

            // 1. Interaction Scan (Center of Screen, reach measured from the player)
            int hitCount = Physics.SphereCastNonAlloc(reachRay, _config.scanRadius,
                                                      _sphereHitBuffer, _config.interactionRange,
                                                      _raycastMask);

            IInteractable best = null;
            float bestAngle = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                var candidate = _sphereHitBuffer[i].collider.GetComponentInParent<IInteractable>();
                if (candidate == null) continue;
                if (!candidate.CanInteract) continue; // in-combat NPCs (or dead) offer no prompt/interaction
                if (IsOccluded(reachRay.origin, _sphereHitBuffer[i], candidate)) continue;

                Vector3 toCollider = (_sphereHitBuffer[i].collider.bounds.center - reachRay.origin).normalized;
                float angle = Vector3.Angle(ray.direction, toCollider);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = candidate;
                }
            }

            // Menus / dialogue / containers open: no focus, so the outline and crosshair tint match the hidden card.
            if (!CursorManager.IsLocked || IsPlayerUnable) best = null;

            // Also fires when the same target's verb/name/legality changes (e.g. a door's lock prompt after
            // unlocking, or an owner dying while its object is focused).
            string verb = InteractionFocus.ResolveVerb(best);
            string targetName = InteractionFocus.ResolveName(best);
            // TryGetComponent only when the target changes.
            Ownership ownership = ReferenceEquals(best, _previousInteractable) ? _focusedOwnership : GetOwnership(best);
            // An NPC's Pickpocket verb is a theft too (spec-pickpocket-core): red prompt / outline, no Ownership.
            bool illegal = (ownership != null && ownership.IsIllegal) || (best != null && best.IsIllegalAction);
            // A disabled verb (spec-npc-interaction-prompt-unify) shows dimmed with its reason; E does nothing on it.
            string reason = InteractionFocus.ResolveDisabledReason(best);
            if (InteractionFocus.HasFocusChanged(_previousInteractable, _focusedVerb, _focusedName, _focusedIllegal,
                                                 _focusedReason, best, verb, targetName, illegal, reason))
                ApplyFocus(best, verb, targetName, illegal, reason, ownership);

            // 2. Name-range scan (Show World-Space UI) — none while a menu has the cursor (hidden above).
            if (!cursorLocked) return;
            _uiToHide.Clear();
            foreach (var ui in _activeUIs) _uiToHide.Add(ui);
            _activeUIs.Clear();
            _nameTagSeen.Clear();

            int nameHitCount = Physics.SphereCastNonAlloc(
                ray, _config.scanRadius,
                _nameTagHitBuffer, _config.nameRange,
                _raycastMask);

            for (int i = 0; i < nameHitCount; i++)
            {
                var candidate = _nameTagHitBuffer[i].collider.GetComponentInParent<IInteractable>();
                if (candidate == null) continue;
                if (IsOccluded(ray.origin, _nameTagHitBuffer[i], candidate)) continue;
                if (!_nameTagSeen.Add(candidate)) continue; // dedup

                var comp = (Component)candidate;
                var entityUI = comp.GetComponent<EntityUI>();
                if (entityUI == null) continue;

                // Name is static per entity; health updates itself via EntityHealth.HealthChanged
                // (EntityUI self-subscribes), so the bar stays live whether or not we are scanning it.
                entityUI.SetName(candidate.NameTag);

                // Show world-space UI
                entityUI.Show(true);
                _activeUIs.Add(entityUI);
                _uiToHide.Remove(entityUI);
            }

            // Hide UIs that are no longer in range
            foreach (var ui in _uiToHide)
            {
                if (ui != null) ui.Show(false);
            }
        }

        private void HideNameTags()
        {
            if (_activeUIs.Count == 0) return;
            foreach (var ui in _activeUIs)
                if (ui != null) ui.Show(false);
            _activeUIs.Clear();
        }

        private void LateUpdate()
        {
            if (!CursorManager.IsLocked || IsPlayerUnable) return;
            // The [E] that closed a dialogue this frame must not re-open it.
            if (_playerState != null && _playerState.DialogueEndedThisFrame) return;
            // Nor the [E] that stood him up from a seat use what he looks at.
            if (_playerState != null && _playerState.StoodUpThisFrame) return;
            // Re-check CanInteract: the scan is throttled by _config.scanInterval, so combat could have
            // started on the cached target since the last scan.
            // IsAlive: the target may have been destroyed (e.g. picked up) since the last scan.
            // Disabled verb (reason re-read at press time: the scan is throttled): E does nothing.
            if (InteractionFocus.IsAlive(CurrentInteractable) && CurrentInteractable.CanInteract
                && _input.Player.Interact.WasPressedThisFrame()
                && string.IsNullOrEmpty(InteractionFocus.ResolveDisabledReason(CurrentInteractable)))
            {
                // The press that stops the walk to it (or the push on a door) is no use of it, so no theft either.
                if (_walkUp != null && _walkUp.Ignores(CurrentInteractable as Object)) return;
                // Before Interact(): a picked-up item destroys itself. Legality re-evaluated at press time.
                if (_focusedOwnership != null && _focusedOwnership.IsIllegal)
                    RaiseTheft(_focusedOwnership);
                CurrentInteractable.Interact();
                // Force a rescan next frame so a destroyed target is dropped before another [E] press.
                _scanTimer = _config.scanInterval;
            }
        }

        /// <summary>
        /// True when a collider on <see cref="_occlusionMask"/>, or a closed door leaf, sits between the probe origin
        /// and the hit point. Probes toward hit.point, not along the centre ray: sphere-cast hits are offset by up to
        /// scanRadius. A nearest blocker that belongs to the candidate (e.g. its Default-layer model collider) means the
        /// candidate itself is in front, so it counts as visible.
        /// </summary>
        private bool IsOccluded(Vector3 origin, RaycastHit hit, IInteractable candidate)
        {
            // The scan started inside the candidate (distance 0, no hit point): only the door probe runs, toward its
            // bounds centre — an NPC's talk capsule can reach through a leaf the player stands against.
            if (hit.distance <= 0f)
                return IsOverlapBehindClosedDoor(origin, hit.collider, _raycastMask, candidate, _doorProbeBuffer);

            Vector3 toPoint = hit.point - origin;
            float length = InteractionFocus.OcclusionProbeLength(hit.distance, toPoint.magnitude, OCCLUSION_BACKOFF);
            if (length <= 0f) return false;
            if (Physics.Raycast(origin, toPoint, out RaycastHit blocker, length, _occlusionMask,
                                QueryTriggerInteraction.Ignore)
                && !ReferenceEquals(blocker.collider.GetComponentInParent<IInteractable>(), candidate))
                return true;
            // Door leaves are on the Interactable layer, outside _occlusionMask (spec-closed-door-blocks-focus).
            return IsBehindClosedDoor(origin, toPoint, length, _raycastMask, candidate, _doorProbeBuffer);
        }

        /// <summary>
        /// Door probe for a candidate the scan started inside: aimed at the collider's bounds centre (its closest point
        /// would lie on the player's side of a leaf it reaches through), stopped <see cref="OCCLUSION_BACKOFF"/> short.
        /// </summary>
        public static bool IsOverlapBehindClosedDoor(Vector3 origin, Collider target, LayerMask mask,
                                                     IInteractable candidate, RaycastHit[] buffer)
        {
            if (target == null) return false;
            Vector3 toCentre = target.bounds.center - origin;
            float length = toCentre.magnitude - OCCLUSION_BACKOFF;
            return length > 0f && IsBehindClosedDoor(origin, toCentre, length, mask, candidate, buffer);
        }

        /// <summary>
        /// True when the probe from <paramref name="origin"/> crosses a closed <see cref="DoorInteractable"/> leaf on
        /// <paramref name="mask"/> that is neither the candidate nor the door of the candidate's latch. Triggers ignored.
        /// </summary>
        public static bool IsBehindClosedDoor(Vector3 origin, Vector3 direction, float length, LayerMask mask,
                                              IInteractable candidate, RaycastHit[] buffer)
        {
            if (length <= 0f || buffer == null || buffer.Length == 0) return false;
            int count = Physics.RaycastNonAlloc(origin, direction, buffer, length, mask, QueryTriggerInteraction.Ignore);
            DoorInteractable latchDoor = candidate is DoorLatch latch ? latch.Door : null;
            for (int i = 0; i < count; i++)
            {
                var door = buffer[i].collider.GetComponentInParent<DoorInteractable>();
                if (door == null) continue;
                if (InteractionFocus.DoorBlocksCandidate(door.IsOpen, ReferenceEquals(door, candidate),
                                                         latchDoor != null && ReferenceEquals(door, latchDoor)))
                    return true;
            }
            return false;
        }

        // The screen-centre ray, advanced to the point closest to the player (reach is a player distance).
        private Ray ReachRay(Ray cameraRay)
        {
            if (_reachOrigin == null) return cameraRay;
            float skip = InteractionFocus.ReachStartDistance(cameraRay.origin, cameraRay.direction, _reachOrigin.position);
            return new Ray(cameraRay.GetPoint(skip), cameraRay.direction);
        }

        private static Ownership GetOwnership(IInteractable interactable)
        {
            if (interactable is Component component && component != null &&
                component.TryGetComponent(out Ownership ownership))
                return ownership;
            return null;
        }

        private void RaiseTheft(Ownership ownership)
        {
            int id = TheftIds.Next();
            string objectName = InteractionFocus.ResolveName(CurrentInteractable);
            if (string.IsNullOrEmpty(objectName)) objectName = ownership.gameObject.name; // doors have no name tag
            string ownerName = ownership.Owner != null ? ownership.Owner.name : "nobody";
            GameLog.Info(TAG, $"Theft #{id}: {ownership.Kind} '{objectName}' owned by {ownerName}");
            ItemSO stolenItem = null;
            int stolenCount = 0;
            if (ownership.TryGetComponent(out ItemPickup pickup)) { stolenItem = pickup.Item; stolenCount = 1; }
            else if (ownership.TryGetComponent(out Harvestable harvestable)) { stolenItem = harvestable.Item; stolenCount = harvestable.YieldCount; }
            _onTheftCommitted?.Raise(new TheftCommittedData
            {
                theftId = id,
                thief = _playerState != null ? _playerState.transform : transform.root,
                position = ownership.transform.position,
                owner = ownership.Owner,
                kind = ownership.Kind,
                objectName = objectName,
                item = stolenItem,
                itemCount = stolenCount,
                sourceInventory = ownership.Kind == TheftKind.Container &&
                                  ownership.TryGetComponent(out InventorySystem containerInventory)
                    ? containerInventory : null,
            });
        }

        private void ApplyFocus(IInteractable next, string verb, string targetName, bool illegal, string reason,
                                Ownership ownership)
        {
            if (_focusedHighlight != null) _focusedHighlight.SetHighlighted(false, _outlineBits);

            // GetComponent only when the target itself changes, not on a verb/name refresh.
            if (!ReferenceEquals(next, _previousInteractable))
            {
                _focusedHighlight = null;
                if (next is Component nextComponent && nextComponent != null)
                    nextComponent.TryGetComponent(out _focusedHighlight);
            }

            if (_focusedHighlight != null)
            {
                Shader.SetGlobalColor(OutlineColorId, InteractionFocus.ResolveOutlineColor(illegal,
                    _config.illegalOutlineColor, _focusedHighlight.HasColorOverride, _focusedHighlight.ColorOverride,
                    _config.outlineColor));
                _focusedHighlight.SetHighlighted(true, _outlineBits);
            }

            CurrentInteractable = next;
            _previousInteractable = next;
            _focusedVerb = verb;
            _focusedName = targetName;
            _focusedOwnership = ownership;
            _focusedIllegal = illegal;
            _focusedReason = reason;
            if (_crosshairImage != null)
                _crosshairImage.color = InteractionFocus.SelectCrosshairColor(next != null, _defaultColor, _highlightColor);

            _onFocusChanged?.Raise(new InteractionFocusData
            {
                target = next as Component,
                verb = verb,
                name = targetName,
                illegal = illegal,
                disabledReason = reason
            });
        }

        private void ClearFocus()
        {
            if (CurrentInteractable == null && _focusedHighlight == null) return;
            ApplyFocus(null, "", "", false, "", null);
        }

        private void OnDrawGizmos()
{
            Camera cam = _mainCamera != null ? _mainCamera : Camera.main;
            if (cam == null || _config == null) return;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool hit = CurrentInteractable != null;

            Gizmos.color = hit ? Color.green : Color.yellow;
            Ray reachRay = ReachRay(ray);
            Gizmos.DrawLine(reachRay.origin, reachRay.origin + reachRay.direction * _config.interactionRange);
            Gizmos.DrawWireSphere(reachRay.origin + reachRay.direction * _config.interactionRange,
                                  _config.scanRadius);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(ray.origin, ray.origin + ray.direction * _config.nameRange);
            Gizmos.DrawWireSphere(
                ray.origin + ray.direction * _config.nameRange,
                _config.scanRadius);
        }
    }
}

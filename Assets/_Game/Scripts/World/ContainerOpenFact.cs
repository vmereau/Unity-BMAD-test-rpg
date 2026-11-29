using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Sets a WorldFact the first time the player opens its container (past any lock gate). Never derived from the open
    /// request (also raised by failed lockpick attempts) or from a save restore: only <see cref="ContainerInteractable.Opened"/>.
    /// Optional <c>_requiredFact</c> (any Fact, computed allowed): an open while it is false is not recorded, so the next
    /// open after it turns true is the first that counts (e.g. a quest's Started fact).
    /// </summary>
    [RequireComponent(typeof(ContainerInteractable))]
    public class ContainerOpenFact : MonoBehaviour
    {
        private const string TAG = "[ContainerOpenFact]";

        [Tooltip("WorldFact set once, the first time the player opens this container.")]
        [SerializeField] private WorldFact _fact;

        [Tooltip("Optional. Opens only count while this fact is true (any Fact, e.g. a QuestFact Started). Null = no gate.")]
        [SerializeField] private Fact _requiredFact;

        private ContainerInteractable _container;

        // A slot that points at a deleted asset (Missing) blocks the gate, never loosens it.
        private bool RequiredMissing => !ReferenceEquals(_requiredFact, null) && _requiredFact == null;

        private void Awake()
        {
            _container = GetComponent<ContainerInteractable>();
            if (RequiredMissing)
                GameLog.Warn(TAG, $"{name}: required fact is Missing (deleted asset) — opens are never recorded");
            if (_fact != null && _container != null) return;
            GameLog.Error(TAG, $"{name}: needs a fact and a sibling ContainerInteractable — disabled.");
            enabled = false;
        }

        private void OnEnable()
        {
            if (_container == null) _container = GetComponent<ContainerInteractable>();
            if (_container != null) _container.Opened += HandleOpened;
        }

        private void OnDisable()
        {
            if (_container == null) return; // Awake may disable before OnEnable runs
            _container.Opened -= HandleOpened;
        }

        private void HandleOpened()
        {
            var state = WorldStateManager.Instance;
            if (state == null)
            {
                GameLog.Warn(TAG, $"{name}: opened without a WorldStateManager — '{(_fact != null ? _fact.name : "no fact")}' not recorded");
                return;
            }
            if (_fact == null) return;
            bool requiredTrue = !RequiredMissing && (_requiredFact == null || state.GetFact(_requiredFact));
            if (!ShouldRecord(state.GetFact(_fact), requiredTrue)) return;
            state.SetWorldEvent(_fact, true);
            GameLog.Info(TAG, $"{name}: first open → {_fact.name}");
        }

        /// <summary>Pure: record this open when the fact is not set yet and the required fact (if any) is true.</summary>
        public static bool ShouldRecord(bool alreadySet, bool requiredFactTrue) => !alreadySet && requiredFactTrue;
    }
}

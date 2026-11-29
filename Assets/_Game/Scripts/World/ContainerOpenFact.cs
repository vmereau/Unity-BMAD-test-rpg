using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Sets a WorldFact the first time the player opens its container (past any lock gate). Never derived from the open
    /// request (also raised by failed lockpick attempts) or from a save restore: only <see cref="ContainerInteractable.Opened"/>.
    /// </summary>
    [RequireComponent(typeof(ContainerInteractable))]
    public class ContainerOpenFact : MonoBehaviour
    {
        private const string TAG = "[ContainerOpenFact]";

        [Tooltip("WorldFact set once, the first time the player opens this container.")]
        [SerializeField] private WorldFact _fact;

        private ContainerInteractable _container;

        private void Awake()
        {
            _container = GetComponent<ContainerInteractable>();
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
            if (_fact == null || state.GetFact(_fact)) return;
            state.SetWorldEvent(_fact, true);
            GameLog.Info(TAG, $"{name}: first open → {_fact.name}");
        }
    }
}

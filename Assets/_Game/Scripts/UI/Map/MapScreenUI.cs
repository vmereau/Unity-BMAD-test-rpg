using System;
using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    /// <summary>
    /// The Map tab (M; spec-map-tab, UX 23A / 24A / 25A): the column lists "Maps I carry" (owned maps only, one row per
    /// map) above the key hints; the picked map is framed on the right over the world (<see cref="MapViewUI"/>). Opening
    /// the tab or picking a map shows the whole map; Home does too. Refuses to open while no map is carried
    /// (<see cref="ITabGate"/>: "I have no map."). The map shows no position and nothing on it changes with play.
    /// </summary>
    public class MapScreenUI : MonoBehaviour, IScreenPanel, ITabGate
    {
        private const string TAG = "[MapScreenUI]";

        [Tooltip("The player's inventory. Empty: the InventorySystem above this tab (UICanvas is nested in Player.prefab).")]
        [SerializeField] private InventorySystem _inventory;
        [SerializeField] private MapViewUI _view;
        [Tooltip("OnPlayerInventoryChanged: repaints the open tab when a map is gained or lost (the game is not paused).")]
        [SerializeField] private GameEventSO_Void _onInventoryChanged;

        [Header("Column")]
        [SerializeField] private Transform _listRoot;
        [Tooltip("Group heading prefab (the shared Glossary heading).")]
        [SerializeField] private GameObject _headingPrefab;
        [SerializeField] private HubListRowUI _rowPrefab;
        [SerializeField] private UiTextScaleGroup _textScaleGroup;

        private InputSystem_Actions _input;
        private HubListPool _pool;
        private MapItemSO _picked;
        private bool _warnedNoInventory;
        private readonly List<MapItemSO> _maps = new List<MapItemSO>();
        private readonly List<MapItemSO> _scratch = new List<MapItemSO>();
        private readonly HashSet<MapItemSO> _warnedArt = new HashSet<MapItemSO>();
        private Action<HubListRowUI> _onPick;

        private void Awake()
        {
            _input = new InputSystem_Actions();
        }

        private void OnEnable()
        {
            _onInventoryChanged?.AddListener(HandleInventoryChanged);
            if (_input == null) return;
            _input.UI.Enable();
            _input.UI.MapHome.performed += HandleHome;
        }

        private void OnDisable()
        {
            _onInventoryChanged?.RemoveListener(HandleInventoryChanged);
            if (_input == null) return;
            _input.UI.MapHome.performed -= HandleHome;
            _input.UI.Disable();
        }

        private void OnDestroy()
        {
            _input?.Dispose();
        }

        private InventorySystem Inventory
        {
            get
            {
                if (_inventory == null)
                {
                    // Looked up again while missing: a failed early lookup must not refuse the tab for the whole session.
                    _inventory = GetComponentInParent<InventorySystem>(true);
                    if (_inventory == null && !_warnedNoInventory)
                    {
                        _warnedNoInventory = true;
                        GameLog.Warn(TAG, "No InventorySystem assigned or above the tab — no map can be listed.");
                    }
                }
                return _inventory;
            }
        }

        public bool CanOpen(out string refusal)
        {
            var inventory = Inventory;
            bool open = inventory != null && MapScreenModel.HasMap(inventory.Items);
            refusal = open ? null : MapScreenModel.NoMapLine;
            return open;
        }

        public void OnScreenOpen()
        {
            CursorManager.Unlock(); // first: OnScreenClose locks it again even when nothing can be shown
            var inventory = Inventory;
            if (inventory != null) MapScreenModel.CarriedMaps(inventory.Items, _maps);
            else _maps.Clear();
            Paint(_maps, MapScreenModel.PickAfterRefresh(_picked, _maps));
            GameLog.Info(TAG, $"Map opened ({_maps.Count} map(s) carried)");
        }

        public void OnScreenClose()
        {
            CursorManager.Lock();
            GameLog.Info(TAG, "Map closed");
        }

        /// <summary>
        /// Fills the column with <paramref name="maps"/> and shows <paramref name="pick"/> whole. Public for the edit-mode
        /// layout preview (<c>UILayoutCapture</c> "Map").
        /// </summary>
        public void Paint(IReadOnlyList<MapItemSO> maps, MapItemSO pick)
        {
            _pool ??= new HubListPool(_listRoot, _headingPrefab, _rowPrefab);
            _onPick ??= row => Pick(row.Key as MapItemSO); // here, not in Awake: the edit-mode preview paints before Awake
            if (!_pool.IsUsable) GameLog.Warn(TAG, "_listRoot or _rowPrefab is not assigned.");
            _pool.Begin();
            _pool.Heading(MapScreenModel.Heading);
            if (maps != null)
                foreach (var map in maps)
                {
                    if (map == null) continue;
                    var row = _pool.Row();
                    row?.Bind(map, map.itemName, null, UiSlate.Bone, UiSlate.TextSecond, _onPick);
                }
            _pool.End();
            if (_pool.MadeNew && _textScaleGroup != null) _textScaleGroup.Refresh();
            _picked = null; // Pick always shows the map, even the one already picked
            Pick(pick);
        }

        private void Pick(MapItemSO map)
        {
            if (_pool != null)
                foreach (var row in _pool.Rows) row.SetSelected(map != null && Equals(row.Key, map));
            if (map != null && map == _picked)
            {
                if (_view != null) _view.ShowWhole(); // picking the shown map again shows it whole
                return;
            }
            _picked = map;
            if (map != null && map.MapArt == null && _warnedArt.Add(map))
                GameLog.Warn(TAG, $"{map.name} has no map art — the frame shows plain parchment.");
            if (_view != null) _view.Show(map != null ? map.MapArt : null);
            else GameLog.Warn(TAG, "_view is not assigned.");
        }

        /// <summary>
        /// A map gained or lost while the tab is open: repaint when the carried maps changed. With none left,
        /// <see cref="UIScreenManager"/> closes the tab (its gate now refuses).
        /// </summary>
        private void HandleInventoryChanged(bool _)
        {
            var inventory = Inventory;
            if (inventory == null) return;
            MapScreenModel.CarriedMaps(inventory.Items, _scratch);
            if (SameMaps(_scratch, _maps)) return;
            _maps.Clear();
            _maps.AddRange(_scratch);
            Paint(_maps, MapScreenModel.PickAfterRefresh(_picked, _maps));
        }

        private static bool SameMaps(List<MapItemSO> a, List<MapItemSO> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        private void HandleHome(InputAction.CallbackContext _)
        {
            if (_view != null) _view.ShowWhole();
        }
    }
}

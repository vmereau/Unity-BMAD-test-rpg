using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Type filter of the inventory list (UX pick 12C): the TYPE column heading opens a short menu of
    /// <see cref="ItemFilter"/> rows with counts; while a type is picked the heading names it and shows a cross
    /// that clears it. View only: <see cref="InventoryUI"/> reads <see cref="Active"/> and pushes the counts.
    /// </summary>
    public class InventoryFilterBarUI : MonoBehaviour
    {
        private const string TAG = "[InventoryFilterBar]";

        [SerializeField] private InventoryFilterTabUI _rowPrefab;
        [Tooltip("Menu panel the rows are spawned into.")]
        [SerializeField] private Transform _rowsRoot;
        [Tooltip("Menu root (blocker + panel), inactive while closed.")]
        [SerializeField] private GameObject _menuRoot;
        [SerializeField] private Button _headerButton;
        [SerializeField] private TMP_Text _headerText;
        [Tooltip("Shown beside the heading while no type is picked.")]
        [SerializeField] private GameObject _chevron;
        [Tooltip("Cross beside the heading, shown while a type is picked; clears it.")]
        [SerializeField] private Button _clearButton;
        [Tooltip("Full-screen click catcher behind the menu panel.")]
        [SerializeField] private Button _blockerButton;

        public ItemFilter Active { get; private set; } = ItemFilter.All;
        public event Action<ItemFilter> FilterChanged;

        private readonly List<InventoryFilterTabUI> _rows = new List<InventoryFilterTabUI>();
        private readonly int[] _counts = new int[ItemFilterRules.COUNT];

        private void Awake()
        {
            BuildTabs();
            if (_headerButton != null) _headerButton.onClick.AddListener(ToggleMenu);
            if (_clearButton != null) _clearButton.onClick.AddListener(Clear);
            if (_blockerButton != null) _blockerButton.onClick.AddListener(CloseMenu);
            CloseMenu();
            Repaint();
        }

        private void OnDisable() => CloseMenu();

        // Name kept: UILayoutCapture calls it by reflection (Awake never runs in the offscreen preview).
        private void BuildTabs()
        {
            if (_rows.Count > 0) return; // already built
            if (_rowPrefab == null || _rowsRoot == null)
            {
                GameLog.Warn(TAG, "_rowPrefab or _rowsRoot not assigned — no type filter");
                return;
            }
            for (int i = 0; i < ItemFilterRules.COUNT; i++)
            {
                var row = Instantiate(_rowPrefab, _rowsRoot);
                row.name = $"Row_{(ItemFilter)i}";
                row.Init(this, (ItemFilter)i);
                row.SetCount(_counts[i]);
                _rows.Add(row);
            }
        }

        /// <summary>Back to All without raising <see cref="FilterChanged"/> (the caller repaints anyway).</summary>
        public void ResetToAll()
        {
            Active = ItemFilter.All;
            CloseMenu();
            Repaint();
        }

        public void Select(ItemFilter filter)
        {
            CloseMenu();
            if (filter == Active) return;
            Active = filter;
            Repaint();
            FilterChanged?.Invoke(filter);
        }

        /// <summary>Slot count per filter, indexed by <c>(int)ItemFilter</c>.</summary>
        public void SetCounts(int[] counts)
        {
            if (counts == null) return;
            Array.Copy(counts, _counts, Mathf.Min(counts.Length, _counts.Length));
            foreach (var row in _rows)
                row.SetCount(_counts[(int)row.Filter]);
        }

        public void CloseMenu()
        {
            if (_menuRoot != null) _menuRoot.SetActive(false);
        }

        private void ToggleMenu()
        {
            if (_menuRoot != null) _menuRoot.SetActive(!_menuRoot.activeSelf);
        }

        private void Clear() => Select(ItemFilter.All);

        private void Repaint()
        {
            bool filtered = Active != ItemFilter.All;
            if (_headerText != null)
            {
                _headerText.text = ItemFilterRules.HeaderText(Active);
                _headerText.color = filtered ? UiSlate.Bone : UiSlate.TextSecond;
            }
            if (_chevron != null) _chevron.SetActive(!filtered);
            if (_clearButton != null) _clearButton.gameObject.SetActive(filtered);
            foreach (var row in _rows)
                row.SetActive(row.Filter == Active);
        }
    }
}

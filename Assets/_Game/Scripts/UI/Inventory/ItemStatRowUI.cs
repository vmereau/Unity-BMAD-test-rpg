using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>One label/value row in the item detail panel's stats block. Pooled by <see cref="ItemDetailPanelUI"/>.</summary>
    public class ItemStatRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _value;

        /// <summary>Label colour of a skinned host (slate inventory card); the prefab colour otherwise.</summary>
        public void SetLabelColor(Color color)
        {
            if (_label != null) _label.color = color;
        }

        /// <param name="diff">Difference with the worn item ("+4", "was Strength"), drawn in brackets after the value in
        /// <paramref name="diffColor"/> as a rich-text run; null / empty = the value alone.</param>
        public void Set(string label, string value, Color valueColor, string diff = null, Color diffColor = default)
        {
            if (_label != null) _label.text = label;
            if (_value == null) return;

            bool hasValue = !string.IsNullOrEmpty(value);
            _value.gameObject.SetActive(hasValue); // tag rows (e.g. "Consumable") have no value
            if (!hasValue) return;
            _value.text = string.IsNullOrEmpty(diff)
                ? value
                : $"{value} <color=#{ColorUtility.ToHtmlStringRGB(diffColor)}>({diff})</color>";
            _value.color = valueColor;
        }
    }
}

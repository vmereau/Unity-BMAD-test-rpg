using TMPro;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Available / unavailable look of a slate action button (spec-unavailable-button-look). The button's colour tint only
    /// reaches its outline, so the word is greyed here with it. The outline's disabled tint is <see cref="UiSlate.Disabled"/>
    /// in the prefabs (<c>InventorySlateLayoutBuilder.SkinActionButtons</c>).
    /// </summary>
    public static class SlateButton
    {
        public static void SetAvailable(Button button, TMP_Text label, bool available)
        {
            if (button != null) button.interactable = available;
            if (label != null) label.color = available ? UiSlate.Bone : UiSlate.Disabled;
        }
    }
}

using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Colour tokens of the "Slate &amp; Bone" UI direction (UX decision log 2026-12-11). The one source for
    /// scripts and editor builders; proved on the Inventory tab first (spec-inventory-slate-and-bone-proof). Also the
    /// "…" cut rule for styled texts (<see cref="EllipsisCut"/>).
    /// </summary>
    public static class UiSlate
    {
        public static readonly Color Slate = new Color32(0x17, 0x1B, 0x24, 0xFF);
        public static readonly Color Raised = new Color32(0x23, 0x29, 0x36, 0xFF);
        public static readonly Color RowSelected = new Color32(0x2C, 0x33, 0x42, 0xFF);
        public static readonly Color Well = new Color32(0x0E, 0x11, 0x18, 0xFF);
        public static readonly Color Bone = new Color32(0xE4, 0xDC, 0xC8, 0xFF);
        public static readonly Color TextSecond = new Color32(0xA7, 0xA9, 0xAC, 0xFF);
        public static readonly Color Torch = new Color32(0xE0, 0xA3, 0x5A, 0xFF);
        public static readonly Color Moss = new Color32(0x91, 0xA2, 0x6D, 0xFF);
        public static readonly Color Danger = new Color32(0xD4, 0x88, 0x7E, 0xFF);
        public static readonly Color Scrim = new Color32(0x0B, 0x0D, 0x12, 0xFF);
        /// <summary>Greyed words that cannot be used (the hub's MAP while no map is carried). Below 4.5:1 on purpose:
        /// disabled controls are exempt (DESIGN.md → Colors).</summary>
        public static readonly Color Disabled = new Color32(0x5F, 0x63, 0x6B, 0xFF);
        /// <summary>The map's paper (DESIGN.md parchment-map): the frame's fill under the map art. The map only.</summary>
        public static readonly Color Parchment = new Color32(0xD8, 0xC7, 0xA0, 0xFF);
        /// <summary>Ink on paper and chalk on slate: the text of the documents the player reads (spec-readable-documents) only.</summary>
        public static readonly Color Ink = new Color32(0x3B, 0x2F, 0x22, 0xFF);
        public static readonly Color Chalk = new Color32(0xDD, 0xDF, 0xDC, 0xFF);
        /// <summary>The dark red wash over the frozen world on the death screen (DESIGN.md death-wash, 28A).</summary>
        public static readonly Color DeathWash = new Color32(0x4A, 0x2A, 0x28, 0xFF);

        // HUD bar fills (spec-hud-slate-and-bone, mockup B_CSS HUD).
        public static readonly Color HealthFill = new Color32(0xB4, 0x48, 0x3D, 0xFF);
        public static readonly Color HealthPending = new Color32(0x6E, 0x2C, 0x26, 0xFF);
        public static readonly Color StaminaFill = new Color32(0xC9, 0xA2, 0x4A, 0xFF);

        /// <summary>Smallest body text size on a slate screen, in pixels at 1080p.</summary>
        public const float MIN_TEXT_SIZE = 18f;

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>
        /// The cut of a one-line text meant to end in "…": Ellipsis for a regular text, Truncate for an italic or bold
        /// one. TMP looks the "…" up with the text's style, and for a styled text it only searches the font weight
        /// table (empty on the Slate faces), so a styled Ellipsis text warns and truncates anyway.
        /// </summary>
        public static TextOverflowModes EllipsisCut(TMP_Text text)
        {
            bool styled = (text.fontStyle & (FontStyles.Italic | FontStyles.Bold)) != 0 || text.fontWeight != FontWeight.Regular;
            return styled ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
        }
    }
}

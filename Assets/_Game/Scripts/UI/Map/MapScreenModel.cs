using System.Collections.Generic;
using Game.Inventory;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure rules of the Map tab (spec-map-tab): which maps the column lists, which one stays picked, and the view math
    /// (zoom between the whole map and <see cref="MAX_ZOOM"/>, the map never leaving its frame). Tested by
    /// <c>MapScreenModelTests</c>.
    /// </summary>
    public static class MapScreenModel
    {
        public const string Heading = "Maps I carry";
        /// <summary>The refusal toast line when M is pressed with no map carried (EXPERIENCE.md → Voice and Tone).</summary>
        public const string NoMapLine = "I have no map.";
        /// <summary>Most zoom, as a multiple of the whole-map scale.</summary>
        public const float MAX_ZOOM = 3f;

        /// <summary>Clears <paramref name="into"/> and fills it with the distinct maps carried, in inventory order.</summary>
        public static void CarriedMaps(IReadOnlyList<InventorySlot> slots, List<MapItemSO> into)
        {
            into.Clear();
            if (slots == null) return;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].Item is MapItemSO map && slots[i].Count > 0 && !into.Contains(map)) into.Add(map);
        }

        public static bool HasMap(IReadOnlyList<InventorySlot> slots)
        {
            if (slots == null) return false;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].Item is MapItemSO && slots[i].Count > 0) return true;
            return false;
        }

        /// <summary>The pick after a refresh: <paramref name="current"/> while still carried, else the first map, else null.</summary>
        public static MapItemSO PickAfterRefresh(MapItemSO current, IReadOnlyList<MapItemSO> maps)
        {
            if (maps == null || maps.Count == 0) return null;
            for (int i = 0; i < maps.Count; i++)
                if (maps[i] == current) return current;
            return maps[0];
        }

        /// <summary>Scale at which the whole map fits the view (0 when either size is empty).</summary>
        public static float FitScale(Vector2 view, Vector2 art)
        {
            if (view.x <= 0f || view.y <= 0f || art.x <= 0f || art.y <= 0f) return 0f;
            return Mathf.Min(view.x / art.x, view.y / art.y);
        }

        /// <summary>Zoom (multiple of the whole-map scale) kept between 1 and <see cref="MAX_ZOOM"/>.</summary>
        public static float ClampZoom(float zoom) => float.IsNaN(zoom) ? 1f : Mathf.Clamp(zoom, 1f, MAX_ZOOM);

        /// <summary>
        /// Offset of the map's centre from the view's centre, clamped so the map's edges stay at or outside the view's
        /// edges; on an axis where the scaled map is narrower than the view it stays centred.
        /// </summary>
        public static Vector2 ClampOffset(Vector2 offset, Vector2 view, Vector2 scaledArt)
        {
            return new Vector2(ClampAxis(offset.x, view.x, scaledArt.x), ClampAxis(offset.y, view.y, scaledArt.y));
        }

        private static float ClampAxis(float offset, float view, float art)
        {
            float slack = (art - view) * 0.5f;
            return slack <= 0f ? 0f : Mathf.Clamp(offset, -slack, slack);
        }

        /// <summary>
        /// Offset after a scale change from <paramref name="oldScale"/> to <paramref name="newScale"/> that keeps the map
        /// point under <paramref name="point"/> (relative to the view's centre) where it is. Not clamped.
        /// </summary>
        public static Vector2 ZoomAround(Vector2 offset, float oldScale, float newScale, Vector2 point)
        {
            if (oldScale <= 0f) return offset;
            Vector2 artPoint = (point - offset) / oldScale;
            return point - artPoint * newScale;
        }
    }
}

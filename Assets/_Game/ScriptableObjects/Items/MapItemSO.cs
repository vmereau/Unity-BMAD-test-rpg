using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// A map the hero can own (spec-map-tab, UX 23A): carried like any item, and listed under "Maps I carry" in the Map
    /// tab (M), which shows its art on parchment. The art is fixed: no position, no marker, nothing updated by play.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Map", fileName = "Item_Map")]
    public class MapItemSO : ItemSO
    {
        [Tooltip("The drawn map (ink on parchment), shown in the Map tab. Never updated by play.")]
        [SerializeField] private Sprite _mapArt;

        public Sprite MapArt => _mapArt;
    }
}

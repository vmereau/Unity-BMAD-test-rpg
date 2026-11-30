using Game.Inventory;

namespace Game.Core
{
    /// <summary>Runtime notification after the player put <see cref="count"/> units of an item into a container.</summary>
    public struct ContainerItemPutData
    {
        public InventorySystem targetInventory;
        public ItemSO item;
        public int count;
    }
}

public partial class Inventory : IPlayerHandUse
{
    // Slots are contiguous. The palm cube can also consume F outside its own slot.
    bool IPlayerHandUse.HandsOccupied => HasPalmCube || PlayerGear.SelectedIndex < SlotsUsed;
}

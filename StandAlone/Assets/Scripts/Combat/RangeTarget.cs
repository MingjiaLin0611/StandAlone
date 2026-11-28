namespace Nightfall
{
    // Only the printed board counts as a target. Supports and walls are ordinary scenery.
    public sealed class RangeTarget : HitPoints
    {
        public WearableLoadout Equipment { get; } = new WearableLoadout();
        protected override GridItem Armor => Equipment.Get(WearableSlot.Armor);
    }
}

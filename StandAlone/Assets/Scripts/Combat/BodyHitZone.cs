using UnityEngine;

namespace Nightfall
{
    public enum BodyRegion { Chest, Limb, Head }

    public sealed class BodyHitZone : MonoBehaviour
    {
        public BodyRegion region;

        public static float Multiplier(BodyRegion region) => region switch
        {
            BodyRegion.Chest => 1.2f,
            BodyRegion.Limb => .8f,
            BodyRegion.Head => 2f,
            _ => throw new System.ArgumentOutOfRangeException(nameof(region))
        };
    }
}

using System;

namespace Nightfall
{
    public sealed class HitPointState
    {
        public float Current { get; private set; }

        public HitPointState(float initial = 100f) => Current = initial;

        public void ApplyHit(float damage, int roundLevel, GridItem armor)
        {
            if (roundLevel < 1 || roundLevel > 6)
                throw new ArgumentOutOfRangeException(nameof(roundLevel));
            if (damage < 0 || float.IsNaN(damage) || float.IsInfinity(damage))
                throw new ArgumentOutOfRangeException(nameof(damage));

            float healthLoss = damage;
            if (armor?.Data.Slot == WearableSlot.Armor && armor.Durability > 0)
            {
                int difference = armor.Data.ArmorLevel - roundLevel;
                if (difference > 0)
                {
                    healthLoss = damage * (6 - difference) / 20f;
                    armor.Durability -= damage;
                }
                else
                    armor.Durability -= damage * .1f;
            }
            Current = Math.Max(0f, Current - healthLoss);
        }
    }
}

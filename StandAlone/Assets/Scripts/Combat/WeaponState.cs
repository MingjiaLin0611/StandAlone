namespace Nightfall
{
    public sealed class WeaponState
    {
        public const int Capacity = 30;
        public const int RoundsPerMinute = 850;
        public const float ShotInterval = 60f / RoundsPerMinute;
        public const float ReloadSeconds = 1.6f;
        public int Rounds { get; private set; } = Capacity;
        public bool IsReloading { get; private set; }
        float nextShot, reloadEnd;
        public bool TryFire(float now) => TryFire(now, 0f);

        public bool TryFire(float now, float heldFrameSeconds)
        {
            if (IsReloading || Rounds <= 0 || now < nextShot) return false;
            // Preserve the scheduled beat across frames, but only for time the trigger was held.
            float shotTime = System.Math.Max(nextShot, now - heldFrameSeconds);
            nextShot = shotTime + ShotInterval;
            Rounds--;
            return true;
        }
        public bool BeginReload(float now, float duration = ReloadSeconds)
        {
            if(IsReloading || Rounds == Capacity) return false;
            IsReloading = true; reloadEnd = now + duration; return true;
        }
        public void Tick(float now)
        {
            if(IsReloading && now >= reloadEnd) { Rounds = Capacity; IsReloading = false; }
        }
    }
}

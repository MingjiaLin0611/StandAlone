namespace Nightfall
{
    // Each trigger pull fires three rounds or one. Losing aim releases the trigger immediately.
    public sealed class GuardFirePattern
    {
        const float Recovery = .65f;
        bool single;
        int shots;
        float readyAt;

        public bool TryFire(WeaponState magazine, float now)
        {
            if (now < readyAt || !magazine.TryFire(now)) return false;
            shots++;
            if (shots == (single ? 1 : 3)) Release(now);
            return true;
        }

        public void Interrupt(float now)
        {
            if (shots > 0) Release(now);
        }

        void Release(float now)
        {
            shots = 0;
            single = !single;
            readyAt = now + Recovery;
        }
    }
}

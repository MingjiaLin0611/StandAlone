namespace Nightfall
{
    public static class MovementSpeed
    {
        public static float Resolve(bool sprint, bool quiet) => Resolve(sprint, quiet, false);

        public static float Resolve(bool sprint, bool quiet, bool crouched)
        {
            if (crouched) return quiet ? 0.75f : 1.8f;
            return quiet ? 1.5f : sprint ? 6f : 3.5f;
        }
    }
}

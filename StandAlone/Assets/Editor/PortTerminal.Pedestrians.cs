using UnityEngine;

internal sealed partial class PortTerminal
{
    void PedestrianRoutes()
    {
        var markings = new PortSection("Staff footways and yard drains", Vector3.zero);
        var green = Paint("Worn green walkway paint", "587666");
        // The painted shoulder follows the outside of the office wall and ends at the shed crossing.
        Footway(78, 90.75f, -50.6f, -49.15f);
        Footway(77.35f, 78.65f, -49.15f, -48.05f);
        Footway(90.05f, 91.45f, -50.6f, -4.25f);
        Footway(90.05f, 91.45f, 4.25f, 11.9f);
        Footway(85.7f, 90.05f, 11.2f, 12.6f);
        Footway(98.05f, 100.95f, 11.2f, 12.6f);

        for (int step = 0; step < 10; step++)
            markings.Box(ivory, 90.36f + step * .78f, .041f, 11.9f, .40f, .008f, 1.42f);
        for (int step = 0; step < 11; step++)
            markings.Box(ivory, 90.75f, .041f, -3.85f + step * .77f, 1.4f, .008f, .40f);
        markings.Box(ivory, 96.15f, .041f, 9.25f, 3.45f, .008f, .25f);
        markings.Box(ivory, 92.68f, .041f, 14.5f, 2.36f, .008f, .25f);

        foreach (int z in new[] { -45, -24, -6, 6, 30, 48 })
        {
            // Slotted storm drains sit in the gutter on the warehouse side of the road.
            markings.Box(steel, 97.66f, .031f, z, .56f, .01f, 1.02f);
            for (int slot = -4; slot <= 4; slot++)
                markings.Box(seal, 97.66f, .037f, z + slot * .103f, .39f, .004f, .052f);
        }
        markings.Finish("Staff footways and storm grates");

        void Footway(float left, float right, float bottom, float top)
        {
            float width = right - left, depth = top - bottom;
            float x = (left + right) * .5f, z = (bottom + top) * .5f;
            markings.Box(green, x, .034f, z, width, .006f, depth);
            if (depth > width)
            {
                markings.Box(ivory, left + .055f, .039f, z, .07f, .003f, depth);
                markings.Box(ivory, right - .055f, .039f, z, .07f, .003f, depth);
            }
            else
            {
                markings.Box(ivory, x, .039f, bottom + .055f, width, .003f, .07f);
                markings.Box(ivory, x, .039f, top - .055f, width, .003f, .07f);
            }
        }
    }
}

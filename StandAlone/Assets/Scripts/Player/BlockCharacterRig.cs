using UnityEngine;

namespace Nightfall
{
    // Opts a prepared block avatar into the player's block-hand presentation.
    [DisallowMultipleComponent]
    public sealed class BlockCharacterRig : MonoBehaviour
    {
        public Pose Frame(Pose equipmentPose, Vector3 pivot, float sprint, float reload)
        {
            float run = sprint * (1 - reload);
            Vector3 angles = run * new Vector3(10f, -18f, -10f);
            // Lift the original clip into view without adding another rotation to the authored arms.
            Vector3 shift = reload * new Vector3(-.025f, .070f, .055f) + run * new Vector3(-.025f, -.022f, .018f);
            // Pivot about the firing hand so both rectangular forearms travel with the prop.
            var turn = Quaternion.Euler(angles);
            return new Pose(equipmentPose.position + equipmentPose.rotation * (pivot - turn * pivot + shift),
                equipmentPose.rotation * turn);
        }
    }
}

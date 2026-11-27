using System;
using UnityEngine;

namespace Nightfall
{
    // The character renderer reads only the cosmetic pose from the current equipment adapter.
    public interface IEquipmentFraming
    {
        float ReloadViewWeight { get; }
        float ShotViewWeight { get; }
        Pose SampleFirstPersonFrame(Vector3 pivot, float stride, float step, float movement, float reload);
    }

    [Serializable]
    public sealed class FirstPersonFramingSettings
    {
        [SerializeField] Vector2 stepTranslation = new(.0045f, .003f);
        [SerializeField] Vector3 stepEuler = new(.20f, .18f, .25f);
        [SerializeField] Vector3 reloadTranslation = new(.083f, .060f, .050f);
        [SerializeField] Vector3 reloadEuler = new(-26f, -32f, 2f);

        public Pose Sample(Vector3 pivot, float stride, float step, float movement, float reload)
        {
            var sway = movement * new Vector3(stepTranslation.x * stride, stepTranslation.y * step, 0);
            var tilt = Quaternion.Euler(movement * new Vector3(stepEuler.x * step, stepEuler.y * stride, stepEuler.z * stride));
            var rotation = Quaternion.Euler(reload * reloadEuler) * tilt;
            var offset = reload * reloadTranslation + sway;
            return new Pose(offset + pivot - rotation * pivot, rotation);
        }
    }
}

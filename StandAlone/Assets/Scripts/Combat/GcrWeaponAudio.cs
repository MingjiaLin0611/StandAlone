using System;
using UnityEngine;

namespace Nightfall
{
    // Clip references and event times come from GCR's sound registry and animation files.
    public sealed class GcrWeaponAudio : ScriptableObject
    {
        [Serializable]
        public sealed class Cue
        {
            public string motion;
            public float time;
            public AudioClip clip;
        }

        [Serializable]
        public sealed class Binding
        {
            public CarriedWeapon weapon;
            public AudioClip shot;
            public Cue[] cues;
        }

        [SerializeField] Binding[] weapons;
        static GcrWeaponAudio library;

        internal static Binding Find(CarriedWeapon weapon)
        {
            if (!library) library = Resources.Load<GcrWeaponAudio>("GcrWeaponAudio");
            if (library)
                foreach (var binding in library.weapons)
                    if (binding.weapon == weapon) return binding;
            return null;
        }

        public static AudioClip Shot(CarriedWeapon weapon) => Find(weapon)?.shot;
    }
}

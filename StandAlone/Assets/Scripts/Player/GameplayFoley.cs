using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    internal static class GameplayFoley
    {
        const string ShoePreference = "Nightfall.Footsteps.HighHeels";
        static readonly Dictionary<string, AudioClip> clips = new();

        public static bool HighHeels { get; private set; } = PlayerPrefs.GetInt(ShoePreference, 0) != 0;

        public static void ToggleShoes()
        {
            HighHeels = !HighHeels;
            PlayerPrefs.SetInt(ShoePreference, HighHeels ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static AudioSource Speaker(GameObject owner, bool spatial)
        {
            var speaker = owner.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = spatial ? 1f : 0f;
            speaker.minDistance = 3f;
            speaker.maxDistance = 40f;
            return speaker;
        }

        public static AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip))
                clips[name] = clip = Resources.Load<AudioClip>("Foley/" + name);
            return clip;
        }

        public static void Play(AudioSource source, string name, float volume)
        {
            var clip = Clip(name);
            if (clip) source.PlayOneShot(clip, volume);
        }
    }

    // Both feet land at a half-cycle boundary in the authored base-layer gait clips.
    internal sealed class FootstepTrack
    {
        static readonly string[] soles = { "Sole1", "Sole2", "Sole3", "Sole4" };
        static readonly string[] heels = { "Heel1", "Heel2", "Heel3", "Heel4" };
        readonly AudioSource[] feet;
        int stateHash, previousContact, variation;
        bool tracking;

        public FootstepTrack(GameObject actor, bool spatial)
        {
            // One channel per foot retains the tail of the other shoe at sprint cadence.
            feet = new[] { GameplayFoley.Speaker(actor, spatial), GameplayFoley.Speaker(actor, spatial) };
        }

        public void Sample(AnimatorStateInfo state, bool moving, bool highHeels, float volume)
        {
            int contact = Mathf.FloorToInt(state.normalizedTime * 2);
            if (moving && tracking && state.fullPathHash == stateHash && contact > previousContact)
            {
                var set = highHeels ? heels : soles;
                var foot = feet[contact & 1];
                foot.clip = GameplayFoley.Clip(set[variation]);
                foot.volume = volume;
                if (foot.clip) foot.Play();
                variation = (variation + 1) % set.Length;
            }
            previousContact = contact;
            stateHash = state.fullPathHash;
            tracking = moving;
        }
    }
}

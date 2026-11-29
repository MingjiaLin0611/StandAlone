using System.Collections.Generic;
using UnityEngine;

namespace Nightfall
{
    internal static class GameplayFoley
    {
        static readonly Dictionary<string, AudioClip> clips = new();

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
}

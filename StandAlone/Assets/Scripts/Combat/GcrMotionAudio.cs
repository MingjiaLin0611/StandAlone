using UnityEngine;

namespace Nightfall
{
    public sealed class GcrMotionAudio : MonoBehaviour
    {
        AudioSource speaker;
        GcrWeaponAudio.Binding binding;
        string motion;
        float previous;
        bool paused;

        public void Bind(CarriedWeapon weapon)
        {
            binding = GcrWeaponAudio.Find(weapon);
            if (speaker) return;
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            speaker.volume = .45f * PlayerWeapon.WeaponVolumeScale;
        }

        public void Begin(string motionName)
        {
            if (speaker) speaker.Stop();
            motion = motionName;
            previous = -1;
        }

        public void Sample(float elapsed)
        {
            if (paused || binding == null || motion == null || elapsed <= previous) return;
            foreach (var cue in binding.cues)
                if (cue.motion == motion && cue.time > previous && cue.time <= elapsed)
                    speaker.PlayOneShot(cue.clip);
            previous = elapsed;
        }

        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (!speaker) return;
            if (paused) speaker.Pause();
            else speaker.UnPause();
        }

        void OnDisable()
        {
            if (speaker) speaker.Stop();
            motion = null;
            paused = false;
        }
    }
}

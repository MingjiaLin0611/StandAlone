using UnityEngine;

namespace Nightfall
{
    // Weapon-model channels from GCR 1.3.3-BETA's RecoilUpdater.applyImpulse/update/applyTransformPost.
    // Values below are the AKMN and MCX SPEAR RecoilData entries in GCRModuleRegistry.
    internal sealed class GcrVisualRecoil
    {
        sealed class Profile
        {
            public float back, pitch, localRandom, globalPitch, globalYaw, randomStart, torqueStart, stableDuration;
            public Vector2 linearSpring, pitchSpring, localSpring, globalSpring, rollSpring;
            public float backScale, backOmegaMin, backZeta, rotScale, rotOmega, rotZeta, rotAdsOmega, shake, shakeAds;
        }

        static readonly Profile Akmn = new()
        {
            back = 7.5f, pitch = 11, localRandom = 6, globalPitch = 16, globalYaw = 17,
            randomStart = .25f, torqueStart = .56f, stableDuration = 12,
            linearSpring = new(355, 40.5f), pitchSpring = new(160, 11.5f), localSpring = new(220, 8),
            globalSpring = new(150, 14.5f), rollSpring = new(900, 18.6f),
            backScale = .65f, backOmegaMin = 25, backZeta = 1.6f, rotScale = .81f, rotOmega = 62,
            rotZeta = .45f, rotAdsOmega = 1.25f, shake = .0133f, shakeAds = .30f
        };
        static readonly Profile McxSpear = new()
        {
            back = 9, pitch = 13.5f, localRandom = 7.5f, globalPitch = 20, globalYaw = 22,
            randomStart = .4f, torqueStart = .5f, stableDuration = 13,
            linearSpring = new(360, 41.2f), pitchSpring = new(155, 15), localSpring = new(230, 9),
            globalSpring = new(145, 15), rollSpring = new(910, 19),
            backScale = .48f, backOmegaMin = 27, backZeta = 1.55f, rotScale = .625f, rotOmega = 65,
            rotZeta = .48f, rotAdsOmega = 1.2f, shake = .013f, shakeAds = .35f
        };

        struct Spring
        {
            public float position, velocity;
            public void Advance(float dt, Vector2 spring, Vector2 ads, bool implicitDamping = false)
            {
                float stiffness = spring.x * ads.x, damping = spring.y * ads.y;
                velocity = implicitDamping ? (velocity - stiffness * position * dt) / (1 + damping * dt)
                    : velocity - (stiffness * position + damping * velocity) * dt;
                position += velocity * dt;
            }
        }

        readonly Profile profile;
        readonly System.Random random = new();
        readonly int pitchNoiseSeed, yawNoiseSeed;
        readonly float fireInterval;
        float noiseTime, age, heat, backAverage, yawSeed, pitchSeed;
        Spring back, pitch, localPitch, localYaw, globalPitch, globalYaw, roll;
        public bool Active { get; private set; }

        public GcrVisualRecoil(CarriedWeapon item, float fireInterval)
        {
            profile = item == CarriedWeapon.Akmn ? Akmn : McxSpear;
            this.fireInterval = fireInterval;
            pitchNoiseSeed = random.Next(3000, 4000);
            yawNoiseSeed = random.Next(3000, 4000);
            noiseTime = Range(0, 200);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        float Sign() => random.Next(2) == 0 ? -1 : 1;

        static float NoiseValue(int index, int seed)
        {
            unchecked
            {
                long n = index * 49632L + seed * 325176L;
                n ^= n << 13;
                return 1 - ((n * (n * n * 15731 + 789221) + 1376312589) & 2147483647) / 1073741824f;
            }
        }

        float Noise(int seed)
        {
            int index = Mathf.FloorToInt(noiseTime);
            return Mathf.SmoothStep(NoiseValue(index, seed), NoiseValue(index + 1, seed), noiseTime - index)
                + Range(-.1f, .1f);
        }

        public void Fire(bool ads)
        {
            var p = profile;
            noiseTime += Mathf.Min(Active ? age : 1, 1) * 20;
            back.velocity -= p.back * Range(.8f, 1.2f);
            pitch.velocity -= p.back * p.pitch * Mathf.Lerp(p.torqueStart, 1, heat) * Range(.9f, 1.1f) * (ads ? .05f : 1);
            localPitch.velocity += Sign() * p.localRandom;
            localYaw.velocity += Sign() * p.localRandom;
            float spread = Mathf.Lerp(p.randomStart, 1, heat) * (ads ? .15f : 2.9f);
            globalPitch.velocity += Noise(pitchNoiseSeed) * p.globalPitch * spread * (ads ? .7f : 1);
            globalYaw.velocity += Noise(yawNoiseSeed) * p.globalYaw * spread;
            float torque = -180 * (1 + Range(-.5f, .5f) * Mathf.Min(1, Mathf.Abs(back.position * 3)) * .5f);
            float rollFactor = ads ? -Range(.5f, 1.5f) : 1 - Mathf.Clamp(-back.position * 10, 0, Range(.7f, .9f));
            float rollScale = ads ? 1 - Range(.9f, .98f) : 1;
            roll.velocity += torque * rollFactor * rollScale;
            roll.position += torque * Mathf.Min(1 - rollFactor, rollScale) * rollScale * .026f;
            heat = Mathf.Min(1, heat + 1 / p.stableDuration);
            yawSeed = Range(0, 1);
            pitchSeed = Range(0, 1);
            age = 0;
            Active = true;
        }

        float Wave(float amplitude, float omega, float damping, float phase) =>
            amplitude * Mathf.Exp(-damping * omega * age) * Mathf.Cos(omega * age + phase);

        public Pose Advance(float delta, bool ads)
        {
            var p = profile;
            var linearAds = ads ? new Vector2(2, 1.25f) : Vector2.one;
            var angularAds = ads ? new Vector2(2.5f, 2) : Vector2.one;
            for (float remaining = delta; remaining > 0;)
            {
                float dt = Mathf.Min(.01f, remaining);
                remaining -= dt;
                age += dt;
                back.Advance(dt, p.linearSpring, linearAds, true);
                pitch.Advance(dt, p.pitchSpring, angularAds);
                localPitch.Advance(dt, p.localSpring, angularAds);
                localYaw.Advance(dt, p.localSpring, angularAds);
                globalPitch.Advance(dt, p.globalSpring, angularAds);
                globalYaw.Advance(dt, p.globalSpring, angularAds);
                roll.Advance(dt, new Vector2(p.rollSpring.x * (1 - 4 * back.position), p.rollSpring.y), angularAds);
                backAverage = Mathf.Lerp(back.position, backAverage, Mathf.Pow(.9f, dt / .01f));
                if (age > fireInterval + .05f) heat = Mathf.Max(0, heat - .1f * dt / .01f);
            }
            if (age >= 3)
            {
                Reset();
                return Pose.identity;
            }

            float shake = p.shake * (1 + .6f * heat) * (ads ? p.shakeAds : 1);
            float shakeOmega = 22 * (1 + 1.5f * heat);
            float factor = (.5f * yawSeed + .5f) * heat;
            float phase = factor * Mathf.PI * (.45f + factor * .1f);
            float x = Wave(shake, shakeOmega, .26f, phase * .67f);
            float y = Wave(shake, shakeOmega * 1.1f, .28f, phase) * .5f;
            float backOmega = Mathf.Lerp(p.backOmegaMin, 30, -8.5f * back.position) * (ads ? .9f : 1);
            float z = back.position - Wave(p.backScale, backOmega, p.backZeta * (ads ? 1.6f : 1), -Mathf.PI / 2);
            if (ads) z -= heat * backAverage;
            float angularWave = Wave(p.rotScale, p.rotOmega * (ads ? p.rotAdsOmega : 1),
                p.rotZeta * (ads ? 2.5f : 1), -1.5079645f);
            float yawWave = Mathf.Sign(yawSeed - .5f) * Mathf.Min(1, yawSeed + .5f) * angularWave;
            float pitchWave = (Mathf.Sign(pitchSeed - .5f) + (ads ? 0 : .5f)) * Mathf.Min(1, pitchSeed + .6f) * angularWave;
            // Unity's held model points along +Z. Its negative local X rotation lifts the muzzle.
            var rotation = Quaternion.Euler(globalPitch.position, globalYaw.position, 0)
                * Quaternion.Euler(pitch.position + localPitch.position + pitchWave, localYaw.position + yawWave, -roll.position);
            return new Pose((new Vector3(x, y, 0) + rotation * new Vector3(0, 0, z)) * .1f, rotation);
        }

        public void Reset()
        {
            back = pitch = localPitch = localYaw = globalPitch = globalYaw = roll = default;
            age = heat = backAverage = 0;
            Active = false;
        }
    }
}

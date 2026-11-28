using UnityEngine;

namespace Nightfall
{
    // Actual camera displacement, in degrees: positive X turns right, positive Y looks up.
    internal sealed class AimRecoil
    {
        const float Hold = .16f;
        const float MaxRise = 8f;
        const float MaxSide = 1.6f;
        readonly System.Random random = new();
        Vector2 current, peak;
        float holdRemaining;

        public Vector2 Offset => current;
        public bool Moving => holdRemaining > 0f || current.sqrMagnitude > 0f;

        public void AddShot(bool aiming, float pitchRoom, float scale = 1f)
        {
            if (holdRemaining <= 0f) peak = current;
            float sideways = (float)(random.NextDouble() * 2 - 1);
            float rise = Mathf.Lerp(.63f, .94f, (float)random.NextDouble());
            peak.x = Mathf.Clamp(peak.x + sideways * scale * (aiming ? .18f : .42f), -MaxSide, MaxSide);
            peak.y = Mathf.Min(peak.y + rise * scale * (aiming ? .72f : 1f), Mathf.Min(MaxRise, pitchRoom));
            holdRemaining = Hold;
        }

        public void Advance(float seconds, float pitchRoom)
        {
            peak.y = Mathf.Min(peak.y, pitchRoom);
            current.y = Mathf.Min(current.y, pitchRoom);
            // Split frames that straddle the end of the hold. A burst can extend the hold
            // every shot, while a release recovers on the same clock at different frame rates.
            float rising = Mathf.Min(holdRemaining, seconds);
            current = Vector2.Lerp(current, peak, 1f - Mathf.Exp(-28f * rising));
            holdRemaining -= rising;
            float returning = seconds - rising;
            if (returning > 0f)
            {
                current *= Mathf.Exp(-9f * returning);
                if (current.sqrMagnitude < .00001f) current = Vector2.zero;
            }
        }

        public Vector2 ApplyLook(Vector2 look)
        {
            // Manual countersteering spends the outstanding displacement first, so the
            // subsequent automatic return cannot undo the same correction a second time.
            return new Vector2(ConsumeCountersteer(look.x, ref current.x, ref peak.x),
                ConsumeCountersteer(look.y, ref current.y, ref peak.y));
        }

        static float ConsumeCountersteer(float input, ref float offset, ref float target)
        {
            if (input * offset >= 0f) return input;
            float amount = Mathf.Min(Mathf.Abs(input), Mathf.Abs(offset));
            if (target * offset > 0f) target = Mathf.MoveTowards(target, 0, amount);
            float consumed = Mathf.Sign(input) * amount;
            offset += consumed;
            return input - consumed;
        }
    }
}

using System;

namespace AdventurersGuild.Core
{
    // First-person head camera (author request 2026-11-24): the head and neck follow the look; looking sideways turns the head up to
    // a limit and past it the body follows; looking up is short, looking down shows the body. Angles in degrees; pitch is positive down.
    public static class HeadLookTuning
    {
        public const float LookUpMax = 60f;         // how far up the head tilts
        public const float LookDownMax = 80f;       // how far down it tilts (the body is seen)
        public const float NeckPitchShare = 0.4f;   // of the pitch the neck takes; the head takes the rest
        public const float NeckYawShare = 0.4f;     // of the head's turn against the body the neck takes; the head takes the rest
        public const float HeadYawMax = 50f;        // the head turns this far from the body, then the body follows
        public const float BodyAlignSpeed = 540f;   // degrees/s the body turns to the look while moving, attacking or casting
        public const float EyeForward = 0.02f;      // m the camera sits ahead of the eyes, so lids and brows stay out of view
    }

    public static class HeadLook
    {
        public static float ClampPitch(float pitch) => Math.Max(-HeadLookTuning.LookUpMax, Math.Min(HeadLookTuning.LookDownMax, pitch));

        // The neck's and the head's pitch, adding up to the whole.
        public static (float neck, float head) SplitPitch(float pitch)
        {
            pitch = ClampPitch(pitch);
            float neck = pitch * HeadLookTuning.NeckPitchShare;
            return (neck, pitch - neck);
        }

        public static float DeltaAngle(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            else if (d < -180f) d += 360f;
            return d;
        }

        // The body's yaw after a frame: while aligning (moving or attacking) it turns to the look at BodyAlignSpeed; otherwise it stays
        // until the head would pass HeadYawMax, and then follows so the head sits at the limit.
        public static float BodyYaw(float bodyYaw, float lookYaw, bool aligning, float dt)
        {
            float delta = DeltaAngle(bodyYaw, lookYaw);
            if (aligning)
            {
                float step = HeadLookTuning.BodyAlignSpeed * Math.Max(0f, dt);
                return bodyYaw + Math.Max(-step, Math.Min(step, delta));
            }
            float excess = Math.Abs(delta) - HeadLookTuning.HeadYawMax;
            return excess > 0f ? bodyYaw + Math.Sign(delta) * excess : bodyYaw;
        }

        // The head's yaw against the body (within the limit when not aligning), split between neck and head.
        public static (float neck, float head) SplitYaw(float bodyYaw, float lookYaw)
        {
            float rel = DeltaAngle(bodyYaw, lookYaw);
            float neck = rel * HeadLookTuning.NeckYawShare;
            return (neck, rel - neck);
        }
    }
}

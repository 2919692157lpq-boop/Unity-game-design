using System;

namespace PetShop
{
    // Live gameplay settings only. Pose, rig and sound settings stay on the Unity side.
    public interface ICatHandlingProfile
    {
        float WarningThreshold { get; }
        float BurstThreshold { get; }
        float CalmThreshold { get; }
        float StressDecay { get; }
        float HissDuration { get; }
        float HissCooldown { get; }
    }

    // Washing and petting the same cat share one warning, recovery and voice latch.
    internal sealed class CatHandlingMood
    {
        private float idleSeconds;
        private ICatHandlingProfile sensitivity;
        private float cooldownRemaining;
        internal void UseProfile(ICatHandlingProfile value) => sensitivity = value;
        internal float Tension { get; private set; }
        internal bool Warning => Tension >= (sensitivity?.WarningThreshold ?? .50f);
        internal bool NeedsBreak { get; private set; }
        internal bool Hissing => HissRemaining > 0f;
        internal float HissRemaining { get; private set; }
        internal int HissCount { get; private set; }

        internal void Reset()
        {
            HissCount = 0;
            NeedsBreak = false;
            Tension = HissRemaining = idleSeconds = cooldownRemaining = 0f;
        }

        internal void Advance(float dt, bool resting)
        {
            HissRemaining = Math.Max(0f, HissRemaining - dt);
            cooldownRemaining = Math.Max(0f, cooldownRemaining - dt);
            if (!resting) return;
            idleSeconds += dt;
            if (idleSeconds >= .30f) Tension = Math.Max(0f, Tension - (sensitivity?.StressDecay ?? .27f) * dt);
            if (!Hissing && cooldownRemaining <= 0f && Tension <= (sensitivity?.CalmThreshold ?? .34f)) NeedsBreak = false;
        }

        internal bool Touch(float tensionChange)
        {
            idleSeconds = 0f;
            if (NeedsBreak) return false;
            Tension = Math.Max(0f, Math.Min(1f, Tension + tensionChange));
            if (Tension < (sensitivity?.BurstThreshold ?? .93f)) return true;
            NeedsBreak = true;
            HissRemaining = sensitivity?.HissDuration ?? 1.05f;
            cooldownRemaining = sensitivity?.HissCooldown ?? 0f;
            HissCount++;
            return false;
        }
    }
}

using System;

namespace DeadBay.Domain
{
    public class PumpCycle
    {
        private const float StartingDuration = 1.4f;
        private const float CooldownDuration = 6f;

        private readonly float _maskingDuration;
        private double _remaining;

        public PumpCycle(float maskingDuration)
        {
            if (maskingDuration <= 0f || float.IsNaN(maskingDuration) || float.IsInfinity(maskingDuration))
            {
                throw new ArgumentOutOfRangeException(nameof(maskingDuration));
            }

            _maskingDuration = maskingDuration;
        }

        public PumpPhase Phase { get; private set; }
        public bool HasMasked { get; private set; }
        public float Remaining => (float)_remaining;

        public bool TryStart()
        {
            if (Phase != PumpPhase.Idle)
            {
                return false;
            }

            SetPhase(PumpPhase.Starting);
            return true;
        }

        public bool Advance(float seconds)
        {
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (Phase == PumpPhase.Idle || seconds == 0f)
            {
                return false;
            }

            PumpPhase previousPhase = Phase;
            double elapsed = seconds;

            while (Phase != PumpPhase.Idle && elapsed >= _remaining)
            {
                elapsed -= _remaining;
                AdvancePhase();
            }

            if (Phase != PumpPhase.Idle)
            {
                _remaining -= elapsed;
            }

            return Phase != previousPhase;
        }

        public float GetDuration(PumpPhase phase)
        {
            switch (phase)
            {
                case PumpPhase.Idle:
                    return 0f;

                case PumpPhase.Starting:
                    return StartingDuration;

                case PumpPhase.Masking:
                    return _maskingDuration;

                case PumpPhase.Cooldown:
                    return CooldownDuration;

                default:
                    throw new ArgumentOutOfRangeException(nameof(phase));
            }
        }

        public void Reset()
        {
            HasMasked = false;
            SetPhase(PumpPhase.Idle);
        }

        private void AdvancePhase()
        {
            switch (Phase)
            {
                case PumpPhase.Starting:
                    HasMasked = true;
                    SetPhase(PumpPhase.Masking);
                    break;

                case PumpPhase.Masking:
                    SetPhase(PumpPhase.Cooldown);
                    break;

                case PumpPhase.Cooldown:
                    SetPhase(PumpPhase.Idle);
                    break;
            }
        }

        private void SetPhase(PumpPhase phase)
        {
            Phase = phase;
            _remaining = GetDuration(phase);
        }
    }
}

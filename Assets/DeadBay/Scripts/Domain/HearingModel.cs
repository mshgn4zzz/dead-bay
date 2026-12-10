using System;

namespace DeadBay.Domain
{
    public class HearingModel
    {
        private const float AdjacentHallFactor = 0.62f;
        private const float PumpMaskingFactor = 0.14f;

        public float GetFootstepRadius(SurfaceKind surface, PaceKind pace)
        {
            switch (surface)
            {
                case SurfaceKind.Concrete:
                    return GetRadiusByPace(pace, 2.4f, 4.5f, 9.2f);

                case SurfaceKind.Grate:
                    return GetRadiusByPace(pace, 5f, 12f, 18f);

                case SurfaceKind.Water:
                    return GetRadiusByPace(pace, 3.8f, 10.5f, 24f);

                default:
                    throw new ArgumentOutOfRangeException(nameof(surface));
            }
        }

        public float GetAudibleRadius(float radius, int hallSeparation, bool isPumpMasking)
        {
            if (radius < 0f || float.IsNaN(radius) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            if (hallSeparation < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(hallSeparation));
            }

            float audibleRadius = radius * MathF.Pow(AdjacentHallFactor, hallSeparation);

            if (isPumpMasking)
            {
                audibleRadius *= PumpMaskingFactor;
            }

            return audibleRadius;
        }

        public bool CanHear(float radius, float distance, int hallSeparation, bool isPumpMasking)
        {
            if (distance < 0f || float.IsNaN(distance) || float.IsInfinity(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            float audibleRadius = GetAudibleRadius(radius, hallSeparation, isPumpMasking);
            return audibleRadius > 0f && distance <= audibleRadius;
        }

        private float GetRadiusByPace(PaceKind pace, float crouch, float walk, float sprint)
        {
            switch (pace)
            {
                case PaceKind.Crouch:
                    return crouch;

                case PaceKind.Walk:
                    return walk;

                case PaceKind.Sprint:
                    return sprint;

                default:
                    throw new ArgumentOutOfRangeException(nameof(pace));
            }
        }
    }
}

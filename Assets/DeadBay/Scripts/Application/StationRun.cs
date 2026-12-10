using System;
using DeadBay.Domain;

namespace DeadBay.Application
{
    public class StationRun
    {
        public const int HallCount = 3;

        private const float IntakeMaskingDuration = 8f;
        private const float SettlingMaskingDuration = 10f;
        private const float DischargeMaskingDuration = 12f;
        private const int IntakeValveRequirement = 2;
        private const int ProcessValveRequirement = 3;

        private readonly PumpCycle[] _pumps;
        private readonly int[] _valveProgress = new int[HallCount];
        private int _completedHallCount;

        public StationRun()
        {
            _pumps = new[]
            {
                new PumpCycle(IntakeMaskingDuration),
                new PumpCycle(SettlingMaskingDuration),
                new PumpCycle(DischargeMaskingDuration)
            };
        }

        public event Action Changed;

        public int CurrentHall { get; private set; }
        public RunStatus Status { get; private set; }

        public PumpPhase GetPumpPhase(int hall)
        {
            return GetPump(hall).Phase;
        }

        public float GetPumpRemaining(int hall)
        {
            return GetPump(hall).Remaining;
        }

        public float GetPumpDuration(int hall, PumpPhase phase)
        {
            return GetPump(hall).GetDuration(phase);
        }

        public bool IsPumpMasking(int hall)
        {
            return GetPump(hall).Phase == PumpPhase.Masking;
        }

        public bool HasPumpRun(int hall)
        {
            return GetPump(hall).HasMasked;
        }

        public bool IsHallComplete(int hall)
        {
            ValidateHall(hall);
            return hall < _completedHallCount;
        }

        public int GetValveRequirement(int hall)
        {
            ValidateHall(hall);
            if (hall == 0)
            {
                return IntakeValveRequirement;
            }

            return ProcessValveRequirement;
        }

        public int GetValveProgress(int hall)
        {
            ValidateHall(hall);
            return _valveProgress[hall];
        }

        public bool CanCompleteHall(int hall)
        {
            return CanOperateHall(hall) && _pumps[hall].HasMasked
                && _valveProgress[hall] == GetValveRequirement(hall);
        }

        public bool TryConfirmValve(int hall, int order)
        {
            if (CanOperateHall(hall) == false || _pumps[hall].HasMasked == false
                || order != _valveProgress[hall] || order >= GetValveRequirement(hall))
            {
                return false;
            }

            _valveProgress[hall]++;
            Changed?.Invoke();
            return true;
        }

        public bool TryStartPump(int hall)
        {
            if (CanOperateHall(hall) == false || _pumps[hall].TryStart() == false)
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        public bool TryCompleteHall(int hall)
        {
            if (CanCompleteHall(hall) == false)
            {
                return false;
            }

            _completedHallCount++;

            if (_completedHallCount < HallCount)
            {
                CurrentHall = _completedHallCount;
            }

            Changed?.Invoke();
            return true;
        }

        public bool TryTransmit()
        {
            if (Status != RunStatus.Running || _completedHallCount != HallCount)
            {
                return false;
            }

            Status = RunStatus.Transmitted;
            Changed?.Invoke();
            return true;
        }

        public void Catch()
        {
            if (Status != RunStatus.Running)
            {
                return;
            }

            Status = RunStatus.Caught;
            Changed?.Invoke();
        }

        public void Restart()
        {
            foreach (PumpCycle pump in _pumps)
            {
                pump.Reset();
            }

            Array.Clear(_valveProgress, 0, _valveProgress.Length);
            _completedHallCount = 0;
            CurrentHall = 0;
            Status = RunStatus.Running;
            Changed?.Invoke();
        }

        public void Tick(float seconds)
        {
            if (Status != RunStatus.Running)
            {
                return;
            }

            bool isPhaseChanged = false;

            foreach (PumpCycle pump in _pumps)
            {
                isPhaseChanged |= pump.Advance(seconds);
            }

            if (isPhaseChanged)
            {
                Changed?.Invoke();
            }
        }

        private bool CanOperateHall(int hall)
        {
            return Status == RunStatus.Running && hall == _completedHallCount && hall < HallCount;
        }

        private PumpCycle GetPump(int hall)
        {
            ValidateHall(hall);
            return _pumps[hall];
        }

        private void ValidateHall(int hall)
        {
            if (hall < 0 || hall >= HallCount)
            {
                throw new ArgumentOutOfRangeException(nameof(hall));
            }
        }
    }
}

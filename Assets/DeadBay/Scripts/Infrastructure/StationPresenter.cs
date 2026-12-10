using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DeadBay.Application;
using DeadBay.Domain;
using DeadBay.Presentation.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace DeadBay.Infrastructure
{
    public class StationPresenter : IStartable, ITickable, IDisposable
    {
        private const float HallLength = 44f;
        private const float InteractionDistance = 2.8f;
        private const float AimThreshold = 0.94f;
        private const float LowestPlayableHeight = -4f;

        private readonly StationRun _run;
        private readonly HearingModel _hearing;
        private readonly StationNavigation _navigation;
        private readonly FieldPlayer _player;
        private readonly StationListener _creature;
        private readonly StationAudio _audio;
        private readonly StationHud _hud;
        private readonly StationDevice[] _devices;
        private readonly CancellationTokenSource _lifetime = new();

        private HudScreen _screen;
        private StationDevice _nearby;
        private StationDevice _activeDevice;
        private bool _isDoorMoving;
        private float _doorSettling;
        private float _noise;
        private int _attempt;

        public StationPresenter(StationRun run, HearingModel hearing, StationNavigation navigation,
            FieldPlayer player, StationListener creature, StationAudio audio, StationHud hud, StationDevice[] devices)
        {
            _run = run;
            _hearing = hearing;
            _navigation = navigation;
            _player = player;
            _creature = creature;
            _audio = audio;
            _hud = hud;
            _devices = devices;
        }

        public void Start()
        {
            SetScreen(HudScreen.Title);
            ResetStation();
            _audio.Begin();
            UpdateHud();
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Tick()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                UpdateScreen(keys);
            }

            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            if (_screen == HudScreen.Playing)
            {
                TickGameplay(keys, deltaTime);
            }
            else if (_screen == HudScreen.Caught)
            {
                _player.PlayImpact(deltaTime);
            }

            SetLanternUniforms();
            UpdateHud();
        }

        private static int GetHall(Vector3 position)
        {
            return Mathf.Clamp(Mathf.FloorToInt((position.z + 4f) / HallLength), 0, StationRun.HallCount - 1);
        }

        private void UpdateScreen(Keyboard keys)
        {
            if (keys.enterKey.wasPressedThisFrame
                && (_screen == HudScreen.Title || _screen == HudScreen.Caught || _screen == HudScreen.Complete))
            {
                ResetStation();
                SetScreen(HudScreen.Playing);
                return;
            }

            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (_screen == HudScreen.Playing)
                {
                    SetScreen(HudScreen.Paused);
                }
                else if (_screen == HudScreen.Paused)
                {
                    SetScreen(HudScreen.Playing);
                }
            }

            if (_screen == HudScreen.Playing && keys.fKey.wasPressedThisFrame)
            {
                _player.ToggleLantern();
            }
        }

        private void SetScreen(HudScreen screen)
        {
            _screen = screen;
            bool isPlaying = screen == HudScreen.Playing;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = isPlaying == false;
            if (isPlaying)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }

            AudioListener.pause = screen == HudScreen.Paused;
            if (screen == HudScreen.Caught || screen == HudScreen.Complete)
            {
                foreach (StationDevice device in _devices)
                {
                    device.Silence();
                }
            }
        }

        private void ResetStation()
        {
            _attempt++;
            _run.Restart();
            _player.ResetAt(new Vector3(0f, 0.05f, -12f), 0f);
            _creature.ResetCreature();
            _audio.ResetEcho();
            foreach (StationDevice device in _devices)
            {
                device.ResetPose();
            }

            _nearby = null;
            _noise = 0f;
            _isDoorMoving = false;
            _activeDevice = null;
            Physics.SyncTransforms();
            _navigation.Rebuild();
        }

        private void TickGameplay(Keyboard keys, float deltaTime)
        {
            _run.Tick(deltaTime);
            Vector2 look = Vector2.zero;
            if (Mouse.current != null)
            {
                look = Mouse.current.delta.ReadValue();
            }

            Keyboard moveKeys = keys;
            if (_activeDevice != null)
            {
                moveKeys = null;
            }

            bool isStep = _player.Move(moveKeys, look, deltaTime);
            if (_player.Position.y < LowestPlayableHeight)
            {
                FinishCaught();
                return;
            }

            _nearby = FindDevice();
            if (keys != null && keys.eKey.wasPressedThisFrame && _activeDevice == null)
            {
                OperateDevice();
            }

            _noise = Mathf.MoveTowards(_noise, 0f, deltaTime * 1.05f);
            if (isStep)
            {
                EmitStep();
            }

            AnimateStation(deltaTime);
            _audio.Tick(deltaTime);
            if (_creature.Tick(_navigation, _player.Position, _run.CurrentHall, deltaTime))
            {
                FinishCaught();
            }
        }

        private void FinishCaught()
        {
            _run.Catch();
            SetScreen(HudScreen.Caught);
        }

        private void EmitStep()
        {
            int hall = GetHall(_player.Position);
            int separation = Mathf.Abs(hall - GetHall(_creature.Position));
            bool isMasking = _run.IsPumpMasking(hall);
            float radius = _hearing.GetFootstepRadius(_player.Surface, _player.Pace);
            float audibleRadius = _hearing.GetAudibleRadius(radius, separation, isMasking);
            _noise = Mathf.Clamp01(audibleRadius / 16f);
            float distance = Vector3.Distance(_player.Position, _creature.Position);
            if (distance <= audibleRadius)
            {
                _creature.Investigate(_player.Position);
            }

            Vector3 echo = _creature.Position + Vector3.up * 0.85f;
            _audio.Step(_player.Surface, _player.Pace, echo, isMasking, separation <= 1);
        }

        private void OperateDevice()
        {
            StationDevice device = _nearby;
            if (device == null)
            {
                return;
            }

            bool isAccepted;
            switch (device.Kind)
            {
                case DeviceKind.Pump:
                    isAccepted = _run.TryStartPump(device.Hall);
                    break;
                case DeviceKind.Valve:
                    isAccepted = _run.TryConfirmValve(device.Hall, device.Order);
                    break;
                case DeviceKind.Relay:
                    isAccepted = _run.TryCompleteHall(device.Hall);
                    if (isAccepted)
                    {
                        _isDoorMoving = true;
                        _doorSettling = 1.85f;
                    }

                    break;
                default:
                    isAccepted = _run.IsHallComplete(StationRun.HallCount - 1);
                    break;
            }

            if (isAccepted)
            {
                PlayOperation(device, _attempt, _lifetime.Token).Forget();
            }
        }

        private async UniTask PlayOperation(StationDevice device, int attempt, CancellationToken cancellationToken)
        {
            _activeDevice = device;
            _player.PlayInteraction(device.Contact, device.Kind != DeviceKind.Transmitter);
            _audio.Interact(device.Kind, device.Contact);
            float elapsed = 0f;
            do
            {
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                if (attempt != _attempt || _run.Status != RunStatus.Running)
                {
                    return;
                }

                if (_screen == HudScreen.Playing)
                {
                    elapsed += Mathf.Min(Time.deltaTime, 0.05f);
                }
            }
            while (elapsed < 0.84f);

            _activeDevice = null;
            if (device.Kind == DeviceKind.Transmitter && _run.TryTransmit())
            {
                SetScreen(HudScreen.Complete);
            }
        }

        private StationDevice FindDevice()
        {
            Transform eye = _player.Eye;
            StationDevice selected = null;
            float best = InteractionDistance;
            foreach (StationDevice device in _devices)
            {
                Vector3 toward = device.Contact - eye.position;
                float distance = toward.magnitude;
                if (distance > best || Vector3.Dot(eye.forward, toward.normalized) < AimThreshold)
                {
                    continue;
                }

                if (Physics.Raycast(eye.position, toward.normalized, distance - 0.16f, StationNavigation.SolidMask))
                {
                    continue;
                }

                selected = device;
                best = distance;
            }

            return selected;
        }

        private void AnimateStation(float deltaTime)
        {
            foreach (StationDevice device in _devices)
            {
                if (device.Kind == DeviceKind.Pump)
                {
                    PumpPhase phase = _run.GetPumpPhase(device.Hall);
                    float remaining = _run.GetPumpRemaining(device.Hall);
                    device.Show(phase, false, remaining, deltaTime);
                    continue;
                }

                bool isOn;
                if (device.Kind == DeviceKind.Transmitter)
                {
                    isOn = _activeDevice == device;
                }
                else if (device.Kind == DeviceKind.Valve)
                {
                    isOn = device.Order < _run.GetValveProgress(device.Hall);
                }
                else
                {
                    isOn = _run.IsHallComplete(device.Hall);
                }

                device.Show(PumpPhase.Idle, isOn, 0f, deltaTime);
            }

            if (_isDoorMoving)
            {
                _doorSettling -= deltaTime;
                if (_doorSettling <= 0f)
                {
                    _isDoorMoving = false;
                    Physics.SyncTransforms();
                    _navigation.Rebuild();
                }
            }
        }

        private void SetLanternUniforms()
        {
            Transform eye = _player.Eye;
            Vector3 direction = eye.forward;
            float strength = 0f;
            if (_player.IsLanternOn)
            {
                strength = 1f;
            }

            Shader.SetGlobalVector("_DeadBayLanternOrigin", eye.position);
            Shader.SetGlobalVector("_DeadBayLanternDirection",
                new Vector4(direction.x, direction.y, direction.z, strength));
        }

        private void UpdateHud()
        {
            int hall = _run.CurrentHall;
            string objective = GetObjective(hall);
            float pump = 0f;
            int playerHall = GetHall(_player.Position);
            if (_run.IsPumpMasking(playerHall))
            {
                pump = _run.GetPumpRemaining(playerHall) / _run.GetPumpDuration(playerHall, PumpPhase.Masking);
            }

            _hud.Refresh(new HudFrame(_screen, hall + 1, objective, GetPrompt(), _noise, pump, _player.IsLanternOn));
        }

        private string GetObjective(int hall)
        {
            if (_run.IsHallComplete(StationRun.HallCount - 1))
            {
                return "Передайте аварийный сигнал";
            }

            if (_run.HasPumpRun(hall) == false)
            {
                return "Запустите насос";
            }

            int valve = _run.GetValveProgress(hall);
            foreach (StationDevice device in _devices)
            {
                if (device.Kind == DeviceKind.Valve && device.Hall == hall && device.Order == valve)
                {
                    return device.Title;
                }
            }

            return "Подтвердите контур на выходе";
        }

        private string GetPrompt()
        {
            if (_nearby == null || _activeDevice != null)
            {
                return string.Empty;
            }

            if (_nearby.Kind == DeviceKind.Transmitter)
            {
                if (_run.IsHallComplete(StationRun.HallCount - 1))
                {
                    return "Передать сигнал";
                }

                return string.Empty;
            }

            int hall = _nearby.Hall;
            if (_run.IsHallComplete(hall) || _run.CurrentHall != hall)
            {
                return string.Empty;
            }

            if (_nearby.Kind == DeviceKind.Relay)
            {
                if (_run.CanCompleteHall(hall))
                {
                    return "Подтвердить контур";
                }

                return string.Empty;
            }

            if (_nearby.Kind == DeviceKind.Valve)
            {
                if (_run.HasPumpRun(hall) && _nearby.Order == _run.GetValveProgress(hall))
                {
                    return "Открыть задвижку";
                }

                return string.Empty;
            }

            if (_run.GetPumpPhase(hall) == PumpPhase.Idle)
            {
                return "Запустить насос";
            }

            return string.Empty;
        }
    }
}

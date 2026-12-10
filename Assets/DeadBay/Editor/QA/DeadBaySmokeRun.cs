using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DeadBay.Application;
using DeadBay.Domain;
using DeadBay.Infrastructure;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;
using EngineApplication = UnityEngine.Application;
using Object = UnityEngine.Object;

namespace DeadBay.Editor.QA
{
    public class DeadBaySmokeRun
    {
        private const float SimulationRate = 60f;
        private const float MinimumWalkDistance = 0.25f;
        private const float MaximumPauseDrift = 0.035f;
        private const float LampTolerance = 0.03f;
        private const float DeviceApproach = 1.9f;
        private const int TimeoutSeconds = 120;
        private const int AnimationFrames = 90;
        private const string LanternName = "Field Lantern";
        private const string SignalLampName = "P01 Signal Lamp";

        private readonly string _captureDirectory;
        private readonly List<string> _errors = new List<string>();
        private readonly DateTime _deadline = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
        private readonly Stack<IEnumerator> _steps = new Stack<IEnumerator>();
        private Keyboard _keyboard;
        private int _lastFrame = -1;

        public DeadBaySmokeRun(string captureDirectory)
        {
            _captureDirectory = captureDirectory;
        }

        public void Start()
        {
            EditorApplication.update += OnUpdate;
            EngineApplication.logMessageReceived += OnLogReceived;
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

        private static Light FindLight(string name)
        {
            GameObject anchor = GameObject.Find(name);
            Ensure(anchor != null, $"The {name} object is missing.");
            Light light = anchor.GetComponentInChildren<Light>(true);
            Ensure(light != null, $"The {name} object has no Light.");
            return light;
        }

        private static StationDevice FindDevice(DeviceKind kind, int hall, int order = 0)
        {
            StationDevice[] devices = Object.FindObjectsByType<StationDevice>();
            foreach (StationDevice device in devices)
            {
                bool isMatch = device.Kind == kind && (kind == DeviceKind.Transmitter || device.Hall == hall);
                if (isMatch && (kind != DeviceKind.Valve || device.Order == order))
                {
                    return device;
                }
            }

            throw new InvalidOperationException($"Missing {kind} for hall {hall + 1}.");
        }

        private static void SetApproach(FieldPlayer player, StationDevice device)
        {
            Vector3 offset = Vector3.back * DeviceApproach;
            if (device.Kind == DeviceKind.Pump && device.Hall > 0)
            {
                offset = new Vector3(1.75f, 0f, -1.15f);
            }

            if (device.Kind == DeviceKind.Valve)
            {
                offset = Vector3.left * (Mathf.Sign(device.Contact.x) * DeviceApproach);
            }

            Vector3 position = device.Contact + offset;
            position.y = 0.02f;
            float yaw = Mathf.Atan2(-offset.x, -offset.z) * Mathf.Rad2Deg;
            player.ResetAt(position, yaw);
            Physics.SyncTransforms();
        }

        private static AudioSource FindPumpMotor()
        {
            foreach (AudioSource source in Object.FindObjectsByType<AudioSource>())
            {
                if (source.gameObject.name.StartsWith("Pump P03", StringComparison.Ordinal))
                {
                    return source;
                }
            }

            return null;
        }

        private static bool IsLightOn(Light light)
        {
            return light.isActiveAndEnabled && light.intensity > 0.01f;
        }

        private static float GetHorizontalDistance(Vector3 first, Vector3 second)
        {
            Vector2 start = new Vector2(first.x, first.z);
            Vector2 end = new Vector2(second.x, second.z);
            return Vector2.Distance(start, end);
        }

        private static void Ensure(bool isSatisfied, string message)
        {
            if (isSatisfied == false)
            {
                throw new InvalidOperationException(message);
            }
        }

        private void OnUpdate()
        {
            try
            {
                Ensure(DateTime.UtcNow < _deadline, "Timed out waiting for the Play Mode scenario.");
                if (EditorApplication.isPlaying == false || Time.frameCount == _lastFrame)
                {
                    return;
                }

                _lastFrame = Time.frameCount;
                if (_keyboard == null)
                {
                    Time.captureDeltaTime = 1f / SimulationRate;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode =
                        InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    _keyboard = InputSystem.AddDevice<Keyboard>();
                    _steps.Push(ExerciseGame());
                }

                if (AdvanceSteps() == false)
                {
                    Ensure(_errors.Count == 0, "Unity logged errors during Play Mode:\n" + string.Join("\n", _errors));
                    Finish(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private void OnLogReceived(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
            {
                _errors.Add(message);
            }
        }

        private bool AdvanceSteps()
        {
            while (_steps.Count > 0)
            {
                IEnumerator step = _steps.Peek();
                if (step.MoveNext() == false)
                {
                    _steps.Pop();
                    continue;
                }

                if (step.Current is IEnumerator innerStep)
                {
                    _steps.Push(innerStep);
                    continue;
                }

                return true;
            }

            return false;
        }

        private IEnumerator ExerciseGame()
        {
            yield return WaitFrames(60);
            Ensure(SceneManager.GetActiveScene().path == DeadBaySmoke.ScenePath, "The station scene is not active.");
            Ensure(GraphicsSettings.currentRenderPipeline != null, "The station is running without a render pipeline.");
            Camera camera = Camera.main;
            Ensure(camera != null, "The station has no active main camera.");
            FieldPlayer player = camera.GetComponentInParent<FieldPlayer>();
            Ensure(player != null, "The main camera has no field player.");
            LifetimeScope scope = Object.FindAnyObjectByType<LifetimeScope>();
            Ensure(scope != null && scope.Container != null, "The station DI scope is not active.");
            StationRun run = scope.Container.Resolve<StationRun>();
            Vector3 spawn = player.Position;
            Capture(camera, "01-title");

            yield return Press(Key.Enter);
            yield return WaitFrames(65);
            Capture(camera, "02-arrival");
            ExerciseRoutes();
            yield return ExerciseMovement(camera, player);
            yield return ExerciseLantern();
            yield return ExerciseStation(camera, player, run);
            yield return ExerciseDetection(camera, player, run);

            yield return Press(Key.Enter);
            yield return WaitFrames(AnimationFrames);
            Ensure(run.Status == RunStatus.Running && run.CurrentHall == 0, "Enter did not restart the station.");
            Ensure(GetHorizontalDistance(spawn, player.Position) < 0.1f, "Restart did not restore the player spawn.");
            for (int hall = 0; hall < StationRun.HallCount; hall++)
            {
                Ensure(run.IsHallComplete(hall) == false && run.GetPumpPhase(hall) == PumpPhase.Idle
                    && run.GetValveProgress(hall) == 0,
                    $"Restart left hall {hall + 1} in a modified state.");
            }

            Debug.Log("Dead Bay smoke passed: routes, input, pause, lantern, three relays, signal, pursuit and restart.");
        }

        private void ExerciseRoutes()
        {
            for (int hall = 0; hall < StationRun.HallCount; hall++)
            {
                float offset = hall * 44f;
                SurfaceKind loud = SurfaceKind.Water;
                if (hall == 0)
                {
                    loud = SurfaceKind.Grate;
                }

                Vector3 begin = new(0f, 0f, offset + 4.65f);
                Vector3 end = new(0f, 0f, offset + 29.8f);
                Vector3 sideBegin = begin + Vector3.left * 6.78f;
                Vector3 sideEnd = end + Vector3.left * 6.78f;
                Ensure(IsClearLane(begin, end), $"Hall {hall + 1} has a blocked direct route.");
                Ensure(IsClearLane(begin, sideBegin) && IsClearLane(sideBegin, sideEnd)
                    && IsClearLane(sideEnd, end), $"Hall {hall + 1} has a blocked concrete route.");

                Vector3 directSurface = new(0f, 0.18f, offset + 15f);
                Vector3 concreteSurface = directSurface + Vector3.left * 6.78f;
                Ensure(ReadSurface(directSurface) == loud, $"Hall {hall + 1} uses the wrong direct-route surface.");
                Ensure(ReadSurface(concreteSurface) == SurfaceKind.Concrete,
                    $"Hall {hall + 1} has an incorrectly flagged quiet lane.");
            }
        }

        private IEnumerator ExerciseDetection(Camera camera, FieldPlayer player, StationRun run)
        {
            yield return Press(Key.Enter);
            yield return WaitFrames(20);
            StationListener creature = Object.FindAnyObjectByType<StationListener>();
            Ensure(creature != null, "The station has no listener.");
            player.ResetAt(new Vector3(0f, 0.05f, 7f), 0f);
            creature.transform.position = new Vector3(5.5f, 0f, 9.2f);
            Physics.SyncTransforms();
            SetKeys(Key.W, Key.LeftShift);
            yield return WaitFrames(23);
            SetKeys();
            yield return null;
            Ensure(creature.IsAlert, "Sprinting over the grate did not draw the listener.");

            creature.transform.position = player.Position + Vector3.forward * 0.68f;
            Physics.SyncTransforms();
            yield return WaitFrames(60);
            Ensure(run.Status == RunStatus.Caught, "Standing in the listener's reach did not end the run.");
            Capture(camera, "09-caught");
        }

        private bool IsClearLane(Vector3 start, Vector3 end)
        {
            Vector3 direction = end - start;
            return Physics.SphereCast(start + Vector3.up * 0.82f, 0.31f,
                direction.normalized, out _, direction.magnitude, StationNavigation.SolidMask) == false;
        }

        private SurfaceKind ReadSurface(Vector3 floor)
        {
            if (Physics.Raycast(floor, Vector3.down, out RaycastHit hit, 0.5f, StationFloor.Mask)
                && hit.collider.TryGetComponent(out StationFloor surface))
            {
                return surface.Kind;
            }

            return SurfaceKind.Concrete;
        }

        private IEnumerator ExerciseMovement(Camera camera, FieldPlayer player)
        {
            Vector3 start = player.Position;
            SetKeys(Key.W);
            yield return WaitFrames(45);
            SetKeys();
            yield return null;
            float walkDistance = GetHorizontalDistance(start, player.Position);
            Ensure(walkDistance > MinimumWalkDistance, $"W moved the player only {walkDistance:F3} metres.");

            yield return Press(Key.Escape);
            yield return WaitFrames(20);
            Vector3 paused = player.Position;
            SetKeys(Key.W);
            yield return WaitFrames(35);
            SetKeys();
            float pauseDrift = GetHorizontalDistance(paused, player.Position);
            Ensure(pauseDrift < MaximumPauseDrift, $"W moved the paused player {pauseDrift:F3} metres.");
            Capture(camera, "03-pause");

            yield return Press(Key.Escape);
            yield return WaitFrames(20);
            SetKeys(Key.W);
            yield return WaitFrames(35);
            SetKeys();
            yield return null;
            float resumedWalk = GetHorizontalDistance(paused, player.Position);
            Ensure(resumedWalk > MinimumWalkDistance, "Player movement did not resume after leaving pause.");
        }

        private IEnumerator ExerciseLantern()
        {
            Light lantern = FindLight(LanternName);
            bool isLanternOn = IsLightOn(lantern);
            yield return Press(Key.F);
            yield return WaitFrames(12);
            Ensure(IsLightOn(lantern) != isLanternOn, "F did not change the lantern state.");
            yield return Press(Key.F);
            yield return WaitFrames(12);
            Ensure(IsLightOn(lantern) == isLanternOn, "The lantern state did not return after a second F press.");
        }

        private IEnumerator ExerciseStation(Camera camera, FieldPlayer player, StationRun run)
        {
            StationDevice transmitter = FindDevice(DeviceKind.Transmitter, 0);
            SetApproach(player, transmitter);
            yield return WaitFrames(3);
            yield return Press(Key.E);
            yield return WaitFrames(AnimationFrames);
            Ensure(run.Status == RunStatus.Running && run.CurrentHall == 0,
                "The transmitter completed the mission before the three relays were armed.");

            for (int hall = 0; hall < StationRun.HallCount; hall++)
            {
                StationDevice relay = FindDevice(DeviceKind.Relay, hall);
                SetApproach(player, relay);
                yield return WaitFrames(3);
                yield return Press(Key.E);
                yield return WaitFrames(AnimationFrames);
                Ensure(run.IsHallComplete(hall) == false, $"Hall {hall + 1} accepted its relay before the pump ran.");

                StationDevice pump = FindDevice(DeviceKind.Pump, hall);
                SetApproach(player, pump);
                yield return WaitFrames(3);
                yield return ExercisePump(camera, run, hall);
                yield return ExerciseValves(camera, player, run, hall);

                SetApproach(player, relay);
                yield return WaitFrames(3);
                yield return Press(Key.E);
                yield return WaitFrames(AnimationFrames);
                Ensure(run.IsHallComplete(hall), $"Hall {hall + 1} did not accept its relay after the pump ran.");
            }

            StationDevice lastPump = FindDevice(DeviceKind.Pump, StationRun.HallCount - 1);
            AudioSource pumpSource = FindPumpMotor();
            Ensure(run.IsPumpMasking(lastPump.Hall), "The last pump did not mask sound at transmission.");
            Ensure(pumpSource != null && pumpSource.isPlaying, "The last pump has no audible masking loop.");
            SetApproach(player, transmitter);
            yield return WaitFrames(3);
            yield return Press(Key.E);
            yield return WaitFrames(AnimationFrames);
            Ensure(run.Status == RunStatus.Transmitted, "The transmitter rejected the three armed relays.");
            Ensure(pumpSource.isPlaying == false, "The masking loop kept running under the completion screen.");
            yield return WaitFrames(60);
            Capture(camera, "08-transmitted");
        }

        private IEnumerator ExerciseValves(Camera camera, FieldPlayer player, StationRun run, int hall)
        {
            StationDevice wrongValve = FindDevice(DeviceKind.Valve, hall, 1);
            SetApproach(player, wrongValve);
            yield return WaitFrames(4);
            yield return Press(Key.E);
            Ensure(run.GetValveProgress(hall) == 0, $"Hall {hall + 1} accepted a valve out of sequence.");

            for (int order = 0; order < run.GetValveRequirement(hall); order++)
            {
                StationDevice valve = FindDevice(DeviceKind.Valve, hall, order);
                SetApproach(player, valve);
                yield return WaitFrames(4);
                yield return Press(Key.E);
                yield return WaitFrames(AnimationFrames);
                Ensure(run.GetValveProgress(hall) == order + 1, $"Valve {order + 1} did not open in hall {hall + 1}.");
                if (hall == 1 && order == 0)
                {
                    Capture(camera, "10-valve");
                }
            }
        }

        private IEnumerator ExercisePump(Camera camera, StationRun run, int hall)
        {
            Light signalLamp = null;
            float idleIntensity = 0f;
            if (hall == 0)
            {
                signalLamp = FindLight(SignalLampName);
                idleIntensity = signalLamp.intensity;
                Capture(camera, "04-pump-idle");
            }
            else
            {
                int captureIndex = hall + 5;
                FieldPlayer player = camera.GetComponentInParent<FieldPlayer>();
                Vector3 approach = player.Position;
                float approachYaw = player.transform.eulerAngles.y;
                float z = hall * 44f + 4.65f;
                player.ResetAt(new Vector3(0f, 0.02f, z), -7f);
                yield return WaitFrames(16);
                Capture(camera, $"0{captureIndex}-hall-{hall + 1}");
                player.ResetAt(approach, approachYaw);
                yield return WaitFrames(4);
            }

            yield return Press(Key.E);
            yield return WaitFrames(25);
            Ensure(run.GetPumpPhase(hall) == PumpPhase.Starting, $"Pump {hall + 1} did not enter its starting phase.");
            yield return WaitFrames(95);
            Ensure(run.GetPumpPhase(hall) == PumpPhase.Masking, $"Pump {hall + 1} did not reach masking phase.");
            if (signalLamp == null)
            {
                yield break;
            }

            yield return WaitFrames(18);
            Ensure(signalLamp.intensity > idleIntensity + LampTolerance, "The first pump signal lamp did not light.");
            Capture(camera, "05-pump-running");
            yield return Press(Key.Escape);
            yield return WaitFrames(6);
            float pausedWindow = run.GetPumpRemaining(hall);
            yield return WaitFrames(65);
            float pauseDrain = Mathf.Abs(run.GetPumpRemaining(hall) - pausedWindow);
            Ensure(pauseDrain <= 0.03f, $"Pause consumed {pauseDrain:F2} seconds of the masking window.");
            yield return Press(Key.Escape);

            for (int frame = 0; frame < 900 && run.GetPumpPhase(hall) != PumpPhase.Cooldown; frame++)
            {
                yield return null;
            }

            Ensure(run.GetPumpPhase(hall) == PumpPhase.Cooldown, "The first pump never left masking phase.");
            yield return WaitFrames(30);
            Ensure(Mathf.Abs(signalLamp.intensity - idleIntensity) <= LampTolerance,
                "The first pump signal lamp did not return to idle brightness.");
        }

        private IEnumerator Press(Key key)
        {
            SetKeys(key);
            yield return null;
            SetKeys();
            yield return null;
        }

        private void SetKeys(params Key[] keys)
        {
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        private void Capture(Camera camera, string name)
        {
            if (string.IsNullOrEmpty(_captureDirectory))
            {
                return;
            }

            Directory.CreateDirectory(_captureDirectory);
            DeadBaySmokeCapture.Write(camera, Path.Combine(_captureDirectory, $"{name}.png"));
        }

        private void Finish(int exitCode)
        {
            EditorApplication.update -= OnUpdate;
            EngineApplication.logMessageReceived -= OnLogReceived;
            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
            }

            SessionState.EraseBool(DeadBaySmoke.ArmedSessionKey);
            SessionState.EraseString(DeadBaySmoke.CaptureSessionKey);
            EditorApplication.Exit(exitCode);
        }
    }
}

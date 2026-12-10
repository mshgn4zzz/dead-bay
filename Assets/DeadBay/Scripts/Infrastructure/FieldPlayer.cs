using DeadBay.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadBay.Infrastructure
{
    [RequireComponent(typeof(CharacterController))]
    public class FieldPlayer : MonoBehaviour
    {
        private const float Gravity = -22f;
        private const float StepLength = 1.65f;
        private const float MouseSensitivity = 0.095f;
        private const float StandingHeight = 1.64f;
        private const float CrouchedHeight = 1.13f;

        [SerializeField] private Camera _camera;
        [SerializeField] private Light _lantern;
        [SerializeField] private Transform _fieldGear;
        [SerializeField] private PoseableSleeve _sleeve;

        private CharacterController _controller;
        private float _pitch;
        private float _verticalVelocity;
        private float _stepDistance;
        private float _stridePhase;
        private float _cameraHeight = StandingHeight;
        private float _stepKick;
        private float _impactTime;
        private Vector2 _localMotion;
        private StationFloor _floor;

        public Transform Eye => _camera.transform;
        public Camera Camera => _camera;
        public bool IsLanternOn => _lantern.enabled;
        public Vector3 Position => transform.position;
        public PaceKind Pace { get; private set; }
        public SurfaceKind Surface { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        public void SetUp(Camera playerCamera, Light lantern, Transform fieldGear, PoseableSleeve sleeve)
        {
            _camera = playerCamera;
            _lantern = lantern;
            _fieldGear = fieldGear;
            _sleeve = sleeve;
        }

        public void ResetAt(Vector3 position, float yaw)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = true;
            _pitch = 0f;
            _verticalVelocity = 0f;
            _stepDistance = 0f;
            _stridePhase = 0f;
            _stepKick = 0f;
            _impactTime = 0f;
            _cameraHeight = StandingHeight;
            _camera.transform.SetLocalPositionAndRotation(new Vector3(0f, StandingHeight, 0f), Quaternion.identity);
            _lantern.enabled = true;
            _sleeve.Cancel();
        }

        public void ToggleLantern()
        {
            _lantern.enabled = _lantern.enabled == false;
        }

        public bool Move(Keyboard keyboard, Vector2 mouse, float deltaTime)
        {
            transform.Rotate(0f, mouse.x * MouseSensitivity, 0f);
            _pitch = Mathf.Clamp(_pitch - mouse.y * MouseSensitivity, -76f, 76f);

            Vector2 steer = Vector2.zero;
            if (keyboard != null)
            {
                steer = ReadSteering(keyboard);
                Pace = ReadPace(keyboard);
            }

            ApplyStance(deltaTime);
            Vector3 direction = transform.right * steer.x + transform.forward * steer.y;
            float speed = GetSpeed(Pace);
            Vector3 start = transform.position;
            if (_controller.isGrounded)
            {
                _verticalVelocity = -1.5f;
            }

            _verticalVelocity += Gravity * deltaTime;
            direction = direction * speed + Vector3.up * _verticalVelocity;
            _controller.Move(direction * deltaTime);
            Vector3 travelled = transform.position - start;
            travelled.y = 0f;
            float distance = travelled.magnitude;
            UpdateSurface();

            _stepDistance += distance;
            _stridePhase += distance * 3.8f;
            bool isStep = _stepDistance >= StepLength && _controller.isGrounded;
            if (isStep)
            {
                _stepDistance -= StepLength;
                _stepKick = 1f;
            }

            AnimateView(steer, mouse, distance, deltaTime);
            return isStep;
        }

        public void PlayInteraction(Vector3 handle, bool isHeavy)
        {
            _sleeve.Reach(handle, isHeavy);
        }

        public void PlayImpact(float deltaTime)
        {
            _impactTime += deltaTime;
            if (_impactTime < 0.23f)
            {
                float drop = Mathf.SmoothStep(0f, 1f, _impactTime / 0.23f);
                _camera.transform.localRotation = Quaternion.Euler(_pitch + 8f * drop, 0f, -23f * drop);
                _camera.transform.localPosition = Vector3.up * (_cameraHeight - 0.45f * drop);
            }

            if (_impactTime >= 0.08f)
            {
                _lantern.enabled = false;
            }
        }

        private static Vector2 ReadSteering(Keyboard keyboard)
        {
            Vector2 steer = Vector2.zero;
            if (keyboard.wKey.isPressed)
            {
                steer.y += 1f;
            }

            if (keyboard.sKey.isPressed)
            {
                steer.y -= 1f;
            }

            if (keyboard.aKey.isPressed)
            {
                steer.x -= 1f;
            }

            if (keyboard.dKey.isPressed)
            {
                steer.x += 1f;
            }

            return Vector2.ClampMagnitude(steer, 1f);
        }

        private static PaceKind ReadPace(Keyboard keyboard)
        {
            if (keyboard.ctrlKey.isPressed)
            {
                return PaceKind.Crouch;
            }

            if (keyboard.shiftKey.isPressed)
            {
                return PaceKind.Sprint;
            }

            return PaceKind.Walk;
        }

        private static float GetSpeed(PaceKind pace)
        {
            switch (pace)
            {
                case PaceKind.Crouch:
                    return 1.52f;
                case PaceKind.Sprint:
                    return 5.2f;
                default:
                    return 2.85f;
            }
        }

        private void ApplyStance(float deltaTime)
        {
            float target = StandingHeight;
            if (Pace == PaceKind.Crouch)
            {
                target = CrouchedHeight;
            }

            _cameraHeight = Mathf.MoveTowards(_cameraHeight, target, 2.3f * deltaTime);
            _controller.height = _cameraHeight + 0.14f;
            _controller.center = Vector3.up * (_controller.height * 0.5f);
        }

        private void UpdateSurface()
        {
            Surface = SurfaceKind.Concrete;
            Vector3 foot = transform.position + Vector3.up * 0.24f;
            if (Physics.Raycast(foot, Vector3.down, out RaycastHit hit, 0.65f, StationFloor.Mask)
                && hit.collider.TryGetComponent(out _floor))
            {
                Surface = _floor.Kind;
            }
        }

        private void AnimateView(Vector2 steering, Vector2 mouse, float distance, float deltaTime)
        {
            _stepKick = Mathf.MoveTowards(_stepKick, 0f, deltaTime * 4f);
            _localMotion = Vector2.Lerp(_localMotion, steering, 1f - Mathf.Exp(-8f * deltaTime));
            float bob = Mathf.Sin(_stridePhase * 2f) * 0.017f * _localMotion.magnitude - _stepKick * 0.016f;
            float roll = _localMotion.x * -1.2f + Mathf.Sin(_stridePhase) * 0.55f * _localMotion.magnitude;
            _camera.transform.SetLocalPositionAndRotation(
                new Vector3(0f, _cameraHeight + bob, 0f), Quaternion.Euler(_pitch, 0f, roll));
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, 64f + Mathf.Min(6f, distance * 32f),
                1f - Mathf.Exp(-6f * deltaTime));
            Quaternion sway = Quaternion.Euler(
                Mathf.Clamp(-mouse.y * 0.18f, -5f, 5f) + bob * 60f,
                Mathf.Clamp(mouse.x * 0.18f, -5f, 5f), _localMotion.x * 3f);
            _fieldGear.localRotation = Quaternion.Slerp(_fieldGear.localRotation, sway, 0.15f);
            _sleeve.Animate(deltaTime);
        }
    }
}

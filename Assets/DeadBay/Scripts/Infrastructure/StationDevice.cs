using DeadBay.Domain;
using UnityEngine;

namespace DeadBay.Infrastructure
{
    public class StationDevice : MonoBehaviour
    {
        private const string EmissionName = "_EmissionColor";

        [SerializeField] private DeviceKind _kind;
        [SerializeField] private int _hall;
        [SerializeField] private int _order;
        [SerializeField] private string _title;
        [SerializeField] private Transform _handle;
        [SerializeField] private Light _signal;
        [SerializeField] private Renderer _lens;
        [SerializeField] private Transform _motor;
        [SerializeField] private Transform _door;
        [SerializeField] private AudioSource _source;

        private MaterialPropertyBlock _lensProperties;
        private Quaternion _handleRest;
        private Vector3 _doorRest;
        private Vector3 _motorRest;
        private float _turn;
        private float _lift;
        private float _signalLevel;
        private float _rumble;
        private float _clock;

        public DeviceKind Kind => _kind;
        public int Hall => _hall;
        public int Order => _order;
        public string Title => _title;
        public Vector3 Contact => _handle.position;

        private void Awake()
        {
            _lensProperties = new MaterialPropertyBlock();
            _handleRest = _handle.localRotation;
            if (_door != null)
            {
                _doorRest = _door.localPosition;
            }

            if (_motor != null)
            {
                _motorRest = _motor.localPosition;
            }
        }

        public void SetUp(DeviceKind kind, int hall, Transform handle, Light signal, Renderer lens,
            Transform motor, Transform door, AudioSource source, int order = 0, string title = null)
        {
            _kind = kind;
            _hall = hall;
            _order = order;
            _title = title;
            _handle = handle;
            _signal = signal;
            _lens = lens;
            _motor = motor;
            _door = door;
            _source = source;
        }

        public void Show(PumpPhase phase, bool isComplete, float remaining, float deltaTime)
        {
            _clock += deltaTime;
            bool isRunning = phase == PumpPhase.Masking;
            bool isStarting = phase == PumpPhase.Starting;
            bool isOn = isRunning || isComplete;
            float turn = 0f;
            float brightness = 0.09f;
            float rumble = 0f;
            if (isOn || isStarting)
            {
                turn = 1f;
            }

            if (isOn)
            {
                brightness = 1f;
                if (isRunning && remaining < 2.2f)
                {
                    brightness = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_clock * 8f));
                }
            }

            if (isStarting)
            {
                brightness = 0.1f + 0.23f * Mathf.Abs(Mathf.Sin(_clock * 31f));
                rumble = 0.63f;
            }

            if (isRunning)
            {
                rumble = 1f;
            }

            _turn = Mathf.MoveTowards(_turn, turn, deltaTime * 3.1f);
            _signalLevel = Mathf.MoveTowards(_signalLevel, brightness, deltaTime * 5f);
            _rumble = Mathf.MoveTowards(_rumble, rumble, deltaTime * 1.7f);
            float travel = Mathf.SmoothStep(0f, 1f, _turn);
            Vector3 rotation = new(-54f * travel, 0f, 0f);
            if (_kind == DeviceKind.Valve)
            {
                rotation = new Vector3(0f, 0f, -125f * travel);
            }

            _handle.localRotation = _handleRest * Quaternion.Euler(rotation);
            _signal.intensity = _signalLevel * 0.13f;
            _lensProperties.SetColor(EmissionName, _signal.color.linear * (_signalLevel * 4.8f));
            _lens.SetPropertyBlock(_lensProperties);
            AnimateMotor();
            AnimateDoor(isComplete, deltaTime);
        }

        public void ResetPose()
        {
            _turn = 0f;
            _lift = 0f;
            _clock = 0f;
            _signalLevel = 0f;
            _rumble = 0f;
            Silence();
            Show(PumpPhase.Idle, false, 0f, 0f);
        }

        public void Silence()
        {
            if (_source != null)
            {
                _source.Stop();
            }
        }

        private void AnimateMotor()
        {
            if (_motor == null)
            {
                return;
            }

            Vector3 vibration = new(Mathf.Sin(_clock * 89f), Mathf.Cos(_clock * 119f), 0f);
            _motor.localPosition = _motorRest + vibration * (_rumble * 0.022f);
            _source.volume = _rumble * 0.94f;
            _source.pitch = 0.69f + _rumble * 0.31f;
            if (_source.isPlaying == false && _rumble > 0.02f && _source.clip != null)
            {
                _source.Play();
            }

            if (_rumble <= 0.02f && _source.isPlaying)
            {
                _source.Stop();
            }
        }

        private void AnimateDoor(bool isOpen, float deltaTime)
        {
            if (_door == null)
            {
                return;
            }

            float destination = 0f;
            if (isOpen)
            {
                destination = 1f;
            }

            _lift = Mathf.MoveTowards(_lift, destination, deltaTime * 0.57f);
            float height = Mathf.SmoothStep(0f, 1f, _lift) * 3.1f;
            if (_lift > 0.12f && _lift < 0.48f)
            {
                height += Mathf.Sin(_lift * 85f) * 0.055f;
            }

            _door.localPosition = _doorRest + Vector3.up * height;
        }
    }
}

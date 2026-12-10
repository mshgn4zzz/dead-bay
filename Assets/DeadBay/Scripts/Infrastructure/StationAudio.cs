using DeadBay.Domain;
using UnityEngine;

namespace DeadBay.Infrastructure
{
    public class StationAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource _operator;
        [SerializeField] private AudioSource _echo;
        [SerializeField] private AudioSource _foley;
        [SerializeField] private AudioSource _roomTone;
        [SerializeField] private AudioClip[] _concrete;
        [SerializeField] private AudioClip[] _grating;
        [SerializeField] private AudioClip[] _water;
        [SerializeField] private AudioClip _lever;
        [SerializeField] private AudioClip _door;
        [SerializeField] private AudioClip _signal;

        private AudioClip _previousStep;
        private AudioClip _pendingEcho;
        private Vector3 _echoPosition;
        private float _echoDelay;

        public void SetUp(AudioSource operatorSource, AudioSource echo, AudioSource foley,
            AudioSource roomTone, AudioClip[] concrete, AudioClip[] grating, AudioClip[] water,
            AudioClip lever, AudioClip door, AudioClip signal)
        {
            _operator = operatorSource;
            _echo = echo;
            _foley = foley;
            _roomTone = roomTone;
            _concrete = concrete;
            _grating = grating;
            _water = water;
            _lever = lever;
            _door = door;
            _signal = signal;
        }

        public void Begin()
        {
            if (_roomTone.clip != null && _roomTone.isPlaying == false)
            {
                _roomTone.Play();
            }
        }

        public void ResetEcho()
        {
            _echo.Stop();
            _operator.Stop();
            _foley.Stop();
            _previousStep = null;
            _pendingEcho = null;
        }

        public void Step(SurfaceKind surface, PaceKind pace, Vector3 echoPosition,
            bool isMasked, bool isEchoInRange)
        {
            AudioClip[] clips = _concrete;
            switch (surface)
            {
                case SurfaceKind.Grate:
                    clips = _grating;
                    break;
                case SurfaceKind.Water:
                    clips = _water;
                    break;
            }

            if (clips.Length == 0)
            {
                return;
            }

            int index = Random.Range(0, clips.Length);
            if (clips.Length > 1 && clips[index] == _previousStep)
            {
                index = (index + 1) % clips.Length;
            }

            AudioClip clip = clips[index];
            _previousStep = clip;
            float volume = 0.42f;
            if (pace == PaceKind.Sprint)
            {
                volume = 0.77f;
            }
            else if (pace == PaceKind.Crouch)
            {
                volume = 0.24f;
            }

            if (isMasked)
            {
                volume *= 0.43f;
                _pendingEcho = null;
            }

            _operator.pitch = Random.Range(0.94f, 1.06f);
            _operator.PlayOneShot(clip, volume);
            if (isMasked == false && isEchoInRange && _pendingEcho == null)
            {
                _pendingEcho = clip;
                _echoPosition = echoPosition;
                _echoDelay = Random.Range(0.29f, 0.49f);
            }
        }

        public void Interact(DeviceKind kind, Vector3 position)
        {
            _foley.transform.position = position;
            AudioClip clip;
            switch (kind)
            {
                case DeviceKind.Pump:
                case DeviceKind.Valve:
                    clip = _lever;
                    break;
                case DeviceKind.Relay:
                    clip = _door;
                    break;
                default:
                    clip = _signal;
                    break;
            }

            if (clip != null)
            {
                _foley.PlayOneShot(clip, 0.78f);
            }
        }

        public void Tick(float deltaTime)
        {
            if (_pendingEcho == null)
            {
                return;
            }

            _echoDelay -= deltaTime;
            if (_echoDelay > 0f)
            {
                return;
            }

            _echo.transform.position = _echoPosition;
            _echo.pitch = 0.72f;
            _echo.PlayOneShot(_pendingEcho, 0.62f);
            _pendingEcho = null;
        }
    }
}

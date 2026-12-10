using System.Collections.Generic;
using UnityEngine;

namespace DeadBay.Infrastructure
{
    public class StationListener : MonoBehaviour
    {
        private const float AlertDuration = 12f;
        private const float CatchRadius = 1.1f;

        [SerializeField] private Transform _spine;
        [SerializeField] private Transform _leftArm;
        [SerializeField] private Transform _rightArm;
        [SerializeField] private Transform _leftLeg;
        [SerializeField] private Transform _rightLeg;
        [SerializeField] private Vector3[] _patrolPoints;

        private readonly List<Vector3> _path = new();
        private Vector3 _destination;
        private int _pathIndex;
        private int _patrolIndex;
        private float _alertTime;
        private float _repathTime;
        private float _idleTime;
        private float _phase;

        public Vector3 Position => transform.position;
        public bool IsAlert => _alertTime > 0f;

        public void SetUp(Transform spine, Transform leftArm, Transform rightArm,
            Transform leftLeg, Transform rightLeg, Vector3[] patrolPoints)
        {
            _spine = spine;
            _leftArm = leftArm;
            _rightArm = rightArm;
            _leftLeg = leftLeg;
            _rightLeg = rightLeg;
            _patrolPoints = patrolPoints;
        }

        public void ResetCreature()
        {
            _alertTime = 0f;
            _repathTime = 0f;
            _idleTime = 2.6f;
            _phase = 0f;
            _pathIndex = 0;
            _patrolIndex = 0;
            _path.Clear();
            transform.SetPositionAndRotation(_patrolPoints[0], Quaternion.Euler(0f, 175f, 0f));
            _destination = Position;
            Animate(0f);
        }

        public void Investigate(Vector3 position)
        {
            _alertTime = AlertDuration;
            _destination = position;
            _repathTime = Mathf.Min(_repathTime, 0.16f);
            _idleTime = 0f;
        }

        public bool Tick(StationNavigation navigation, Vector3 player, int accessibleHall, float deltaTime)
        {
            _alertTime = Mathf.Max(0f, _alertTime - deltaTime);
            _repathTime -= deltaTime;
            _idleTime -= deltaTime;
            Vector3 offset = player - Position;
            float distance = offset.magnitude;
            bool isClear = distance < 4.0f && HasUnobstructedPath(player);
            if (isClear && distance <= CatchRadius)
            {
                return true;
            }

            if (isClear && IsAlert)
            {
                _destination = player;
            }

            if (IsAlert == false && _idleTime <= 0f && _pathIndex >= _path.Count)
            {
                int lastPoint = Mathf.Min(_patrolPoints.Length - 1, accessibleHall * 3 + 2);
                _patrolIndex++;
                if (_patrolIndex > lastPoint)
                {
                    _patrolIndex = accessibleHall * 3;
                }

                _destination = _patrolPoints[_patrolIndex];
                _repathTime = 0f;
                _idleTime = 4.1f;
            }

            if (_repathTime <= 0f)
            {
                navigation.FindPath(Position, _destination, _path);
                _pathIndex = 0;
                _repathTime = 0.65f;
            }

            if (_pathIndex >= _path.Count)
            {
                Animate(0f);
                return false;
            }

            Vector3 waypoint = _path[_pathIndex];
            if (Vector3.Distance(Position, waypoint) < 0.14f)
            {
                _pathIndex++;
                Animate(0f);
                return false;
            }

            float speed = 1.32f;
            if (IsAlert)
            {
                speed = 3.76f;
            }

            Vector3 ahead = waypoint - Position;
            Transform body = transform;
            Quaternion look = Quaternion.LookRotation(ahead);
            body.rotation = Quaternion.RotateTowards(body.rotation, look, deltaTime * 250f);
            body.position = Vector3.MoveTowards(body.position, waypoint, speed * deltaTime);
            _phase += speed * 4.2f * deltaTime;
            Animate(speed);
            return false;
        }

        public bool HasUnobstructedPath(Vector3 target)
        {
            Vector3 height = Vector3.up * 1.08f;
            return Physics.Linecast(Position + height, target + height, StationNavigation.SolidMask) == false;
        }

        private void Animate(float speed)
        {
            float stride = Mathf.Sin(_phase);
            _spine.localRotation = Quaternion.Euler(14f + speed * 3.8f, stride * 6f, stride * 3.5f);
            _leftArm.localRotation = Quaternion.Euler(stride * 22f + speed * 4f, 0f, -14f);
            _rightArm.localRotation = Quaternion.Euler(-stride * 25f + speed * 4f, 0f, 17f);
            _leftLeg.localRotation = Quaternion.Euler(-stride * 24f, 0f, -4f);
            _rightLeg.localRotation = Quaternion.Euler(stride * 24f, 0f, 4f);
        }
    }
}

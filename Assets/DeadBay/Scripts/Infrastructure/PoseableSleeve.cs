using UnityEngine;

namespace DeadBay.Infrastructure
{
    public class PoseableSleeve : MonoBehaviour
    {
        [SerializeField] private Transform _upper;
        [SerializeField] private Transform _glove;
        [SerializeField] private Transform _camera;

        private Vector3 _target;
        private float _age = 2f;
        private float _length = 1f;

        public void SetUp(Transform upper, Transform glove, Transform camera)
        {
            _upper = upper;
            _glove = glove;
            _camera = camera;
        }

        public void Reach(Vector3 target, bool isHeavy)
        {
            _target = target;
            _age = 0f;
            _length = 0.77f;
            if (isHeavy)
            {
                _length = 1.48f;
            }

            gameObject.SetActive(true);
        }

        public void Cancel()
        {
            gameObject.SetActive(false);
        }

        public void Animate(float deltaTime)
        {
            if (gameObject.activeSelf == false)
            {
                return;
            }

            _age += deltaTime / _length;
            if (_age >= 1f)
            {
                Cancel();
                return;
            }

            Vector3 local = _camera.InverseTransformPoint(_target);
            Vector3 rest = new(0.52f, -0.51f, 0.28f);
            Vector3 contact = new(Mathf.Clamp(local.x * 0.45f, -0.32f, 0.42f),
                Mathf.Clamp(local.y * 0.35f, -0.26f, 0.19f), 0.87f);
            float extension = Mathf.SmoothStep(0f, 1f, Mathf.Min(_age * 3f, (1f - _age) * 3f));
            Vector3 palm = Vector3.Lerp(rest, contact, extension);
            palm.y -= 0.11f * Mathf.SmoothStep(0f, 1f, (_age - 0.35f) * 3f);
            _glove.localPosition = palm;
            _glove.localRotation = Quaternion.Euler(27f - 43f * extension, -8f, -26f * extension);
            Vector3 shoulder = new(0.61f, -0.59f, 0.12f);
            Vector3 arm = palm - shoulder;
            _upper.localPosition = shoulder + arm * 0.5f;
            _upper.localRotation = Quaternion.FromToRotation(Vector3.up, arm.normalized);
            _upper.localScale = new Vector3(0.21f, arm.magnitude * 0.57f, 0.18f);
        }
    }
}

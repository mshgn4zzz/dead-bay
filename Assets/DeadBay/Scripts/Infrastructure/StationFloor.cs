using DeadBay.Domain;
using UnityEngine;

namespace DeadBay.Infrastructure
{
    public class StationFloor : MonoBehaviour
    {
        public const int Layer = 9;
        public const int Mask = 1 << Layer;

        [SerializeField] private SurfaceKind _kind;

        public SurfaceKind Kind => _kind;

        public void SetKind(SurfaceKind kind)
        {
            _kind = kind;
        }
    }
}

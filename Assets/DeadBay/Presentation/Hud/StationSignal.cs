using UnityEngine;
using UnityEngine.UI;

namespace DeadBay.Presentation.Hud
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class StationSignal : MaskableGraphic
    {
        private const int SegmentCount = 12;
        private const int Resolution = SegmentCount * 8;
        private const float SegmentGap = 5f;

        private readonly Color _unlit = new Color32(132, 117, 91, 176);
        private Color _tint;
        private int _reading;

        public void SetReading(float fraction, Color tint)
        {
            int reading = Mathf.RoundToInt(Mathf.Clamp01(fraction) * Resolution);
            if (reading == _reading && tint == _tint)
            {
                return;
            }

            _reading = reading;
            _tint = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect area = GetPixelAdjustedRect();
            float interval = area.width / SegmentCount;
            float width = interval - SegmentGap;
            float reading = (float)_reading * SegmentCount / Resolution;
            for (int index = 0; index < SegmentCount; index++)
            {
                float x = area.xMin + interval * index;
                float height = Mathf.Lerp(area.height * 0.32f, area.height, (float)index / (SegmentCount - 1));
                Color tint = Color.Lerp(_unlit, _tint, Mathf.Clamp01(reading - index));
                AddSegment(vertices, x, area.yMin, width, height, tint);
            }
        }

        private static void AddSegment(VertexHelper mesh, float x, float y, float width, float height, Color32 tint)
        {
            int offset = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, y + height), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + width, y + height), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + width, y), tint, Vector2.zero);
            mesh.AddTriangle(offset, offset + 1, offset + 2);
            mesh.AddTriangle(offset + 2, offset + 3, offset);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace DeadBay.Presentation.Hud
{
    public partial class StationHud
    {
        private RawImage _cover;
        private CanvasGroup _coverGroup;
        private Vector2 _coverSize;

        private void BuildCover(RectTransform root)
        {
            RectTransform layer = AddRect("Cover", root);
            Stretch(layer);
            _coverGroup = AddGroup(layer);

            RectTransform matte = AddRect("Cover matte", layer);
            matte.anchorMin = new Vector2(-0.25f, -0.25f);
            matte.anchorMax = new Vector2(1.25f, 1.25f);
            matte.offsetMin = Vector2.zero;
            matte.offsetMax = Vector2.zero;
            AddImage(matte, new Color32(13, 15, 15, 255));

            Texture2D texture = Resources.Load<Texture2D>("DeadBayHud/Cover");
            if (texture == null)
            {
                return;
            }

            RectTransform frame = AddRect("Pump gallery cover", layer);
            Stretch(frame);
            _cover = frame.gameObject.AddComponent<RawImage>();
            _cover.texture = texture;
            _cover.raycastTarget = false;
        }

        private void UpdateCover(float deltaTime)
        {
            float target = 0f;
            if (_frame.Screen == HudScreen.Title)
            {
                target = 1f;
            }

            float alpha = Approach(_coverGroup.alpha, target, CoverResponse, deltaTime);
            if (Mathf.Abs(target - alpha) < MinimumActiveAlpha)
            {
                alpha = target;
            }

            if (_coverGroup.alpha != alpha)
            {
                _coverGroup.alpha = alpha;
            }

            bool isVisible = alpha > MinimumActiveAlpha;
            if (_coverGroup.gameObject.activeSelf != isVisible)
            {
                _coverGroup.gameObject.SetActive(isVisible);
            }
        }

        private void UpdateCoverCrop()
        {
            if (_cover == null || _coverGroup.gameObject.activeSelf == false)
            {
                return;
            }

            Vector2 size = _cover.rectTransform.rect.size;
            if (size == _coverSize || size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            _coverSize = size;
            float canvasAspect = size.x / size.y;
            float imageAspect = (float)_cover.texture.width / _cover.texture.height;
            if (canvasAspect >= imageAspect)
            {
                float height = imageAspect / canvasAspect;
                _cover.uvRect = new Rect(0f, (1f - height) * 0.5f, 1f, height);
            }
            else
            {
                float width = canvasAspect / imageAspect;
                _cover.uvRect = new Rect((1f - width) * 0.83f, 0f, width, 1f);
            }
        }
    }
}

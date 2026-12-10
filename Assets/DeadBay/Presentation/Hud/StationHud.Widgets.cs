using UnityEngine;

namespace DeadBay.Presentation.Hud
{
    public partial class StationHud
    {
        private static RectTransform AddRect(string name, RectTransform parent)
        {
            GameObject element = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)element.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform AddRect(
            string name,
            RectTransform parent,
            Vector2 anchor,
            Vector2 pivot,
            float x,
            float y,
            float width,
            float height)
        {
            RectTransform rect = AddRect(name, parent);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static CanvasGroup AddGroup(RectTransform rect)
        {
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static UnityEngine.UI.Image AddImage(RectTransform rect, Color color)
        {
            UnityEngine.UI.Image image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private static UnityEngine.UI.Image AddBlock(
            string name,
            RectTransform parent,
            Vector2 anchor,
            float x,
            float y,
            float width,
            float height,
            Color color)
        {
            RectTransform rect = AddRect(name, parent, anchor, new Vector2(0f, 1f), x, y, width, height);
            return AddImage(rect, color);
        }

        private static UnityEngine.UI.Text AddText(
            string name,
            RectTransform parent,
            Vector2 anchor,
            float x,
            float y,
            float width,
            float height,
            int fontSize,
            Font font,
            Color color)
        {
            RectTransform rect = AddRect(name, parent, anchor, new Vector2(0f, 1f), x, y, width, height);
            UnityEngine.UI.Text label = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            label.font = font;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static void AddShadow(UnityEngine.UI.Text label)
        {
            UnityEngine.UI.Shadow shadow = label.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color32(0, 0, 0, 220);
            shadow.effectDistance = new Vector2(1f, -2f);
        }

        private void AddOpenKey(
            RectTransform parent,
            Vector2 anchor,
            float x,
            float y,
            float width,
            string copy,
            float height = 32f)
        {
            Color line = new Color32(228, 200, 154, 153);
            AddBlock($"{copy} upper edge", parent, anchor, x, y, width, 1f, line);
            AddBlock($"{copy} lower edge", parent, anchor, x, y - height, width, 1f, line);
            AddBlock($"{copy} left edge", parent, anchor, x, y, 1f, height, line);
            AddBlock($"{copy} right edge", parent, anchor, x + width, y, 1f, height, line);
            UnityEngine.UI.Text key = AddText($"{copy} key", parent, anchor, x, y, width, height, 18,
                _monoFont, _amber);
            key.text = copy;
            key.alignment = TextAnchor.MiddleCenter;
        }
    }
}

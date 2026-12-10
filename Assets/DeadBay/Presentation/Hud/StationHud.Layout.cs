using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeadBay.Presentation.Hud
{
    public partial class StationHud
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float TitleLeft = 104f;
        private const float TaskLeft = 66f;
        private const float TaskTop = -52f;
        private const float PromptTop = -292f;
        private const float PromptHeight = 47f;
        private const float KeyWidth = 88f;
        private const float ActionInset = 112f;

        private static string FormatHall(int hall)
        {
            return $"ОТСЕК {Mathf.Clamp(hall, 1, 3):00} / 03";
        }

        private void BuildCanvas()
        {
            _canvasRoot = new GameObject("Station HUD", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(_canvasRoot, gameObject.scene);
            Canvas canvas = _canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = _canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform root = (RectTransform)_canvasRoot.transform;
            BuildCover(root);
            RectTransform shading = AddRect("Dimming", root);
            Stretch(shading);
            _sceneShade = shading.gameObject.AddComponent<RawImage>();
            _sceneShade.material = _dimmingMaterial;
            _sceneShade.raycastTarget = false;

            RectTransform gameplay = AddRect("Instruments", root);
            Stretch(gameplay);
            _gameplay = AddGroup(gameplay);
            BuildGameplay(gameplay);

            RectTransform overlay = AddRect("Emergency dispatch", root);
            Stretch(overlay);
            _overlay = AddGroup(overlay);
            _overlayContent = AddRect("Dispatch typesetting", overlay);
            Stretch(_overlayContent);
            BuildOverlay(_overlayContent);
        }

        private void BuildGameplay(RectTransform gameplay)
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            _taskRoot = AddRect("Current task", gameplay, topLeft, topLeft, TaskLeft, TaskTop, 632f, 112f);
            _taskGroup = AddGroup(_taskRoot);
            _taskBacking = AddBlock("Task backing", _taskRoot, topLeft, -13f, 9f, 260f, 100f,
                new Color32(16, 20, 20, 198)).rectTransform;
            _taskLocation = AddText("Hall", _taskRoot, topLeft, 0f, 0f, 290f, 26f, 21, _monoFont, _amber);
            AddBlock("Instrument rule", _taskRoot, topLeft, 0f, -31f, 41f, 2f, _amber);
            _taskObjective = AddText("Objective", _taskRoot, topLeft, 0f, -44f, 610f, 74f, 34, _displayFont, _paper);
            _taskObjective.horizontalOverflow = HorizontalWrapMode.Wrap;
            _taskObjective.alignment = TextAnchor.UpperLeft;
            AddShadow(_taskLocation);
            AddShadow(_taskObjective);

            Vector2 center = new Vector2(0.5f, 0.5f);
            _reticle = AddBlock("Sight", gameplay, center, -2f, 2f, 4f, 4f, _paper);

            _promptRoot = AddRect("Interaction", gameplay, center, center, 0f, PromptTop, 288f, PromptHeight);
            _promptGroup = AddGroup(_promptRoot);
            RectTransform surface = AddRect("Interaction glass", _promptRoot);
            Stretch(surface);
            AddImage(surface, new Color32(16, 20, 20, 229));
            Vector2 leftMiddle = new Vector2(0f, 0.5f);
            AddBlock("Interaction indicator", _promptRoot, leftMiddle, 0f, PromptHeight / 2f, 3f, PromptHeight, _amber);
            AddOpenKey(_promptRoot, leftMiddle, 13f, 15f, 31f, "E");
            _promptMessage = AddText("Interaction verb", _promptRoot, leftMiddle, 56f, 20f, 540f, 40f, 23,
                _displayFont, _paper);

            BuildMeter(gameplay);
        }

        private void BuildMeter(RectTransform gameplay)
        {
            RectTransform meter = AddRect("Acoustic instrument", gameplay, Vector2.zero, Vector2.zero,
                TaskLeft, 52f, 272f, 97f);
            Vector2 topLeft = new Vector2(0f, 1f);
            AddBlock("Acoustic backing", meter, topLeft, -13f, 6f, 298f, 103f, new Color32(16, 20, 20, 210));
            AddBlock("Acoustic divider", meter, topLeft, 0f, -64f, 272f, 1f, new Color32(207, 183, 142, 73));
            _meterLabel = AddText("Acoustic state", meter, topLeft, 0f, -2f, 272f, 23f, 18, _monoFont, _paper);
            _meterLabel.text = "СЛЫШИМОСТЬ";

            RectTransform scale = AddRect("Acoustic scale", meter, topLeft, topLeft, 0f, -31f, 272f, 22f);
            _signal = scale.gameObject.AddComponent<StationSignal>();
            _signal.raycastTarget = false;

            _lamp = AddBlock("Lantern indicator", meter, topLeft, 1f, -79f, 6f, 6f, _muted);
            _flashlightLabel = AddText("Flashlight state", meter, topLeft, 15f, -70f, 209f, 26f, 17,
                _monoFont, _muted);
            AddOpenKey(meter, topLeft, 242f, -70f, 30f, "F", 25f);
            UpdateFlashlightLabel(false);
        }

        private void BuildOverlay(RectTransform overlay)
        {
            Vector2 centerLeft = new Vector2(0f, 0.5f);
            RectTransform dispatch = AddRect("Dispatch record", overlay, centerLeft, centerLeft,
                TitleLeft, 7f, 990f, 684f);

            Vector2 topLeft = new Vector2(0f, 1f);
            _titleBadge = AddBadge(dispatch, topLeft);
            _overlayStatus = AddText("Dispatch state", dispatch, topLeft, 0f, 0f, 920f, 44f, 23, _monoFont, _amber);
            _overlayRule = AddBlock("Dispatch rule", dispatch, topLeft, 0f, -51f, 65f, 2f, _amber);

            _overlayTitle = AddText("Dispatch title", dispatch, topLeft, -7f, -85f, 990f, 318f, 138,
                _displayFont, _paper);
            _overlayTitle.alignment = TextAnchor.UpperLeft;
            _overlayTitle.lineSpacing = 0.87f;
            _overlayMessage = AddText("Dispatch message", dispatch, topLeft, 1f, -412f, 693f, 105f, 29,
                _monoFont, _paper);
            _overlayMessage.horizontalOverflow = HorizontalWrapMode.Wrap;
            _overlayMessage.alignment = TextAnchor.UpperLeft;

            _dispatchAction = AddRect("Dispatch command", dispatch, topLeft, topLeft, 0f, -550f, 570f, 56f);
            _actionKey = AddBlock("Dispatch keycap", _dispatchAction, topLeft, 0f, 0f, KeyWidth, 54f, _amber);
            _overlayKey = AddText("Dispatch key", _dispatchAction, topLeft, 0f, 0f, KeyWidth, 54f, 21,
                _monoFont, _ink);
            _overlayKey.alignment = TextAnchor.MiddleCenter;
            _overlayAction = AddText("Dispatch action", _dispatchAction, topLeft, ActionInset, 0f, 444f, 54f, 28,
                _displayFont, _paper);

            BuildControls(overlay);
        }

        private static GameObject AddBadge(RectTransform parent, Vector2 topLeft)
        {
            Texture2D sheet = Resources.Load<Texture2D>("DeadBayHud/BadgeSheet");
            if (sheet == null)
            {
                return null;
            }

            RectTransform frame = AddRect("Station seal", parent, topLeft, topLeft, -2f, 4f, 49f, 49f);
            RawImage image = frame.gameObject.AddComponent<RawImage>();
            image.texture = sheet;
            image.uvRect = new Rect(0.525f, 0.02f, 0.45f, 0.455f);
            image.color = new Color32(228, 209, 178, 223);
            image.raycastTarget = false;
            return frame.gameObject;
        }

        private void BuildControls(RectTransform overlay)
        {
            Vector2 leftBottom = Vector2.zero;
            Vector2 topLeft = new Vector2(0f, 1f);
            RectTransform controls = AddRect("Shift controls", overlay, leftBottom, leftBottom,
                TitleLeft, 56f, 1532f, 40f);
            _controls = controls.gameObject;
            AddBlock("Instructions rule", controls, topLeft, 0f, 17f, 1542f, 1f, new Color32(207, 183, 142, 114));

            AddInstruction(controls, 0f, 68f, "WASD", "Движение");
            AddInstruction(controls, 234f, 85f, "SHIFT", "Бег");
            AddInstruction(controls, 422f, 68f, "CTRL", "Тихий шаг");
            AddInstruction(controls, 694f, 32f, "F", "Фонарь");
            AddInstruction(controls, 868f, 32f, "E", "Взаимодействие");
            RectTransform pause = AddRect("Pause instruction", controls, topLeft, topLeft, 1183f, 0f, 179f, 34f);
            AddInstruction(pause, 0f, 57f, "ESC", "Пауза");
            _pauseControl = pause.gameObject;
        }

        private void AddInstruction(RectTransform parent, float x, float keyWidth, string key, string action)
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            AddOpenKey(parent, topLeft, x, 0f, keyWidth, key);
            UnityEngine.UI.Text label = AddText(action, parent, topLeft, x + keyWidth + 12f, 0f, 218f,
                32f, 21, _monoFont, _paper);
            label.text = action;
        }

        private void SetOverlayCopy(HudScreen screen, int hall)
        {
            bool isTitle = screen == HudScreen.Title;
            _pauseControl.SetActive(isTitle);
            if (_titleBadge != null)
            {
                _titleBadge.SetActive(isTitle);
                float statusX = 0f;
                if (isTitle)
                {
                    statusX = 64f;
                }

                _overlayStatus.rectTransform.anchoredPosition = new Vector2(statusX, 0f);
            }

            _overlayTitle.fontSize = 138;
            _dispatchAction.anchoredPosition = new Vector2(0f, -550f);
            switch (screen)
            {
                case HudScreen.Title:
                    SetOverlay(
                        "ПОРТ 17  /  НАСОСНАЯ СТАНЦИЯ",
                        "ГЛУХОЙ\nОТСЕК",
                        "За стеной кто-то повторяет ваши шаги.",
                        "ENTER", "Начать смену", _amber, true);
                    break;

                case HudScreen.Paused:
                    _dispatchAction.anchoredPosition = new Vector2(0f, -277f);
                    SetOverlay(
                        FormatHall(hall),
                        "ПАУЗА",
                        string.Empty,
                        "ESC", "Продолжить смену", _amber, true);
                    break;

                case HudScreen.Caught:
                    _overlayTitle.fontSize = 117;
                    SetOverlay(
                        "СИГНАЛ НЕ ПЕРЕДАН",
                        "СВЯЗЬ\nПРЕРВАНА",
                        "Ответа на ваши шаги больше нет.",
                        "ENTER", "Начать заново", _fault, false);
                    break;

                case HudScreen.Complete:
                    _overlayTitle.fontSize = 127;
                    SetOverlay(
                        "РАДИОРУБКА  /  КАНАЛ ОТКРЫТ",
                        "СИГНАЛ\nПРИНЯТ",
                        "На поверхности услышали ваш вызов.",
                        "ENTER", "Начать снова", _amber, false);
                    break;
            }
        }

        private void SetOverlay(
            string status,
            string title,
            string message,
            string key,
            string action,
            Color accent,
            bool isControlsVisible)
        {
            _overlayStatus.text = status;
            _overlayStatus.color = accent;
            _overlayRule.color = accent;
            _overlayTitle.text = title;
            _overlayMessage.text = message;
            _overlayKey.text = key;
            _actionKey.color = accent;
            _overlayAction.text = action;
            _controls.SetActive(isControlsVisible);
        }
    }
}

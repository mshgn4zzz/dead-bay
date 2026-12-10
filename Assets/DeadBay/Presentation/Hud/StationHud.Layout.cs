using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadBay.Presentation.Hud
{
    public partial class StationHud
    {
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

            UnityEngine.UI.CanvasScaler scaler = _canvasRoot.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            RectTransform root = (RectTransform)_canvasRoot.transform;
            RectTransform shading = AddRect("Dimming", root);
            Stretch(shading);
            _sceneShade = shading.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _sceneShade.material = _dimmingMaterial;
            _sceneShade.raycastTarget = false;

            RectTransform gameplay = AddRect("Gameplay", root);
            Stretch(gameplay);
            _gameplay = AddGroup(gameplay);
            BuildGameplay(gameplay);

            RectTransform overlay = AddRect("Dispatch overlay", root);
            Stretch(overlay);
            _overlay = AddGroup(overlay);
            _overlayContent = AddRect("Dispatch content", overlay);
            Stretch(_overlayContent);
            BuildOverlay(_overlayContent);
        }

        private void BuildGameplay(RectTransform gameplay)
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            _taskRoot = AddRect("Current task", gameplay, topLeft, topLeft, 62f, -60f, 603f, 130f);
            _taskGroup = AddGroup(_taskRoot);
            AddBlock("Task mark", _taskRoot, topLeft, -10f, -6f, 2f, 44f, _amber);
            _taskLocation = AddText("Hall", _taskRoot, topLeft, 0f, 0f, 285f, 31f, 24, _monoFont, _amber);
            _taskObjective = AddText("Objective", _taskRoot, topLeft, 0f, -34f, 590f, 96f, 32, _displayFont, _paper);
            _taskObjective.horizontalOverflow = HorizontalWrapMode.Wrap;
            _taskObjective.alignment = TextAnchor.UpperLeft;
            AddShadow(_taskLocation);
            AddShadow(_taskObjective);

            Vector2 center = new Vector2(0.5f, 0.5f);
            _reticle = AddBlock("Sight", gameplay, center, -2f, 2f, 4f, 4f, _paper);
            _promptRoot = AddRect("Interaction", gameplay, center, center, 0f, -72f, 288f, 48f);
            _promptGroup = AddGroup(_promptRoot);
            RectTransform promptSurface = AddRect("Prompt backing", _promptRoot);
            Stretch(promptSurface);
            AddImage(promptSurface, _ink);
            Vector2 leftMiddle = new Vector2(0f, 0.5f);
            AddKey(_promptRoot, leftMiddle, 9f, 16f, 34f, "E", _amber);
            _promptMessage = AddText("Interaction verb", _promptRoot, leftMiddle, 56f, 20f, 540f, 40f, 23,
                _displayFont, _paper);

            BuildMeter(gameplay);
        }

        private void BuildMeter(RectTransform gameplay)
        {
            Vector2 bottomRight = new Vector2(1f, 0f);
            RectTransform meter = AddRect("Acoustics", gameplay, bottomRight, bottomRight, -62f, 59f, 260f, 94f);
            Vector2 topLeft = new Vector2(0f, 1f);
            AddBlock("Meter backing", meter, topLeft, -12f, 6f, 284f, 106f, new Color32(14, 17, 18, 188));
            _meterLabel = AddText("Sound state", meter, topLeft, 0f, 0f, 265f, 32f, 21, _monoFont, _paper);
            _meterLabel.text = "СЛЫШИМОСТЬ";
            _meterSegments = new UnityEngine.UI.Image[MeterSegmentCount];
            for (int index = 0; index < MeterSegmentCount; index++)
            {
                _meterSegments[index] = AddBlock($"Segment {index + 1}", meter, topLeft, index * 22f,
                    -38f, 17f, 6f, _muted);
            }

            AddKey(meter, topLeft, 0f, -61f, 30f, "F", _muted, 25f, 17);
            _flashlightLabel = AddText("Flashlight state", meter, topLeft, 42f, -61f, 218f, 25f, 18, _monoFont, _muted);
            UpdateFlashlightLabel(false);
        }

        private void BuildOverlay(RectTransform overlay)
        {
            Vector2 lowerLeft = new Vector2(0f, 0f);
            RectTransform dispatch = AddRect("Dispatch plate", overlay, lowerLeft, lowerLeft, 96f, 129f, 1030f, 700f);
            _overlayRule = AddBlock("Dispatch mark", dispatch, lowerLeft, 0f, 561f, 54f, 4f, _amber);
            Vector2 topLeft = new Vector2(0f, 1f);
            _overlayStatus = AddText("Dispatch state", dispatch, topLeft, 0f, -153f, 970f, 40f, 23,
                _monoFont, _amber);
            _overlayTitle = AddText("State title", dispatch, topLeft, -6f, -202f, 1030f, 315f, 130,
                _displayFont, _paper);
            _overlayTitle.alignment = TextAnchor.MiddleLeft;
            _overlayTitle.lineSpacing = 0.91f;
            _overlayMessage = AddText("Dispatch message", dispatch, topLeft, 0f, -532f, 760f, 67f, 27,
                _monoFont, _paper);
            _overlayMessage.horizontalOverflow = HorizontalWrapMode.Wrap;
            _overlayMessage.alignment = TextAnchor.UpperLeft;
            _actionKey = AddBlock("Action key", dispatch, topLeft, 0f, -626f, 91f, 44f, _amber);
            _overlayKey = AddText("Key label", dispatch, topLeft, 0f, -626f, 91f, 44f, 21, _monoFont, _ink);
            _overlayKey.alignment = TextAnchor.MiddleCenter;
            _overlayAction = AddText("Primary action", dispatch, topLeft, 110f, -626f, 540f, 44f, 27,
                _displayFont, _paper);

            RectTransform controls = AddRect("Keyboard controls", overlay, lowerLeft, lowerLeft, 96f, 48f, 1070f, 44f);
            _controls = controls.gameObject;
            AddBlock("Instruction divider", controls, topLeft, 0f, 15f, 1050f, 1f, new Color32(220, 199, 168, 91));
            AddInstruction(controls, 0f, 58f, "WASD", "Движение");
            AddInstruction(controls, 185f, 67f, "SHIFT", "Бег");
            AddInstruction(controls, 318f, 55f, "CTRL", "Тихий шаг");
            AddInstruction(controls, 516f, 31f, "F", "Фонарь");
            AddInstruction(controls, 657f, 31f, "E", "Взаимодействие");
            RectTransform pauseControl = AddRect("Pause control", controls, topLeft, topLeft, 887f, 0f, 180f, 44f);
            AddInstruction(pauseControl, 0f, 48f, "ESC", "Пауза");
            _pauseControl = pauseControl.gameObject;
        }

        private void AddInstruction(RectTransform parent, float x, float keyWidth, string key, string action)
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            AddKey(parent, topLeft, x, 0f, keyWidth, key, _muted, 32f, 19);
            UnityEngine.UI.Text label = AddText(action, parent, topLeft, x + keyWidth + 11f, 0f, 220f,
                32f, 21, _monoFont, _muted);
            label.text = action;
        }

        private void SetOverlayCopy(HudScreen screen, int hall)
        {
            _pauseControl.SetActive(screen == HudScreen.Title);
            float actionY = -626f;
            if (screen == HudScreen.Paused)
            {
                actionY = -474f;
            }

            _actionKey.rectTransform.anchoredPosition = new Vector2(0f, actionY);
            _overlayKey.rectTransform.anchoredPosition = new Vector2(0f, actionY);
            _overlayAction.rectTransform.anchoredPosition = new Vector2(110f, actionY);
            switch (screen)
            {
                case HudScreen.Title:
                    SetOverlay(
                        "ПОДЗЕМНАЯ НАСОСНАЯ СТАНЦИЯ",
                        "ГЛУХОЙ\nОТСЕК",
                        "За стеной кто-то повторяет ваши шаги.",
                        "ENTER", "Начать смену", _amber, true);
                    break;

                case HudScreen.Paused:
                    SetOverlay(
                        FormatHall(hall),
                        "ПАУЗА",
                        string.Empty,
                        "ESC", "Продолжить смену", _amber, true);
                    break;

                case HudScreen.Caught:
                    SetOverlay(
                        "СИГНАЛ НЕ ПЕРЕДАН",
                        "СВЯЗЬ\nПРЕРВАНА",
                        "Ответа на ваши шаги больше нет.",
                        "ENTER", "Начать заново", _fault, false);
                    break;

                case HudScreen.Complete:
                    SetOverlay(
                        "РАДИОРУБКА · КАНАЛ ОТКРЫТ",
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

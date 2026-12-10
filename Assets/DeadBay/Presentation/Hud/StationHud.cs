using UnityEngine;

namespace DeadBay.Presentation.Hud
{
    [DisallowMultipleComponent]
    public partial class StationHud : MonoBehaviour
    {
        private const float OverlayResponse = 5f;
        private const float PromptResponse = 25f;
        private const float MeterRise = 17f;
        private const float MeterFall = 4f;
        private const float ObjectiveAnimationDuration = 0.6f;
        private const float CoverResponse = 16f;
        private const float MinimumActiveAlpha = 0.006f;

        private readonly Color _ink = new Color32(14, 17, 18, 243);
        private readonly Color _paper = new Color32(242, 231, 211, 255);
        private readonly Color _muted = new Color32(192, 183, 166, 255);
        private readonly Color _amber = new Color32(240, 178, 103, 255);
        private readonly Color _fault = new Color32(225, 119, 89, 255);

        private GameObject _canvasRoot;
        private Material _dimmingMaterial;
        private Font _displayFont;
        private Font _monoFont;
        private UnityEngine.UI.RawImage _sceneShade;
        private CanvasGroup _overlay;
        private CanvasGroup _gameplay;
        private CanvasGroup _taskGroup;
        private CanvasGroup _promptGroup;
        private RectTransform _overlayContent;
        private RectTransform _dispatchAction;
        private RectTransform _taskRoot;
        private RectTransform _taskBacking;
        private RectTransform _promptRoot;
        private UnityEngine.UI.Text _overlayTitle;
        private UnityEngine.UI.Text _overlayMessage;
        private UnityEngine.UI.Text _overlayStatus;
        private UnityEngine.UI.Text _overlayKey;
        private UnityEngine.UI.Text _overlayAction;
        private UnityEngine.UI.Text _taskLocation;
        private UnityEngine.UI.Text _taskObjective;
        private UnityEngine.UI.Text _promptMessage;
        private UnityEngine.UI.Text _meterLabel;
        private UnityEngine.UI.Text _flashlightLabel;
        private GameObject _controls;
        private GameObject _pauseControl;
        private GameObject _titleBadge;
        private UnityEngine.UI.Image _overlayRule;
        private UnityEngine.UI.Image _actionKey;
        private UnityEngine.UI.Image _reticle;
        private UnityEngine.UI.Image _lamp;
        private StationSignal _signal;
        private HudFrame _frame;
        private float _screenAge;
        private float _objectiveAge;
        private float _visibleNoise;
        private float _darkening;
        private float _sideShade;
        private float _backgroundFault;
        private bool _isReady;
        private bool _isMeterMasking;

        private void Awake()
        {
            _displayFont = Resources.Load<Font>("DeadBayHud/IBMPlexSans-Bold");
            _monoFont = Resources.Load<Font>("DeadBayHud/IBMPlexMono-Regular");
            Shader dimmingShader = Resources.Load<Shader>("DeadBayHud/StationHudDimming");
            if (_displayFont == null || _monoFont == null || dimmingShader == null)
            {
                Debug.LogError("Station HUD requires its fonts and dimming shader in DeadBayHud resources.", this);
                return;
            }

            _dimmingMaterial = new Material(dimmingShader);
            BuildCanvas();
            SetOverlayCopy(HudScreen.Title, 1);
            _gameplay.alpha = 0f;
            _promptGroup.alpha = 0f;
            _overlay.alpha = 0f;
            _sideShade = 0.76f;
            _darkening = 0.10f;
            _isReady = true;
            Refresh(new HudFrame(HudScreen.Title, 1, string.Empty, string.Empty, 0f, 0f, false));
            _dimmingMaterial.SetFloat("_Darkening", _darkening);
            _dimmingMaterial.SetFloat("_SideShade", _sideShade);
        }

        private void OnEnable()
        {
            Canvas.willRenderCanvases += UpdateCoverCrop;
            if (_canvasRoot != null)
            {
                _canvasRoot.SetActive(true);
            }
        }

        private void Update()
        {
            if (_isReady == false)
            {
                return;
            }

            UpdateAnimation(Time.deltaTime);
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= UpdateCoverCrop;
            if (_canvasRoot != null)
            {
                _canvasRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_canvasRoot != null)
            {
                Destroy(_canvasRoot);
            }

            if (_dimmingMaterial != null)
            {
                Destroy(_dimmingMaterial);
            }
        }

        public void Refresh(HudFrame frame)
        {
            if (_isReady == false)
            {
                return;
            }

            if (_frame.Screen != frame.Screen)
            {
                _screenAge = 0f;
                if (frame.Screen != HudScreen.Playing)
                {
                    SetOverlayCopy(frame.Screen, frame.Hall);
                }
            }

            if (_frame.Hall != frame.Hall || _frame.Objective != frame.Objective)
            {
                _taskLocation.text = FormatHall(frame.Hall);
                _taskObjective.text = frame.Objective;
                float labelWidth = Mathf.Clamp(_taskObjective.preferredWidth, 156f, 610f);
                _taskBacking.sizeDelta = new Vector2(labelWidth + 26f, _taskObjective.preferredHeight + 68f);
                _objectiveAge = 0f;
            }

            if (_frame.Prompt != frame.Prompt && string.IsNullOrWhiteSpace(frame.Prompt) == false)
            {
                UpdatePromptLabel(frame.Prompt);
            }

            if (_frame.IsFlashlightOn != frame.IsFlashlightOn)
            {
                UpdateFlashlightLabel(frame.IsFlashlightOn);
            }

            _frame = frame;
        }

        private static float Approach(float value, float target, float response, float deltaTime)
        {
            return Mathf.Lerp(value, target, 1f - Mathf.Exp(-response * deltaTime));
        }

        private void UpdateAnimation(float deltaTime)
        {
            _screenAge += deltaTime;
            _objectiveAge += deltaTime;
            bool isPlaying = _frame.Screen == HudScreen.Playing;
            float overlayTarget = 1f;
            float gameplayTarget = 0f;
            if (isPlaying)
            {
                overlayTarget = 0f;
                gameplayTarget = 1f;
            }
            else if (_frame.Screen == HudScreen.Caught)
            {
                overlayTarget = Mathf.SmoothStep(0f, 1f, (_screenAge - 0.3f) / 0.75f);
            }

            ApplyAlpha(_overlay, overlayTarget, deltaTime);
            ApplyAlpha(_gameplay, gameplayTarget, deltaTime);
            _overlayContent.anchoredPosition = new Vector2(0f, -13f * (1f - _overlay.alpha));
            UpdateCover(deltaTime);
            ApplyShade(deltaTime);
            if (_gameplay.alpha < MinimumActiveAlpha)
            {
                return;
            }

            float objectiveProgress = Mathf.SmoothStep(0f, 1f, _objectiveAge / ObjectiveAnimationDuration);
            _taskGroup.alpha = Mathf.Lerp(0.35f, 1f, objectiveProgress);
            _taskRoot.anchoredPosition = new Vector2(TaskLeft, TaskTop + 6f * (1f - objectiveProgress));
            UpdatePrompt(deltaTime, isPlaying);
            UpdateMeter(deltaTime);
        }

        private static void ApplyAlpha(CanvasGroup group, float target, float deltaTime)
        {
            float alpha = Approach(group.alpha, target, OverlayResponse, deltaTime);
            if (Mathf.Abs(target - alpha) < MinimumActiveAlpha)
            {
                alpha = target;
            }

            if (alpha != group.alpha)
            {
                group.alpha = alpha;
            }

            bool isVisible = alpha > MinimumActiveAlpha;
            if (group.gameObject.activeSelf != isVisible)
            {
                group.gameObject.SetActive(isVisible);
            }
        }

        private void ApplyShade(float deltaTime)
        {
            float darknessTarget = 0.02f;
            float sideTarget = 0f;
            float faultTarget = 0f;
            switch (_frame.Screen)
            {
                case HudScreen.Title:
                    darknessTarget = 0.10f;
                    sideTarget = 0.76f;
                    break;

                case HudScreen.Paused:
                    darknessTarget = 0.42f;
                    sideTarget = 0.88f;
                    break;

                case HudScreen.Caught:
                    darknessTarget = 0.94f;
                    sideTarget = 0.82f;
                    faultTarget = 1f - Mathf.Clamp01(_screenAge / 1.05f);
                    break;

                case HudScreen.Complete:
                    darknessTarget = 0.76f;
                    sideTarget = 0.95f;
                    break;
            }

            _darkening = Approach(_darkening, darknessTarget, OverlayResponse, deltaTime);
            _sideShade = Approach(_sideShade, sideTarget, OverlayResponse, deltaTime);
            _backgroundFault = Approach(_backgroundFault, faultTarget, PromptResponse, deltaTime);
            _sceneShade.enabled = _darkening > 0.025f || _sideShade > MinimumActiveAlpha;
            if (_sceneShade.enabled)
            {
                _dimmingMaterial.SetFloat("_Darkening", _darkening);
                _dimmingMaterial.SetFloat("_SideShade", _sideShade);
                _dimmingMaterial.SetFloat("_Fault", _backgroundFault);
                _dimmingMaterial.SetFloat("_HudClock", _screenAge);
            }
        }

        private void UpdatePromptLabel(string prompt)
        {
            _promptMessage.fontSize = 23;
            _promptMessage.text = prompt;
            float preferredWidth = _promptMessage.preferredWidth;
            if (preferredWidth > 540f)
            {
                _promptMessage.fontSize = Mathf.Max(17, Mathf.FloorToInt(23 * 540f / preferredWidth));
            }

            float width = Mathf.Clamp(_promptMessage.preferredWidth, 100f, 540f);
            _promptRoot.sizeDelta = new Vector2(width + 74f, PromptHeight);
        }

        private void UpdatePrompt(float deltaTime, bool isPlaying)
        {
            bool isPromptVisible = isPlaying && string.IsNullOrWhiteSpace(_frame.Prompt) == false;
            float promptTarget = 0f;
            if (isPromptVisible)
            {
                promptTarget = 1f;
            }

            _promptGroup.alpha = Approach(_promptGroup.alpha, promptTarget, PromptResponse, deltaTime);
            _promptRoot.anchoredPosition = new Vector2(0f, PromptTop - 8f * (1f - _promptGroup.alpha));
            _reticle.color = Color.Lerp(new Color32(233, 223, 204, 117), _amber, _promptGroup.alpha);
        }

        private void UpdateMeter(float deltaTime)
        {
            bool isMasking = _frame.Pump > 0f;
            if (_isMeterMasking != isMasking)
            {
                _isMeterMasking = isMasking;
                _meterLabel.text = "СЛЫШИМОСТЬ";
                if (isMasking)
                {
                    _meterLabel.text = "ШАГИ ПОД ГУЛОМ";
                }
            }

            float noise = Mathf.Clamp01(_frame.Noise);
            float noiseResponse = MeterFall;
            if (noise > _visibleNoise)
            {
                noiseResponse = MeterRise;
            }

            _visibleNoise = Approach(_visibleNoise, noise, noiseResponse, deltaTime);
            float meterLevel = _visibleNoise;
            if (isMasking)
            {
                meterLevel = Mathf.Clamp01(_frame.Pump);
            }

            Color activeColor = _amber;
            if (isMasking == false)
            {
                activeColor = Color.Lerp(_amber, _fault, Mathf.InverseLerp(0.63f, 0.95f, meterLevel));
            }

            _signal.SetReading(meterLevel, activeColor);
        }

        private void UpdateFlashlightLabel(bool isFlashlightOn)
        {
            if (isFlashlightOn)
            {
                _flashlightLabel.text = "ФОНАРЬ ВКЛ";
                _flashlightLabel.color = _paper;
                _lamp.color = _amber;
            }
            else
            {
                _flashlightLabel.text = "ФОНАРЬ ВЫКЛ";
                _flashlightLabel.color = _muted;
                _lamp.color = new Color32(120, 110, 93, 220);
            }
        }
    }
}

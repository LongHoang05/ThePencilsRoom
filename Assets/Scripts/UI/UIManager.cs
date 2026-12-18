using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace ThePencilRoom
{
    public enum ToastType
    {
        Info = 0,
        Success = 1,
        Warning = 2,
        Error = 3
    }

    /// <summary>
    /// Centralized Singleton UI Text &amp; Notification Manager (1920x1080 Scale With Screen Size, Match 0.5).
    /// Enforces 3 strictly separated, non-overlapping display channels sharing one unified font:
    ///   - Channel 1 (Center below Crosshair): Interaction Prompt — single line, hides instantly on look-away.
    ///   - Channel 2 (Upper-Left Toast): System / Action Toast — queued, smooth Fade In/Out (2.5-3s), never overlaps.
    ///   - Channel 3 (Bottom-Center, 80px above bottom): Monologue / Subtitle — auto-sizing dark card, max 70% width,
    ///     word-wrapped, auto-hides after 3.5-5s, latest event always takes priority.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        // =========================================================================
        // SHARED TYPOGRAPHY & COLOR TOKENS (Unified across the entire project)
        // =========================================================================
        public static readonly Color PanelBgDark = new Color(14f / 255f, 16f / 255f, 20f / 255f, 0.86f);
        public static readonly Color SubtitleBgDark = new Color(10f / 255f, 12f / 255f, 16f / 255f, 0.84f);
        public static readonly Color PanelBorderSubtle = new Color(1f, 1f, 1f, 0.14f);
        public static readonly Color TextPrimaryIvory = new Color(0.953f, 0.933f, 0.886f, 1f);
        public static readonly Color TextKeyDark = new Color(0.08f, 0.09f, 0.11f, 1f);
        public static readonly Color KeyBadgeBg = new Color(0.95f, 0.92f, 0.84f, 1f);

        public static readonly Color ColorInfo = new Color(0.45f, 0.84f, 0.96f, 1f);
        public static readonly Color ColorSuccess = new Color(0.28f, 0.88f, 0.56f, 1f);
        public static readonly Color ColorWarning = new Color(0.96f, 0.72f, 0.24f, 1f);
        public static readonly Color ColorError = new Color(0.94f, 0.30f, 0.26f, 1f);

        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float MaxPromptWidth = 680f;
        private const float MaxToastWidth = 540f;
        private const float MaxSubtitleWidth = 1344f; // 70% of 1920px
        private const float DefaultSubtitleBottomPx = 80f;

        private static TMP_FontAsset _sharedFont;

        /// <summary>
        /// Single cached Vietnamese-capable SDF font shared by UIManager, PencilRoomHud,
        /// WorkshopHUDManager, and CutsceneTransitionManager.
        /// </summary>
        public static TMP_FontAsset SharedFont
        {
            get
            {
                if (_sharedFont == null)
                    EnsureSharedFont();
                return _sharedFont;
            }
        }

        private struct ToastEntry
        {
            public string Message;
            public Color AccentColor;
            public float Duration;
        }

        [Header("Channel Timing Settings")]
        [SerializeField] private float toastFadeInDuration = 0.18f;
        [SerializeField] private float toastFadeOutDuration = 0.26f;
        [SerializeField] private float defaultToastDuration = 2.8f;
        [SerializeField] private float subtitleFadeDuration = 0.22f;
        [SerializeField] private int maxToastQueueSize = 4;

        // Root overlay container inside Main HUD Canvas (always rendered cleanly above base HUD panels)
        private Canvas _canvas;
        private RectTransform _channelsRoot;
        private CanvasGroup _channelsRootGroup;
        private bool _gameplayChannelsVisible = true;

        // Channel 1 — Interaction Prompt (Center below Crosshair)
        private RectTransform _promptRoot;
        private CanvasGroup _promptGroup;
        private RectTransform _promptBox;
        private GameObject _promptKeyBadgeGo;
        private TextMeshProUGUI _promptKeyText;
        private TextMeshProUGUI _promptActionText;
        private LayoutElement _promptActionLayout;
        private string _lastPromptKey;
        private string _lastPromptAction;
        private bool _promptVisible;

        // Channel 2 — System / Action Toast (Upper-Left, Queue + Smooth Fade)
        private RectTransform _toastRoot;
        private CanvasGroup _toastGroup;
        private RectTransform _toastBox;
        private UnityEngine.UI.Image _toastAccentBar;
        private TextMeshProUGUI _toastText;
        private LayoutElement _toastTextLayout;
        private readonly Queue<ToastEntry> _toastQueue = new Queue<ToastEntry>();
        private bool _toastActive;
        private string _activeToastMessage;
        private float _toastElapsed;
        private float _toastHoldDuration;
        private bool _toastFadingOut;
        private float _toastFadeTimer;
        private float _toastFadeStartAlpha;

        // Channel 3 — Monologue / Subtitle (Bottom-Center ~80px, Auto-width <= 70%, Latest-wins)
        private RectTransform _subtitleRoot;
        private CanvasGroup _subtitleGroup;
        private RectTransform _subtitleBox;
        private TextMeshProUGUI _subtitleText;
        private LayoutElement _subtitleTextLayout;
        private bool _subtitleActive;
        private float _subtitleRemaining;
        private float _subtitleTargetAlpha;
        private float _subtitleBottomOffset = DefaultSubtitleBottomPx;

        // Screen Burn Flash Overlay (triggered when touching hot furnace/tray without heat gloves)
        private UnityEngine.UI.Image _burnFlashImage;
        private float _burnFlashAlpha;

        private bool _channelsBuilt;
        private static Sprite _roundedSprite;
        private static Sprite _solidSprite;

        /// <summary>
        /// Safely returns the active UIManager Singleton, auto-creating one on a 1920x1080 Canvas if needed.
        /// </summary>
        public static UIManager GetOrCreate()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<UIManager>();
            if (existing != null)
            {
                Instance = existing;
                existing.InitializeIfNeeded();
                return existing;
            }

            // Prefer attaching to existing UI_Canvas if present in the scene
            GameObject targetCanvasGo = GameObject.Find("UI_Canvas");
            if (targetCanvasGo == null)
            {
                targetCanvasGo = new GameObject("UI_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            }

            var mgr = targetCanvasGo.GetComponent<UIManager>();
            if (mgr == null) mgr = targetCanvasGo.AddComponent<UIManager>();
            mgr.InitializeIfNeeded();
            return mgr;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void InitializeIfNeeded()
        {
            EnsureSharedFont();
            EnsureRuntimeSprites();
            ConfigureMainCanvas();
            if (!_channelsBuilt || _channelsRoot == null)
                BuildAllChannels();
        }

        /// <summary>
        /// Ensures the Main HUD Canvas always uses Scale With Screen Size (1920x1080, Match 0.5).
        /// </summary>
        public void ConfigureMainCanvas()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (_canvas.sortingOrder < 20)
                _canvas.sortingOrder = 20;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();
        }

        /// <summary>
        /// Keeps the 3 notification channels rendered above base HUD panels (e.g. after PencilRoomHud rebuilds).
        /// </summary>
        public void BringChannelsToFront()
        {
            InitializeIfNeeded();
            if (_channelsRoot != null)
                _channelsRoot.SetAsLastSibling();
        }

        /// <summary>
        /// Show/hide all 3 gameplay text channels cleanly (e.g., hide during Title, Clipboard, Lore Popup, Night Dream, Ending).
        /// </summary>
        public void SetGameplayChannelsVisible(bool visible)
        {
            _gameplayChannelsVisible = visible;
            if (_channelsRootGroup != null)
            {
                _channelsRootGroup.alpha = visible ? 1f : 0f;
            }
            if (!visible)
                HideInteractPrompt();
        }

        /// <summary>
        /// Optional vertical offset override for Channel 3 Subtitle when a focus-mode bottom dock is open.
        /// Pass negative value to restore default 80px bottom margin.
        /// </summary>
        public void SetSubtitleBottomOffset(float bottomPixels = -1f)
        {
            float target = bottomPixels < 0f ? DefaultSubtitleBottomPx : bottomPixels;
            if (Mathf.Approximately(_subtitleBottomOffset, target)) return;
            _subtitleBottomOffset = target;
            if (_subtitleRoot != null)
                _subtitleRoot.anchoredPosition = new Vector2(0f, _subtitleBottomOffset);
        }

        // =========================================================================
        // CHANNEL 1 — INTERACTION PROMPT (Center below Crosshair)
        // =========================================================================

        /// <summary>
        /// Displays a single-line interaction prompt directly below the center Crosshair.
        /// Automatically extracts a leading "[KEY]" badge (e.g. "[E] Mở cửa") for crisp visual hierarchy.
        /// </summary>
        public void ShowInteractPrompt(string promptText)
        {
            InitializeIfNeeded();
            if (!_gameplayChannelsVisible || string.IsNullOrWhiteSpace(promptText))
            {
                HideInteractPrompt();
                return;
            }

            string clean = SanitizeSingleLine(promptText);
            if (TrySplitLeadingKeyBadge(clean, out string key, out string action))
                ShowInteractPrompt(key, action);
            else
                ShowInteractPrompt(string.Empty, clean);
        }

        /// <summary>
        /// Displays a single-line interaction prompt with explicit key badge and action text.
        /// </summary>
        public void ShowInteractPrompt(string keyText, string actionText)
        {
            InitializeIfNeeded();
            if (!_gameplayChannelsVisible || (string.IsNullOrWhiteSpace(keyText) && string.IsNullOrWhiteSpace(actionText)))
            {
                HideInteractPrompt();
                return;
            }

            string k = string.IsNullOrWhiteSpace(keyText) ? string.Empty : keyText.Trim();
            string a = SanitizeSingleLine(actionText);

            bool changed = k != _lastPromptKey || a != _lastPromptAction || !_promptVisible;
            if (!changed) return;

            _lastPromptKey = k;
            _lastPromptAction = a;
            _promptVisible = true;

            bool hasKey = !string.IsNullOrEmpty(k);
            if (_promptKeyBadgeGo != null && _promptKeyBadgeGo.activeSelf != hasKey)
                _promptKeyBadgeGo.SetActive(hasKey);
            if (hasKey && _promptKeyText != null)
                _promptKeyText.text = k;

            if (_promptActionText != null)
            {
                _promptActionText.text = a;
                float prefW = _promptActionText.GetPreferredValues(a).x;
                if (_promptActionLayout != null)
                    _promptActionLayout.preferredWidth = Mathf.Min(prefW + 4f, hasKey ? MaxPromptWidth - 72f : MaxPromptWidth);
            }

            if (_promptRoot != null && !_promptRoot.gameObject.activeSelf)
                _promptRoot.gameObject.SetActive(true);

            if (_promptBox != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_promptBox);

            if (_promptGroup != null)
                _promptGroup.alpha = 1f;
        }

        /// <summary>
        /// Immediately hides the center Crosshair Interaction Prompt when looking away or out of range.
        /// </summary>
        public void HideInteractPrompt()
        {
            if (!_promptVisible && (_promptGroup == null || _promptGroup.alpha <= 0f))
                return;

            _promptVisible = false;
            _lastPromptKey = null;
            _lastPromptAction = null;
            if (_promptGroup != null)
                _promptGroup.alpha = 0f;
            if (_promptRoot != null && _promptRoot.gameObject.activeSelf)
                _promptRoot.gameObject.SetActive(false);
        }

        // =========================================================================
        // CHANNEL 2 — SYSTEM / ACTION TOAST (Upper-Left, Queued + Smooth Fade)
        // =========================================================================

        /// <summary>
        /// Enqueues or smoothly transitions a concise system/action notification in the Upper-Left Toast channel.
        /// Guaranteed never to overlap another toast, crosshair prompt, or subtitle.
        /// </summary>
        public void ShowNotification(string message, ToastType type = ToastType.Info, float duration = -1f, bool replaceImmediate = false)
        {
            Color accent = type switch
            {
                ToastType.Success => ColorSuccess,
                ToastType.Warning => ColorWarning,
                ToastType.Error => ColorError,
                _ => ColorInfo
            };
            ShowNotification(message, accent, duration, replaceImmediate);
        }

        /// <summary>
        /// Overload accepting an explicit semantic accent color (maps cleanly from legacy NotifyToast callers).
        /// </summary>
        public void ShowNotification(string message, Color accentColor, float duration = -1f, bool replaceImmediate = false)
        {
            InitializeIfNeeded();
            if (string.IsNullOrWhiteSpace(message)) return;

            string clean = message.Trim();
            float dur = duration > 0f ? Mathf.Clamp(duration, 1.4f, 5.0f) : defaultToastDuration;

            // Avoid stacking identical consecutive toasts — just refresh the active timer cleanly
            if (_toastActive && !_toastFadingOut && _activeToastMessage == clean)
            {
                _toastElapsed = Mathf.Min(_toastElapsed, toastFadeInDuration);
                _toastHoldDuration = dur;
                if (_toastAccentBar != null) _toastAccentBar.color = accentColor;
                return;
            }

            var entry = new ToastEntry
            {
                Message = clean,
                AccentColor = accentColor,
                Duration = dur
            };

            if (replaceImmediate)
            {
                _toastQueue.Clear();
                _toastQueue.Enqueue(entry);
                if (_toastActive)
                    BeginToastFadeOut();
                else
                    DequeueAndStartToast();
                return;
            }

            // Drop duplicate tail in queue
            foreach (var q in _toastQueue)
            {
                if (q.Message == clean)
                    return;
            }

            while (_toastQueue.Count >= maxToastQueueSize)
                _toastQueue.Dequeue();

            _toastQueue.Enqueue(entry);

            if (!_toastActive)
            {
                DequeueAndStartToast();
            }
            else if (!_toastFadingOut)
            {
                // Trim remaining display time of the older toast so the new event appears promptly without overlapping
                float maxRemaining = 0.42f;
                float remaining = _toastHoldDuration - _toastElapsed;
                if (remaining > maxRemaining)
                    _toastHoldDuration = _toastElapsed + maxRemaining;
            }
        }

        public void ClearNotifications()
        {
            _toastQueue.Clear();
            _toastActive = false;
            _toastFadingOut = false;
            _activeToastMessage = null;
            if (_toastGroup != null) _toastGroup.alpha = 0f;
            if (_toastRoot != null) _toastRoot.gameObject.SetActive(false);
        }

        // =========================================================================
        // CHANNEL 3 — MONOLOGUE / SUBTITLE (Bottom-Center ~80px, Auto-size <= 70%)
        // =========================================================================

        /// <summary>
        /// Displays protagonist #07's monologue, intercom speech, or note excerpt at Bottom-Center (~80px from bottom).
        /// Always prioritizes the latest triggered line, wraps within 70% screen width, and auto-hides after 3.5-5s.
        /// </summary>
        public void ShowSubtitle(string text, float duration = -1f, string speaker = "")
        {
            InitializeIfNeeded();
            if (string.IsNullOrWhiteSpace(text))
            {
                HideSubtitle();
                return;
            }

            string clean = text.Trim();
            string formatted = string.IsNullOrWhiteSpace(speaker)
                ? clean
                : $"<color=#F2C96B><b>[{speaker.Trim()}]</b></color>  {clean}";

            // Automatic reading time clamped between 3.5s and 5.0s unless explicitly requested
            float readingDur = duration > 0f
                ? Mathf.Clamp(duration, 2.0f, 10.0f)
                : Mathf.Clamp(2.4f + clean.Length * 0.032f, 3.5f, 5.0f);

            if (_subtitleText != null)
            {
                _subtitleText.text = formatted;
                // Measure unconstrained width and clamp to 70% of 1920px (1344px) so card hugs short lines & wraps long lines
                float prefW = _subtitleText.GetPreferredValues(formatted).x;
                if (_subtitleTextLayout != null)
                    _subtitleTextLayout.preferredWidth = Mathf.Clamp(prefW + 8f, 120f, MaxSubtitleWidth - 56f);
            }

            if (_subtitleRoot != null)
            {
                _subtitleRoot.anchoredPosition = new Vector2(0f, _subtitleBottomOffset);
                if (!_subtitleRoot.gameObject.activeSelf)
                    _subtitleRoot.gameObject.SetActive(true);
            }

            if (_subtitleBox != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_subtitleBox);

            _subtitleActive = true;
            _subtitleRemaining = readingDur;
            _subtitleTargetAlpha = 1f;
        }

        public void HideSubtitle()
        {
            _subtitleActive = false;
            _subtitleRemaining = 0f;
            _subtitleTargetAlpha = 0f;
        }

        // =========================================================================
        // UPDATE LOOP (Smooth Fade In/Out & Timers — Unscaled Time)
        // =========================================================================

        public void TriggerBurnFlash(float intensity = 0.48f)
        {
            InitializeIfNeeded();
            _burnFlashAlpha = Mathf.Clamp(intensity, 0.15f, 0.72f);
            if (_burnFlashImage != null)
            {
                _burnFlashImage.color = new Color(0.88f, 0.12f, 0.08f, _burnFlashAlpha);
                if (!_burnFlashImage.gameObject.activeSelf)
                    _burnFlashImage.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            // Clamp dt so a frame hitch, scene load, or alt-tab never expires a Toast/Subtitle before the player reads it
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            UpdateToastChannel(dt);
            UpdateSubtitleChannel(dt);
            if (_burnFlashAlpha > 0f && _burnFlashImage != null)
            {
                _burnFlashAlpha = Mathf.MoveTowards(_burnFlashAlpha, 0f, dt * 0.92f);
                _burnFlashImage.color = new Color(0.88f, 0.12f, 0.08f, _burnFlashAlpha);
                if (_burnFlashAlpha <= 0.002f && _burnFlashImage.gameObject.activeSelf)
                    _burnFlashImage.gameObject.SetActive(false);
            }
        }

        private void UpdateToastChannel(float dt)
        {
            if (!_toastActive || _toastGroup == null) return;

            if (_toastFadingOut)
            {
                _toastFadeTimer += dt;
                float t = toastFadeOutDuration > 0.001f ? Mathf.Clamp01(_toastFadeTimer / toastFadeOutDuration) : 1f;
                _toastGroup.alpha = Mathf.Lerp(_toastFadeStartAlpha, 0f, t);

                if (t >= 1f)
                {
                    _toastActive = false;
                    _toastFadingOut = false;
                    _activeToastMessage = null;
                    if (_toastQueue.Count > 0)
                        DequeueAndStartToast();
                    else if (_toastRoot != null)
                        _toastRoot.gameObject.SetActive(false);
                }
                return;
            }

            _toastElapsed += dt;
            if (_toastElapsed < toastFadeInDuration)
            {
                _toastGroup.alpha = Mathf.Clamp01(_toastElapsed / Mathf.Max(0.01f, toastFadeInDuration));
            }
            else
            {
                _toastGroup.alpha = 1f;
            }

            if (_toastElapsed >= _toastHoldDuration)
                BeginToastFadeOut();
        }

        private void DequeueAndStartToast()
        {
            if (_toastQueue.Count == 0) return;

            var entry = _toastQueue.Dequeue();
            _toastActive = true;
            _toastFadingOut = false;
            _toastElapsed = 0f;
            _toastHoldDuration = entry.Duration;
            _activeToastMessage = entry.Message;

            if (_toastAccentBar != null)
                _toastAccentBar.color = entry.AccentColor;

            if (_toastText != null)
            {
                _toastText.text = entry.Message;
                float prefW = _toastText.GetPreferredValues(entry.Message).x;
                if (_toastTextLayout != null)
                    _toastTextLayout.preferredWidth = Mathf.Clamp(prefW + 6f, 160f, MaxToastWidth - 44f);
            }

            if (_toastRoot != null && !_toastRoot.gameObject.activeSelf)
                _toastRoot.gameObject.SetActive(true);

            if (_toastBox != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_toastBox);

            if (_toastGroup != null)
                _toastGroup.alpha = 0f;
        }

        private void BeginToastFadeOut()
        {
            _toastFadingOut = true;
            _toastFadeTimer = 0f;
            _toastFadeStartAlpha = _toastGroup != null ? _toastGroup.alpha : 1f;
        }

        private void UpdateSubtitleChannel(float dt)
        {
            if (_subtitleGroup == null) return;

            if (_subtitleActive)
            {
                _subtitleRemaining -= dt;
                if (_subtitleRemaining <= 0f)
                {
                    _subtitleActive = false;
                    _subtitleTargetAlpha = 0f;
                }
            }

            if (!Mathf.Approximately(_subtitleGroup.alpha, _subtitleTargetAlpha))
            {
                float speed = 1f / Mathf.Max(0.05f, subtitleFadeDuration);
                _subtitleGroup.alpha = Mathf.MoveTowards(_subtitleGroup.alpha, _subtitleTargetAlpha, speed * dt);
                if (_subtitleGroup.alpha <= 0.001f && _subtitleTargetAlpha <= 0f)
                {
                    _subtitleGroup.alpha = 0f;
                    if (_subtitleRoot != null && _subtitleRoot.gameObject.activeSelf)
                        _subtitleRoot.gameObject.SetActive(false);
                }
            }
        }

        // =========================================================================
        // HIERARCHY BUILDER (1920x1080 Reference — 3 Non-Overlapping Zones)
        // =========================================================================

        private void BuildAllChannels()
        {
            // Clean up any previous channel container or legacy overlapping text nodes on this Canvas
            Transform oldRoot = transform.Find("UIManager_Channels");
            if (oldRoot != null)
                Destroy(oldRoot.gameObject);

            var rootGo = new GameObject("UIManager_Channels", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(transform, false);
            _channelsRoot = rootGo.GetComponent<RectTransform>();
            _channelsRoot.anchorMin = Vector2.zero;
            _channelsRoot.anchorMax = Vector2.one;
            _channelsRoot.offsetMin = Vector2.zero;
            _channelsRoot.offsetMax = Vector2.zero;

            _channelsRootGroup = rootGo.GetComponent<CanvasGroup>();
            _channelsRootGroup.alpha = _gameplayChannelsVisible ? 1f : 0f;
            _channelsRootGroup.interactable = false;
            _channelsRootGroup.blocksRaycasts = false;

            BuildChannel1_InteractPrompt();
            BuildChannel2_ToastNotification();
            BuildChannel3_Subtitle();
            BuildBurnFlashOverlay();

            _channelsRoot.SetAsLastSibling();
            _channelsBuilt = true;
        }

        private void BuildBurnFlashOverlay()
        {
            var go = new GameObject("BurnFlashOverlay", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(_channelsRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _burnFlashImage = go.GetComponent<UnityEngine.UI.Image>();
            _burnFlashImage.color = new Color(0.88f, 0.12f, 0.08f, 0f);
            _burnFlashImage.raycastTarget = false;
            go.SetActive(false);
        }

        private void BuildChannel1_InteractPrompt()
        {
            // Center screen, 28px below Crosshair
            var rootGo = new GameObject("Channel1_InteractPrompt", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(_channelsRoot, false);
            _promptRoot = rootGo.GetComponent<RectTransform>();
            _promptRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _promptRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _promptRoot.pivot = new Vector2(0.5f, 1f);
            _promptRoot.anchoredPosition = new Vector2(0f, -28f);
            _promptRoot.sizeDelta = new Vector2(MaxPromptWidth, 52f);

            _promptGroup = rootGo.GetComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            _promptGroup.interactable = false;
            _promptGroup.blocksRaycasts = false;

            var boxGo = new GameObject("PromptBox", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            boxGo.transform.SetParent(_promptRoot, false);
            _promptBox = boxGo.GetComponent<RectTransform>();
            _promptBox.anchorMin = new Vector2(0.5f, 1f);
            _promptBox.anchorMax = new Vector2(0.5f, 1f);
            _promptBox.pivot = new Vector2(0.5f, 1f);
            _promptBox.anchoredPosition = Vector2.zero;

            var boxImg = boxGo.GetComponent<UnityEngine.UI.Image>();
            boxImg.sprite = _roundedSprite;
            boxImg.type = UnityEngine.UI.Image.Type.Sliced;
            boxImg.color = PanelBgDark;
            boxImg.raycastTarget = false;

            var border = boxGo.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = PanelBorderSubtle;
            border.effectDistance = new Vector2(1.2f, -1.2f);

            var hlg = boxGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 18, 8, 8);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = boxGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Key Badge [E]
            _promptKeyBadgeGo = new GameObject("KeyBadge", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            _promptKeyBadgeGo.transform.SetParent(_promptBox, false);
            var keyImg = _promptKeyBadgeGo.GetComponent<UnityEngine.UI.Image>();
            keyImg.sprite = _roundedSprite;
            keyImg.type = UnityEngine.UI.Image.Type.Sliced;
            keyImg.color = KeyBadgeBg;
            keyImg.raycastTarget = false;

            var keyHlg = _promptKeyBadgeGo.GetComponent<HorizontalLayoutGroup>();
            keyHlg.padding = new RectOffset(9, 9, 3, 3);
            keyHlg.childAlignment = TextAnchor.MiddleCenter;
            keyHlg.childControlWidth = true;
            keyHlg.childControlHeight = true;
            keyHlg.childForceExpandWidth = false;
            keyHlg.childForceExpandHeight = false;

            var keyLe = _promptKeyBadgeGo.GetComponent<LayoutElement>();
            keyLe.minWidth = 34f;
            keyLe.minHeight = 32f;

            _promptKeyText = CreateTMP("KeyText", _promptKeyBadgeGo.transform, "E", 19f, FontStyles.Bold, TextKeyDark, TextAlignmentOptions.Center);
            _promptKeyText.textWrappingMode = TextWrappingModes.NoWrap;

            // Single-line Action Text
            _promptActionText = CreateTMP("ActionText", _promptBox, "", 21f, FontStyles.Bold, TextPrimaryIvory, TextAlignmentOptions.MidlineLeft);
            _promptActionText.textWrappingMode = TextWrappingModes.NoWrap;
            _promptActionText.overflowMode = TextOverflowModes.Ellipsis;
            _promptActionLayout = _promptActionText.gameObject.AddComponent<LayoutElement>();
            _promptActionLayout.preferredWidth = 220f;

            rootGo.SetActive(false);
        }

        private void BuildChannel2_ToastNotification()
        {
            // Upper-Left, cleanly below Top-Left Quota/Objective card (y = -162 at 1920x1080)
            var rootGo = new GameObject("Channel2_ToastNotification", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(_channelsRoot, false);
            _toastRoot = rootGo.GetComponent<RectTransform>();
            _toastRoot.anchorMin = new Vector2(0f, 1f);
            _toastRoot.anchorMax = new Vector2(0f, 1f);
            _toastRoot.pivot = new Vector2(0f, 1f);
            _toastRoot.anchoredPosition = new Vector2(28f, -162f);
            _toastRoot.sizeDelta = new Vector2(MaxToastWidth, 84f);

            _toastGroup = rootGo.GetComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.interactable = false;
            _toastGroup.blocksRaycasts = false;

            var boxGo = new GameObject("ToastBox", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            boxGo.transform.SetParent(_toastRoot, false);
            _toastBox = boxGo.GetComponent<RectTransform>();
            _toastBox.anchorMin = new Vector2(0f, 1f);
            _toastBox.anchorMax = new Vector2(0f, 1f);
            _toastBox.pivot = new Vector2(0f, 1f);
            _toastBox.anchoredPosition = Vector2.zero;

            var bgImg = boxGo.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = _roundedSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = new Color(15f / 255f, 17f / 255f, 22f / 255f, 0.90f);
            bgImg.raycastTarget = false;

            var border = boxGo.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = PanelBorderSubtle;
            border.effectDistance = new Vector2(1.2f, -1.2f);

            var hlg = boxGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 18, 0, 0);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var csf = boxGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Left semantic accent stripe (5px)
            var barGo = new GameObject("AccentBar", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(LayoutElement));
            barGo.transform.SetParent(_toastBox, false);
            _toastAccentBar = barGo.GetComponent<UnityEngine.UI.Image>();
            _toastAccentBar.sprite = _solidSprite;
            _toastAccentBar.color = ColorInfo;
            _toastAccentBar.raycastTarget = false;
            var barLe = barGo.GetComponent<LayoutElement>();
            barLe.minWidth = 5f;
            barLe.preferredWidth = 5f;
            barLe.minHeight = 42f;

            // Padded text wrapper
            var textWrapGo = new GameObject("TextWrap", typeof(RectTransform), typeof(VerticalLayoutGroup));
            textWrapGo.transform.SetParent(_toastBox, false);
            var vlg = textWrapGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, 10, 10);
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            _toastText = CreateTMP("ToastText", textWrapGo.transform, "", 19.5f, FontStyles.Bold, TextPrimaryIvory, TextAlignmentOptions.MidlineLeft);
            _toastText.textWrappingMode = TextWrappingModes.Normal;
            _toastTextLayout = _toastText.gameObject.AddComponent<LayoutElement>();
            _toastTextLayout.preferredWidth = 360f;

            rootGo.SetActive(false);
        }

        private void BuildChannel3_Subtitle()
        {
            // Bottom-Center, ~80px from screen bottom, auto-sizing width clamped to 70% of 1920px (1344px)
            var rootGo = new GameObject("Channel3_Subtitle", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(_channelsRoot, false);
            _subtitleRoot = rootGo.GetComponent<RectTransform>();
            _subtitleRoot.anchorMin = new Vector2(0.5f, 0f);
            _subtitleRoot.anchorMax = new Vector2(0.5f, 0f);
            _subtitleRoot.pivot = new Vector2(0.5f, 0f);
            _subtitleRoot.anchoredPosition = new Vector2(0f, _subtitleBottomOffset);
            _subtitleRoot.sizeDelta = new Vector2(MaxSubtitleWidth, 120f);

            _subtitleGroup = rootGo.GetComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f;
            _subtitleGroup.interactable = false;
            _subtitleGroup.blocksRaycasts = false;

            var boxGo = new GameObject("SubtitleBox", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            boxGo.transform.SetParent(_subtitleRoot, false);
            _subtitleBox = boxGo.GetComponent<RectTransform>();
            _subtitleBox.anchorMin = new Vector2(0.5f, 0f);
            _subtitleBox.anchorMax = new Vector2(0.5f, 0f);
            _subtitleBox.pivot = new Vector2(0.5f, 0f);
            _subtitleBox.anchoredPosition = Vector2.zero;

            var bgImg = boxGo.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = _roundedSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = SubtitleBgDark;
            bgImg.raycastTarget = false;

            var border = boxGo.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = new Color(1f, 1f, 1f, 0.10f);
            border.effectDistance = new Vector2(1f, -1f);

            var hlg = boxGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(28, 28, 14, 14);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = boxGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _subtitleText = CreateTMP("SubtitleText", _subtitleBox, "", 23f, FontStyles.Normal, TextPrimaryIvory, TextAlignmentOptions.Center);
            _subtitleText.textWrappingMode = TextWrappingModes.Normal;
            _subtitleText.lineSpacing = 6f;
            _subtitleTextLayout = _subtitleText.gameObject.AddComponent<LayoutElement>();
            _subtitleTextLayout.preferredWidth = 600f;

            rootGo.SetActive(false);
        }

        // =========================================================================
        // HELPERS
        // =========================================================================

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (SharedFont != null) tmp.font = SharedFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static string SanitizeSingleLine(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string s = raw.Replace("\r\n", " ").Replace("\n", " ").Trim();
            while (s.Contains("  "))
                s = s.Replace("  ", " ");
            return s;
        }

        private static bool TrySplitLeadingKeyBadge(string input, out string key, out string action)
        {
            key = string.Empty;
            action = input;
            if (string.IsNullOrEmpty(input) || input[0] != '[') return false;

            int closeIdx = input.IndexOf(']');
            if (closeIdx <= 1 || closeIdx > 16 || closeIdx >= input.Length - 1)
                return false;

            string candidateKey = input.Substring(1, closeIdx - 1).Trim();
            string rest = input.Substring(closeIdx + 1).Trim();
            if (string.IsNullOrEmpty(candidateKey) || string.IsNullOrEmpty(rest))
                return false;

            // Only treat as a key badge when it looks like a key prompt (not "[KHÓA ĐỎ]" or "[MẤT ĐIỆN]")
            string upper = candidateKey.ToUpperInvariant();
            if (upper.Contains("KHÓA") || upper.Contains("MẤT ĐIỆN") || upper.Contains("CẢNH BÁO"))
                return false;

            key = candidateKey;
            action = rest;
            return true;
        }

        private static void EnsureSharedFont()
        {
            if (_sharedFont != null) return;
            var ttf = Resources.Load<Font>("Fonts/BeVietnamPro-SemiBold");
            if (ttf != null)
            {
                _sharedFont = TMP_FontAsset.CreateFontAsset(ttf, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                if (_sharedFont != null)
                {
                    _sharedFont.name = "BeVietnamPro-SemiBold SDF (Shared)";
                    _sharedFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    _sharedFont.isMultiAtlasTexturesEnabled = true;
                    _sharedFont.hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
            }
            if (_sharedFont == null)
                _sharedFont = TMP_Settings.defaultFontAsset;
        }

        private static void EnsureRuntimeSprites()
        {
            if (_roundedSprite == null)
            {
                const int sz = 48;
                const int r = 10;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = Mathf.Max(r - x, 0, x - (sz - 1 - r));
                        float dy = Mathf.Max(r - y, 0, y - (sz - 1 - r));
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(r - dist + 0.5f) * 255f);
                        px[y * sz + x] = new Color32(255, 255, 255, a);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _roundedSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            }

            if (_solidSprite == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var cols = new Color32[16];
                for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(cols);
                tex.Apply(false, true);
                _solidSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }
}

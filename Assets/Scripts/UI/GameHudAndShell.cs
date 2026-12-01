using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TangleUntangler
{
    /// <summary>
    /// Builds and drives the palette-styled uGUI + TextMeshPro HUD, pull-tension gauge, combo badge,
    /// bag counter, Title, Pause/4-way Upgrades, and Mission Result screens.
    /// </summary>
    public class GameHudAndShell : MonoBehaviour
    {
        private Canvas _canvas;
        private Sprite _whiteSprite;

        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _endPanel;
        private Image _fadeOverlay;

        private TextMeshProUGUI _titlePromptText;

        // HUD
        private TextMeshProUGUI _objectiveText;
        private Image _progressFill;
        private TextMeshProUGUI _timerText;
        private TextMeshProUGUI _resourcesText;
        private TextMeshProUGUI _comboText;
        private GameObject _pullBarBg;
        private Image _pullBarFill;
        private TextMeshProUGUI _hoverPromptText;
        private TextMeshProUGUI _toolHintText;
        private Image _tool1Bg;
        private Image _tool2Bg;
        private TextMeshProUGUI _toastText;
        private Image _toastBg;
        private Coroutine _toastRoutine;

        // Pause & Upgrades
        private TextMeshProUGUI _pauseCoinsText;
        private TextMeshProUGUI _upScannerText;
        private TextMeshProUGUI _upPliersText;
        private TextMeshProUGUI _upRecyclerText;
        private TextMeshProUGUI _upBagText;
        private Slider _musicSlider;
        private Slider _sfxSlider;

        // End
        private TextMeshProUGUI _endTitleText;
        private TextMeshProUGUI _endSummaryText;

        private void Awake()
        {
            CreateWhiteSprite();
            BuildUiHierarchy();
        }

        private void OnEnable()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.HudChanged += RefreshHud;
            }
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.HudChanged -= RefreshHud;
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.HudChanged += RefreshHud;
                OnStateChanged(GameLoop.Instance.State);
                RefreshHud();
            }
        }

        private void OnDisable()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.HudChanged -= RefreshHud;
            }
        }

        private void Update()
        {
            if (_titlePanel != null && _titlePanel.activeSelf && _titlePromptText != null)
            {
                float alpha = Mathf.Lerp(0.45f, 1.0f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
                Color c = Palette.UiTextMain;
                c.a = alpha;
                _titlePromptText.color = c;
            }

            if (GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
            {
                var player = GameLoop.Instance.Player;
                UpdateHoverPrompt(player);
                UpdatePullGauge(player);
            }
        }

        private void UpdateHoverPrompt(FirstPersonController player)
        {
            if (_hoverPromptText == null || player == null) return;

            if (player.HoveredBreaker != null)
            {
                _hoverPromptText.text = player.HoveredBreaker.GetPromptText();
                _hoverPromptText.color = player.HoveredBreaker.IsPowerOff ? Palette.AccentGreen : Palette.AccentAmber;
            }
            else if (player.HoveredRecycler != null)
            {
                _hoverPromptText.text = player.HoveredRecycler.GetPromptText();
                _hoverPromptText.color = Palette.AccentCyan;
            }
            else if (player.HoveredCable != null)
            {
                var c = player.HoveredCable;
                _hoverPromptText.text = c.GetStatusLabel();
                if (c.CurrentStatus == CableStatus.Active)
                    _hoverPromptText.color = Palette.AccentRed;
                else if (c.IsBlocked() || c.CurrentStatus == CableStatus.Unknown)
                    _hoverPromptText.color = Palette.AccentAmber;
                else
                    _hoverPromptText.color = Palette.AccentGreen;
            }
            else if (player.IsClimbing)
            {
                _hoverPromptText.text = "ĐANG TRÊN THANG  —  [W/S] Lên/Xuống  |  [Space] Nhảy xuống";
                _hoverPromptText.color = Palette.AccentCyan;
            }
            else if (player.CarriedLadder != null)
            {
                _hoverPromptText.text = "ĐANG MANG THANG  —  Nhìn xuống vị trí muốn đặt và bấm [E]";
                _hoverPromptText.color = Palette.AccentAmber;
            }
            else if (player.HoveredLadder != null)
            {
                _hoverPromptText.text = "THANG CLEANWIRE  —  Đi tới bấm [W] để leo  |  [E] Nhấc mang đi";
                _hoverPromptText.color = Palette.AccentGreen;
            }
            else
            {
                _hoverPromptText.text = "";
            }
        }

        private void UpdatePullGauge(FirstPersonController player)
        {
            if (_pullBarBg == null || _pullBarFill == null || player == null) return;
            bool pulling = player.PullProgress > 0.01f;
            _pullBarBg.SetActive(pulling);
            if (pulling)
                _pullBarFill.fillAmount = player.PullProgress;
        }

        private void CreateWhiteSprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var pixels = new[] { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(pixels);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        private void BuildUiHierarchy()
        {
            if (FindObjectsByType<EventSystem>().Length == 0)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = Camera.main;
            _canvas.planeDistance = 0.45f;
            _canvas.sortingOrder = 100;

            var scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            BuildTitlePanel();
            BuildHudPanel();
            BuildPausePanel();
            BuildEndPanel();
            BuildFadeOverlay();
        }

        private void BuildTitlePanel()
        {
            _titlePanel = CreatePanel("TitlePanel", transform, Vector2.zero, Vector2.one, Color.clear);

            var titlePill = CreatePanel("TitlePill", _titlePanel.transform, new Vector2(0.16f, 0.45f), new Vector2(0.84f, 0.76f), WithAlpha(Palette.UiPanelBg, 0.64f));
            AddOutline(titlePill, Palette.UiPanelBorder, 2f);

            var titleTmp = CreateText("TitleText", titlePill.transform, "TANGLE UNTANGLER", 78, FontStyles.Bold, Palette.AccentAmber, TextAlignmentOptions.Center);
            SetRect(titleTmp.rectTransform, new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.90f));
            titleTmp.characterSpacing = 6f;
            titleTmp.outlineWidth = 0.24f;

            var subTmp = CreateText("SubtitleText", titlePill.transform, "CLEANWIRE  -  WIRETOWN SHIFT 01", 26, FontStyles.Bold, Palette.AccentCyan, TextAlignmentOptions.Center);
            SetRect(subTmp.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.36f));
            subTmp.characterSpacing = 4f;
            subTmp.outlineWidth = 0.20f;

            var promptPill = CreatePanel("PromptPill", _titlePanel.transform, new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.23f), WithAlpha(Palette.UiPanelBg, 0.82f));
            AddOutline(promptPill, Palette.UiPanelBorder, 2f);
            _titlePromptText = CreateText("PromptText", promptPill.transform, "NHẤN PHÍM BẤT KỲ HOẶC CLICK ĐỂ BẮT ĐẦU", 24, FontStyles.Bold, Palette.UiTextMain, TextAlignmentOptions.Center);
            SetRect(_titlePromptText.rectTransform, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.9f));
            _titlePromptText.characterSpacing = 3f;
        }

        private void BuildHudPanel()
        {
            _hudPanel = CreatePanel("HudPanel", transform, Vector2.zero, Vector2.one, Color.clear);

            // Top-left: Objective, Cluster Progress & Timer
            var topLeft = CreatePanel("ObjectiveBox", _hudPanel.transform, new Vector2(0.02f, 0.79f), new Vector2(0.35f, 0.96f), WithAlpha(Palette.UiPanelBg, 0.86f));
            AddOutline(topLeft, Palette.UiPanelBorder, 2f);

            _objectiveText = CreateText("ObjectiveText", topLeft.transform, "Dây đã gỡ: 0 / 24  |  Cụm: 0/5", 24, FontStyles.Bold, Palette.UiTextMain, TextAlignmentOptions.Left);
            SetRect(_objectiveText.rectTransform, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.90f));

            var barBg = CreatePanel("ProgressBg", topLeft.transform, new Vector2(0.06f, 0.33f), new Vector2(0.94f, 0.48f), Palette.UiPanelHeader);
            var fillGo = CreatePanel("ProgressFill", barBg.transform, Vector2.zero, Vector2.one, Palette.AccentGreen);
            _progressFill = fillGo.GetComponent<Image>();
            _progressFill.type = Image.Type.Filled;
            _progressFill.fillMethod = Image.FillMethod.Horizontal;
            _progressFill.fillAmount = 0f;

            _timerText = CreateText("TimerText", topLeft.transform, "Thời gian: 03:00", 21, FontStyles.Bold, Palette.AccentAmber, TextAlignmentOptions.Left);
            SetRect(_timerText.rectTransform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.30f));

            // Top-right: Coins, Bag Spools, Combo
            var topRight = CreatePanel("ResourcesBox", _hudPanel.transform, new Vector2(0.64f, 0.79f), new Vector2(0.98f, 0.96f), WithAlpha(Palette.UiPanelBg, 0.86f));
            AddOutline(topRight, Palette.UiPanelBorder, 2f);
            _resourcesText = CreateText("ResourcesText", topRight.transform, "", 21, FontStyles.Bold, Palette.UiTextMain, TextAlignmentOptions.Right);
            SetRect(_resourcesText.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.90f));

            _comboText = CreateText("ComboText", _hudPanel.transform, "", 30, FontStyles.Bold, Palette.AccentAmber, TextAlignmentOptions.Right);
            SetRect(_comboText.rectTransform, new Vector2(0.68f, 0.71f), new Vector2(0.98f, 0.78f));

            // Center Crosshair + Pull Tension Bar + Prompt
            var cross = CreatePanel("Crosshair", _hudPanel.transform, new Vector2(0.496f, 0.494f), new Vector2(0.504f, 0.506f), Palette.UiTextMain);
            AddOutline(cross, Palette.UiPanelBg, 1.5f);

            _pullBarBg = CreatePanel("PullBarBg", _hudPanel.transform, new Vector2(0.43f, 0.46f), new Vector2(0.57f, 0.478f), Palette.UiPanelBg);
            AddOutline(_pullBarBg, Palette.AccentAmber, 1.5f);
            var pFill = CreatePanel("PullBarFill", _pullBarBg.transform, Vector2.zero, Vector2.one, Palette.AccentGreen);
            _pullBarFill = pFill.GetComponent<Image>();
            _pullBarFill.type = Image.Type.Filled;
            _pullBarFill.fillMethod = Image.FillMethod.Horizontal;
            _pullBarFill.fillAmount = 0f;
            _pullBarBg.SetActive(false);

            _hoverPromptText = CreateText("HoverPrompt", _hudPanel.transform, "", 23, FontStyles.Bold, Palette.AccentGreen, TextAlignmentOptions.Center);
            SetRect(_hoverPromptText.rectTransform, new Vector2(0.20f, 0.37f), new Vector2(0.80f, 0.45f));

            // Toast notification
            _toastBg = CreatePanel("ToastBg", _hudPanel.transform, new Vector2(0.23f, 0.71f), new Vector2(0.77f, 0.78f), WithAlpha(Palette.UiPanelBg, 0.92f)).GetComponent<Image>();
            AddOutline(_toastBg.gameObject, Palette.AccentCyan, 2f);
            _toastText = CreateText("ToastText", _toastBg.transform, "", 20, FontStyles.Bold, Palette.UiTextMain, TextAlignmentOptions.Center);
            SetRect(_toastText.rectTransform, new Vector2(0.03f, 0.1f), new Vector2(0.97f, 0.9f));
            _toastBg.gameObject.SetActive(false);

            // Bottom Tool Selector
            var bottomBar = CreatePanel("ToolBar", _hudPanel.transform, new Vector2(0.26f, 0.03f), new Vector2(0.74f, 0.14f), WithAlpha(Palette.UiPanelBg, 0.88f));
            AddOutline(bottomBar, Palette.UiPanelBorder, 2f);

            _tool1Bg = CreatePanel("Tool1", bottomBar.transform, new Vector2(0.03f, 0.24f), new Vector2(0.48f, 0.88f), Palette.UiPanelHeader).GetComponent<Image>();
            var t1 = CreateText("Tool1Txt", _tool1Bg.transform, "[1] KÌM CẮT (GIỮ TRÁI)", 20, FontStyles.Bold, Palette.UiTextMain, TextAlignmentOptions.Center);
            SetRect(t1.rectTransform, Vector2.zero, Vector2.one);

            _tool2Bg = CreatePanel("Tool2", bottomBar.transform, new Vector2(0.52f, 0.24f), new Vector2(0.97f, 0.88f), Palette.UiPanelHeader).GetComponent<Image>();
            var t2 = CreateText("Tool2Txt", _tool2Bg.transform, "[2] KÍNH QUÉT", 20, FontStyles.Bold, Palette.UiTextMain, TextAlignmentOptions.Center);
            SetRect(t2.rectTransform, Vector2.zero, Vector2.one);

            _toolHintText = CreateText("ToolHint", bottomBar.transform, "[Giữ Trái] Rút cắt  |  [Phải/F] Quét  |  [E] Cầu dao / Tái chế / Thang  |  [U] Nâng cấp", 14, FontStyles.Normal, Palette.UiTextMuted, TextAlignmentOptions.Center);
            SetRect(_toolHintText.rectTransform, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.22f));
        }

        private void BuildPausePanel()
        {
            _pausePanel = CreatePanel("PausePanel", transform, Vector2.zero, Vector2.one, WithAlpha(Palette.UiPanelBg, 0.78f));
            var box = CreatePanel("PauseCard", _pausePanel.transform, new Vector2(0.22f, 0.10f), new Vector2(0.78f, 0.90f), Palette.UiPanelBg);
            AddOutline(box, Palette.UiPanelBorder, 3f);

            var hdr = CreateText("PauseHdr", box.transform, "XƯỞNG & NÂNG CẤP CLEANWIRE", 32, FontStyles.Bold, Palette.AccentAmber, TextAlignmentOptions.Center);
            SetRect(hdr.rectTransform, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));

            _pauseCoinsText = CreateText("PauseCoins", box.transform, "Coins: 0", 22, FontStyles.Bold, Palette.AccentGreen, TextAlignmentOptions.Center);
            SetRect(_pauseCoinsText.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.85f));

            _upScannerText = CreateActionButton(box.transform, "BtnUpScanner", new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.75f), Palette.UiPanelHeader, () =>
            {
                if (GameLoop.Instance != null && GameLoop.Instance.TryUpgradeScanner()) RefreshHud();
            });
            _upPliersText = CreateActionButton(box.transform, "BtnUpPliers", new Vector2(0.08f, 0.55f), new Vector2(0.92f, 0.64f), Palette.UiPanelHeader, () =>
            {
                if (GameLoop.Instance != null && GameLoop.Instance.TryUpgradePliers()) RefreshHud();
            });
            _upRecyclerText = CreateActionButton(box.transform, "BtnUpRecycler", new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.53f), Palette.UiPanelHeader, () =>
            {
                if (GameLoop.Instance != null && GameLoop.Instance.TryUpgradeRecycler()) RefreshHud();
            });
            _upBagText = CreateActionButton(box.transform, "BtnUpBag", new Vector2(0.08f, 0.33f), new Vector2(0.92f, 0.42f), Palette.UiPanelHeader, () =>
            {
                if (GameLoop.Instance != null && GameLoop.Instance.TryUpgradeBag()) RefreshHud();
            });

            _musicSlider = CreateLabeledSlider(box.transform, "Nhạc nền", new Vector2(0.08f, 0.21f), new Vector2(0.48f, 0.29f),
                SynthAudio.Instance != null ? SynthAudio.Instance.MusicVolume : 0.55f,
                v => SynthAudio.Instance?.SetMusicVolume(v));
            _sfxSlider = CreateLabeledSlider(box.transform, "Hiệu ứng SFX", new Vector2(0.52f, 0.21f), new Vector2(0.92f, 0.29f),
                SynthAudio.Instance != null ? SynthAudio.Instance.SFXVolume : 0.80f,
                v => SynthAudio.Instance?.SetSFXVolume(v));

            CreateActionButton(box.transform, "BtnResume", new Vector2(0.08f, 0.06f), new Vector2(0.48f, 0.16f), Palette.AccentGreen, () => GameLoop.Instance?.ResumeRun(), "TIẾP TỤC", Palette.UiPanelBg);
            CreateActionButton(box.transform, "BtnRestartPause", new Vector2(0.52f, 0.06f), new Vector2(0.92f, 0.16f), Palette.AccentAmber, () => GameLoop.Instance?.RestartRun(), "CHƠI LẠI", Palette.UiPanelBg);
        }

        private void BuildEndPanel()
        {
            _endPanel = CreatePanel("EndPanel", transform, Vector2.zero, Vector2.one, WithAlpha(Palette.UiPanelBg, 0.82f));
            var box = CreatePanel("EndCard", _endPanel.transform, new Vector2(0.25f, 0.22f), new Vector2(0.75f, 0.80f), Palette.UiPanelBg);
            AddOutline(box, Palette.UiPanelBorder, 3f);

            _endTitleText = CreateText("EndTitle", box.transform, "HOÀN THÀNH CA LÀM!", 42, FontStyles.Bold, Palette.AccentGreen, TextAlignmentOptions.Center);
            SetRect(_endTitleText.rectTransform, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.90f));

            _endSummaryText = CreateText("EndSummary", box.transform, "", 25, FontStyles.Normal, Palette.UiTextMain, TextAlignmentOptions.Center);
            SetRect(_endSummaryText.rectTransform, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.66f));

            CreateActionButton(box.transform, "BtnRestartEnd", new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.22f), Palette.AccentGreen, () => GameLoop.Instance?.RestartRun(), "CHƠI LẠI CA MỚI", Palette.UiPanelBg);
        }

        private void BuildFadeOverlay()
        {
            var fadeGo = CreatePanel("FadeOverlay", transform, Vector2.zero, Vector2.one, WithAlpha(Palette.UiPanelBg, 0f));
            _fadeOverlay = fadeGo.GetComponent<Image>();
            _fadeOverlay.raycastTarget = false;
        }

        public void ShowPauseUpgrades(bool highlight) => RefreshHud();

        public void ShowToast(string msg, Color borderColor)
        {
            if (_toastBg == null || _toastText == null) return;
            _toastText.text = msg;
            var ol = _toastBg.GetComponent<Outline>();
            if (ol != null) ol.effectColor = borderColor;
            _toastBg.gameObject.SetActive(true);
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(HideToastAfter(2.6f));
        }

        private IEnumerator HideToastAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (_toastBg != null) _toastBg.gameObject.SetActive(false);
        }

        private void OnStateChanged(GameState state)
        {
            if (_titlePanel != null) _titlePanel.SetActive(state == GameState.Title);
            if (_hudPanel != null) _hudPanel.SetActive(state == GameState.Playing);
            if (_pausePanel != null) _pausePanel.SetActive(state == GameState.Paused);
            if (_endPanel != null) _endPanel.SetActive(state == GameState.Won || state == GameState.Lost);

            if (state == GameState.Won || state == GameState.Lost)
            {
                var g = GameLoop.Instance;
                bool won = state == GameState.Won;
                _endTitleText.text = won ? "HOÀN THÀNH KHU PHỐ!" : "HẾT GIỜ CA LÀM!";
                _endTitleText.color = won ? Palette.AccentGreen : Palette.AccentRed;
                _endSummaryText.text =
                    $"Đánh giá: {g.EarnedStars} / 3 SAO\n" +
                    $"Dây đã gỡ: {g.ClearedSafeCables} / {g.TotalSafeCables}  ({g.ClearedClusters}/{g.TotalClusters} cụm sáng đèn)\n" +
                    $"Coins kiếm được: +{g.ShiftCoinsEarned}  (Tổng: {g.Profile.Coins})\n" +
                    $"Sự cố dây điện: {g.ShiftMistakes}";
            }

            StartCoroutine(FadePulse());
            RefreshHud();
        }

        private IEnumerator FadePulse()
        {
            if (_fadeOverlay == null) yield break;
            Color c = Palette.UiPanelBg;
            yield return Ease.Tween(0.28f, t =>
            {
                c.a = Mathf.Lerp(0.75f, 0f, t);
                _fadeOverlay.color = c;
            }, Ease.OutCubic, true);
        }

        private void RefreshHud()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (_objectiveText != null)
                _objectiveText.text = $"Dây đã gỡ: {g.ClearedSafeCables} / {g.TotalSafeCables}  |  Cụm: {g.ClearedClusters}/{g.TotalClusters}";

            if (_progressFill != null)
                _progressFill.fillAmount = g.TotalSafeCables > 0 ? (float)g.ClearedSafeCables / g.TotalSafeCables : 0f;

            if (_timerText != null)
            {
                int secs = Mathf.CeilToInt(g.TimeRemaining);
                _timerText.text = $"Thời gian: {secs / 60:00}:{secs % 60:00}";
                _timerText.color = secs <= 25 ? Palette.AccentRed : Palette.AccentAmber;
            }

            if (_resourcesText != null && g.Profile != null)
            {
                string bagStr = g.IsBagFull() ? $"Túi ĐẦY ({g.BagSpoolCount}/{g.GetBagCapacity()})" : $"Túi: {g.BagSpoolCount}/{g.GetBagCapacity()} cuộn";
                _resourcesText.text =
                    $"Lv.{g.Profile.PlayerLevel}  |  Coins: {g.Profile.Coins}\n" +
                    $"{bagStr}  |  Đồng:{g.Profile.Copper} Nhựa:{g.Profile.Plastic}";
            }

            if (_comboText != null)
            {
                _comboText.text = g.ComboCount >= 2 ? $"COMBO x{g.ComboCount}!" : "";
            }

            if (g.Player != null && _tool1Bg != null && _tool2Bg != null)
            {
                bool isPliers = g.Player.ActiveTool == CleanTool.Pliers;
                _tool1Bg.color = isPliers ? Palette.AccentAmber : Palette.UiPanelHeader;
                _tool2Bg.color = !isPliers ? Palette.AccentCyan : Palette.UiPanelHeader;
                var txt1 = _tool1Bg.GetComponentInChildren<TextMeshProUGUI>();
                var txt2 = _tool2Bg.GetComponentInChildren<TextMeshProUGUI>();
                if (txt1 != null) txt1.color = isPliers ? Palette.UiPanelBg : Palette.UiTextMain;
                if (txt2 != null) txt2.color = !isPliers ? Palette.UiPanelBg : Palette.UiTextMain;
            }

            if (g.Profile != null && _pauseCoinsText != null)
            {
                _pauseCoinsText.text = $"Coins hiện có: {g.Profile.Coins}  |  Túi đang giữ: {g.BagSpoolCount}/{g.GetBagCapacity()} cuộn";
                _upScannerText.text = FormatUpgradeLabel("Kính quét (tăng tầm quét)", g.Profile.ScannerLevel, g.GetUpgradeCost(g.Profile.ScannerLevel));
                _upPliersText.text = FormatUpgradeLabel("Kìm cắt (rút nhanh & cắt đôi Lv.3)", g.Profile.PliersLevel, g.GetUpgradeCost(g.Profile.PliersLevel));
                _upRecyclerText.text = FormatUpgradeLabel("Máy tái chế (+35% Coins/cấp)", g.Profile.RecyclerLevel, g.GetUpgradeCost(g.Profile.RecyclerLevel));
                _upBagText.text = FormatUpgradeLabel($"Túi chứa dây (+3 cuộn, hiện {g.GetBagCapacity()})", g.Profile.BagLevel, g.GetUpgradeCost(g.Profile.BagLevel));
            }
        }

        private static string FormatUpgradeLabel(string name, int lv, int cost)
        {
            return lv >= 3 ? $"{name}  —  [CẤP TỐI ĐA Lv.3]" : $"{name} (Lv.{lv})  —  Nâng cấp: {cost} Coins";
        }

        private GameObject CreatePanel(string goName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(goName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetRect(rt, anchorMin, anchorMax);
            var img = go.GetComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return go;
        }

        private static TextMeshProUGUI CreateText(string goName, Transform parent, string content, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(goName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.characterSpacing = 1.5f;
            tmp.outlineWidth = 0.16f;
            tmp.outlineColor = Palette.UiPanelBg;
            tmp.raycastTarget = false;
            return tmp;
        }

        private TextMeshProUGUI CreateActionButton(Transform parent, string goName, Vector2 min, Vector2 max, Color bg, UnityEngine.Events.UnityAction onClick, string label = "", Color? textColor = null)
        {
            var go = CreatePanel(goName, parent, min, max, bg);
            AddOutline(go, Palette.UiPanelBorder, 2f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            var tmp = CreateText("Label", go.transform, label, 20, FontStyles.Bold, textColor ?? Palette.UiTextMain, TextAlignmentOptions.Center);
            SetRect(tmp.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            return tmp;
        }

        private Slider CreateLabeledSlider(Transform parent, string title, Vector2 min, Vector2 max, float initial, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var container = CreatePanel($"Slider_{title}", parent, min, max, Color.clear);
            var lbl = CreateText("Title", container.transform, title, 18, FontStyles.Bold, Palette.UiTextMuted, TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0f, 0.55f), new Vector2(1f, 1f));

            var sliderGo = CreatePanel("Slider", container.transform, new Vector2(0f, 0.08f), new Vector2(1f, 0.45f), Palette.UiPanelHeader);
            var fillArea = CreatePanel("FillArea", sliderGo.transform, new Vector2(0.02f, 0.2f), new Vector2(0.98f, 0.8f), Color.clear);
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Palette.AccentCyan);
            var handleArea = CreatePanel("HandleArea", sliderGo.transform, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), Color.clear);
            var handle = CreatePanel("Handle", handleArea.transform, Vector2.zero, new Vector2(0.06f, 1f), Palette.UiTextMain);

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddOutline(GameObject go, Color color, float dist)
        {
            var ol = go.AddComponent<Outline>();
            ol.effectColor = color;
            ol.effectDistance = new Vector2(dist, -dist);
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThePencilRoom
{
    /// <summary>
    /// Industrial paper-form HUD for The Pencil Room (GDD Section 11):
    /// - Top-Left: Day, Shift Clock, Daily Quota
    /// - Top-Right: Credits, Reputation, Power state
    /// - Bottom-Center: Held workpiece / station interaction prompt + Toast + Foreman Intercom
    /// - Bottom-Right: Compact Machine Lamp LEDs (Green/Yellow/Red) &amp; Quality readout
    /// - [Tab] Clipboard Overlay: Current Order Rules, Upgrades &amp; Machines Shop, Collected Lore Evidence, Assist Mode
    /// </summary>
    public class PencilRoomHud : MonoBehaviour
    {
        private GameObject _titleRoot;
        private GameObject _hudRoot;
        private GameObject _clipboardRoot;
        private GameObject _loreRoot;
        private GameObject _day4LetterRoot;
        private GameObject _basementChoiceRoot;
        private GameObject _endingRoot;
        private GameObject _dreamRoot;
        private TextMeshProUGUI _dreamTitleText;
        private TextMeshProUGUI _dreamBodyText;
        private GameObject _stealthBanner;
        private Image _stealthBannerImg;
        private TextMeshProUGUI _stealthText;

        private TextMeshProUGUI _dayQuotaText;
        private TextMeshProUGUI _creditsRepText;
        private TextMeshProUGUI _promptText;
        private GameObject _promptPanel;
        private TextMeshProUGUI _foremanText;
        private GameObject _foremanBar;
        private TextMeshProUGUI _toastText;
        private TextMeshProUGUI _impactStampText;
        private TextMeshProUGUI _inspectBoxText;
        private RectTransform _inspectPanelRt;
        private TextMeshProUGUI _machineStatusText;

        // Tactile Station Mini-Mechanic HUD + Day 1 Step Tutorial
        private GameObject _miniPanel;
        private TextMeshProUGUI _miniTitleText;
        private TextMeshProUGUI _miniVerbText;
        private TextMeshProUGUI _miniStatusText;
        private RectTransform _miniSweetBand;
        private RectTransform _miniDangerBand;
        private RectTransform _miniFillBar;
        private RectTransform _miniNeedle;
        private RectTransform _miniSteadyTrack;
        private RectTransform _miniSteadyDot;
        private GameObject _miniSectorRow;
        private Image[] _miniSectorDots;

        // Diegetic 3D-projected Handle Grab Ring for Station 3 Screw Press
        private RectTransform _pressHandleRingRoot;
        private Image _pressHandleRingImg;
        private RectTransform _pressHandleKnobRt;
        private Image _pressHandleKnobImg;
        private TextMeshProUGUI _pressHandleLabelText;
        private RectTransform _kilnTempRingRoot;
        private Image _kilnTempRingImg;
        private RectTransform _kilnTempDotRt;
        private TextMeshProUGUI _kilnTempLabelText;
        private RectTransform _kilnTimeRingRoot;
        private Image _kilnTimeRingImg;
        private RectTransform _kilnTimeDotRt;
        private TextMeshProUGUI _kilnTimeLabelText;
        private float _pressRingDisplayAngleDeg;
        private bool _pressRingInit;
        private static Sprite _circleRingSprite;
        private static Sprite _circleDotSprite;

        // Right-side Physical Chisel Telemetry UI (keeps center 3D workbench unobstructed!)
        private GameObject _chiselTelPanel;
        private TextMeshProUGUI _chiselTitleText;
        private TextMeshProUGUI _chiselWoodText;
        private TextMeshProUGUI _chiselPressLabel;
        private RectTransform _chiselPressFill;
        private Image _chiselPressFillImg;
        private TextMeshProUGUI _chiselAngleLabel;
        private RectTransform _chiselAngleNeedle;
        private Image _chiselAngleNeedleImg;
        private TextMeshProUGUI _chiselDepthLabel;
        private RectTransform _chiselDepthFill;
        private TextMeshProUGUI _chiselAlertText;

        private GameObject _tutorialBanner;
        private TextMeshProUGUI _tutorialText;
        private WorkStation[] _cachedStations;

        // Station 5 On-Screen Pencil Rotation, Brush Width & Mix-Bay Controls
        private GameObject _paintControlsBar;
        private GameObject _paintDoneBtn;
        private GameObject _paintClearMixBtn;
        private TextMeshProUGUI _paintFineTipBtnText;
        private int _paintUiSpinDir;
        private float _paintUiHoldDuration;

        // Station 6 Unified Craftsman Dock (clean bottom-center controls + telemetry, zero overlap over 3D sharpener!)
        private GameObject _sharpenerDockPanel;
        private TextMeshProUGUI _sharpLengthText;
        private TextMeshProUGUI _sharpPressText;
        private RectTransform _sharpPressFill;
        private Image _sharpPressFillImg;
        private RectTransform _sharpPressNeedle;
        private TextMeshProUGUI _sharpStatusText;
        private Image _sharpToggleBtnImg;
        private TextMeshProUGUI _sharpToggleBtnText;
        private GameObject _sharpPressMinusBtn;
        private GameObject _sharpPressPlusBtn;
        private GameObject _sharpSpinInspectBtn;
        private bool _sharpUiSpinHeld;

        private TextMeshProUGUI _clipOrderText;
        private TextMeshProUGUI _clipCreditsText;
        private TextMeshProUGUI _clipLoreText;
        private TextMeshProUGUI _assistBtnText;

        private TextMeshProUGUI _loreTitleText;
        private TextMeshProUGUI _loreBodyText;
        private TextMeshProUGUI _endingTitleText;
        private TextMeshProUGUI _endingBodyText;

        private static TMP_FontAsset _vnFont;

        private void Awake()
        {
            EnsureFont();
            BuildUi();
        }

        private static void EnsureFont()
        {
            if (_vnFont != null) return;
            var ttf = Resources.Load<Font>("Fonts/BeVietnamPro-SemiBold");
            if (ttf != null)
            {
                _vnFont = TMP_FontAsset.CreateFontAsset(ttf, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                if (_vnFont != null)
                {
                    _vnFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    _vnFont.isMultiAtlasTexturesEnabled = true;
                    _vnFont.hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
            }
        }

        private void Update()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null) return;
            if (gm.ScreenState == RoomScreenState.Playing)
                UpdatePlayingHud(gm);
        }

        public void RefreshAll()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null) return;

            _titleRoot?.SetActive(gm.ScreenState == RoomScreenState.Title);
            _hudRoot?.SetActive(gm.ScreenState == RoomScreenState.Playing);
            _clipboardRoot?.SetActive(gm.ScreenState == RoomScreenState.ClipboardOpen);
            _loreRoot?.SetActive(gm.ScreenState == RoomScreenState.LorePopup);
            _day4LetterRoot?.SetActive(gm.ScreenState == RoomScreenState.Day4LetterChoice);
            _basementChoiceRoot?.SetActive(gm.ScreenState == RoomScreenState.BasementChoice);
            _endingRoot?.SetActive(gm.ScreenState == RoomScreenState.EndingReached);
            _dreamRoot?.SetActive(gm.ScreenState == RoomScreenState.NightDream);

            if (gm.ScreenState == RoomScreenState.Playing) UpdatePlayingHud(gm);
            else if (gm.ScreenState == RoomScreenState.ClipboardOpen) UpdateClipboardUi(gm);
            else if (gm.ScreenState == RoomScreenState.LorePopup)
            {
                _loreTitleText.text = gm.ActivePopupTitle;
                _loreBodyText.text = gm.ActivePopupBody;
            }
            else if (gm.ScreenState == RoomScreenState.EndingReached)
            {
                _endingTitleText.text = gm.EndingTitle;
                _endingBodyText.text = gm.EndingBody;
            }
            else if (gm.ScreenState == RoomScreenState.NightDream)
            {
                if (_dreamTitleText != null) _dreamTitleText.text = gm.DreamTitle;
                if (_dreamBodyText != null) _dreamBodyText.text = gm.DreamBody;
            }
        }

        private void UpdatePlayingHud(PencilRoomGameManager gm)
        {
            var p = gm.Profile;
            var ord = gm.GetCurrentOrder();
            _dayQuotaText.text =
                $"NGÀY {p.Day}/7\n" +
                $"Đơn: {ord.CodeName}\n" +
                $"Yêu cầu: {p.DeliveredToday}/{ord.RequiredCount} Bút {PencilItem.GetColorName(ord.RequiredColor)} {ord.RequiredGrade} (Tối thiểu {ord.MinQualityGrade})";

            string evLine = p.Day >= 6
                ? $"\nChìa cầu dao: {(p.HasBreakerKey ? "CÓ" : "CHƯA")} | Nhật ký: {(p.HasDiary ? "CÓ" : "-")} | Hồ sơ #06: {(p.HasFile06 ? "CÓ" : "-")}"
                : "";
            _creditsRepText.text =
                $"CÔNG NHÂN #07  |  ĐIỆN XƯỞNG: {(p.PowerBreakerOn ? "BẬT" : "CÚP ĐIỆN")}{evLine}";

            if (_stealthBanner != null)
            {
                string stMsg = "";
                if (gm.IsInBasementClimax)
                {
                    if (!gm.HasSnappedPencil07)
                    {
                        int pct = Mathf.RoundToInt(gm.Pencil07SnapProgress * 100f);
                        stMsg = pct > 0
                            ? $"ĐANG BẺ GÃY ĐÔI CÂY BÚT #07... [{pct}%] — GIỮ CHẶT CHUỘT TRÁI!"
                            : "TẦNG HẦM — GIỮ [CHUỘT TRÁI 2 GIÂY] ĐỂ TỰ TAY BẺ GÃY CÂY BÚT #07!";
                    }
                    else if (!gm.HasUnlockedSonChains)
                    {
                        stMsg = "100% KÝ ỨC ĐÃ TRỞ VỀ — TIẾN LẠI MỞ KHÓA XÍCH [E/F] CHO CẬU THIẾU NIÊN!";
                    }
                    else
                    {
                        stMsg = "ĐÃ GIẢI THOÁT CẬU BÉ — CHẠY RA CỬA THOÁT HIỂM BÊN PHẢI [E/F]!";
                    }
                }
                else if (gm.ProfessorStealth != null)
                {
                    stMsg = gm.ProfessorStealth.HudAlertText;
                }

                bool showStealth = !string.IsNullOrEmpty(stMsg);
                _stealthBanner.SetActive(showStealth);
                if (showStealth)
                {
                    _stealthText.text = stMsg;
                    bool danger = stMsg.Contains("NGUY HIỂM") || stMsg.Contains("NẤP NGAY") || stMsg.Contains("NGHE THẤY") || stMsg.Contains("TRUY ĐUỔI") || stMsg.Contains("BẺ GÃY");
                    bool advantage = stMsg.Contains("DÍNH KEO") || stMsg.Contains("BỊ MÙ") || stMsg.Contains("KÝ ỨC ĐÃ TRỞ VỀ") || stMsg.Contains("GIẢI THOÁT");
                    bool hiding = gm.IsPlayerHidingInArchive;
                    if (_stealthBannerImg != null)
                    {
                        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 8f);
                        _stealthBannerImg.color = hiding
                            ? new Color(0.12f, 0.28f, 0.22f, 0.92f)
                            : (advantage
                                ? new Color(0.16f, 0.44f, 0.36f, 0.94f)
                                : (danger
                                    ? new Color(0.68f * pulse, 0.14f, 0.12f, 0.95f)
                                    : new Color(0.16f, 0.20f, 0.24f, 0.90f)));
                    }
                }
            }

            bool inSharpener = gm.Player != null && gm.Player.IsFocusMode && gm.Player.FocusedStation != null && gm.Player.FocusedStation.IsSharpenerPhase;
            string prompt = gm.Player != null ? gm.Player.GetInteractionPrompt() : "";
            bool activePrompt = !inSharpener && !string.IsNullOrEmpty(prompt) && !prompt.StartsWith("Tìm nguyên liệu");
            if (_promptPanel != null) _promptPanel.SetActive(activePrompt);
            if (activePrompt) _promptText.text = prompt;

            bool showForeman = gm.ForemanSpeechTimer > 0f && !string.IsNullOrEmpty(gm.ForemanSpeech);
            _foremanBar.SetActive(showForeman);
            if (showForeman) _foremanText.text = gm.ForemanSpeech;

            bool showToast = gm.ToastTimer > 0f && !string.IsNullOrEmpty(gm.ToastMessage);
            _toastText.gameObject.SetActive(showToast);
            if (showToast)
            {
                _toastText.text = gm.ToastMessage;
                _toastText.color = gm.ToastColor;
                _toastText.rectTransform.anchoredPosition = new Vector2(0f, showForeman ? -78f : -24f);
            }

            if (_impactStampText != null)
            {
                bool showStamp = gm.ImpactStampTimer > 0f && !string.IsNullOrEmpty(gm.ImpactStampText);
                _impactStampText.gameObject.SetActive(showStamp);
                if (showStamp)
                {
                    _impactStampText.text = gm.ImpactStampText;
                    _impactStampText.color = gm.ImpactStampColor;
                    float pop = Mathf.Lerp(1.0f, 1.24f, Mathf.Clamp01(gm.ImpactStampTimer / 1.85f));
                    _impactStampText.transform.localScale = Vector3.one * pop;
                }
            }

            bool hasInspect = !string.IsNullOrEmpty(gm.LastInspectSummary);
            if (_inspectPanelRt != null)
                _inspectPanelRt.sizeDelta = hasInspect ? new Vector2(268f, 76f) : new Vector2(150f, 34f);
            _inspectBoxText.text = hasInspect
                ? $"KÝ ỨC: {p.MemoryLevel}% | {gm.LastInspectSummary}"
                : $"KÝ ỨC: {p.MemoryLevel}%";

            if (_machineStatusText != null) _machineStatusText.text = "";

            UpdateMiniMechanicHud(gm);
            UpdatePressHandleRingHud(gm);
            UpdatePaintControlsHud(gm);
            UpdateSharpenerDockHud(gm);
            UpdateDay1TutorialHud(gm);
        }

        private void UpdateSharpenerDockHud(PencilRoomGameManager gm)
        {
            if (_sharpenerDockPanel == null) return;
            var st = gm.Player != null && gm.Player.IsFocusMode ? gm.Player.FocusedStation : null;
            bool show = st != null && st.IsSharpenerPhase;
            if (_sharpenerDockPanel.activeSelf != show)
            {
                _sharpenerDockPanel.SetActive(show);
                if (!show) _sharpUiSpinHeld = false;
            }
            if (!show) return;

            bool inserted = st.IsSharpenerPencilInserted;
            bool stub = st.SlottedItem != null && st.SlottedItem.IsSharpenedToStub;
            float lenCm = st.SharpenerLengthCm;
            float press = st.SharpenerPressure01;
            float stress = st.SharpenerStress01;

            if (_sharpUiSpinHeld && !inserted)
                st.RequestSharpenerSpinInspect(195f * Time.deltaTime);

            if (_sharpLengthText != null)
            {
                _sharpLengthText.text = $"DÀI: {lenCm:0.0} cm";
                _sharpLengthText.color = lenCm >= 15.0f
                    ? new Color(0.95f, 0.90f, 0.74f)
                    : (lenCm >= 12.0f ? new Color(0.96f, 0.72f, 0.30f) : new Color(0.96f, 0.36f, 0.28f));
            }

            if (_sharpPressText != null)
            {
                int pPct = Mathf.RoundToInt(press * 100f);
                _sharpPressText.text = $"LỰC: {pPct}%";
                _sharpPressText.color = press >= 0.78f
                    ? new Color(0.96f, 0.34f, 0.26f)
                    : (press >= 0.38f && press <= 0.68f ? new Color(0.38f, 0.94f, 0.64f) : new Color(0.96f, 0.80f, 0.34f));
            }

            const float gaugeW = 148f;
            if (_sharpPressFill != null)
                _sharpPressFill.sizeDelta = new Vector2(Mathf.Clamp01(press) * gaugeW, 12f);
            if (_sharpPressFillImg != null)
                _sharpPressFillImg.color = press >= 0.78f
                    ? new Color(0.88f, 0.24f, 0.20f, 0.95f)
                    : (press >= 0.38f && press <= 0.68f ? new Color(0.28f, 0.78f, 0.46f, 0.95f) : new Color(0.86f, 0.64f, 0.24f, 0.92f));
            if (_sharpPressNeedle != null)
                _sharpPressNeedle.anchoredPosition = new Vector2(Mathf.Clamp01(press) * gaugeW - 2f, 0f);

            if (_sharpStatusText != null)
            {
                if (inserted)
                {
                    string cue = !string.IsNullOrEmpty(st.SharpenerFeelCue) ? st.SharpenerFeelCue : "Giữ [LMB] xoay tay cầm (hoặc [A/D]) để gọt...";
                    _sharpStatusText.text = cue;
                    _sharpStatusText.color = stress >= 0.55f
                        ? new Color(0.98f, 0.34f, 0.26f)
                        : (st.SharpenerProgress01 >= 0.92f ? new Color(0.36f, 0.96f, 0.66f) : new Color(0.95f, 0.88f, 0.68f));
                }
                else
                {
                    string tipLbl = st.GetSharpenerVisualTipLabel();
                    _sharpStatusText.text = $"Soi mũi: {tipLbl}";
                    bool snapped = st.SlottedItem != null && st.SlottedItem.LeadTipSnapped;
                    bool sharpOk = st.SlottedItem != null && !snapped && st.SlottedItem.TipSharpness >= 0.92f;
                    _sharpStatusText.color = snapped
                        ? new Color(0.98f, 0.36f, 0.28f)
                        : (sharpOk ? new Color(0.36f, 0.96f, 0.66f) : new Color(0.68f, 0.90f, 0.98f));
                }
            }

            if (_sharpToggleBtnText != null && _sharpToggleBtnImg != null)
            {
                if (inserted)
                {
                    _sharpToggleBtnText.text = "<< RÚT RA SOI  [Space / RMB]";
                    _sharpToggleBtnImg.color = new Color(0.22f, 0.34f, 0.48f, 0.96f);
                }
                else if (stub)
                {
                    _sharpToggleBtnText.text = "[X] ĐÃ GỌT CỤT SÁT TẨY";
                    _sharpToggleBtnImg.color = new Color(0.36f, 0.20f, 0.18f, 0.92f);
                }
                else
                {
                    _sharpToggleBtnText.text = ">> ĐÚT VÀO GỌT  [Space]";
                    _sharpToggleBtnImg.color = new Color(0.16f, 0.44f, 0.54f, 0.96f);
                }
            }

            if (_sharpPressMinusBtn != null) _sharpPressMinusBtn.SetActive(inserted);
            if (_sharpPressPlusBtn != null) _sharpPressPlusBtn.SetActive(inserted);
            if (_sharpSpinInspectBtn != null) _sharpSpinInspectBtn.SetActive(!inserted);
        }

        private void UpdatePaintControlsHud(PencilRoomGameManager gm)
        {
            if (_paintControlsBar == null) return;
            var st = gm.Player != null && gm.Player.IsFocusMode ? gm.Player.FocusedStation : null;
            bool show = st != null && st.IsPaintingPhase;
            if (_paintControlsBar.activeSelf != show)
            {
                _paintControlsBar.SetActive(show);
                if (!show) _paintUiSpinDir = 0;
            }
            if (!show) return;

            if (_paintUiSpinDir != 0)
            {
                _paintUiHoldDuration += Time.deltaTime;
                st.RotatePaintedPencil(_paintUiSpinDir * 195f * Time.deltaTime);
            }

            if (_paintFineTipBtnText != null)
                _paintFineTipBtnText.text = $"NÉT: {st.BrushSizeLabel.ToUpper()} [C]";

            if (_paintClearMixBtn != null)
            {
                bool hasMix = st.HasMixedTrayPaint;
                if (_paintClearMixBtn.activeSelf != hasMix)
                    _paintClearMixBtn.SetActive(hasMix);
            }

            if (_paintDoneBtn != null)
            {
                bool canFinish = st.PaintCoverage01 >= 0.80f;
                if (_paintDoneBtn.activeSelf != canFinish)
                    _paintDoneBtn.SetActive(canFinish);
            }
        }

        private void UpdatePressHandleRingHud(PencilRoomGameManager gm)
        {
            if (_pressHandleRingRoot == null) return;
            var st = gm.Player != null && gm.Player.IsFocusMode ? gm.Player.FocusedStation : null;
            bool showGluePickup = st != null && st.IsGluingPhase && !st.IsHoldingGlueBottle && Camera.main != null;
            bool showBrushPickup = st != null && st.IsPaintingPhase && !st.IsHoldingPaintBrush && Camera.main != null;
            bool showPaintZoneHover = st != null && st.IsPaintingPhase && st.IsHoldingPaintBrush && !st.IsBrushDipping && !string.IsNullOrEmpty(st.HoveredPaintTrayZoneLabel) && Camera.main != null;
            bool showPaintWipeHint = st != null && st.IsPaintingPhase && st.IsHoldingPaintBrush && !st.IsBrushDipping && !showPaintZoneHover && st.IsBrushOverloaded && Camera.main != null;
            bool showPaintDipHint = st != null && st.IsPaintingPhase && st.IsHoldingPaintBrush && !st.IsBrushDipping && !showPaintZoneHover && st.BrushInk01 <= 0.04f && Camera.main != null;
            bool showViseHandle = st != null && st.IsViseCrankingPhase && Camera.main != null;
            bool showPressHandle = st != null && st.IsPressingPhase && st.UsesFreeCursorDrag && Camera.main != null;
            bool showStation2Knead = st != null && st.IsStation2Kneading && Camera.main != null;
            bool showStation2Extrude = st != null && st.IsStation2Extruding && Camera.main != null;
            bool showSharpener = st != null && st.IsSharpenerPhase && Camera.main != null;
            bool showKiln = st != null && (st.IsKilnReadyToSet || st.IsKilnAutoBaking) && Camera.main != null;

            if (_kilnTempRingRoot != null) _kilnTempRingRoot.gameObject.SetActive(showKiln);
            if (_kilnTimeRingRoot != null) _kilnTimeRingRoot.gameObject.SetActive(showKiln);

            bool show = showViseHandle || showGluePickup || showBrushPickup || showPaintZoneHover || showPaintWipeHint || showPaintDipHint || showPressHandle || showStation2Knead || showStation2Extrude || showSharpener || showKiln;
            _pressHandleRingRoot.gameObject.SetActive(show);
            if (!show) return;
            _pressHandleRingImg.enabled = true;

            if (showSharpener)
            {
                bool inserted = st.IsSharpenerPencilInserted;
                Vector3 targetW = inserted ? st.GetSharpenerCrankWorldPos() : st.GetSharpenerHoleWorldPos();
                Vector3 ssp = Camera.main.WorldToScreenPoint(targetW);
                if (ssp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(ssp.x, ssp.y, 0f);

                if (!inserted)
                {
                    float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.10f;
                    _pressHandleRingRoot.localScale = Vector3.one * (0.76f * pulse);
                    bool stub = st.SlottedItem != null && st.SlottedItem.IsSharpenedToStub;
                    Color col = stub ? new Color(0.95f, 0.45f, 0.28f, 0.92f) : new Color(0.38f, 0.92f, 0.98f, 0.92f);
                    _pressHandleRingImg.color = col;
                    _pressHandleKnobRt.gameObject.SetActive(false);
                    _pressHandleLabelText.text = stub ? "[X] ĐÃ CỤT" : ">> ĐÚT BÚT";
                    _pressHandleLabelText.color = col;
                }
                else
                {
                    float stress = st.SharpenerStress01;
                    float press = st.SharpenerPressure01;
                    float pulse = stress > 0.45f ? (1.0f + Mathf.Sin(Time.unscaledTime * 18f) * 0.08f * stress) : 1.0f;
                    _pressHandleRingRoot.localScale = Vector3.one * (0.86f * pulse);
                    Color safeCol = (press >= 0.38f && press <= 0.68f)
                        ? new Color(0.34f, 0.94f, 0.66f, 0.92f)
                        : new Color(0.96f, 0.78f, 0.34f, 0.90f);
                    Color col = Color.Lerp(safeCol, new Color(0.98f, 0.28f, 0.22f, 0.98f), Mathf.Clamp01(stress * 1.25f));
                    _pressHandleRingImg.color = col;
                    _pressHandleKnobRt.gameObject.SetActive(true);
                    _pressHandleKnobImg.color = Color.white;
                    float radS = (-Time.unscaledTime * 165f - st.SharpenerCrankAngleDeg) * Mathf.Deg2Rad;
                    _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(radS) * 64f, Mathf.Sin(radS) * 64f);
                    _pressHandleLabelText.text = stress >= 0.55f ? "[!] NHẸ TAY!" : "QUAY TAY GỌT";
                    _pressHandleLabelText.color = col;
                }
                return;
            }

            if (showViseHandle)
            {
                Vector3 vsp = Camera.main.WorldToScreenPoint(st.GetViseHandleWorldPos());
                if (vsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(vsp.x, vsp.y, 0f);
                _pressHandleRingRoot.localScale = Vector3.one * 1.02f;
                bool loosening = st.IsViseLooseningPhase;
                float prog = loosening ? (1f - st.ViseClampProgress01) : st.ViseClampProgress01;
                Color col = Color.Lerp(
                    loosening ? new Color(0.46f, 0.88f, 0.98f, 0.92f) : new Color(0.96f, 0.78f, 0.34f, 0.92f),
                    new Color(0.32f, 0.94f, 0.64f, 0.96f),
                    prog);
                _pressHandleRingImg.color = col;
                _pressHandleKnobRt.gameObject.SetActive(true);
                _pressHandleKnobImg.color = Color.white;
                float dirSign = loosening ? 1f : -1f;
                float radV = (dirSign * Time.unscaledTime * 175f - st.ViseHandleAngleDeg) * Mathf.Deg2Rad;
                _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(radV) * 64f, Mathf.Sin(radV) * 64f);
                int pct = Mathf.RoundToInt(prog * 100f);
                _pressHandleLabelText.text = loosening
                    ? $"↺ GIỮ [CHUỘT TRÁI] + XOAY NGƯỢC MỞ Ê-TÔ ({pct}%)"
                    : $"↻ GIỮ [CHUỘT TRÁI] + XOAY VÒNG TRÒN SIẾT Ê-TÔ ({pct}%)";
                _pressHandleLabelText.color = col;
                return;
            }

            if (showStation2Knead)
            {
                Vector3 msp = Camera.main.WorldToScreenPoint(st.GetStation2MortarWorldPos());
                if (msp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(msp.x, msp.y, 0f);
                bool missingWater = st.IsStation2MissingWater;
                float pulse = missingWater ? (0.90f + Mathf.Sin(Time.unscaledTime * 7f) * 0.10f) : 1.0f;
                _pressHandleRingRoot.localScale = Vector3.one * (1.05f * pulse);
                Color col = missingWater
                    ? new Color(0.98f, 0.34f, 0.24f, 0.94f)
                    : Color.Lerp(new Color(0.95f, 0.85f, 0.45f, 0.88f), new Color(0.32f, 0.94f, 0.62f, 0.94f), st.Station2KneadProgress01);
                _pressHandleRingImg.color = col;
                _pressHandleKnobRt.gameObject.SetActive(!missingWater);
                _pressHandleKnobImg.color = Color.white;
                float orbRad = (-Time.unscaledTime * 190f) * Mathf.Deg2Rad;
                _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(orbRad) * 64f, Mathf.Sin(orbRad) * 64f);
                int pct = Mathf.RoundToInt(st.Station2KneadProgress01 * 100f);
                _pressHandleLabelText.text = missingWater
                    ? "⚠ THIẾU NƯỚC — [Esc] MÚC 1 GÁO NƯỚC ĐỔ VÀO CỐI!"
                    : $"↻ GIỮ [CHUỘT TRÁI] + XOAY VÒNG TRÒN NHÀO BỘT ({pct}%)";
                _pressHandleLabelText.color = col;
                return;
            }

            if (showStation2Extrude)
            {
                Vector3 csp = Camera.main.WorldToScreenPoint(st.GetStation2CrankWorldPos());
                if (csp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(csp.x, csp.y, 0f);
                _pressHandleRingRoot.localScale = Vector3.one * 0.96f;
                Color col = Color.Lerp(new Color(0.96f, 0.78f, 0.34f, 0.90f), new Color(0.32f, 0.94f, 0.64f, 0.95f), st.Station2ExtrudeProgress01);
                _pressHandleRingImg.color = col;
                _pressHandleKnobRt.gameObject.SetActive(true);
                _pressHandleKnobImg.color = Color.white;
                float rad2 = (-Time.unscaledTime * 175f - st.Station2CrankAngleDeg) * Mathf.Deg2Rad;
                _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(rad2) * 64f, Mathf.Sin(rad2) * 64f);
                int pct = Mathf.RoundToInt(st.Station2ExtrudeProgress01 * 100f);
                _pressHandleLabelText.text = $"↻ GIỮ [CHUỘT TRÁI] + XOAY VÒNG TRÒN QUAY MÁY ĐÙN ({pct}%)";
                _pressHandleLabelText.color = col;
                return;
            }

            if (showKiln)
            {
                // 1. Circle on Knob_Temp (left knob)
                if (_kilnTempRingRoot != null)
                {
                    Vector3 tsp = Camera.main.WorldToScreenPoint(st.GetKilnTempKnobWorldPos());
                    if (tsp.z > 0.05f)
                    {
                        _kilnTempRingRoot.position = new Vector3(tsp.x, tsp.y, 0f);
                        int hLvl = st.KilnHeatLevel;
                        Color hCol = hLvl == 1 ? new Color(0.42f, 0.86f, 0.98f, 0.95f) : (hLvl == 2 ? new Color(0.98f, 0.80f, 0.34f, 0.95f) : new Color(0.98f, 0.38f, 0.22f, 0.95f));
                        _kilnTempRingImg.color = hCol;
                        // Match exact sculpted knob pointer: 7:30 (225°) = Lv1 -> 12:00 (90°) = Lv2 -> 4:30 (-45°) = Lv3 (clockwise!)
                        float deg = hLvl == 1 ? 225f : (hLvl == 2 ? 90f : -45f);
                        _kilnTempDotRt.anchoredPosition = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * 44f, Mathf.Sin(deg * Mathf.Deg2Rad) * 44f);
                        string hName = hLvl == 1 ? "MỨC 1 (THẤP)" : (hLvl == 2 ? "MỨC 2 (VỪA)" : "MỨC 3 (CAO)");
                        _kilnTempLabelText.text = st.IsKilnAutoBaking ? $"NHIỆT: {hName}" : $"CLICK VẶN NHIỆT:\n{hName}";
                        _kilnTempLabelText.color = hCol;
                    }
                    else _kilnTempRingRoot.gameObject.SetActive(false);
                }

                // 2. Circle on Knob_Time (right knob)
                if (_kilnTimeRingRoot != null)
                {
                    Vector3 msp = Camera.main.WorldToScreenPoint(st.GetKilnTimeKnobWorldPos());
                    if (msp.z > 0.05f)
                    {
                        _kilnTimeRingRoot.position = new Vector3(msp.x, msp.y, 0f);
                        int tLvl = st.KilnTimeLevel;
                        Color tCol = new Color(0.46f, 0.92f, 0.96f, 0.95f);
                        _kilnTimeRingImg.color = tCol;
                        float baseDeg = tLvl == 1 ? 225f : (tLvl == 2 ? 90f : -45f);
                        float deg = st.IsKilnAutoBaking ? Mathf.Lerp(baseDeg, 225f, st.KilnBakeProgress01) : baseDeg;
                        _kilnTimeDotRt.anchoredPosition = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * 44f, Mathf.Sin(deg * Mathf.Deg2Rad) * 44f);
                        string tName = tLvl == 1 ? "NGẮN (3s)" : (tLvl == 2 ? "VỪA (4s)" : "DÀI (6s)");
                        _kilnTimeLabelText.text = st.IsKilnAutoBaking ? $"CÒN: {Mathf.RoundToInt((1f - st.KilnBakeProgress01) * 100)}%" : $"CLICK VẶN GIỜ:\n{tName}";
                        _kilnTimeLabelText.color = tCol;
                    }
                    else _kilnTimeRingRoot.gameObject.SetActive(false);
                }

                // 3. Start Button ring right over the small round switch above Knob_Time!
                Vector3 dsp = Camera.main.WorldToScreenPoint(st.GetKilnDoorHandleWorldPos());
                if (dsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(dsp.x, dsp.y, 0f);
                float pulse = 0.90f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.10f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.58f * pulse);
                _pressHandleKnobRt.gameObject.SetActive(false);
                if (st.IsKilnAutoBaking)
                {
                    Color cBake = new Color(0.38f, 0.88f, 0.98f, 0.94f);
                    _pressHandleRingImg.color = cBake;
                    _pressHandleLabelText.text = $"⏳ ĐANG NUNG ({Mathf.RoundToInt(st.KilnBakeProgress01 * 100)}%) — [Esc] đi làm việc khác";
                    _pressHandleLabelText.color = cBake;
                }
                else
                {
                    Color cStart = new Color(0.30f, 0.95f, 0.58f, 0.95f);
                    _pressHandleRingImg.color = cStart;
                    _pressHandleLabelText.text = "▶ BẬT LÒ [CLICK / SPACE]";
                    _pressHandleLabelText.color = cStart;
                }
                return;
            }

            if (showBrushPickup)
            {
                Vector3 bsp = Camera.main.WorldToScreenPoint(st.GetPaintBrushWorldPos());
                if (bsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(bsp.x, bsp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.74f * pulse);
                Color brushCol = new Color(0.98f, 0.86f, 0.36f, 0.94f);
                _pressHandleRingImg.color = brushCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "CLICK [CHUỘT TRÁI] CẦM CỌ SƠN";
                _pressHandleLabelText.color = brushCol;
                return;
            }

            if (showPaintZoneHover)
            {
                Vector3 zsp = Camera.main.WorldToScreenPoint(st.HoveredPaintTrayZoneWorldPos);
                if (zsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(zsp.x, zsp.y, 0f);
                _pressHandleRingRoot.localScale = Vector3.one * 0.85f;
                // Show ONLY clean floating label text (no bright circle ring flashing around the brush!)
                _pressHandleRingImg.enabled = false;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = st.HoveredPaintTrayZoneLabel;
                _pressHandleLabelText.color = new Color(0.98f, 0.94f, 0.78f, 0.96f);
                return;
            }

            if (showPaintWipeHint)
            {
                Vector3 wsp = Camera.main.WorldToScreenPoint(st.GetWipePadWorldPos());
                if (wsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(wsp.x, wsp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 6.0f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.54f * pulse);
                Color wipeCol = new Color(0.98f, 0.72f, 0.30f, 0.94f);
                _pressHandleRingImg.color = wipeCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "GẠT SƠN THỪA (Ô GIẺ) KHỎI CHẢY GIỌT!";
                _pressHandleLabelText.color = wipeCol;
                return;
            }

            if (showPaintDipHint)
            {
                Vector3 psp = Camera.main.WorldToScreenPoint(st.GetPaintPotWorldPos(st.SelectedPaintColor));
                if (psp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(psp.x, psp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 5.6f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.64f * pulse);
                Color dipCol = Color.Lerp(PencilItem.GetUnityColor(st.SelectedPaintColor), Color.white, 0.28f);
                dipCol.a = 0.95f;
                _pressHandleRingImg.color = dipCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "NHÚNG CỌ VÀO HŨ MÀU [CHUỘT TRÁI]";
                _pressHandleLabelText.color = dipCol;
                return;
            }

            if (showGluePickup)
            {
                Vector3 gsp = Camera.main.WorldToScreenPoint(st.GetGlueBottleWorldPos());
                if (gsp.z <= 0.05f)
                {
                    _pressHandleRingRoot.gameObject.SetActive(false);
                    return;
                }
                _pressHandleRingRoot.position = new Vector3(gsp.x, gsp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.76f * pulse);
                Color glueCol = new Color(0.98f, 0.86f, 0.36f, 0.92f);
                _pressHandleRingImg.color = glueCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "CLICK [CHUỘT TRÁI] CẦM LỌ KEO";
                _pressHandleLabelText.color = glueCol;
                return;
            }

            _pressHandleRingRoot.localScale = Vector3.one;
            _pressHandleKnobRt.gameObject.SetActive(true);
            Vector3 sp = Camera.main.WorldToScreenPoint(st.GetPressHandleWorldPos());
            if (sp.z <= 0.05f)
            {
                _pressHandleRingRoot.gameObject.SetActive(false);
                return;
            }
            float res = st.PressResistance01;
            bool isCuring = st.IsPressCuring;
            bool isUnclamping = st.IsPressUnclamping;
            bool heavyZone = !isCuring && !isUnclamping && res >= 0.65f && res < 0.95f;
            bool overStrain = !isCuring && !isUnclamping && res >= 0.95f;
            float jitterPx = (!isCuring && !isUnclamping && st.IsGrabbingPressHandle && res > 0.35f) ? Mathf.Sin(Time.unscaledTime * 62f) * (2.5f * res) : 0f;
            _pressHandleRingRoot.position = new Vector3(sp.x + jitterPx, sp.y + jitterPx * 0.6f, 0f);

            // Diegetic color shift without any numeric bar:
            // Tightening: ivory-gold -> warm amber (ready to lock) -> rust-red (over-strain)
            // Curing: cool cyan | Unclamping: vibrant mint-emerald
            Color ringCol;
            if (isUnclamping)
                ringCol = new Color(0.28f, 0.94f, 0.68f, 0.95f);
            else if (isCuring)
                ringCol = new Color(0.38f, 0.86f, 0.98f, 0.92f);
            else if (overStrain)
                ringCol = new Color(0.96f, 0.28f, 0.22f, 0.95f);
            else if (heavyZone)
                ringCol = new Color(0.96f, 0.62f, 0.24f, 0.95f);
            else
                ringCol = new Color(0.94f, 0.85f, 0.56f, st.IsGrabbingPressHandle ? 0.90f : 0.68f);

            _pressHandleRingImg.color = ringCol;
            _pressHandleKnobImg.color = st.IsGrabbingPressHandle ? Color.white : ringCol;

            // Idle demo dot orbits CLOCKWISE (-angle) while tightening, and COUNTER-CLOCKWISE (+angle) when unclamping!
            float idleOrbitDeg = (isUnclamping || isCuring)
                ? ((Time.unscaledTime * (isUnclamping ? 165f : 70f)) % 360f)
                : ((-Time.unscaledTime * 145f) % 360f);
            float targetAngle = st.IsGrabbingPressHandle ? st.PressHandleGrabAngleDeg : idleOrbitDeg;
            if (!_pressRingInit || !st.IsGrabbingPressHandle)
            {
                _pressRingDisplayAngleDeg = targetAngle;
                _pressRingInit = true;
            }
            else
            {
                float followSpeed = (isUnclamping || isCuring) ? 26f : Mathf.Lerp(26f, 4.5f, res);
                _pressRingDisplayAngleDeg = Mathf.LerpAngle(_pressRingDisplayAngleDeg, targetAngle, Time.unscaledDeltaTime * followSpeed);
            }

            float rad = _pressRingDisplayAngleDeg * Mathf.Deg2Rad;
            const float radius = 64f;
            _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);

            if (isUnclamping)
                _pressHandleLabelText.text = st.IsGrabbingPressHandle
                    ? "↺ ĐANG XOAY NGƯỢC MỞ KẸP..."
                    : "✓ KEO ĐÃ KHÔ — ↺ NẮM & XOAY NGƯỢC CHIỀU KIM ĐỒNG HỒ ĐỂ MỞ KẸP!";
            else if (isCuring)
                _pressHandleLabelText.text = st.IsGrabbingPressHandle
                    ? "⚠ KEO CHƯA KHÔ — MỞ SỚM SẼ YẾU MÉP DÍNH!"
                    : $"⏳ ĐANG CHỜ KEO KHÔ ({Mathf.RoundToInt(st.PressCureProgress01 * 100)}%) — [Esc] đi làm việc khác | ↺ mở sớm";
            else if (overStrain)
                _pressHandleLabelText.text = "⚠ RĂNG RẮC!! SẮP VỠ PHÔI — XOAY NGƯỢC LẠI NGAY!";
            else if (heavyZone)
                _pressHandleLabelText.text = "NẶNG CHẮC TAY — BẤM [SPACE] KHÓA KẸP CHỜ KHÔ!";
            else if (st.IsGrabbingPressHandle && res >= 0.10f)
                _pressHandleLabelText.text = "↻ BẮT ĐẦU KHÍT NẮP...";
            else if (st.IsGrabbingPressHandle)
                _pressHandleLabelText.text = "↻ NHẸ — ĐANG HẠ TẤM ÉP...";
            else
                _pressHandleLabelText.text = "↻ NẮM & XOAY TAY CẦM THEO CHIỀU KIM ĐỒNG HỒ";
            _pressHandleLabelText.color = ringCol;
        }

        private void UpdateMiniMechanicHud(PencilRoomGameManager gm)
        {
            if (_miniPanel == null) return;
            var st = gm.Player != null ? gm.Player.HoveredStation : null;
            if (st == null)
            {
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            var fb = st.GetHudFeedback(gm);
            if (!fb.Active)
            {
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            if (fb.Mode == MiniMechanicMode.PhysicalChisel
                || fb.Mode == MiniMechanicMode.ScrewPressClamp
                || fb.Mode == MiniMechanicMode.GlueJustRight
                || fb.Mode == MiniMechanicMode.PaintRotateTiming
                || fb.Mode == MiniMechanicMode.SharpenTip)
            {
                // Diegetic 3D feedback & dedicated station docks — no redundant center progress bar!
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
            _miniPanel.SetActive(true);

            string stepStr = fb.SubStepTotal > 0 ? $"  [{fb.SubStepDone}/{fb.SubStepTotal}]" : "";
            _miniTitleText.text = fb.Title + stepStr;
            _miniVerbText.text = fb.VerbHint;

            const float barW = 460f;
            float sMin = Mathf.Clamp01(fb.SweetMin);
            float sMax = Mathf.Clamp01(fb.SweetMax);
            _miniSweetBand.anchoredPosition = new Vector2(sMin * barW, 0f);
            _miniSweetBand.sizeDelta = new Vector2(Mathf.Max(6f, (sMax - sMin) * barW), 18f);

            float dMin = Mathf.Clamp01(fb.DangerMin);
            _miniDangerBand.gameObject.SetActive(dMin < 0.99f);
            if (dMin < 0.99f)
            {
                _miniDangerBand.anchoredPosition = new Vector2(dMin * barW, 0f);
                _miniDangerBand.sizeDelta = new Vector2((1f - dMin) * barW, 18f);
            }

            float g = Mathf.Clamp01(fb.GaugeValue);
            _miniFillBar.sizeDelta = new Vector2(g * barW, 18f);
            var fillImg = _miniFillBar.GetComponent<Image>();
            if (fillImg != null)
            {
                fillImg.color = g >= dMin
                    ? new Color(0.698f, 0.227f, 0.180f, 0.92f)
                    : (fb.IsInSweetSpot ? new Color(0.28f, 0.62f, 0.36f, 0.92f) : new Color(0.75f, 0.54f, 0.26f, 0.88f));
            }
            _miniNeedle.anchoredPosition = new Vector2(g * barW - 2f, 0f);

            bool showTrack = fb.Mode == MiniMechanicMode.SteadyDragPressure
                          || fb.Mode == MiniMechanicMode.AlignSnapClick
                          || fb.Mode == MiniMechanicMode.KneadAndExtrude
                          || fb.Mode == MiniMechanicMode.FerruleCrimp;
            _miniSteadyTrack.gameObject.SetActive(showTrack);
            if (showTrack)
            {
                float dev = Mathf.Clamp(fb.TrackDeviation, -1f, 1f);
                _miniSteadyDot.anchoredPosition = new Vector2(dev * 180f, 0f);
                var dotImg = _miniSteadyDot.GetComponent<Image>();
                if (dotImg != null)
                    dotImg.color = Mathf.Abs(dev) > 0.55f ? new Color(0.78f, 0.22f, 0.18f) : new Color(0.22f, 0.68f, 0.36f);
            }

            bool showSectors = fb.Mode == MiniMechanicMode.RotateSand360 || fb.Mode == MiniMechanicMode.PaintRotateTiming;
            _miniSectorRow.SetActive(showSectors);
            if (showSectors && _miniSectorDots != null)
            {
                int totalDots = fb.SubStepTotal > 0 ? Mathf.Min(fb.SubStepTotal, _miniSectorDots.Length) : _miniSectorDots.Length;
                for (int i = 0; i < _miniSectorDots.Length; i++)
                {
                    _miniSectorDots[i].gameObject.SetActive(i < totalDots);
                    bool lit = (fb.SectorMask & (1 << i)) != 0;
                    _miniSectorDots[i].color = lit ? new Color(0.28f, 0.64f, 0.38f) : new Color(0.26f, 0.28f, 0.30f, 0.45f);
                }
            }

            _miniStatusText.text = !string.IsNullOrEmpty(fb.StatusWarning)
                ? fb.StatusWarning
                : (fb.IsInSweetSpot ? "VÙNG CHUẨN — Thao tác tốt!" : $"Tiến độ: {Mathf.RoundToInt(fb.PrimaryProgress * 100f)}%");
            _miniStatusText.color = !string.IsNullOrEmpty(fb.StatusWarning) && (fb.StatusWarning.Contains("QUÁ") || fb.StatusWarning.Contains("LỆCH") || fb.StatusWarning.Contains("CHẢY") || fb.StatusWarning.Contains("MỎNG"))
                ? new Color(0.698f, 0.227f, 0.180f)
                : new Color(0.165f, 0.165f, 0.173f);
        }

        private void UpdatePhysicalChiselHud(StationHudFeedback fb)
        {
            if (_chiselTelPanel == null) return;
            _chiselTelPanel.SetActive(true);

            _chiselTitleText.text = fb.Title;
            _chiselWoodText.text = fb.ExtraWoodInfo ?? "";

            float p = Mathf.Clamp01(fb.GaugeValue);
            const float barW = 248f;
            _chiselPressFill.sizeDelta = new Vector2(p * barW, 12f);
            string pZone = p < 0.40f ? "Nhẹ" : (p <= 0.70f ? "An toàn" : (p <= 0.85f ? "Rủi ro!" : "NGUY HIỂM NỨT!"));
            Color pCol = p < 0.40f
                ? new Color(0.55f, 0.70f, 0.85f)
                : (p <= 0.70f ? new Color(0.30f, 0.84f, 0.48f) : (p <= 0.85f ? new Color(0.96f, 0.74f, 0.24f) : new Color(0.92f, 0.26f, 0.22f)));
            _chiselPressFillImg.color = pCol;
            _chiselPressLabel.text = $"Áp lực: {Mathf.RoundToInt(p * 100f)}%  [{pZone}]";

            float ang = fb.ExtraAngleDeg;
            float absA = Mathf.Abs(ang);
            float normA = Mathf.Clamp(ang / 15f, -1f, 1f);
            _chiselAngleNeedle.anchoredPosition = new Vector2(normA * (barW * 0.46f), 0f);
            string aZone = absA <= 5.5f ? "Chuẩn" : (absA <= 10.5f ? "Tạm được" : "TRƯỢT DAO!");
            _chiselAngleNeedleImg.color = absA <= 5.5f
                ? new Color(0.30f, 0.90f, 0.50f)
                : (absA <= 10.5f ? new Color(0.96f, 0.78f, 0.24f) : new Color(0.95f, 0.25f, 0.20f));
            _chiselAngleLabel.text = $"Góc dao: {ang:+0.0;-0.0;0.0}°  [{aZone}]";

            float d = Mathf.Clamp01(fb.PrimaryProgress);
            _chiselDepthFill.sizeDelta = new Vector2(d * barW, 12f);
            _chiselDepthLabel.text = $"Độ sâu rãnh: {Mathf.RoundToInt(d * 100f)}%  (Mục tiêu >= 75%)";

            if (fb.KnotAlert)
            {
                _chiselAlertText.text = !string.IsNullOrEmpty(fb.StatusWarning) ? fb.StatusWarning : "CẢNH BÁO MẮT GỖ — HẠ ÁP LỰC [Ctrl]!";
                _chiselAlertText.color = p > 0.72f ? new Color(0.98f, 0.30f, 0.22f) : new Color(0.98f, 0.82f, 0.26f);
            }
            else if (!string.IsNullOrEmpty(fb.StatusWarning))
            {
                _chiselAlertText.text = fb.StatusWarning;
                _chiselAlertText.color = new Color(0.96f, 0.65f, 0.26f);
            }
            else
            {
                _chiselAlertText.text = "[LMB]+Y Đẩy | X Góc | A/D Căn vân\n[Scroll/Ctrl] Lực | [Space] Rút | [Esc] Thoát";
                _chiselAlertText.color = new Color(0.84f, 0.82f, 0.76f);
            }
        }

        private void UpdateDay1TutorialHud(PencilRoomGameManager gm)
        {
            if (_tutorialBanner == null) return;
            bool inFocus = gm.Player != null && gm.Player.IsFocusMode;
            bool show = gm.Profile.Day == 1 && !gm.Profile.OrderCompletedToday && !inFocus;
            _tutorialBanner.SetActive(show);
            if (!show) return;

            if (_cachedStations == null || _cachedStations.Length == 0)
                _cachedStations = FindObjectsByType<WorkStation>();

            WorkStation FindSt(StationKind k)
            {
                foreach (var s in _cachedStations)
                    if (s != null && s.Kind == k) return s;
                return null;
            }

            var vise = FindSt(StationKind.ViseAndGroove);
            var mixer = FindSt(StationKind.GraphiteCutter);
            var kiln = FindSt(StationKind.LeadKiln);
            var glue = FindSt(StationKind.GlueAndPress);
            var sand = FindSt(StationKind.TrimAndSand);
            var insp = FindSt(StationKind.InspectionTray);
            var deliv = FindSt(StationKind.DeliveryHatch);
            var held = gm.Player != null ? gm.Player.HeldItem : null;

            string stepMsg;
            if (deliv != null && deliv.TrayItems.Count > 0)
                stepMsg = $"HƯỚNG DẪN NGÀY 1: Đã có {deliv.TrayItems.Count} bút trên khay — bấm [F] vào Cửa Giao Hàng để nộp đơn!";
            else if (insp != null && insp.SlottedItem != null)
                stepMsg = !insp.SlottedItem.IsTipSharpened
                    ? "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Xoay chuột/[A-D] quay tay gọt chuốt nhọn đầu chì!"
                    : "HƯỚNG DẪN NGÀY 1: Bút đã chuốt nhọn! Bấm [E] lấy đặt lên Cửa Giao Hàng (bên phải).";
            else if (sand != null && sand.SlottedItem != null)
                stepMsg = sand.SlottedItem.Stage >= PencilStage.Sanded
                    ? "HƯỚNG DẪN NGÀY 1: Bút đã tiện tròn xong! Bấm [E] lấy đặt lên Bàn 6 (Chuốt nhọn & Soi)."
                    : "HƯỚNG DẪN NGÀY 1: Giữ [Chuột trái] + Di chuột Trái/Phải bào tròn mượt hết thân bút!";
            else if (glue != null && glue.SlottedItem != null)
            {
                stepMsg = glue.SlottedItem.Stage switch
                {
                    PencilStage.Grooved => held != null && held.PartKind == RawPartKind.GraphiteRod
                        ? "HƯỚNG DẪN NGÀY 1: Bấm [E] gắn Lõi Chì đã nung vào rãnh gỗ trên Trạm 3!"
                        : "HƯỚNG DẪN NGÀY 1: Làm & nung [Lõi Chì] (Trạm 2 -> Lò Nung) rồi mang lại Trạm 3 [E] gắn vào gỗ!",
                    PencilStage.LeadFitted => "HƯỚNG DẪN NGÀY 1: Vào Trạm 3 -> Click [Chuột trái] cầm LỌ KEO trên bàn, di chuột dọc rãnh + giữ [Chuột phải / F] để bóp keo!",
                    PencilStage.Glued => held != null && held.IsTopWoodHalf
                        ? "HƯỚNG DẪN NGÀY 1: Cầm gỗ đã đục rãnh bấm [E] vào Trạm 3 để úp làm nắp trên!"
                        : "HƯỚNG DẪN NGÀY 1: Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi đem về Trạm 3 [E] úp nắp!",
                    PencilStage.Assembled when glue.IsPressCuring => $"HƯỚNG DẪN NGÀY 1: Đang kẹp chờ keo khô ({Mathf.RoundToInt(glue.PressCureProgress01 * 100)}%) — chờ khô xong rồi vào Trạm 3 xoay NGƯỢC tay cầm mở kẹp!",
                    PencilStage.Assembled when glue.IsPressUnclamping => "HƯỚNG DẪN NGÀY 1: Keo đã khô! Bấm [F / LMB] vào Trạm 3 rồi nắm tay cầm xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp!",
                    PencilStage.Assembled when glue.GetHudFeedback(gm).Mode == MiniMechanicMode.ScrewPressClamp => "HƯỚNG DẪN NGÀY 1: Bấm [F / LMB] vào Trạm 3 -> nắm tay cầm xoay thuận chiều (↻) -> thấy NẶNG CHẮC TAY bấm [Space] khóa kẹp chờ keo khô!",
                    _ => "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy phôi sang Trạm 4 (Máy Tiện Tròn)."
                };
            }
            else if (kiln != null && kiln.SlottedItem != null)
            {
                stepMsg = kiln.SlottedItem.PartKind == RawPartKind.UnfiredLeadRod
                    ? "HƯỚNG DẪN NGÀY 1: Lò đang tự động nung chín ruột chì (~4.5s) — xong sẽ đẩy ra ngoài!"
                    : "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Lõi Chì đã nung mang sang gắn vào rãnh gỗ ở Trạm 3!";
            }
            else if (mixer != null && mixer.SlottedItem != null)
            {
                stepMsg = mixer.SlottedItem.PartKind == RawPartKind.PowderPouch
                    ? "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Xoay tròn chuột nhào bột -> Đẩy LÊN / Kéo XUỐNG để cán thành thanh!"
                    : "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Thanh Chì Sống bỏ vào [Lò Nung] (tự động nung)!";
            }
            else if (vise != null && vise.SlottedItem != null)
            {
                if (vise.SlottedItem.Stage == PencilStage.RawBlock)
                    stepMsg = "HƯỚNG DẪN NGÀY 1: Giữ [Chuột trái] để tự động đục hết thanh gỗ!";
                else
                    stepMsg = "HƯỚNG DẪN NGÀY 1: Đã đục rãnh xong! Bấm [E] lấy gỗ đặt sang Trạm 3 (Keo & Ép) trước rồi mới gắn chì!";
            }
            else if (held != null)
            {
                stepMsg = held.PartKind switch
                {
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.RawBlock => "HƯỚNG DẪN NGÀY 1: Đặt thanh gỗ vào Trạm 1 (Kẹp) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.Grooved => "HƯỚNG DẪN NGÀY 1: Đặt gỗ đã đục rãnh sang Trạm 3 (Keo & Ép) bằng [E]!",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.LeadFitted => "HƯỚNG DẪN NGÀY 1: Đặt phôi vào Trạm 3 (Keo & Ép) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.Assembled => "HƯỚNG DẪN NGÀY 1: Đặt phôi vào Trạm 4 (Mài 360°) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage >= PencilStage.Sanded && !held.IsTipSharpened => "HƯỚNG DẪN NGÀY 1: Đặt bút lên Bàn 6 [E] để chuốt nhọn đầu chì!",
                    RawPartKind.PencilWorkpiece when held.Stage >= PencilStage.Sanded => "HƯỚNG DẪN NGÀY 1: Đặt bút đã chuốt nhọn lên Cửa Giao Hàng [E] (bên phải).",
                    RawPartKind.PowderPouch => "HƯỚNG DẪN NGÀY 1: Đổ Gói Bột vào cối Trạm 2 (Nhào Bột Chì) bằng phím [E].",
                    RawPartKind.UnfiredLeadRod => "HƯỚNG DẪN NGÀY 1: Đặt Thanh Chì Sống vào [Lò Nung Chì] (bên trái Trạm 1) bằng [E].",
                    RawPartKind.GraphiteRod => "HƯỚNG DẪN NGÀY 1: Mang Lõi Chì đã nung sang gắn vào rãnh gỗ ở Trạm 3 bằng [E]!",
                    _ => "HƯỚNG DẪN NGÀY 1: Mang vật phẩm tới đúng trạm sáng nhãn."
                };
            }
            else
            {
                stepMsg = "HƯỚNG DẪN NGÀY 1: Đến thùng [GỖ CEDAR] bấm [E] lấy thanh gỗ đầu tiên.";
            }

            _tutorialText.text = stepMsg;
        }

        private void UpdateClipboardUi(PencilRoomGameManager gm)
        {
            var p = gm.Profile;
            var ord = gm.GetCurrentOrder();
            _clipCreditsText.text = $"NGÂN QUỸ: {p.Credits} Credits  |  Ngày {p.Day}/7  |  Ký ức: {p.MemoryLevel}%  |  Assist: {(p.AssistMode ? "BẬT" : "TẮT")}";
            _clipOrderText.text =
                $"{ord.CodeName}\n" +
                $"Số lượng: {p.DeliveredToday}/{ord.RequiredCount} | Màu: {PencilItem.GetColorName(ord.RequiredColor)} | Độ cứng: {ord.RequiredGrade} | Hạng >= {ord.MinQualityGrade}\n" +
                $"Ghi chú đơn: {ord.CreepyMemo}";

            var sb = new System.Text.StringBuilder("MANH MỐI ĐÃ THU THẬP:\n");
            for (int i = 0; i < PencilRoomGameManager.LoreClueTitles.Length; i++)
            {
                bool found = (p.CollectedCluesMask & (1 << i)) != 0;
                sb.AppendLine(found ? $"• {PencilRoomGameManager.LoreClueTitles[i]}: {PencilRoomGameManager.LoreClueTexts[i]}" : $"• {PencilRoomGameManager.LoreClueTitles[i]}: [Chưa tìm thấy]");
            }
            _clipLoreText.text = sb.ToString();
            _assistBtnText.text = $"CHẾ ĐỘ HỖ TRỢ (ASSIST): {(p.AssistMode ? "ĐANG BẬT" : "ĐANG TẮT")}";
        }

        private void BuildUi()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            BuildHudLayer();
            BuildTitleLayer();
            BuildClipboardLayer();
            BuildLoreLayer();
            BuildDay4LetterLayer();
            BuildBasementChoiceLayer();
            BuildEndingLayer();
            BuildNightDreamLayer();
        }

        private void BuildHudLayer()
        {
            _hudRoot = CreateRect("HUD", transform);

            // Art Bible v2.0 UI: Old Ivory Paper (#D8CDB4), Thin Ink Border (#262B30), Graphite Ink (#2A2A2C), Rust Stamp (#B23A2E)
            Color paperBg = new Color(0.847f, 0.804f, 0.706f, 0.94f); // #D8CDB4
            Color inkFg = new Color(0.165f, 0.165f, 0.173f, 1f);      // #2A2A2C
            Color rustCol = new Color(0.698f, 0.227f, 0.180f, 1f);    // #B23A2E
            Color darkSlate = new Color(0.149f, 0.169f, 0.188f, 0.90f); // #262B30

            var tl = CreatePaperPanel("TopLeft", _hudRoot.transform, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(420f, 84f), paperBg);
            _dayQuotaText = CreateText("DayQuota", tl.transform, "", 13f, FontStyles.Bold, inkFg, TextAlignmentOptions.Left, new Vector2(12f, -8f), new Vector2(396f, 70f), new Vector2(0f, 1f));

            var tr = CreatePaperPanel("TopRight", _hudRoot.transform, new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(340f, 60f), paperBg);
            _creditsRepText = CreateText("Credits", tr.transform, "", 13.5f, FontStyles.Bold, inkFg, TextAlignmentOptions.Right, new Vector2(-12f, -9f), new Vector2(316f, 44f), new Vector2(1f, 1f));

            _foremanBar = CreatePaperPanel("ForemanBar", _hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(640f, 42f), new Color(0.22f, 0.11f, 0.10f, 0.94f));
            _foremanText = CreateText("ForemanTxt", _foremanBar.transform, "", 13f, FontStyles.Bold, new Color(0.937f, 0.902f, 0.824f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(620f, 36f), new Vector2(0.5f, 0.5f));
            _foremanBar.SetActive(false);

            // Crosshair
            var ch = CreatePanel("Crosshair", _hudRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f), new Color(0.937f, 0.902f, 0.824f, 0.85f));
            ch.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            _toastText = CreateText("Toast", _hudRoot.transform, "", 15.5f, FontStyles.Bold, rustCol, TextAlignmentOptions.Center, new Vector2(0f, -104f), new Vector2(780f, 34f), new Vector2(0.5f, 1f));
            _toastText.gameObject.SetActive(false);

            _stealthBanner = CreatePaperPanel("StealthBanner", _hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(680f, 34f), new Color(0.16f, 0.20f, 0.24f, 0.90f));
            _stealthBanner.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _stealthBannerImg = _stealthBanner.GetComponent<Image>();
            _stealthText = CreateText("StealthTxt", _stealthBanner.transform, "", 13.5f, FontStyles.Bold, new Color(0.96f, 0.94f, 0.88f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(660f, 28f), new Vector2(0.5f, 0.5f));
            _stealthBanner.SetActive(false);

            _impactStampText = CreateText("ImpactStamp", _hudRoot.transform, "", 22f, FontStyles.Bold, rustCol, TextAlignmentOptions.Center, new Vector2(0f, 92f), new Vector2(680f, 38f), new Vector2(0.5f, 0.5f));
            _impactStampText.gameObject.SetActive(false);

            _promptPanel = CreatePaperPanel("PromptBg", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(720f, 34f), darkSlate);
            _promptPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _promptText = CreateText("PromptTxt", _promptPanel.transform, "", 13.5f, FontStyles.Bold, new Color(0.847f, 0.804f, 0.706f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(700f, 28f), new Vector2(0.5f, 0.5f));
            _promptPanel.SetActive(false);

            var bl = CreatePaperPanel("InspectCard", _hudRoot.transform, new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(150f, 34f), paperBg);
            _inspectPanelRt = bl.GetComponent<RectTransform>();
            _inspectPanelRt.pivot = new Vector2(0f, 0f);
            _inspectBoxText = CreateText("InspectTxt", bl.transform, "", 11.5f, FontStyles.Bold, inkFg, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero, Vector2.zero);
            var ibRt = _inspectBoxText.rectTransform;
            ibRt.anchorMin = Vector2.zero; ibRt.anchorMax = Vector2.one; ibRt.pivot = new Vector2(0.5f, 0.5f);
            ibRt.offsetMin = new Vector2(10f, 4f); ibRt.offsetMax = new Vector2(-10f, -4f);

            var br = CreatePaperPanel("MachCard", _hudRoot.transform, new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(226f, 44f), darkSlate);
            br.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            _machineStatusText = CreateText("MachTxt", br.transform, "", 11.5f, FontStyles.Bold, new Color(0.949f, 0.851f, 0.553f), TextAlignmentOptions.Right, new Vector2(-10f, -6f), new Vector2(206f, 34f), new Vector2(1f, 1f));
            br.SetActive(false);

            // Tactile Mini-Mechanic HUD Panel (center-bottom above prompt)
            _miniPanel = CreatePaperPanel("MiniMechPanel", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(510f, 114f), paperBg);
            _miniPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _miniTitleText = CreateText("MiniTitle", _miniPanel.transform, "", 13f, FontStyles.Bold, rustCol, TextAlignmentOptions.Center, new Vector2(0f, -8f), new Vector2(486f, 20f), new Vector2(0.5f, 1f));
            _miniVerbText = CreateText("MiniVerb", _miniPanel.transform, "", 11f, FontStyles.Normal, inkFg, TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(486f, 18f), new Vector2(0.5f, 1f));

            var barBg = CreatePanel("GaugeBg", _miniPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -49f), new Vector2(460f, 18f), new Color(0.16f, 0.17f, 0.19f, 0.88f));
            barBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _miniFillBar = CreatePanel("GaugeFill", barBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 18f), new Color(0.32f, 0.65f, 0.42f, 0.90f)).GetComponent<RectTransform>();
            _miniFillBar.pivot = new Vector2(0f, 0.5f);
            _miniSweetBand = CreatePanel("SweetBand", barBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(100f, 18f), new Color(0.95f, 0.85f, 0.45f, 0.36f)).GetComponent<RectTransform>();
            _miniSweetBand.pivot = new Vector2(0f, 0.5f);
            _miniDangerBand = CreatePanel("DangerBand", barBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(50f, 18f), new Color(0.75f, 0.18f, 0.15f, 0.36f)).GetComponent<RectTransform>();
            _miniDangerBand.pivot = new Vector2(0f, 0.5f);
            _miniNeedle = CreatePanel("GaugeNeedle", barBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 24f), new Color(0.96f, 0.94f, 0.88f, 1f)).GetComponent<RectTransform>();
            _miniNeedle.pivot = new Vector2(0f, 0.5f);

            var trackGo = CreatePanel("SteadyTrack", _miniPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(360f, 10f), new Color(0.18f, 0.20f, 0.22f, 0.72f));
            trackGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _miniSteadyTrack = trackGo.GetComponent<RectTransform>();
            CreatePanel("TrackCenter", trackGo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 10f), new Color(0.35f, 0.75f, 0.45f, 0.35f)).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _miniSteadyDot = CreatePanel("TrackDot", trackGo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 14f), Color.green).GetComponent<RectTransform>();
            _miniSteadyDot.pivot = new Vector2(0.5f, 0.5f);
            trackGo.SetActive(false);

            _miniSectorRow = CreatePanel("SectorRow", _miniPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(260f, 14f), Color.clear);
            _miniSectorRow.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _miniSectorDots = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                var dotGo = CreatePanel($"Sec{i}", _miniSectorRow.transform, new Vector2(0f, 0.5f), new Vector2(8f + i * 32f, 0f), new Vector2(26f, 10f), darkSlate);
                dotGo.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
                _miniSectorDots[i] = dotGo.GetComponent<Image>();
            }
            _miniSectorRow.SetActive(false);

            _miniStatusText = CreateText("MiniStat", _miniPanel.transform, "", 11.5f, FontStyles.Bold, inkFg, TextAlignmentOptions.Center, new Vector2(0f, -90f), new Vector2(486f, 20f), new Vector2(0.5f, 1f));
            _miniPanel.SetActive(false);

            // Diegetic Handle Crank Ring overlaid onto the 3D PressScrew T-Handle during Phase 3
            EnsureCircleSprites();
            var ringGo = new GameObject("PressHandleRing");
            ringGo.transform.SetParent(_hudRoot.transform, false);
            _pressHandleRingRoot = ringGo.AddComponent<RectTransform>();
            _pressHandleRingRoot.sizeDelta = new Vector2(140f, 140f);
            _pressHandleRingImg = ringGo.AddComponent<Image>();
            _pressHandleRingImg.sprite = _circleRingSprite;
            _pressHandleRingImg.raycastTarget = false;

            var centerDot = new GameObject("CenterAxle");
            centerDot.transform.SetParent(ringGo.transform, false);
            var cdRt = centerDot.AddComponent<RectTransform>();
            cdRt.sizeDelta = new Vector2(10f, 10f);
            var cdImg = centerDot.AddComponent<Image>();
            cdImg.sprite = _circleDotSprite;
            cdImg.color = new Color(0.95f, 0.88f, 0.62f, 0.85f);
            cdImg.raycastTarget = false;

            var knobGo = new GameObject("GrabKnob");
            knobGo.transform.SetParent(ringGo.transform, false);
            _pressHandleKnobRt = knobGo.AddComponent<RectTransform>();
            _pressHandleKnobRt.sizeDelta = new Vector2(20f, 20f);
            _pressHandleKnobImg = knobGo.AddComponent<Image>();
            _pressHandleKnobImg.sprite = _circleDotSprite;
            _pressHandleKnobImg.raycastTarget = false;

            _pressHandleLabelText = CreateText("PressHandleLbl", ringGo.transform, "", 12.5f, FontStyles.Bold, new Color(0.96f, 0.82f, 0.36f), TextAlignmentOptions.Center, new Vector2(0f, 88f), new Vector2(390f, 28f), new Vector2(0.5f, 0.5f));
            _pressHandleLabelText.raycastTarget = false;
            ringGo.SetActive(false);

            // Interactive Rotary Knob Rings for Furnace (Knob_Temp & Knob_Time) — both labels cleanly above knobs!
            BuildRotaryKnobRing("KilnTempKnobRing", new Vector2(0f, 68f), out _kilnTempRingRoot, out _kilnTempRingImg, out _kilnTempDotRt, out _kilnTempLabelText);
            BuildRotaryKnobRing("KilnTimeKnobRing", new Vector2(0f, 68f), out _kilnTimeRingRoot, out _kilnTimeRingImg, out _kilnTimeDotRt, out _kilnTimeLabelText);

            // Right-Side Craftsman Telemetry Card for Physical Chisel (keeps center wood slab 100% clear)
            _chiselTelPanel = CreatePaperPanel("ChiselTelemetry", _hudRoot.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 20f), new Vector2(288f, 282f), darkSlate);
            _chiselTelPanel.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            _chiselTitleText = CreateText("ChTitle", _chiselTelPanel.transform, "ĐỤC RÃNH VẬT LÝ", 13f, FontStyles.Bold, new Color(0.95f, 0.84f, 0.42f), TextAlignmentOptions.Left, new Vector2(16f, -10f), new Vector2(256f, 22f), new Vector2(0f, 1f));
            _chiselWoodText = CreateText("ChWood", _chiselTelPanel.transform, "", 10.8f, FontStyles.Normal, new Color(0.86f, 0.82f, 0.74f), TextAlignmentOptions.Left, new Vector2(16f, -34f), new Vector2(256f, 28f), new Vector2(0f, 1f));

            // 1. Pressure Bar (0..100%, sweet 40-70%, danger >85%)
            _chiselPressLabel = CreateText("ChPressLbl", _chiselTelPanel.transform, "Áp lực: 55%", 11f, FontStyles.Bold, new Color(0.94f, 0.92f, 0.86f), TextAlignmentOptions.Left, new Vector2(16f, -66f), new Vector2(256f, 18f), new Vector2(0f, 1f));
            var pBg = CreatePanel("ChPressBg", _chiselTelPanel.transform, new Vector2(0f, 1f), new Vector2(16f, -86f), new Vector2(248f, 12f), new Color(0.10f, 0.11f, 0.13f, 0.95f));
            pBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreatePanel("PSafe", pBg.transform, new Vector2(0f, 0.5f), new Vector2(248f * 0.40f, 0f), new Vector2(248f * 0.30f, 12f), new Color(0.28f, 0.68f, 0.38f, 0.35f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            CreatePanel("PDanger", pBg.transform, new Vector2(0f, 0.5f), new Vector2(248f * 0.85f, 0f), new Vector2(248f * 0.15f, 12f), new Color(0.82f, 0.22f, 0.18f, 0.42f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var pFillGo = CreatePanel("PFill", pBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(120f, 12f), new Color(0.30f, 0.84f, 0.48f));
            _chiselPressFill = pFillGo.GetComponent<RectTransform>();
            _chiselPressFill.pivot = new Vector2(0f, 0.5f);
            _chiselPressFillImg = pFillGo.GetComponent<Image>();

            // 2. Blade Angle Bar (-15..0..+15 deg)
            _chiselAngleLabel = CreateText("ChAngLbl", _chiselTelPanel.transform, "Góc dao: 0.0°", 11f, FontStyles.Bold, new Color(0.94f, 0.92f, 0.86f), TextAlignmentOptions.Left, new Vector2(16f, -106f), new Vector2(256f, 18f), new Vector2(0f, 1f));
            var aBg = CreatePanel("ChAngBg", _chiselTelPanel.transform, new Vector2(0f, 1f), new Vector2(16f, -126f), new Vector2(248f, 12f), new Color(0.10f, 0.11f, 0.13f, 0.95f));
            aBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreatePanel("ASweet", aBg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 12f), new Color(0.28f, 0.68f, 0.38f, 0.38f)).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            var aNeedleGo = CreatePanel("ANeedle", aBg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 16f), Color.green);
            _chiselAngleNeedle = aNeedleGo.GetComponent<RectTransform>();
            _chiselAngleNeedle.pivot = new Vector2(0.5f, 0.5f);
            _chiselAngleNeedleImg = aNeedleGo.GetComponent<Image>();

            // 3. Groove Depth Bar
            _chiselDepthLabel = CreateText("ChDepLbl", _chiselTelPanel.transform, "Độ sâu: 0%", 11f, FontStyles.Bold, new Color(0.94f, 0.92f, 0.86f), TextAlignmentOptions.Left, new Vector2(16f, -146f), new Vector2(256f, 18f), new Vector2(0f, 1f));
            var dBg = CreatePanel("ChDepBg", _chiselTelPanel.transform, new Vector2(0f, 1f), new Vector2(16f, -166f), new Vector2(248f, 12f), new Color(0.10f, 0.11f, 0.13f, 0.95f));
            dBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            var dFillGo = CreatePanel("DFill", dBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 12f), new Color(0.88f, 0.68f, 0.28f));
            _chiselDepthFill = dFillGo.GetComponent<RectTransform>();
            _chiselDepthFill.pivot = new Vector2(0f, 0.5f);
            CreatePanel("DTargetMark", dBg.transform, new Vector2(0f, 0.5f), new Vector2(248f * 0.75f, 0f), new Vector2(3f, 16f), new Color(0.96f, 0.94f, 0.88f, 0.95f)).GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            // 4. Alert / Keybind Footer
            _chiselAlertText = CreateText("ChAlert", _chiselTelPanel.transform, "", 10.6f, FontStyles.Bold, new Color(0.84f, 0.82f, 0.76f), TextAlignmentOptions.Left, new Vector2(16f, -188f), new Vector2(256f, 80f), new Vector2(0f, 1f));
            _chiselTelPanel.SetActive(false);

            // Day 1 Step-by-step Action Tutorial Strip
            _tutorialBanner = CreatePaperPanel("Day1Tut", _hudRoot.transform, new Vector2(0f, 1f), new Vector2(16f, -106f), new Vector2(420f, 36f), darkSlate);
            _tutorialText = CreateText("Day1TutTxt", _tutorialBanner.transform, "", 10.8f, FontStyles.Bold, new Color(0.949f, 0.851f, 0.553f), TextAlignmentOptions.Left, new Vector2(12f, -5f), new Vector2(398f, 26f), new Vector2(0f, 1f));

            // Station 5 On-Screen Controls docked cleanly at BOTTOM-CENTER right above the prompt bar
            // (zero overlap with top-left Day panel, and right beneath the pencil for effortless clicking!)
            _paintControlsBar = new GameObject("PaintRotateBar");
            _paintControlsBar.transform.SetParent(_hudRoot.transform, false);
            var prRt = _paintControlsBar.AddComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.5f, 0f);
            prRt.anchorMax = new Vector2(0.5f, 0f);
            prRt.pivot = new Vector2(0.5f, 0f);
            prRt.anchoredPosition = new Vector2(0f, 64f);
            prRt.sizeDelta = new Vector2(880f, 42f);

            var rotLeftBtn = CreateButton("PaintRotLeftBtn", _paintControlsBar.transform, "▲ XOAY LÊN [W]", new Vector2(0.5f, 0.5f), new Vector2(-248f, 0f), new Vector2(158f, 36f), darkSlate, new Color(0.96f, 0.88f, 0.62f), 12f, () =>
            {
                if (_paintUiHoldDuration >= 0.16f) return;
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsPaintingPhase)
                {
                    st.RotatePaintedPencil(35f);
                    PencilRoomAudio.Instance?.PlayScrollTick(1.05f);
                }
            });
            AttachHoldPointerEvents(rotLeftBtn, () => { _paintUiHoldDuration = 0f; _paintUiSpinDir = 1; }, () => { if (_paintUiSpinDir == 1) _paintUiSpinDir = 0; });

            var rotRightBtn = CreateButton("PaintRotRightBtn", _paintControlsBar.transform, "▼ XOAY XUỐNG [S]", new Vector2(0.5f, 0.5f), new Vector2(-78f, 0f), new Vector2(166f, 36f), darkSlate, new Color(0.96f, 0.88f, 0.62f), 12f, () =>
            {
                if (_paintUiHoldDuration >= 0.16f) return;
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsPaintingPhase)
                {
                    st.RotatePaintedPencil(-35f);
                    PencilRoomAudio.Instance?.PlayScrollTick(1.15f);
                }
            });
            AttachHoldPointerEvents(rotRightBtn, () => { _paintUiHoldDuration = 0f; _paintUiSpinDir = -1; }, () => { if (_paintUiSpinDir == -1) _paintUiSpinDir = 0; });

            var fineTipBtn = CreateButton("PaintFineTipBtn", _paintControlsBar.transform, "NÉT: TO [C]", new Vector2(0.5f, 0.5f), new Vector2(96f, 0f), new Vector2(168f, 36f), new Color(0.20f, 0.25f, 0.30f, 0.94f), new Color(0.70f, 0.94f, 0.98f), 11.8f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsPaintingPhase)
                    st.ToggleFineTipBrush();
            });
            _paintFineTipBtnText = fineTipBtn.GetComponentInChildren<TextMeshProUGUI>();

            _paintClearMixBtn = CreateButton("PaintClearMixBtn", _paintControlsBar.transform, "RỬA KHAY PHA", new Vector2(0.5f, 0.5f), new Vector2(262f, 0f), new Vector2(148f, 36f), new Color(0.32f, 0.22f, 0.20f, 0.94f), new Color(0.98f, 0.82f, 0.72f), 11.8f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsPaintingPhase)
                    st.ClearMixingBay();
            });
            _paintClearMixBtn.SetActive(false);

            _paintDoneBtn = CreateButton("PaintDoneBtn", _paintControlsBar.transform, "✓ XONG SƠN [SPACE]", new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(188f, 36f), new Color(0.18f, 0.48f, 0.30f, 0.96f), Color.white, 12.5f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsPaintingPhase)
                    st.RequestFinishPainting(gm, gm.Player);
            });
            _paintDoneBtn.SetActive(false);
            _paintControlsBar.SetActive(false);

            // Station 6 Unified Craftsman Dock (bottom-center, sits cleanly on the lower wood desk below the sharpener!)
            _sharpenerDockPanel = CreatePaperPanel("SharpenerDock", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(760f, 102f), darkSlate);
            _sharpenerDockPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            // Row 1: Length badge | Feed-Force mini bar (sweet 38–68%, danger >78%) | Live Tactile / Visual Inspection Status
            _sharpLengthText = CreateText("SharpLen", _sharpenerDockPanel.transform, "DÀI: 18.0 cm", 12.5f, FontStyles.Bold, new Color(0.95f, 0.90f, 0.74f), TextAlignmentOptions.Left, new Vector2(18f, -12f), new Vector2(106f, 22f), new Vector2(0f, 1f));
            _sharpPressText = CreateText("SharpPressLbl", _sharpenerDockPanel.transform, "LỰC: 55%", 12f, FontStyles.Bold, new Color(0.38f, 0.94f, 0.64f), TextAlignmentOptions.Left, new Vector2(130f, -12f), new Vector2(78f, 22f), new Vector2(0f, 1f));

            var spBg = CreatePanel("SharpPressBg", _sharpenerDockPanel.transform, new Vector2(0f, 1f), new Vector2(212f, -17f), new Vector2(148f, 12f), new Color(0.09f, 0.10f, 0.12f, 0.95f));
            spBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreatePanel("SpSweet", spBg.transform, new Vector2(0f, 0.5f), new Vector2(148f * 0.38f, 0f), new Vector2(148f * 0.30f, 12f), new Color(0.28f, 0.76f, 0.44f, 0.34f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            CreatePanel("SpDanger", spBg.transform, new Vector2(0f, 0.5f), new Vector2(148f * 0.78f, 0f), new Vector2(148f * 0.22f, 12f), new Color(0.86f, 0.22f, 0.18f, 0.42f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var spFillGo = CreatePanel("SpFill", spBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(82f, 12f), new Color(0.28f, 0.78f, 0.46f, 0.95f));
            _sharpPressFill = spFillGo.GetComponent<RectTransform>();
            _sharpPressFill.pivot = new Vector2(0f, 0.5f);
            _sharpPressFillImg = spFillGo.GetComponent<Image>();
            _sharpPressNeedle = CreatePanel("SpNeedle", spBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 16f), Color.white).GetComponent<RectTransform>();
            _sharpPressNeedle.pivot = new Vector2(0f, 0.5f);

            _sharpStatusText = CreateText("SharpStat", _sharpenerDockPanel.transform, "", 12f, FontStyles.Bold, new Color(0.95f, 0.88f, 0.68f), TextAlignmentOptions.Right, new Vector2(-18f, -12f), new Vector2(374f, 22f), new Vector2(1f, 1f));

            // Subtle divider line between Row 1 and Row 2
            var divGo = CreatePanel("SharpDiv", _sharpenerDockPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -43f), new Vector2(724f, 1.5f), new Color(1f, 1f, 1f, 0.12f));
            divGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            // Row 2: Clean Clickable Controls (Insert/Pull-Out | Pressure -/+ or Spin 360° | Done & Inspect)
            var toggleBtn = CreateButton("SharpToggleBtn", _sharpenerDockPanel.transform, ">> ĐÚT VÀO GỌT  [Space]", new Vector2(0.5f, 0f), new Vector2(-236f, 29f), new Vector2(246f, 36f), new Color(0.16f, 0.44f, 0.54f, 0.96f), Color.white, 12.2f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsSharpenerPhase)
                    st.RequestSharpenerToggleInsert(gm);
            });
            _sharpToggleBtnImg = toggleBtn.GetComponent<Image>();
            _sharpToggleBtnText = toggleBtn.GetComponentInChildren<TextMeshProUGUI>();

            _sharpPressMinusBtn = CreateButton("SharpPressMinusBtn", _sharpenerDockPanel.transform, "- NHẸ LỰC", new Vector2(0.5f, 0f), new Vector2(-42f, 29f), new Vector2(114f, 36f), new Color(0.20f, 0.24f, 0.28f, 0.96f), new Color(0.84f, 0.92f, 0.98f), 11.8f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsSharpenerPhase)
                    st.RequestSharpenerAdjustPressure(-0.08f);
            });

            _sharpPressPlusBtn = CreateButton("SharpPressPlusBtn", _sharpenerDockPanel.transform, "+ TĂNG LỰC", new Vector2(0.5f, 0f), new Vector2(82f, 29f), new Vector2(114f, 36f), new Color(0.20f, 0.24f, 0.28f, 0.96f), new Color(0.98f, 0.86f, 0.66f), 11.8f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsSharpenerPhase)
                    st.RequestSharpenerAdjustPressure(0.08f);
            });

            _sharpSpinInspectBtn = CreateButton("SharpSpinBtn", _sharpenerDockPanel.transform, "XOAY SOI 360°  [RMB]", new Vector2(0.5f, 0f), new Vector2(20f, 29f), new Vector2(236f, 36f), new Color(0.20f, 0.24f, 0.28f, 0.96f), new Color(0.96f, 0.88f, 0.64f), 11.8f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsSharpenerPhase)
                    st.RequestSharpenerSpinInspect(45f);
            });
            AttachHoldPointerEvents(_sharpSpinInspectBtn, () => { _sharpUiSpinHeld = true; }, () => { _sharpUiSpinHeld = false; });

            CreateButton("SharpDoneBtn", _sharpenerDockPanel.transform, "XONG & NGHIỆM THU  [F]", new Vector2(0.5f, 0f), new Vector2(256f, 29f), new Vector2(210f, 36f), new Color(0.18f, 0.50f, 0.32f, 0.96f), Color.white, 12.2f, () =>
            {
                var gm = PencilRoomGameManager.Instance;
                var st = gm != null && gm.Player != null ? gm.Player.FocusedStation : null;
                if (st != null && st.IsSharpenerPhase)
                    st.RequestFinishSharpening(gm, gm.Player);
            });
            _sharpenerDockPanel.SetActive(false);

            _tutorialBanner.SetActive(false);
        }

        private void BuildTitleLayer()
        {
            _titleRoot = CreateRect("Title", transform);
            var bg = _titleRoot.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.04f, 0.05f, 0.88f);

            var card = CreatePanel("Card", _titleRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 340f), new Color(0.11f, 0.11f, 0.13f, 0.97f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            CreateText("Tag", card.transform, "FIRST-PERSON JOB SIM  •  PHYSICS CRAFTING  •  PSYCHOLOGICAL MYSTERY", 12f, FontStyles.Bold, new Color(0.85f, 0.45f, 0.35f), TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(580f, 22f), new Vector2(0.5f, 1f));
            CreateText("Title", card.transform, "THE PENCIL ROOM", 42f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.42f), TextAlignmentOptions.Center, new Vector2(0f, -54f), new Vector2(580f, 54f), new Vector2(0.5f, 1f));
            CreateText("Desc", card.transform,
                "Bạn tỉnh dậy trong xưởng ngầm cũ với vết graphite không thể rửa sạch trên tay.\nMỗi cây bút chì bạn gọt đều chứa ký ức của ai đó — làm đúng chỉ tiêu, giải mã hiện vật và quyết định liệu bạn có muốn nhớ lại hay tiếp tục quên...",
                15f, FontStyles.Normal, new Color(0.88f, 0.89f, 0.91f), TextAlignmentOptions.Center, new Vector2(0f, -124f), new Vector2(540f, 96f), new Vector2(0.5f, 1f));

            CreateButton("StartBtn", card.transform, "THỨC DẬY — CA LÀM VIỆC NGÀY 01", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(440f, 54f),
                new Color(0.94f, 0.76f, 0.24f), new Color(0.08f, 0.08f, 0.10f), 19f, () => PencilRoomGameManager.Instance?.StartDemo());
        }

        private void BuildClipboardLayer()
        {
            _clipboardRoot = CreateRect("Clipboard", transform);
            var bg = _clipboardRoot.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.03f, 0.04f, 0.78f);

            var panel = CreatePaperPanel("Panel", _clipboardRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 580f), new Color(0.847f, 0.804f, 0.706f, 0.98f)); // #D8CDB4 Old Paper
            panel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            CreateText("Header", panel.transform, "PHIẾU ĐƠN HÀNG & HỒ SƠ XƯỞNG GRAPHITE [TAB]", 21f, FontStyles.Bold, new Color(0.698f, 0.227f, 0.180f), TextAlignmentOptions.Center, new Vector2(0f, -16f), new Vector2(840f, 32f), new Vector2(0.5f, 1f));
            _clipCreditsText = CreateText("ClipCr", panel.transform, "", 14.5f, FontStyles.Bold, new Color(0.165f, 0.165f, 0.173f), TextAlignmentOptions.Center, new Vector2(0f, -50f), new Vector2(840f, 24f), new Vector2(0.5f, 1f));
            _clipOrderText = CreateText("ClipOrd", panel.transform, "", 13.5f, FontStyles.Bold, new Color(0.165f, 0.165f, 0.173f), TextAlignmentOptions.TopLeft, new Vector2(28f, -84f), new Vector2(824f, 70f), new Vector2(0f, 1f));

            // Upgrade Shop Buttons Grid
            CreateShopBtn(panel.transform, "Dao Sắc (-20% lỗi rãnh) — 150 Cr", new Vector2(-210f, -182f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("SharpKnife"));
            CreateShopBtn(panel.transform, "Kẹp Tự Giữ (Ổn định) — 300 Cr", new Vector2(210f, -182f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("AutoClamp"));
            CreateShopBtn(panel.transform, "Cân & Nhiệt Kế Chuẩn (Mở rộng vùng bột/lò) — 250 Cr", new Vector2(-210f, -228f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("GraphiteRuler"));
            CreateShopBtn(panel.transform, "Máy Cắt Rãnh Tự Động — 800 Cr", new Vector2(210f, -228f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("GrooveMachine"));
            CreateShopBtn(panel.transform, "Máy Nhào & Nung Chì Tự Động — 650 Cr", new Vector2(-210f, -274f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("GraphiteMachine"));
            CreateShopBtn(panel.transform, "Mua Thêm Keo (+12) & Sơn (+16) — 40/50 Cr", new Vector2(210f, -274f), () => { PencilRoomGameManager.Instance?.TryBuyUpgrade("GluePack"); PencilRoomGameManager.Instance?.TryBuyUpgrade("PaintPack"); });

            _clipLoreText = CreateText("LoreLog", panel.transform, "", 11.3f, FontStyles.Normal, new Color(0.165f, 0.165f, 0.173f), TextAlignmentOptions.TopLeft, new Vector2(28f, -310f), new Vector2(824f, 194f), new Vector2(0f, 1f));

            var assistBtn = CreateButton("AssistBtn", panel.transform, "ASSIST MODE", new Vector2(0.5f, 0f), new Vector2(-210f, 20f), new Vector2(310f, 42f),
                new Color(0.227f, 0.251f, 0.271f), new Color(0.937f, 0.902f, 0.824f), 14f, () => PencilRoomGameManager.Instance?.ToggleAssistMode());
            _assistBtnText = assistBtn.GetComponentInChildren<TextMeshProUGUI>();

            CreateButton("CloseClip", panel.transform, "ĐÓNG HỒ SƠ [TAB / ESC]", new Vector2(0.5f, 0f), new Vector2(180f, 20f), new Vector2(330f, 42f),
                new Color(0.698f, 0.227f, 0.180f), new Color(0.937f, 0.902f, 0.824f), 16f, () => PencilRoomGameManager.Instance?.CloseClipboard());

            _clipboardRoot.SetActive(false);
        }

        private void BuildLoreLayer()
        {
            _loreRoot = CreateRect("LorePopup", transform);
            var bg = _loreRoot.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.03f, 0.78f);

            var card = CreatePanel("LoreCard", _loreRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 300f), new Color(0.14f, 0.13f, 0.11f, 0.98f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _loreTitleText = CreateText("LT", card.transform, "", 20f, FontStyles.Bold, new Color(0.95f, 0.76f, 0.28f), TextAlignmentOptions.Center, new Vector2(0f, -24f), new Vector2(560f, 32f), new Vector2(0.5f, 1f));
            _loreBodyText = CreateText("LB", card.transform, "", 16f, FontStyles.Normal, new Color(0.94f, 0.92f, 0.88f), TextAlignmentOptions.TopLeft, new Vector2(0f, -72f), new Vector2(530f, 140f), new Vector2(0.5f, 1f));
            CreateButton("CloseLore", card.transform, "ĐÃ GHI VÀO SỔ [E / ESC]", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(300f, 44f),
                new Color(0.92f, 0.74f, 0.24f), new Color(0.08f, 0.08f, 0.1f), 16f, () => PencilRoomGameManager.Instance?.CloseLorePopup());
            _loreRoot.SetActive(false);
        }

        private void BuildDay4LetterLayer()
        {
            _day4LetterRoot = CreateRect("Day4Letter", transform);
            var bg = _day4LetterRoot.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.03f, 0.85f);

            var card = CreatePanel("LetterCard", _day4LetterRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 380f), new Color(0.13f, 0.12f, 0.11f, 0.98f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            CreateText("LT", card.transform, "PHONG BÌ ƯỚT NƯỚC MƯA TỪ CỬA GIAO HÀNG", 20f, FontStyles.Bold, new Color(0.75f, 0.88f, 0.96f), TextAlignmentOptions.Center, new Vector2(0f, -24f), new Vector2(640f, 32f), new Vector2(0.5f, 1f));
            CreateText("LB", card.transform,
                "Cửa tường Đông rít lên rồi trượt ra một tờ giấy thấm mưa không chữ ký:\n\n\"Nếu ông nhận được thư này, nghĩa là tôi vẫn còn nhớ ông.\nĐừng giao lô hàng ngày mai.\nĐừng để nó lấy tên con.\"\n\n[LOA QUẢN ĐỐC]: \"Công nhân #04. Hãy đặt tài liệu lạ đó vào thùng hủy ngay. Đây là quy định.\"",
                15f, FontStyles.Normal, new Color(0.92f, 0.91f, 0.89f), TextAlignmentOptions.TopLeft, new Vector2(0f, -72f), new Vector2(620f, 165f), new Vector2(0.5f, 1f));

            CreateButton("L_Destroy", card.transform, "VỨT VÀO THÙNG HỦY (+150 Cr)", new Vector2(0.5f, 0f), new Vector2(-200f, 24f), new Vector2(205f, 44f),
                new Color(0.24f, 0.34f, 0.28f), Color.white, 13.5f, () => PencilRoomGameManager.Instance?.ResolveDay4Letter(0));
            CreateButton("L_Keep", card.transform, "GIẤU THƯ VÀO TÚI", new Vector2(0.5f, 0f), new Vector2(10f, 24f), new Vector2(190f, 44f),
                new Color(0.92f, 0.72f, 0.24f), new Color(0.08f, 0.08f, 0.1f), 13.5f, () => PencilRoomGameManager.Instance?.ResolveDay4Letter(1));
            CreateButton("L_Aloud", card.transform, "ĐỌC TO LÊN LOA", new Vector2(0.5f, 0f), new Vector2(215f, 24f), new Vector2(195f, 44f),
                new Color(0.52f, 0.20f, 0.20f), Color.white, 13.5f, () => PencilRoomGameManager.Instance?.ResolveDay4Letter(2));

            _day4LetterRoot.SetActive(false);
        }

        private void BuildBasementChoiceLayer()
        {
            _basementChoiceRoot = CreateRect("BasementChoice", transform);
            var bg = _basementChoiceRoot.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.01f, 0.02f, 0.90f);

            var card = CreatePanel("ChoiceCard", _basementChoiceRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 460f), new Color(0.11f, 0.10f, 0.12f, 0.98f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            CreateText("CT", card.transform, "TẦNG HẦM ĐIỀU KHIỂN — BỘ MÁY QUẢN ĐỐC", 21f, FontStyles.Bold, new Color(0.95f, 0.58f, 0.35f), TextAlignmentOptions.Center, new Vector2(0f, -22f), new Vector2(700f, 32f), new Vector2(0.5f, 1f));
            CreateText("CB", card.transform,
                "Dưới hầm chỉ có một tủ máy cũ, thẻ #01–#04 và màn hình xanh nhấp nháy:\n\"QUẢN ĐỐC: HỆ THỐNG ĐIỀU PHỐI KÝ ỨC — TRẠNG THÁI: CẦN NGƯỜI VẬN HÀNH.\"\n\n\"Tôi không phải kẻ giữ ông lại. Tôi là phần còn lại của người đầu tiên chọn quên. Nếu ông rút phích cắm, mọi ký ức chưa xử lý sẽ tràn ra.\"",
                14.5f, FontStyles.Normal, new Color(0.90f, 0.88f, 0.90f), TextAlignmentOptions.TopLeft, new Vector2(0f, -66f), new Vector2(670f, 136f), new Vector2(0.5f, 1f));

            CreateButton("BtnEndB", card.transform, "NHỚ LẠI TẤT CẢ & BƯỚC RA NGOÀI (ENDING B)", new Vector2(0.5f, 0f), new Vector2(0f, 184f), new Vector2(590f, 42f),
                new Color(0.92f, 0.72f, 0.24f), new Color(0.08f, 0.08f, 0.1f), 14.5f, () => PencilRoomGameManager.Instance?.ChooseEndingB_Remember());
            CreateButton("BtnEndC", card.transform, "TIẾP QUẢN HỆ THỐNG — GỌI CÔNG NHÂN #05 (ENDING C)", new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(590f, 42f),
                new Color(0.28f, 0.34f, 0.44f), Color.white, 14.5f, () => PencilRoomGameManager.Instance?.ChooseEndingC_TakeOver());
            CreateButton("BtnEndC2", card.transform, "RÚT PHÍCH CẮM LÕI ĐIỀU KHIỂN (THOÁT TRONG HỖN LOẠN)", new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(590f, 42f),
                new Color(0.36f, 0.28f, 0.32f), Color.white, 14f, () => PencilRoomGameManager.Instance?.ChooseEndingC_Unplug());
            CreateButton("BtnEndC3", card.transform, "PHÁ HỦY TOÀN BỘ HỒ SƠ, MÁY & HỘP #07", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(590f, 42f),
                new Color(0.55f, 0.18f, 0.18f), Color.white, 14f, () => PencilRoomGameManager.Instance?.ChooseEndingC_DestroySystem());

            _basementChoiceRoot.SetActive(false);
        }

        private void BuildEndingLayer()
        {
            _endingRoot = CreateRect("Ending", transform);
            var bg = _endingRoot.AddComponent<Image>();
            bg.color = new Color(0.01f, 0.01f, 0.02f, 0.92f);

            var card = CreatePanel("EndCard", _endingRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 380f), new Color(0.10f, 0.10f, 0.12f, 0.98f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _endingTitleText = CreateText("ET", card.transform, "", 24f, FontStyles.Bold, new Color(0.95f, 0.42f, 0.35f), TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(640f, 38f), new Vector2(0.5f, 1f));
            _endingBodyText = CreateText("EB", card.transform, "", 16f, FontStyles.Normal, new Color(0.90f, 0.90f, 0.92f), TextAlignmentOptions.TopLeft, new Vector2(0f, -82f), new Vector2(610f, 200f), new Vector2(0.5f, 1f));
            CreateButton("ReplayBtn", card.transform, "BẮT ĐẦU LẠI / CHU KỲ MỚI (NGÀY 01)", new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(400f, 48f),
                new Color(0.92f, 0.74f, 0.24f), new Color(0.08f, 0.08f, 0.1f), 16f, () =>
                {
                    var gm = PencilRoomGameManager.Instance;
                    if (gm == null) return;
                    if (gm.EndingTitle != null && gm.EndingTitle.Contains("TIẾP TỤC QUÊN"))
                        gm.ContinueNextCyclePreservingCarving();
                    else
                        gm.ResetAndRestartDemo();
                });
            _endingRoot.SetActive(false);
        }

        private void BuildNightDreamLayer()
        {
            _dreamRoot = CreateRect("NightDream", transform);
            var bg = _dreamRoot.AddComponent<Image>();
            bg.color = new Color(0.01f, 0.01f, 0.018f, 0.985f);

            var card = CreatePanel("DreamCard", _dreamRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 400f), new Color(0.04f, 0.045f, 0.06f, 0.92f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _dreamTitleText = CreateText("DreamTitle", card.transform, "", 22f, FontStyles.Bold, new Color(0.86f, 0.78f, 0.56f), TextAlignmentOptions.Center, new Vector2(0f, -32f), new Vector2(660f, 36f), new Vector2(0.5f, 1f));
            _dreamBodyText = CreateText("DreamBody", card.transform, "", 16.5f, FontStyles.Italic, new Color(0.88f, 0.87f, 0.85f), TextAlignmentOptions.TopLeft, new Vector2(0f, -92f), new Vector2(640f, 210f), new Vector2(0.5f, 1f));
            CreateButton("WakeBtn", card.transform, "TỈNH DẬY SANG NGÀY TIẾP THEO  [Space]", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(420f, 46f),
                new Color(0.847f, 0.804f, 0.706f), new Color(0.12f, 0.12f, 0.14f), 15f, () => PencilRoomGameManager.Instance?.FinishNightDreamAndWakeUp());
            _dreamRoot.SetActive(false);
        }

        private void CreateShopBtn(Transform parent, string label, Vector2 offsetFromTopCenter, UnityEngine.Events.UnityAction onClick)
        {
            CreateButton("Shop_" + label.Substring(0, 6), parent, label, new Vector2(0.5f, 1f), offsetFromTopCenter, new Vector2(390f, 36f),
                new Color(0.227f, 0.251f, 0.271f), new Color(0.937f, 0.902f, 0.824f), 13.5f, onClick);
        }

        private static GameObject CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreatePaperPanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color bg)
        {
            var go = CreatePanel(name, parent, anchor, pos, size, bg);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.149f, 0.169f, 0.188f, 0.95f); // #262B30 thin black border
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.AddComponent<Image>().color = bg;
            return go;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, FontStyles style, Color col, TextAlignmentOptions align, Vector2 pos, Vector2 box, Vector2 anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_vnFont != null) tmp.font = _vnFont;
            tmp.text = text; tmp.fontSize = size; tmp.fontStyle = style;
            tmp.color = col; tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateButton(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg, float fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(name, parent, anchor, pos, size, bg);
            go.GetComponent<RectTransform>().pivot = new Vector2(0.5f, anchor.y);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText("Lbl", go.transform, label, fontSize, FontStyles.Bold, fg, TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(14f, 4f), new Vector2(0.5f, 0.5f));
            return go;
        }

        private static void AttachHoldPointerEvents(GameObject go, System.Action onDown, System.Action onUp)
        {
            if (go == null) return;
            var trig = go.GetComponent<EventTrigger>() ?? go.AddComponent<EventTrigger>();

            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ => onDown?.Invoke());
            trig.triggers.Add(downEntry);

            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => onUp?.Invoke());
            trig.triggers.Add(upEntry);

            var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitEntry.callback.AddListener(_ => onUp?.Invoke());
            trig.triggers.Add(exitEntry);
        }

        private static void EnsureCircleSprites()
        {
            if (_circleRingSprite == null)
            {
                const int sz = 128;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                float half = (sz - 1) * 0.5f;
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = x - half;
                        float dy = y - half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float distFromRing = Mathf.Abs(r - 56f);
                        float a = Mathf.Clamp01(1f - Mathf.Max(0f, distFromRing - 2.2f) / 1.8f);
                        px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _circleRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            }
            if (_circleDotSprite == null)
            {
                const int sz = 32;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                float half = (sz - 1) * 0.5f;
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = x - half;
                        float dy = y - half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((13.5f - r) / 1.5f);
                        px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _circleDotSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        private void BuildRotaryKnobRing(
            string name, Vector2 labelOffset,
            out RectTransform rootRt, out Image ringImg, out RectTransform dotRt, out TextMeshProUGUI lbl)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_hudRoot.transform, false);
            rootRt = go.AddComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(96f, 96f);
            ringImg = go.AddComponent<Image>();
            ringImg.sprite = _circleRingSprite;
            ringImg.raycastTarget = false;

            var dGo = new GameObject("KnobIndicatorDot");
            dGo.transform.SetParent(go.transform, false);
            dotRt = dGo.AddComponent<RectTransform>();
            dotRt.sizeDelta = new Vector2(16f, 16f);
            var dImg = dGo.AddComponent<Image>();
            dImg.sprite = _circleDotSprite;
            dImg.color = Color.white;
            dImg.raycastTarget = false;

            lbl = CreateText(name + "_Lbl", go.transform, "", 11.5f, FontStyles.Bold, new Color(0.98f, 0.86f, 0.42f), TextAlignmentOptions.Center, labelOffset, new Vector2(210f, 36f), new Vector2(0.5f, 0.5f));
            lbl.raycastTarget = false;
            go.SetActive(false);
        }
    }
}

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
    public partial class PencilRoomHud : MonoBehaviour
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
        private GameObject _crosshairObj;
        private TextMeshProUGUI _sharpHintText;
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

        private static TMP_FontAsset _vnFont => UIManager.SharedFont;

        private void Awake()
        {
            var ui = UIManager.GetOrCreate();
            BuildUi();
            ui.BringChannelsToFront();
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

            UIManager.GetOrCreate().SetGameplayChannelsVisible(gm.ScreenState == RoomScreenState.Playing);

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
            if (_crosshairObj != null)
                _crosshairObj.SetActive(!(gm.Player != null && gm.Player.UsesFreeCursor));

            // Channel 1 (Interaction Prompt), Channel 2 (Toast), and Channel 3 (Subtitle/Monologue)
            // are managed centrally by UIManager — zero duplicate TMP elements or overwrites here.

            bool hasInspect = !string.IsNullOrEmpty(gm.LastInspectSummary);
            if (_inspectPanelRt != null)
            {
                _inspectPanelRt.gameObject.SetActive(!inSharpener);
                _inspectPanelRt.sizeDelta = hasInspect ? new Vector2(450f, 174f) : new Vector2(210f, 46f);
            }
            if (_inspectBoxText != null)
            {
                _inspectBoxText.fontSize = hasInspect ? 15f : 16.5f;
                _inspectBoxText.text = hasInspect
                    ? $"KÝ ỨC: {p.MemoryLevel}% | {gm.LastInspectSummary}"
                    : $"KÝ ỨC: {p.MemoryLevel}%";
            }

            if (_machineStatusText != null) _machineStatusText.text = "";

            UpdateMiniMechanicHud(gm);
            UpdatePressHandleRingHud(gm);
            UpdatePaintControlsHud(gm);
            UpdateSharpenerDockHud(gm);
            UpdateDay1TutorialHud(gm);

            // Lift Channel 3 Subtitle cleanly above any active focus-mode bottom dock to guarantee zero overlap
            bool hasBottomDock = (_sharpenerDockPanel != null && _sharpenerDockPanel.activeSelf)
                              || (_paintControlsBar != null && _paintControlsBar.activeSelf)
                              || (_miniPanel != null && _miniPanel.activeSelf);
            UIManager.Instance?.SetSubtitleBottomOffset(hasBottomDock ? 176f : 80f);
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

            const float gaugeW = 196f;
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
                    string cue = !string.IsNullOrEmpty(st.SharpenerFeelCue) ? st.SharpenerFeelCue : "Giữ chuột trái xoay tay cầm • Chuột phải rút ra soi";
                    _sharpStatusText.text = cue;
                    _sharpStatusText.color = stress >= 0.55f
                        ? new Color(0.98f, 0.34f, 0.26f)
                        : (st.SharpenerProgress01 >= 0.92f ? new Color(0.36f, 0.96f, 0.66f) : new Color(0.95f, 0.88f, 0.68f));
                }
                else
                {
                    string tipLbl = st.GetSharpenerVisualTipLabel();
                    _sharpStatusText.text = tipLbl;
                    bool snapped = st.SlottedItem != null && st.SlottedItem.LeadTipSnapped;
                    bool sharpOk = st.SlottedItem != null && !snapped && st.SlottedItem.TipSharpness >= 0.92f;
                    _sharpStatusText.color = snapped
                        ? new Color(0.98f, 0.36f, 0.28f)
                        : (sharpOk ? new Color(0.36f, 0.96f, 0.66f) : new Color(0.68f, 0.90f, 0.98f));
                }
            }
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

    }
}

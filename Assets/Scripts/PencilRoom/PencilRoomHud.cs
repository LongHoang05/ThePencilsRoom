using TMPro;
using UnityEngine;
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

        // Right-side Physical Chisel Telemetry UI (keeps center 3D workbench unobstructed!)
        private GameObject _chiselTelPanel;
        private GameObject _chiselTurnBar;
        private Image[] _chiselTabBg;
        private TextMeshProUGUI[] _chiselTabTxt;
        private TextMeshProUGUI _turnMatchText;
        private RectTransform _turnMatchFill;
        private Image _turnMatchFillImg;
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
        }

        private void UpdatePlayingHud(PencilRoomGameManager gm)
        {
            var p = gm.Profile;
            var ord = gm.GetCurrentOrder();
            int hh = Mathf.FloorToInt(p.HourOfDay);
            int mm = Mathf.FloorToInt((p.HourOfDay - hh) * 60f);

            _dayQuotaText.text =
                $"NGÀY {p.Day}/7   |   {hh:00}:{mm:00}\n" +
                $"Đơn: {ord.CodeName}\n" +
                $"Yêu cầu: {p.DeliveredToday}/{ord.RequiredCount} Bút {PencilItem.GetColorName(ord.RequiredColor)} {ord.RequiredGrade} (Tối thiểu {ord.MinQualityGrade})" +
                (ord.ForbidMachines ? "\n[LUẬT: CẤM DÙNG MÁY]" : "");

            string streakTxt = gm.CraftPerfectStreak >= 2 ? $"  |  Chuỗi: x{gm.CraftPerfectStreak}" : "";
            _creditsRepText.text =
                $"CREDITS: {p.Credits} Cr  |  DANH TIẾNG: {p.Reputation}{streakTxt}\n" +
                $"Keo: {p.GlueStock}  |  Sơn: {p.PaintStock}  |  Điện: {(p.PowerBreakerOn ? "BẬT" : "TẮT")}";

            string prompt = gm.Player != null ? gm.Player.GetInteractionPrompt() : "";
            bool activePrompt = !string.IsNullOrEmpty(prompt) && !prompt.StartsWith("Tìm nguyên liệu");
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

            if (!p.HasGrooveMachine && !p.HasGraphiteMachine)
            {
                _machineStatusText.text = "[Tab] Sổ đơn & Nâng cấp";
            }
            else
            {
                string m1 = !p.HasGrooveMachine ? "—" : (p.GrooveMachineJammed ? "KẸT ĐỎ!" : (p.MachineDustLevel >= 65 ? "BỤI VÀNG" : "CHẠY"));
                string m2 = !p.HasGraphiteMachine ? "—" : (p.GraphiteMachineJammed ? "KẸT ĐỎ!" : "CHẠY");
                _machineStatusText.text = $"MÁY RÃNH: {m1} | ÉP CHÌ: {m2}\n[Tab] Sổ & Shop";
            }

            UpdateMiniMechanicHud(gm);
            UpdateDay1TutorialHud(gm);
        }

        private void UpdateMiniMechanicHud(PencilRoomGameManager gm)
        {
            if (_miniPanel == null) return;
            var st = gm.Player != null ? gm.Player.HoveredStation : null;
            if (st == null)
            {
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                if (_chiselTurnBar != null) _chiselTurnBar.SetActive(false);
                return;
            }

            var fb = st.GetHudFeedback(gm);
            if (!fb.Active)
            {
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            if (fb.Mode == MiniMechanicMode.PhysicalChisel)
            {
                // Diegetic 3D analog gauge card on vise + slim bottom Wood Turning 3D Chisel & Blueprint Match strip
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                UpdateWoodTurnBar(gm, st);
                return;
            }

            if (_chiselTurnBar != null) _chiselTurnBar.SetActive(false);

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

        private void UpdateWoodTurnBar(PencilRoomGameManager gm, WorkStation st)
        {
            if (_chiselTurnBar == null) return;
            bool show = gm.Player != null && gm.Player.IsFocusMode && st.SlottedItem != null && st.SlottedItem.Stage == PencilStage.RawBlock;
            _chiselTurnBar.SetActive(show);
            if (!show) return;

            int activeIdx = (int)st.ActiveChiselProfile;
            for (int i = 0; i < 3; i++)
            {
                bool active = i == activeIdx;
                if (_chiselTabBg != null && _chiselTabBg[i] != null)
                    _chiselTabBg[i].color = active ? new Color(0.88f, 0.66f, 0.24f, 0.96f) : new Color(0.20f, 0.22f, 0.25f, 0.90f);
                if (_chiselTabTxt != null && _chiselTabTxt[i] != null)
                    _chiselTabTxt[i].color = active ? new Color(0.11f, 0.11f, 0.12f, 1f) : new Color(0.82f, 0.80f, 0.74f, 1f);
            }

            float match = Mathf.Clamp01(st.SlottedItem.CarveMatch01);
            float over = Mathf.Clamp01(st.SlottedItem.OverCarve01);
            if (_turnMatchFill != null)
                _turnMatchFill.sizeDelta = new Vector2(match * 138f, 12f);
            if (_turnMatchFillImg != null)
            {
                _turnMatchFillImg.color = over > 0.15f
                    ? new Color(0.88f, 0.30f, 0.22f, 0.95f)
                    : (match >= 0.75f ? new Color(0.28f, 0.82f, 0.48f, 0.95f) : new Color(0.22f, 0.76f, 0.86f, 0.95f));
            }
            if (_turnMatchText != null)
            {
                string overStr = over > 0.05f ? $"  (Lẹm {Mathf.RoundToInt(over * 100)}%)" : "";
                _turnMatchText.text = $"Khớp mẫu: {Mathf.RoundToInt(match * 100)}%{overStr}";
                _turnMatchText.color = over > 0.15f ? new Color(0.98f, 0.45f, 0.36f) : new Color(0.94f, 0.92f, 0.86f);
            }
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
                    ? "HƯỚNG DẪN NGÀY 1: Bút đã mài xong! Bấm [E] lấy đặt lên Bàn 6 (Chuốt nhọn & Soi)."
                    : "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Kéo ngang & xoay [A/D] mài đủ 6 mặt lục giác (Scroll chỉnh lực).";
            else if (glue != null && glue.SlottedItem != null)
            {
                if (glue.SlottedItem.Stage == PencilStage.Glued)
                {
                    if (held != null && held.IsTopWoodHalf)
                        stepMsg = "HƯỚNG DẪN NGÀY 1: Đem Gỗ đã tạo rãnh về Trạm 3 bấm [E] úp lên phôi!";
                    else if (vise != null && vise.SlottedItem != null)
                        stepMsg = vise.SlottedItem.Stage == PencilStage.Grooved
                            ? "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Gỗ đã tạo rãnh ở Trạm 1 mang sang Trạm 3 úp lên!"
                            : (!vise.IsViseClamped
                                ? "HƯỚNG DẪN NGÀY 1: Bấm [F] khóa cánh tay kẹp giữ chặt gỗ trước khi đục!"
                                : "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Kéo chuột Trái/Phải dọc gỗ để đục rãnh làm nắp úp!");
                    else if (held != null && held.Stage == PencilStage.RawBlock)
                        stepMsg = "HƯỚNG DẪN NGÀY 1: Đặt gỗ thô lên Trạm 1 [E] và đục rãnh trước khi úp lên Trạm 3!";
                    else
                        stepMsg = "HƯỚNG DẪN NGÀY 1: Lấy [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi úp lên Trạm 3!";
                }
                else
                {
                    stepMsg = glue.SlottedItem.Stage switch
                    {
                        PencilStage.LeadFitted => "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Di chuột dọc rãnh bôi keo 55–85% rồi nhả / [Space].",
                        PencilStage.Assembled when glue.GetHudFeedback(gm).Mode == MiniMechanicMode.ScrewPressClamp => "HƯỚNG DẪN NGÀY 1: Giữ [LMB] hoặc [Space] vặn ép nắp gỗ xuống 100%!",
                        _ => "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy phôi sang Trạm 4 (Trống Mài 360°)."
                    };
                }
            }
            else if (kiln != null && kiln.SlottedItem != null)
            {
                stepMsg = kiln.SlottedItem.PartKind == RawPartKind.UnfiredLeadRod
                    ? (!kiln.IsKilnDoorClosed
                        ? "HƯỚNG DẪN NGÀY 1: Bấm [F] đóng cửa Lò Nung, giữ [LMB]/[Scroll↑] giữ 820–980°C -> [Space]!"
                        : "HƯỚNG DẪN NGÀY 1: Giữ nhiệt lò 820–980°C đến 100%, rồi bấm [Space] mở lò lấy chì!")
                    : "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Lõi Chì đã nung lắp vào gỗ có rãnh ở Trạm 1!";
            }
            else if (mixer != null && mixer.SlottedItem != null)
            {
                stepMsg = mixer.SlottedItem.PartKind == RawPartKind.PowderPouch
                    ? "HƯỚNG DẪN NGÀY 1: [A/D] Cân bột, [Scroll] Nước (45–68%), giữ [LMB]+Xoay chuột nhào >=85% -> [Space] nặn!"
                    : "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Thanh Chì Sống mang sang [Lò Nung] (bên trái bàn) để nung!";
            }
            else if (vise != null && vise.SlottedItem != null)
            {
                if (vise.SlottedItem.Stage == PencilStage.RawBlock)
                    stepMsg = !vise.IsViseClamped
                        ? "HƯỚNG DẪN NGÀY 1: Bấm [F] khóa cánh tay kẹp giữ chặt gỗ trước khi đục!"
                        : "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Kéo chuột Trái/Phải đục 2–3 nhát -> [Space] rút dao.";
                else if (vise.SlottedItem.Stage == PencilStage.Grooved)
                {
                    if (held != null && held.PartKind == RawPartKind.GraphiteRod)
                        stepMsg = "HƯỚNG DẪN NGÀY 1: Bấm [E] lắp Lõi Chì đã nung vào rãnh gỗ ở Trạm 1!";
                    else if (held != null && held.PartKind == RawPartKind.UnfiredLeadRod)
                        stepMsg = "HƯỚNG DẪN NGÀY 1: Chì chưa nung! Đặt vào [Lò Nung] (bên trái Trạm 1) nung chín trước.";
                    else
                        stepMsg = "HƯỚNG DẪN NGÀY 1: Lấy [BỘT CHÌ & ĐẤT SÉT] ở kệ, đem nhào ở Trạm 2 rồi nung ở Lò Nung!";
                }
                else
                    stepMsg = "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy phôi đã lắp chì sang Trạm 3 (Keo & Ép).";
            }
            else if (held != null)
            {
                stepMsg = held.PartKind switch
                {
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.RawBlock => "HƯỚNG DẪN NGÀY 1: Đặt thanh gỗ vào Trạm 1 (Kẹp) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.LeadFitted => "HƯỚNG DẪN NGÀY 1: Đặt phôi vào Trạm 3 (Keo & Ép) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.Assembled => "HƯỚNG DẪN NGÀY 1: Đặt phôi vào Trạm 4 (Mài 360°) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage >= PencilStage.Sanded && !held.IsTipSharpened => "HƯỚNG DẪN NGÀY 1: Đặt bút lên Bàn 6 [E] để chuốt nhọn đầu chì!",
                    RawPartKind.PencilWorkpiece when held.Stage >= PencilStage.Sanded => "HƯỚNG DẪN NGÀY 1: Đặt bút đã chuốt nhọn lên Cửa Giao Hàng [E] (bên phải).",
                    RawPartKind.PowderPouch => "HƯỚNG DẪN NGÀY 1: Đổ Gói Bột vào cối Trạm 2 (Nhào Bột Chì) bằng phím [E].",
                    RawPartKind.UnfiredLeadRod => "HƯỚNG DẪN NGÀY 1: Đặt Thanh Chì Sống vào [Lò Nung Chì] (bên trái Trạm 1) bằng [E].",
                    RawPartKind.GraphiteRod => "HƯỚNG DẪN NGÀY 1: Đặt hoặc lắp Lõi Chì đã nung vào rãnh gỗ ở Trạm 1 bằng [E].",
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

            // Slim bottom Wood Turning 3D Chisel Switcher & Blueprint Match Bar (Focus Mode only)
            _chiselTurnBar = CreatePaperPanel("ChiselTurnBar", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(676f, 40f), darkSlate);
            _chiselTurnBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _chiselTabBg = new Image[3];
            _chiselTabTxt = new TextMeshProUGUI[3];
            string[] chiselNames = { "[1] Dẹt Phá", "[2] Mũi U", "[3] Nhọn Tỉa" };
            for (int i = 0; i < 3; i++)
            {
                var tab = CreatePanel($"ChTab{i}", _chiselTurnBar.transform, new Vector2(0f, 0.5f), new Vector2(10f + i * 114f, 0f), new Vector2(108f, 26f), new Color(0.20f, 0.22f, 0.25f, 0.90f));
                tab.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
                _chiselTabBg[i] = tab.GetComponent<Image>();
                _chiselTabTxt[i] = CreateText($"ChTabTxt{i}", tab.transform, chiselNames[i], 11.5f, FontStyles.Bold, new Color(0.85f, 0.82f, 0.76f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(104f, 24f), new Vector2(0.5f, 0.5f));
            }
            _turnMatchText = CreateText("TurnMatchTxt", _chiselTurnBar.transform, "Khớp mẫu: 0%", 11.5f, FontStyles.Bold, new Color(0.94f, 0.92f, 0.86f), TextAlignmentOptions.Left, new Vector2(360f, 0f), new Vector2(162f, 24f), new Vector2(0f, 0.5f));
            var mBg = CreatePanel("TurnMatchBg", _chiselTurnBar.transform, new Vector2(0f, 0.5f), new Vector2(526f, 0f), new Vector2(138f, 12f), new Color(0.10f, 0.11f, 0.13f, 0.95f));
            mBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var mFill = CreatePanel("TurnMatchFill", mBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 12f), new Color(0.22f, 0.76f, 0.86f, 0.95f));
            _turnMatchFill = mFill.GetComponent<RectTransform>();
            _turnMatchFill.pivot = new Vector2(0f, 0.5f);
            _turnMatchFillImg = mFill.GetComponent<Image>();
            _chiselTurnBar.SetActive(false);

            // Day 1 Step-by-step Action Tutorial Strip
            _tutorialBanner = CreatePaperPanel("Day1Tut", _hudRoot.transform, new Vector2(0f, 1f), new Vector2(16f, -106f), new Vector2(420f, 36f), darkSlate);
            _tutorialText = CreateText("Day1TutTxt", _tutorialBanner.transform, "", 10.8f, FontStyles.Bold, new Color(0.949f, 0.851f, 0.553f), TextAlignmentOptions.Left, new Vector2(12f, -5f), new Vector2(398f, 26f), new Vector2(0f, 1f));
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
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThePencilRoom
{
    public partial class PencilRoomHud : MonoBehaviour
    {
        private void BuildUi()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "UIManager_Channels") continue;
                Destroy(child.gameObject);
            }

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

            // Art Bible v2.0 UI (1920x1080 Reference): Old Ivory Paper (#D8CDB4), Thin Ink Border (#262B30), Graphite Ink (#2A2A2C), Rust Stamp (#B23A2E)
            Color paperBg = new Color(0.847f, 0.804f, 0.706f, 0.94f); // #D8CDB4
            Color inkFg = new Color(0.165f, 0.165f, 0.173f, 1f);      // #2A2A2C
            Color rustCol = new Color(0.698f, 0.227f, 0.180f, 1f);    // #B23A2E
            Color darkSlate = new Color(0.149f, 0.169f, 0.188f, 0.90f); // #262B30

            // Top-Left: Day & Quota Card (y: -24..-138, leaves y: -162.. cleanly free for UIManager Channel 2 Toast)
            var tl = CreatePaperPanel("TopLeft", _hudRoot.transform, new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(520f, 114f), paperBg);
            _dayQuotaText = CreateText("DayQuota", tl.transform, "", 18f, FontStyles.Bold, inkFg, TextAlignmentOptions.Left, new Vector2(18f, -12f), new Vector2(484f, 90f), new Vector2(0f, 1f));

            // Top-Right: Worker #07 & Power Card (y: -24..-108)
            var tr = CreatePaperPanel("TopRight", _hudRoot.transform, new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(470f, 84f), paperBg);
            _creditsRepText = CreateText("Credits", tr.transform, "", 18f, FontStyles.Bold, inkFg, TextAlignmentOptions.Right, new Vector2(-18f, -12f), new Vector2(434f, 62f), new Vector2(1f, 1f));

            // Center Crosshair (UIManager Channel 1 Prompt attaches cleanly at y = -28px directly below this dot)
            var ch = CreatePanel("Crosshair", _hudRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), new Color(0.937f, 0.902f, 0.824f, 0.88f));
            ch.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            ch.GetComponent<Image>().raycastTarget = false;
            _crosshairObj = ch;

            // Top-Center: Stealth / Boss Climax Banner (strictly top-center y: -24..-72, zero collision with corners or toast)
            _stealthBanner = CreatePaperPanel("StealthBanner", _hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(780f, 48f), new Color(0.16f, 0.20f, 0.24f, 0.92f));
            _stealthBanner.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _stealthBannerImg = _stealthBanner.GetComponent<Image>();
            _stealthText = CreateText("StealthTxt", _stealthBanner.transform, "", 18f, FontStyles.Bold, new Color(0.96f, 0.94f, 0.88f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(752f, 40f), new Vector2(0.5f, 0.5f));
            _stealthBanner.SetActive(false);

            // Bottom-Left: Memory % & Inspect Card
            var bl = CreatePaperPanel("InspectCard", _hudRoot.transform, new Vector2(0f, 0f), new Vector2(28f, 24f), new Vector2(210f, 46f), paperBg);
            _inspectPanelRt = bl.GetComponent<RectTransform>();
            _inspectPanelRt.pivot = new Vector2(0f, 0f);
            _inspectBoxText = CreateText("InspectTxt", bl.transform, "", 16.5f, FontStyles.Bold, inkFg, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero, Vector2.zero);
            var ibRt = _inspectBoxText.rectTransform;
            ibRt.anchorMin = Vector2.zero; ibRt.anchorMax = Vector2.one; ibRt.pivot = new Vector2(0.5f, 0.5f);
            ibRt.offsetMin = new Vector2(14f, 6f); ibRt.offsetMax = new Vector2(-14f, -6f);

            var br = CreatePaperPanel("MachCard", _hudRoot.transform, new Vector2(1f, 0f), new Vector2(-28f, 24f), new Vector2(280f, 54f), darkSlate);
            br.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            _machineStatusText = CreateText("MachTxt", br.transform, "", 15.5f, FontStyles.Bold, new Color(0.949f, 0.851f, 0.553f), TextAlignmentOptions.Right, new Vector2(-14f, -8f), new Vector2(252f, 40f), new Vector2(1f, 1f));
            br.SetActive(false);

            // Tactile Mini-Mechanic HUD Panel (Focus-mode bottom dock, y: 20..156)
            _miniPanel = CreatePaperPanel("MiniMechPanel", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(560f, 128f), paperBg);
            _miniPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _miniTitleText = CreateText("MiniTitle", _miniPanel.transform, "", 16.5f, FontStyles.Bold, rustCol, TextAlignmentOptions.Center, new Vector2(0f, -10f), new Vector2(530f, 24f), new Vector2(0.5f, 1f));
            _miniVerbText = CreateText("MiniVerb", _miniPanel.transform, "", 14f, FontStyles.Normal, inkFg, TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(530f, 20f), new Vector2(0.5f, 1f));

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

            var lblBg = CreatePanel("PressHandleLblBg", ringGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(180f, 26f), new Color(0.06f, 0.07f, 0.09f, 0.72f));
            lblBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            lblBg.GetComponent<Image>().raycastTarget = false;
            var lblBgFit = lblBg.AddComponent<ContentSizeFitter>();
            lblBgFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            lblBgFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var lblHlg = lblBg.AddComponent<HorizontalLayoutGroup>();
            lblHlg.padding = new RectOffset(12, 12, 0, 0);
            lblHlg.childAlignment = TextAnchor.MiddleCenter;
            lblHlg.childControlWidth = true;
            lblHlg.childControlHeight = false;
            lblHlg.childForceExpandWidth = false;
            lblHlg.childForceExpandHeight = false;
            _pressHandleLabelText = CreateText("PressHandleLbl", lblBg.transform, "", 12.5f, FontStyles.Bold, new Color(0.96f, 0.82f, 0.36f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(220f, 24f), new Vector2(0.5f, 0.5f));
            _pressHandleLabelText.textWrappingMode = TextWrappingModes.NoWrap;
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

            // Day 1 Step-by-step Action Tutorial Strip — parked Upper-Right below Worker card so Upper-Left stays 100% clear for Channel 2 Toast!
            _tutorialBanner = CreatePaperPanel("Day1Tut", _hudRoot.transform, new Vector2(1f, 1f), new Vector2(-28f, -122f), new Vector2(470f, 60f), darkSlate);
            _tutorialBanner.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            _tutorialText = CreateText("Day1TutTxt", _tutorialBanner.transform, "", 15f, FontStyles.Bold, new Color(0.949f, 0.851f, 0.553f), TextAlignmentOptions.Left, new Vector2(16f, -8f), new Vector2(438f, 44f), new Vector2(0f, 1f));

            // Station 5 On-Screen Controls docked cleanly at BOTTOM-CENTER during Focus Mode
            _paintControlsBar = new GameObject("PaintRotateBar");
            _paintControlsBar.transform.SetParent(_hudRoot.transform, false);
            var prRt = _paintControlsBar.AddComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.5f, 0f);
            prRt.anchorMax = new Vector2(0.5f, 0f);
            prRt.pivot = new Vector2(0.5f, 0f);
            prRt.anchoredPosition = new Vector2(0f, 24f);
            prRt.sizeDelta = new Vector2(880f, 46f);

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

            // Station 6 Minimal Mouse-Only Bar (ultra-clean bottom bar: status line + Length + Force gauge + XONG button!)
            _sharpenerDockPanel = CreatePaperPanel("SharpenerDock", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(548f, 70f), darkSlate);
            _sharpenerDockPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            // Top line: concise real-time status (no keyboard hints!)
            _sharpStatusText = CreateText("SharpStat", _sharpenerDockPanel.transform, "", 12f, FontStyles.Bold, new Color(0.95f, 0.88f, 0.68f), TextAlignmentOptions.Center, new Vector2(0f, -8f), new Vector2(520f, 20f), new Vector2(0.5f, 1f));
            _sharpStatusText.textWrappingMode = TextWrappingModes.NoWrap;
            _sharpStatusText.overflowMode = TextOverflowModes.Ellipsis;

            // Bottom row: Length | Force + Gauge | single clean XONG button
            _sharpLengthText = CreateText("SharpLen", _sharpenerDockPanel.transform, "DÀI: 18.0 cm", 12f, FontStyles.Bold, new Color(0.95f, 0.90f, 0.74f), TextAlignmentOptions.Left, new Vector2(18f, -38f), new Vector2(100f, 22f), new Vector2(0f, 1f));
            _sharpPressText = CreateText("SharpPressLbl", _sharpenerDockPanel.transform, "LỰC: 55%", 11.8f, FontStyles.Bold, new Color(0.38f, 0.94f, 0.64f), TextAlignmentOptions.Left, new Vector2(124f, -38f), new Vector2(72f, 22f), new Vector2(0f, 1f));

            var spBg = CreatePanel("SharpPressBg", _sharpenerDockPanel.transform, new Vector2(0f, 1f), new Vector2(202f, -43f), new Vector2(196f, 12f), new Color(0.09f, 0.10f, 0.12f, 0.95f));
            spBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreatePanel("SpSweet", spBg.transform, new Vector2(0f, 0.5f), new Vector2(196f * 0.38f, 0f), new Vector2(196f * 0.30f, 12f), new Color(0.28f, 0.76f, 0.44f, 0.40f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            CreatePanel("SpDanger", spBg.transform, new Vector2(0f, 0.5f), new Vector2(196f * 0.78f, 0f), new Vector2(196f * 0.22f, 12f), new Color(0.86f, 0.22f, 0.18f, 0.45f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            var spFillGo = CreatePanel("SpFill", spBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(108f, 12f), new Color(0.28f, 0.78f, 0.46f, 0.95f));
            _sharpPressFill = spFillGo.GetComponent<RectTransform>();
            _sharpPressFill.pivot = new Vector2(0f, 0.5f);
            _sharpPressFillImg = spFillGo.GetComponent<Image>();
            _sharpPressNeedle = CreatePanel("SpNeedle", spBg.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 16f), Color.white).GetComponent<RectTransform>();
            _sharpPressNeedle.pivot = new Vector2(0f, 0.5f);

            CreateButton("SharpDoneBtn", _sharpenerDockPanel.transform, "XONG [Space]", new Vector2(1f, 0f), new Vector2(-72f, 22f), new Vector2(118f, 28f), new Color(0.18f, 0.52f, 0.32f, 0.96f), Color.white, 11.8f, () =>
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

            var card = CreatePanel("Card", _titleRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 460f), new Color(0.11f, 0.11f, 0.13f, 0.97f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            CreateText("Tag", card.transform, "FIRST-PERSON JOB SIM  •  PHYSICS CRAFTING  •  PSYCHOLOGICAL MYSTERY", 16f, FontStyles.Bold, new Color(0.85f, 0.45f, 0.35f), TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(780f, 28f), new Vector2(0.5f, 1f));
            CreateText("Title", card.transform, "THE PENCIL ROOM", 56f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.42f), TextAlignmentOptions.Center, new Vector2(0f, -74f), new Vector2(780f, 72f), new Vector2(0.5f, 1f));
            CreateText("Desc", card.transform,
                "Bạn tỉnh dậy trong xưởng ngầm cũ với vết graphite không thể rửa sạch trên tay.\nMỗi cây bút chì bạn gọt đều chứa ký ức của ai đó — làm đúng chỉ tiêu, giải mã hiện vật và quyết định liệu bạn có muốn nhớ lại hay tiếp tục quên...",
                20f, FontStyles.Normal, new Color(0.88f, 0.89f, 0.91f), TextAlignmentOptions.Center, new Vector2(0f, -168f), new Vector2(740f, 136f), new Vector2(0.5f, 1f));

            CreateButton("StartBtn", card.transform, "THỨC DẬY — CA LÀM VIỆC NGÀY 01", new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(560f, 68f),
                new Color(0.94f, 0.76f, 0.24f), new Color(0.08f, 0.08f, 0.10f), 24f, () => PencilRoomGameManager.Instance?.StartDemo());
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

            var card = CreatePanel("LoreCard", _loreRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 440f), new Color(0.14f, 0.13f, 0.11f, 0.98f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _loreTitleText = CreateText("LT", card.transform, "", 26f, FontStyles.Bold, new Color(0.95f, 0.76f, 0.28f), TextAlignmentOptions.Center, new Vector2(0f, -30f), new Vector2(760f, 42f), new Vector2(0.5f, 1f));
            _loreBodyText = CreateText("LB", card.transform, "", 20f, FontStyles.Normal, new Color(0.94f, 0.92f, 0.88f), TextAlignmentOptions.TopLeft, new Vector2(0f, -92f), new Vector2(740f, 236f), new Vector2(0.5f, 1f));
            CreateButton("CloseLore", card.transform, "ĐÃ GHI VÀO SỔ [E / ESC]", new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(380f, 56f),
                new Color(0.92f, 0.74f, 0.24f), new Color(0.08f, 0.08f, 0.1f), 20f, () => PencilRoomGameManager.Instance?.CloseLorePopup());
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

            var card = CreatePanel("EndCard", _endingRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 520f), new Color(0.10f, 0.10f, 0.12f, 0.98f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _endingTitleText = CreateText("ET", card.transform, "", 30f, FontStyles.Bold, new Color(0.95f, 0.42f, 0.35f), TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(860f, 48f), new Vector2(0.5f, 1f));
            _endingBodyText = CreateText("EB", card.transform, "", 20f, FontStyles.Normal, new Color(0.90f, 0.90f, 0.92f), TextAlignmentOptions.TopLeft, new Vector2(0f, -104f), new Vector2(840f, 290f), new Vector2(0.5f, 1f));
            CreateButton("ReplayBtn", card.transform, "BẮT ĐẦU LẠI / CHU KỲ MỚI (NGÀY 01)", new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(520f, 60f),
                new Color(0.92f, 0.74f, 0.24f), new Color(0.08f, 0.08f, 0.1f), 20f, () =>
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

            var card = CreatePanel("DreamCard", _dreamRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 520f), new Color(0.04f, 0.045f, 0.06f, 0.94f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            _dreamTitleText = CreateText("DreamTitle", card.transform, "", 28f, FontStyles.Bold, new Color(0.86f, 0.78f, 0.56f), TextAlignmentOptions.Center, new Vector2(0f, -40f), new Vector2(880f, 44f), new Vector2(0.5f, 1f));
            _dreamBodyText = CreateText("DreamBody", card.transform, "", 21f, FontStyles.Italic, new Color(0.88f, 0.87f, 0.85f), TextAlignmentOptions.TopLeft, new Vector2(0f, -116f), new Vector2(860f, 270f), new Vector2(0.5f, 1f));
            CreateButton("WakeBtn", card.transform, "TỈNH DẬY SANG NGÀY TIẾP THEO  [Space]", new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(540f, 58f),
                new Color(0.847f, 0.804f, 0.706f), new Color(0.12f, 0.12f, 0.14f), 19f, () => PencilRoomGameManager.Instance?.FinishNightDreamAndWakeUp());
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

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
        private TextMeshProUGUI _foremanText;
        private GameObject _foremanBar;
        private TextMeshProUGUI _toastText;
        private TextMeshProUGUI _inspectBoxText;
        private TextMeshProUGUI _machineStatusText;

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

            _creditsRepText.text =
                $"CREDITS: {p.Credits} Cr  |  DANH TIẾNG: {p.Reputation}\n" +
                $"Keo: {p.GlueStock}  |  Sơn: {p.PaintStock}  |  Điện: {(p.PowerBreakerOn ? "BẬT" : "TẮT")}";

            _promptText.text = gm.Player != null ? gm.Player.GetInteractionPrompt() : "";

            bool showForeman = gm.ForemanSpeechTimer > 0f && !string.IsNullOrEmpty(gm.ForemanSpeech);
            _foremanBar.SetActive(showForeman);
            if (showForeman) _foremanText.text = gm.ForemanSpeech;

            bool showToast = gm.ToastTimer > 0f && !string.IsNullOrEmpty(gm.ToastMessage);
            _toastText.gameObject.SetActive(showToast);
            if (showToast) { _toastText.text = gm.ToastMessage; _toastText.color = gm.ToastColor; }

            string memHdr = $"KÝ ỨC (MEMORY): {p.MemoryLevel}%";
            _inspectBoxText.text = string.IsNullOrEmpty(gm.LastInspectSummary)
                ? $"{memHdr}\nKHAY KIỂM TRA: Đặt bút lên đèn soi [E]\nhoặc giữ [Chuột phải] xoay bút trước mặt."
                : $"{memHdr} | {gm.LastInspectSummary}";

            string m1 = !p.HasGrooveMachine ? "Chưa mua" : (p.GrooveMachineJammed ? "KẸT ĐỎ!" : (p.MachineDustLevel >= 65 ? "BỤI VÀNG" : "CHẠY XANH"));
            string m2 = !p.HasGraphiteMachine ? "Chưa mua" : (p.GraphiteMachineJammed ? "KẸT ĐỎ!" : "CHẠY XANH");
            _machineStatusText.text = $"MÁY CẮT RÃNH: {m1}\nMÁY GRAPHITE: {m2}  |  [Tab] Sổ & Shop";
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

            var tl = CreatePaperPanel("TopLeft", _hudRoot.transform, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(465f, 94f), paperBg);
            _dayQuotaText = CreateText("DayQuota", tl.transform, "", 13.5f, FontStyles.Bold, inkFg, TextAlignmentOptions.Left, new Vector2(12f, -8f), new Vector2(440f, 80f), new Vector2(0f, 1f));

            var tr = CreatePaperPanel("TopRight", _hudRoot.transform, new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(360f, 64f), paperBg);
            _creditsRepText = CreateText("Credits", tr.transform, "", 14f, FontStyles.Bold, inkFg, TextAlignmentOptions.Right, new Vector2(-12f, -10f), new Vector2(336f, 48f), new Vector2(1f, 1f));

            _foremanBar = CreatePaperPanel("ForemanBar", _hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(680f, 44f), new Color(0.22f, 0.11f, 0.10f, 0.94f));
            _foremanText = CreateText("ForemanTxt", _foremanBar.transform, "", 13.5f, FontStyles.Bold, new Color(0.937f, 0.902f, 0.824f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(660f, 38f), new Vector2(0.5f, 0.5f));
            _foremanBar.SetActive(false);

            // Crosshair
            var ch = CreatePanel("Crosshair", _hudRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), new Color(0.937f, 0.902f, 0.824f, 0.88f));
            ch.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            _toastText = CreateText("Toast", _hudRoot.transform, "", 16.5f, FontStyles.Bold, rustCol, TextAlignmentOptions.Center, new Vector2(0f, -130f), new Vector2(780f, 34f), new Vector2(0.5f, 1f));
            _toastText.gameObject.SetActive(false);

            var promptBg = CreatePaperPanel("PromptBg", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(780f, 38f), darkSlate);
            promptBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _promptText = CreateText("PromptTxt", promptBg.transform, "", 14f, FontStyles.Bold, new Color(0.847f, 0.804f, 0.706f), TextAlignmentOptions.Center, Vector2.zero, new Vector2(760f, 32f), new Vector2(0.5f, 0.5f));

            var bl = CreatePaperPanel("InspectCard", _hudRoot.transform, new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(256f, 102f), paperBg);
            bl.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            _inspectBoxText = CreateText("InspectTxt", bl.transform, "", 11f, FontStyles.Bold, inkFg, TextAlignmentOptions.TopLeft, new Vector2(10f, -8f), new Vector2(236f, 88f), new Vector2(0f, 1f));

            var br = CreatePaperPanel("MachCard", _hudRoot.transform, new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(246f, 64f), darkSlate);
            br.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            _machineStatusText = CreateText("MachTxt", br.transform, "", 12f, FontStyles.Bold, new Color(0.949f, 0.851f, 0.553f), TextAlignmentOptions.Right, new Vector2(-10f, -10f), new Vector2(226f, 46f), new Vector2(1f, 1f));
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
            CreateShopBtn(panel.transform, "Thước Đo Graphite (Vạch chuẩn) — 250 Cr", new Vector2(-210f, -228f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("GraphiteRuler"));
            CreateShopBtn(panel.transform, "Máy Cắt Rãnh Tự Động — 800 Cr", new Vector2(210f, -228f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("GrooveMachine"));
            CreateShopBtn(panel.transform, "Máy Cắt Graphite Tự Động — 650 Cr", new Vector2(-210f, -274f), () => PencilRoomGameManager.Instance?.TryBuyUpgrade("GraphiteMachine"));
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

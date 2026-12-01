using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TangleUntangler
{
    /// <summary>
    /// 3-second hook Workshop HUD + Sweet-Spot Force/Heat Sharpening Gauge + 3-Branch Factory Upgrade Shop.
    /// </summary>
    public class GameHudAndShell : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _hudRoot;
        private GameObject _titleRoot;
        private GameObject _shopRoot;
        private GameObject _storyRoot;
        private GameObject _orderRoot;
        private GameObject _victoryRoot;
        private UpgradeCardRefs[] _orderCards = new UpgradeCardRefs[3];

        // Top HUD
        private TextMeshProUGUI _coinsText;
        private TextMeshProUGUI _inventoryText;
        private TextMeshProUGUI _goalTitleText;
        private TextMeshProUGUI _goalBarText;
        private Image _goalBarFill;
        private TextMeshProUGUI _objectiveText;
        private TextMeshProUGUI _contractHeaderText;
        private TextMeshProUGUI _contractBodyText;
        private Image _shopBadgeBg;
        private TextMeshProUGUI _shopBadgeText;
        private Image[] _toolSlotBgs = new Image[3];
        private TextMeshProUGUI[] _toolSlotTexts = new TextMeshProUGUI[3];

        // Story Popup
        private TextMeshProUGUI _storyTitleText;
        private TextMeshProUGUI _storyBodyText;

        // Center Crosshair + Sweet-Spot Sharpening Bar
        private Image _crosshairDot;
        private TextMeshProUGUI _promptText;
        private GameObject _gaugeRoot;
        private Image _gaugeHeatFill;
        private RectTransform _gaugeGreenZone;
        private RectTransform _gaugeRedZone;
        private TextMeshProUGUI _gaugeStatusText;

        // Toast + Floating Coins
        private TextMeshProUGUI _toastText;
        private float _toastTimer;
        private Transform _popupAnchor;
        private readonly List<TextMeshProUGUI> _coinPopups = new List<TextMeshProUGUI>();
        private readonly List<float> _coinTimers = new List<float>();

        // Shop UI
        private TextMeshProUGUI _shopHeaderText;
        private TextMeshProUGUI _recipeRowText;
        private UpgradeCardRefs _cardSharpener;
        private UpgradeCardRefs _cardStability;
        private UpgradeCardRefs _cardMachinery;
        private UpgradeCardRefs _cardAutomation;
        private Slider _musicSlider;
        private Slider _sfxSlider;

        // Victory
        private TextMeshProUGUI _victoryStatsText;

        private static TMP_FontAsset _vnFontAsset;

        private struct UpgradeCardRefs
        {
            public Image Bg;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Desc;
            public TextMeshProUGUI CostText;
            public Image CostBg;
        }

        private void Awake()
        {
            EnsureVietnameseFont();
            BuildUiHierarchy();
        }

        private static void EnsureVietnameseFont()
        {
            if (_vnFontAsset != null) return;
            var ttf = Resources.Load<Font>("Fonts/BeVietnamPro-SemiBold");
            if (ttf != null)
            {
                _vnFontAsset = TMP_FontAsset.CreateFontAsset(ttf, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024);
                if (_vnFontAsset != null)
                {
                    _vnFontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    _vnFontAsset.isMultiAtlasTexturesEnabled = true;
                }
            }
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (g.State == GameState.Playing)
                UpdatePlayingHud(g);

            UpdatePopupsAndToast();
        }

        public void RefreshAll()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (_titleRoot != null) _titleRoot.SetActive(g.State == GameState.Title);
            if (_hudRoot != null) _hudRoot.SetActive(g.State == GameState.Playing);
            if (_shopRoot != null) _shopRoot.SetActive(g.State == GameState.ShopPaused);
            if (_storyRoot != null) _storyRoot.SetActive(g.State == GameState.Playing && g.IsStoryPopupOpen);
            if (_orderRoot != null) _orderRoot.SetActive(g.State == GameState.Playing && g.IsOrderBoardOpen);
            if (_victoryRoot != null) _victoryRoot.SetActive(g.State == GameState.FactoryVictory);

            if (g.State == GameState.Playing)
            {
                UpdatePlayingHud(g);
                if (g.IsStoryPopupOpen) UpdateStoryPopupUi(g);
                if (g.IsOrderBoardOpen) UpdateOrderBoardUi(g);
            }
            else if (g.State == GameState.ShopPaused) UpdateShopUi(g);
            else if (g.State == GameState.FactoryVictory) UpdateVictoryUi(g);
        }

        public void ShowToast(string msg, Color col)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.color = col;
            _toastText.gameObject.SetActive(true);
            _toastTimer = 2.4f;
        }

        public void PushFloatingCoin(long amount)
        {
            if (_popupAnchor == null) return;
            if (_coinPopups.Count >= 5)
            {
                var old = _coinPopups[0];
                _coinPopups.RemoveAt(0);
                _coinTimers.RemoveAt(0);
                if (old != null) Destroy(old.gameObject);
            }

            var go = new GameObject("CoinPopup");
            go.transform.SetParent(_popupAnchor, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(240f, 30f);
            rt.anchoredPosition = new Vector2(Random.Range(0f, 18f), -_coinPopups.Count * 24f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_vnFontAsset != null) tmp.font = _vnFontAsset;
            tmp.text = "+$" + GameLoop.FormatCoins(amount);
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Palette.AccentGreen;
            tmp.alignment = TextAlignmentOptions.Left;

            _coinPopups.Add(tmp);
            _coinTimers.Add(1.0f);
        }

        private void UpdatePopupsAndToast()
        {
            if (_toastTimer > 0f && _toastText != null)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) _toastText.gameObject.SetActive(false);
            }

            for (int i = _coinPopups.Count - 1; i >= 0; i--)
            {
                _coinTimers[i] -= Time.deltaTime;
                var tmp = _coinPopups[i];
                if (tmp == null || _coinTimers[i] <= 0f)
                {
                    if (tmp != null) Destroy(tmp.gameObject);
                    _coinPopups.RemoveAt(i);
                    _coinTimers.RemoveAt(i);
                    continue;
                }
                tmp.rectTransform.anchoredPosition += Vector2.up * (34f * Time.deltaTime);
                Color c = tmp.color;
                c.a = Mathf.Clamp01(_coinTimers[i] / 0.55f);
                tmp.color = c;
            }
        }

        private void UpdatePlayingHud(GameLoop g)
        {
            var p = g.Profile;
            int maxCarry = g.GetMaxCarry();
            _coinsText.text = "$ " + GameLoop.FormatCoins(p.Coins);
            _inventoryText.text =
                $"Đang vác: Gỗ {p.CarriedLogs}/{maxCarry}  |  Than {p.CarriedOre}/{maxCarry}\n" +
                $"Kho: Gỗ {p.WoodLogs}->Vỏ {p.WoodSlats} | Than {p.LeadOre}->Ruột {p.LeadSticks} | Thô:{p.RawPencils} | Gọt:{p.SharpenedLoose}/12 (Hộp:{p.PackedBoxes})";

            float goalPct = Mathf.Clamp01((float)p.TotalPencilsShipped / GameLoop.GoalPencils);
            _goalTitleText.text = $"GIAI ĐOẠN {g.GetCurrentPhase()}/4  —  Rìu/Xẻng Lv.{p.GatherToolLevel}  |  {g.GetSharpenerName(p.SharpenerTier)}";
            _goalBarFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.015f, goalPct), 1f);
            _goalBarText.text = $"XUẤT XƯỞNG: {p.TotalPencilsShipped:N0} / 1.000.000 BÚT CHÌ";
            if (_objectiveText != null)
                _objectiveText.text = g.GetCurrentObjectiveText();

            var contract = g.GetCurrentContract();
            if (_contractHeaderText != null)
            {
                _contractHeaderText.text = p.DebtRemaining > 0
                    ? $"CHƯƠNG {p.StoryChapter}/4  |  NỢ MEGAPEN: ${GameLoop.FormatCoins(p.DebtRemaining)}"
                    : "ĐÃ XÓA NỢ MEGAPEN CORP!";
                _contractHeaderText.color = p.DebtRemaining > 0 ? Palette.AccentAmber : Palette.AccentGreen;
            }
            if (_contractBodyText != null)
            {
                string timerLine = contract.TimeLimitSeconds > 0f
                    ? $"\nGẤP: Còn {Mathf.CeilToInt(p.ContractTimer)}s!"
                    : "";
                _contractBodyText.text =
                    $"Đơn: {contract.ClientName}\n" +
                    $"Giao: {p.ContractProgress}/{contract.RequiredCount} {g.GetRecipeName((int)contract.RequiredRecipe)} (+${GameLoop.FormatCoins(contract.RewardCoins)}){timerLine}";
            }

            bool canBuy = CanAffordAny(g);
            if (_shopBadgeBg != null)
            {
                float pulse = canBuy ? (0.86f + Mathf.Sin(Time.time * 6f) * 0.14f) : 1f;
                Color bg = canBuy ? Palette.AccentGreen * pulse : Palette.UiPanelHeader;
                bg.a = 0.94f;
                _shopBadgeBg.color = bg;
                _shopBadgeText.color = canBuy ? Palette.UiPanelBg : Palette.UiTextMain;
                _shopBadgeText.text = canBuy ? "MUA MÁY TỰ ĐỘNG! [B]" : "MUA MÁY & NÂNG CẤP [B]";
            }

            var player = g.Player;
            if (player == null) return;

            for (int i = 0; i < 3; i++)
            {
                if (_toolSlotBgs[i] == null) continue;
                bool active = (int)player.ActiveTool == (i + 1);
                _toolSlotBgs[i].color = active ? Palette.AccentAmber : new Color(0.11f, 0.15f, 0.23f, 0.90f);
                if (_toolSlotTexts[i] != null)
                    _toolSlotTexts[i].color = active ? Palette.UiPanelBg : Palette.UiTextMain;
            }

            var st = player.HoveredStation;
            var drop = player.HoveredDrop;
            if (_crosshairDot != null)
                _crosshairDot.color = (st != null || drop != null) ? Palette.AccentCyan : new Color(1f, 1f, 1f, 0.78f);

            if (drop != null)
            {
                _promptText.text = drop.Kind == ResourceKind.WoodLog
                    ? $"[Đi qua / E] NHẶT KHÚC GỖ VÁC VỀ KHO ({p.CarriedLogs}/{maxCarry})"
                    : $"[Đi qua / E] NHẶT CỤC THAN CHÌ ({p.CarriedOre}/{maxCarry})";
            }
            else if (st != null)
            {
                _promptText.text = st.Type switch
                {
                    StationType.CedarTree => st.IsTreeFelled
                        ? "Cây đang mọc lại... hãy chặt cây bên cạnh!"
                        : $"[Chuột Trái / E] CHẶT CÂY TUYẾT TÙNG (Rơi Gỗ ra đất | Còn {st.TreeHitsRemaining} nhát)",
                    StationType.GoldenCedarTree => st.IsTreeFelled
                        ? "Cổ Thụ Vàng đang mọc lại..."
                        : $"[Chuột Trái / E] CHẶT CỔ THỤ VÀNG (Rơi x3 Gỗ! Còn {st.TreeHitsRemaining} nhát)",
                    StationType.LeadOrePile => $"[Chuột Trái / E] XÚC THAN CHÌ TẦNG 1 ({p.CarriedOre}/{maxCarry})",
                    StationType.ColorOrePile => $"[Chuột Trái / E] XÚC KHOÁNG MÀU TẦNG 2 (x2! {p.CarriedOre}/{maxCarry})",
                    StationType.DiamondOrePile => $"[Chuột Trái / E] XÚC TINH THỂ KIM CƯƠNG TẦNG 3 (x4! {p.CarriedOre}/{maxCarry})",
                    StationType.CaveBarrierTier2 => (p.GatherToolLevel >= 2 || p.Coins >= 90)
                        ? "[E / Click] ĐẶT THUỐC NỔ PHÁ ĐÁ VÀO TẦNG 2 (Xẻng Lv.2 hoặc $90)"
                        : "[Vách Đá Tầng 2] Cần nâng Xẻng Lv.2 [B] hoặc $90 thuốc nổ!",
                    StationType.CaveBarrierTier3 => (p.GatherToolLevel >= 3 || p.Coins >= 300)
                        ? "[E / Click] PHÁ ĐÁ TẦNG 3 — TỚI MẠCH KIM CƯƠNG (Xẻng Lv.3 hoặc $300)"
                        : "[Vách Đá Tầng 3] Cần nâng Xẻng Lv.3 [B] hoặc $300 thuốc nổ!",
                    StationType.LoreNote => "[E / Click] ĐỌC TRANG NHẬT KÝ CỦA ÔNG NỘI (+Thưởng Tiền!)",
                    StationType.OrderBoard => $"[E / Click] XEM BẢNG HỢP ĐỒNG ({g.GetCurrentContract().ClientName})",
                    StationType.ManualCraftBench => (p.WoodSlats > 0 && p.LeadSticks > 0)
                        ? $"[E / Click] GHÉP THỦ CÔNG VỎ + RUỘT -> +{g.GetShellsPerLog()} BÚT THÔ"
                        : (p.WoodLogs > 0
                            ? $"[E / Click] BÀO GỖ THỦ CÔNG -> +{g.GetShellsPerLog()} VỎ GỖ"
                            : (p.LeadOre > 0
                                ? $"[E / Click] NẮN THAN CHÌ -> +{g.GetLeadsPerOre()} RUỘT CHÌ"
                                : "[Bàn Thủ Công] Mang Gỗ & Than Chì về đây để chế tác!")),
                    StationType.SawmillStation => p.SawmillUnlocked
                        ? $"[E / Click] MÁY XẺ GỖ TỰ ĐỘNG -> +{g.GetShellsPerLog()} VỎ GỖ (Có {p.WoodLogs} Gỗ)"
                        : "[Ô Trống] Mua Máy Xẻ Gỗ ($25) trong Cửa Hàng [B]!",
                    StationType.LeadKilnStation => p.KilnUnlocked
                        ? $"[E / Click] LÒ ĐÚC -> +{g.GetLeadsPerOre()} RUỘT CHÌ (Có {p.LeadOre} Than)"
                        : "[Ô Trống] Mua Lò Đúc Chì ($75) trong Cửa Hàng [B]!",
                    StationType.SandwichPressStation => p.PressUnlocked
                        ? $"[E / Click] MÁY ÉP -> +{g.GetShellsPerLog()} BÚT THÔ (Vỏ:{p.WoodSlats} Ruột:{p.LeadSticks})"
                        : "[Ô Trống] Mua Máy Ép Thủy Lực ($140) trong Cửa Hàng [B]!",
                    StationType.SharpeningBench => p.SharpenerTier <= 3
                        ? $"[Giữ Chuột Trái + Lia Chuột] GỌT VỎ TỪNG LỚP ({g.GetRecipeName(p.ActiveRecipe)} | Còn {p.RawPencils} cây)"
                        : $"[Giữ Chuột Trái] GỌT CỤM {player.CurrentSharpenBatchSize} BÚT ({g.GetRecipeName(p.ActiveRecipe)} | Còn {p.RawPencils} cây)",
                    StationType.PackingTruckBay => (g.Customers != null && g.Customers.HasWaitingCustomer && (p.PackedBoxes > 0 || p.SharpenedLoose > 0))
                        ? $"[E / Click] BÁN CHO KHÁCH TẠI QUẦY (+25% Tip! Khách cần {g.Customers.RequestedCount} cây)"
                        : $"[E / Click] XUẤT HÀNG QUA QUẦY (Hộp:{p.PackedBoxes} Lẻ:{p.SharpenedLoose})",
                    _ => ""
                };
            }
            else
            {
                _promptText.text = player.ActiveTool switch
                {
                    HandToolMode.WoodAxe => p.CarriedLogs > 0
                        ? $"Đang vác {p.CarriedLogs}/{maxCarry} Gỗ — Mang về Bàn Chế Tác trong Kho!"
                        : "Đang cầm RÌU [1] — Ra Cửa Sau chặt Cây Tuyết Tùng!",
                    HandToolMode.LeadShovel => p.CarriedOre > 0
                        ? $"Đang xúc {p.CarriedOre}/{maxCarry} Than Chì trên xẻng — Mang về Kho!"
                        : "Đang cầm XẺNG [2] — Vào Hang gần rừng sau để xúc Than Chì!",
                    _ => p.RawPencils > 0
                        ? $"Đang cầm Bút Thô ({p.RawPencils}) — Giữ Chuột Trái để gọt! ({g.GetRecipeName(p.ActiveRecipe)})"
                        : "Hết Bút Thô! Mang Gỗ & Than Chì về Kho chế tác rồi gọt!"
                };
            }

            // Sweet-Spot Sharpening Bar
            bool showGauge = player.IsSharpening || player.IsPerfectFreezing || player.SharpenHeat > 0.02f;
            if (_gaugeRoot != null) _gaugeRoot.SetActive(showGauge);
            if (showGauge)
            {
                _gaugeGreenZone.anchorMin = new Vector2(player.GreenZoneStart, 0f);
                _gaugeGreenZone.anchorMax = new Vector2(player.RedZoneStart, 1f);
                _gaugeRedZone.anchorMin = new Vector2(player.RedZoneStart, 0f);
                _gaugeRedZone.anchorMax = new Vector2(1f, 1f);

                _gaugeHeatFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(player.SharpenHeat), 1f);
                bool inRed = player.SharpenHeat >= player.RedZoneStart && p.SharpenerTier < 5 && (PencilRecipe)p.ActiveRecipe != PencilRecipe.Tech2H;
                bool inGreen = player.SharpenHeat >= player.GreenZoneStart && !inRed;
                string comboTxt = p.SharpenComboStreak > 0 ? $" | Combo x{1f + p.SharpenComboStreak * 0.2f:0.#}" : "";
                string batchTxt = player.CurrentSharpenBatchSize > 1 ? $" [x{player.CurrentSharpenBatchSize} cây]" : "";

                if (player.IsPerfectFreezing)
                {
                    _gaugeHeatFill.color = Palette.PencilYellow;
                    _gaugeStatusText.text = $"100% SẮC BÉN!{comboTxt}";
                }
                else
                {
                    _gaugeHeatFill.color = inRed ? Palette.AccentRed : (inGreen ? Palette.AccentGreen : Palette.AccentCyan);
                    _gaugeStatusText.text = inRed
                        ? "NGUY HIỂM GÃY NGÒI! NHẢ NHẸ CHUỘT!"
                        : (inGreen
                            ? $"VÙNG XANH x2! ({Mathf.RoundToInt(player.PencilProgress * 100)}%){batchTxt}{comboTxt}"
                            : $"Đang gọt... ({Mathf.RoundToInt(player.PencilProgress * 100)}%){batchTxt}{comboTxt}");
                }
            }
        }

        private bool CanAffordAny(GameLoop g)
        {
            var p = g.Profile;
            long c1 = g.GetNextGatherCost();
            long c2 = g.GetNextSharpenerCost();
            long c3 = g.GetNextMachineryCost(out _);
            long c4 = g.GetNextAutomationCost(out _);
            return (c1 > 0 && p.Coins >= c1) || (c2 > 0 && p.Coins >= c2) || (c3 > 0 && p.Coins >= c3) || (c4 > 0 && p.Coins >= c4);
        }

        private void UpdateStoryPopupUi(GameLoop g)
        {
            if (_storyTitleText != null) _storyTitleText.text = g.ActiveStoryTitle ?? "";
            if (_storyBodyText != null) _storyBodyText.text = g.ActiveStoryBody ?? "";
        }

        private void UpdateShopUi(GameLoop g)
        {
            var p = g.Profile;
            _shopHeaderText.text = $"TIỀN: $ {GameLoop.FormatCoins(p.Coins)}   |   ĐÃ XUẤT XƯỞNG: {p.TotalPencilsShipped:N0} / 1.000.000 BÚT";
            _recipeRowText.text = p.FormulasUnlocked
                ? $"Công thức ruột chì: {g.GetRecipeName(p.ActiveRecipe)}"
                : "Công thức: HB Tiêu chuẩn (Mở thêm ở mục [3])";

            long c1 = g.GetNextGatherCost();
            string d1 = c1 == 0
                ? $"Rìu, Xẻng & Ba-lô Tối Đa! (Sức vác {g.GetMaxCarry()} | Thu +{p.GatherToolLevel})"
                : $"Nâng Ba-lô ({g.GetMaxCarry()} -> {g.GetMaxCarry() + 5} gỗ/than) & chặt/xúc nhanh hơn!";
            SetCard(_cardSharpener, $"[1] RÌU, XẺNG & TÚI VÁC (Cấp {p.GatherToolLevel}/5)", d1, c1 == 0, c1, p.Coins >= c1);

            long c2 = g.GetNextSharpenerCost();
            string d2 = c2 == 0
                ? $"Đã đạt tối đa: {g.GetSharpenerName(p.SharpenerTier)} (Gọt được Lõi Kim Cương!)"
                : $"{g.GetSharpenerName(p.SharpenerTier)}  ->  {g.GetSharpenerName(p.SharpenerTier + 1)}";
            SetCard(_cardStability, $"[2] CÔNG CỤ GỌT BÚT CHÌ (Cấp {p.SharpenerTier}/6)", d2, c2 == 0, c2, p.Coins >= c2);

            long c3 = g.GetNextMachineryCost(out string machLabel);
            SetCard(_cardMachinery, "[3] MUA MÁY XƯỞNG (DẦN TỰ ĐỘNG HÓA!)", machLabel, c3 == 0, c3, p.Coins >= c3);

            long c4 = g.GetNextAutomationCost(out string autoLabel);
            SetCard(_cardAutomation, "[4] DÂY CHUYỀN TỰ ĐỘNG TOÀN PHẦN", autoLabel, c4 == 0, c4, p.Coins >= c4);

            if (SynthAudio.Instance != null)
            {
                if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(SynthAudio.Instance.MusicVolume);
                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(SynthAudio.Instance.SFXVolume);
            }
        }

        private void SetCard(UpgradeCardRefs card, string title, string desc, bool isMax, long cost, bool affordable)
        {
            card.Title.text = title;
            card.Desc.text = desc;
            if (isMax)
            {
                card.CostText.text = "TỐI ĐA";
                card.CostBg.color = Palette.AccentAmber;
                card.CostText.color = Palette.UiPanelBg;
                card.Bg.color = new Color(0.16f, 0.21f, 0.30f, 0.96f);
            }
            else if (affordable)
            {
                card.CostText.text = "$ " + GameLoop.FormatCoins(cost);
                card.CostBg.color = Palette.AccentGreen;
                card.CostText.color = Palette.UiPanelBg;
                card.Bg.color = new Color(0.14f, 0.25f, 0.28f, 0.97f);
            }
            else
            {
                card.CostText.text = "$ " + GameLoop.FormatCoins(cost);
                card.CostBg.color = Palette.UiPanelBorder;
                card.CostText.color = Palette.UiTextMuted;
                card.Bg.color = new Color(0.11f, 0.15f, 0.23f, 0.94f);
            }
        }

        private void UpdateVictoryUi(GameLoop g)
        {
            _victoryStatsText.text =
                $"Tổng sản lượng xuất xưởng: {g.Profile.TotalPencilsShipped:N0} cây bút chì!\n" +
                $"Tiền tích lũy: $ {GameLoop.FormatCoins(g.Profile.Coins)}";
        }

        private void BuildUiHierarchy()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            BuildHudLayer();
            BuildTitleLayer();
            BuildShopLayer();
            BuildStoryLayer();
            BuildOrderBoardLayer();
            BuildVictoryLayer();
        }

        private void UpdateOrderBoardUi(GameLoop g)
        {
            for (int i = 0; i < 3; i++)
            {
                var opt = g.GetContractOption(i);
                bool unlocked = g.CanSelectRecipe(opt.RequiredRecipe);
                bool selected = g.Profile.ActiveOrderSlot == i;
                string tag = i == 0 ? "[1] ĐƠN AN TOÀN" : (i == 1 ? "[2] ĐƠN GẤP x2.5!" : "[3] THỊ TRƯỜNG HIẾM +60%");
                string timerNote = opt.TimeLimitSeconds > 0f ? $" | {Mathf.RoundToInt(opt.TimeLimitSeconds)}s" : " | Không giới hạn";
                _orderCards[i].Title.text = $"{tag} — {opt.ClientName}" + (selected ? " (ĐANG CHẠY)" : "");
                _orderCards[i].Desc.text = unlocked
                    ? $"Giao: {opt.RequiredCount} cây {g.GetRecipeName((int)opt.RequiredRecipe)} | Giảm nợ: -${GameLoop.FormatCoins(opt.DebtCut)}{timerNote}"
                    : $"Cần mở {g.GetRecipeName((int)opt.RequiredRecipe)} trong Cửa Hàng [B] / Hang sâu!";
                _orderCards[i].CostText.text = selected ? "ĐANG CHỌN" : (unlocked ? $"+${GameLoop.FormatCoins(opt.RewardCoins)}" : "KHÓA");
                _orderCards[i].CostBg.color = selected ? Palette.AccentCyan : (unlocked ? Palette.AccentGreen : Palette.UiPanelBorder);
                _orderCards[i].CostText.color = unlocked ? Palette.UiPanelBg : Palette.UiTextMuted;
                _orderCards[i].Bg.color = selected ? new Color(0.14f, 0.25f, 0.34f, 0.98f) : new Color(0.11f, 0.15f, 0.23f, 0.95f);
            }
        }

        private void BuildOrderBoardLayer()
        {
            _orderRoot = CreateFullRect("OrderBoard_Layer", transform);
            var bg = _orderRoot.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.06f, 0.11f, 0.74f);

            var panel = CreatePanel("OrderPanel", _orderRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(810f, 440f),
                Palette.UiPanelBg);

            CreateText("OrderTitle", panel.transform, "BẢNG HỢP ĐỒNG XƯỞNG BÚT CHÌ [O]", 24f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -20f), new Vector2(760f, 34f), new Vector2(0.5f, 1f));
            CreateText("OrderSub", panel.transform, "Chọn đơn hàng phù hợp chiến lược: An Toàn, Đơn Gấp thưởng x2.5, hoặc Thị Trường Hiếm!", 14.5f, FontStyles.Normal, Palette.UiTextMuted,
                TextAlignmentOptions.Center, new Vector2(0f, -56f), new Vector2(760f, 24f), new Vector2(0.5f, 1f));

            _orderCards[0] = CreateUpgradeCard(panel.transform, "OrderCard_0", -100f, () => GameLoop.Instance?.SelectOrderSlot(0));
            _orderCards[1] = CreateUpgradeCard(panel.transform, "OrderCard_1", -186f, () => GameLoop.Instance?.SelectOrderSlot(1));
            _orderCards[2] = CreateUpgradeCard(panel.transform, "OrderCard_2", -272f, () => GameLoop.Instance?.SelectOrderSlot(2));

            var closeBtn = CreateButton("CloseOrdersBtn", panel.transform, "ĐÓNG [O / ESC]",
                new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(280f, 46f),
                Palette.AccentCyan, Palette.UiPanelBg, 18f, () => GameLoop.Instance?.CloseOrderBoard());
            closeBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _orderRoot.SetActive(false);
        }

        private void BuildHudLayer()
        {
            _hudRoot = CreateFullRect("HUD_Layer", transform);

            // Top-Left Coins & Inventory
            var coinsCard = CreatePanel("CoinsCard", _hudRoot.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(440f, 96f),
                new Color(0.09f, 0.13f, 0.20f, 0.90f));
            coinsCard.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            _coinsText = CreateText("CoinsValue", coinsCard.transform, "$ 0", 30f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Left, new Vector2(14f, -6f), new Vector2(410f, 34f), new Vector2(0f, 1f));
            _inventoryText = CreateText("InvText", coinsCard.transform, "Gỗ: 0 -> Vỏ: 0", 13.5f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(14f, -44f), new Vector2(416f, 44f), new Vector2(0f, 1f));

            var popGo = new GameObject("CoinPopupAnchor");
            popGo.transform.SetParent(_hudRoot.transform, false);
            var popRt = popGo.AddComponent<RectTransform>();
            popRt.anchorMin = new Vector2(0f, 1f);
            popRt.anchorMax = new Vector2(0f, 1f);
            popRt.pivot = new Vector2(0f, 1f);
            popRt.anchoredPosition = new Vector2(22f, -118f);
            _popupAnchor = popGo.transform;

            // Top-Center 1,000,000 Pencils Goal + Guided Step Pill
            var goalCard = CreatePanel("GoalCard", _hudRoot.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(68f, -16f), new Vector2(416f, 76f),
                new Color(0.09f, 0.13f, 0.20f, 0.90f));
            goalCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            _goalTitleText = CreateText("GoalTitle", goalCard.transform, "GIAI ĐOẠN 1/4 — DAO RỌC GIẤY", 14.5f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -6f), new Vector2(404f, 24f), new Vector2(0.5f, 1f));

            var barBg = CreatePanel("BarBg", goalCard.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -35f), new Vector2(390f, 28f),
                Palette.UiPanelBorder);
            barBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barBg.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            _goalBarFill = fillGo.AddComponent<Image>();
            _goalBarFill.color = Palette.AccentCyan;

            _goalBarText = CreateText("GoalBarText", barBg.transform, "XUẤT XƯỞNG: 0 / 1.000.000", 14f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(382f, 24f), new Vector2(0.5f, 0.5f));

            var objPill = CreatePanel("ObjectivePill", _hudRoot.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(68f, -100f), new Vector2(610f, 30f),
                new Color(0.08f, 0.12f, 0.19f, 0.88f));
            objPill.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _objectiveText = CreateText("ObjectiveText", objPill.transform, "BƯỚC 1: Chặt Cây Tuyết Tùng lấy Gỗ!", 14f, FontStyles.Bold, Palette.AccentCyan,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(596f, 26f), new Vector2(0.5f, 0.5f));

            // Top-Right Upgrade Shop Badge + Contract & Debt Card
            var shopBtn = CreateButton("ShopBtn", _hudRoot.transform, "MUA MÁY & NÂNG CẤP [B]",
                new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(276f, 48f),
                Palette.UiPanelHeader, Palette.UiTextMain, 15.5f, () => GameLoop.Instance?.ToggleShopPause());
            shopBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            _shopBadgeBg = shopBtn.GetComponent<Image>();
            _shopBadgeText = shopBtn.GetComponentInChildren<TextMeshProUGUI>();

            var contractCard = CreatePanel("ContractCard", _hudRoot.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -72f), new Vector2(292f, 108f),
                new Color(0.09f, 0.13f, 0.20f, 0.90f));
            contractCard.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            _contractHeaderText = CreateText("ContractHeader", contractCard.transform, "CHƯƠNG 1/4 | NỢ: $5.000", 13f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Left, new Vector2(10f, -6f), new Vector2(272f, 22f), new Vector2(0f, 1f));
            _contractBodyText = CreateText("ContractBody", contractCard.transform, "Đơn: Học Sinh Xóm Rừng\nGiao: 0/4 HB (+$40)", 12.5f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(10f, -32f), new Vector2(272f, 70f), new Vector2(0f, 1f));

            // Center Crosshair & Prompt Pill
            var crossGo = new GameObject("Crosshair");
            crossGo.transform.SetParent(_hudRoot.transform, false);
            var crossRt = crossGo.AddComponent<RectTransform>();
            crossRt.anchorMin = new Vector2(0.5f, 0.5f);
            crossRt.anchorMax = new Vector2(0.5f, 0.5f);
            crossRt.sizeDelta = new Vector2(10f, 10f);
            _crosshairDot = crossGo.AddComponent<Image>();
            _crosshairDot.color = new Color(1f, 1f, 1f, 0.8f);

            var promptPill = CreatePanel("PromptPill", _hudRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(640f, 34f),
                new Color(0.08f, 0.11f, 0.18f, 0.82f));
            _promptText = CreateText("PromptText", promptPill.transform, "", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(624f, 30f), new Vector2(0.5f, 0.5f));

            // Sweet-Spot Force/Heat Gauge below prompt
            _gaugeRoot = CreatePanel("SweetSpotGauge", _hudRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(360f, 44f),
                new Color(0.08f, 0.11f, 0.18f, 0.88f));
            var barTrack = CreatePanel("Track", _gaugeRoot.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(336f, 14f),
                Palette.UiPanelBorder);
            barTrack.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var greenGo = CreatePanel("GreenZone", barTrack.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.18f, 0.72f, 0.40f, 0.45f));
            _gaugeGreenZone = greenGo.GetComponent<RectTransform>();
            var redGo = CreatePanel("RedZone", barTrack.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 0.28f, 0.25f, 0.55f));
            _gaugeRedZone = redGo.GetComponent<RectTransform>();
            var heatGo = CreatePanel("HeatFill", barTrack.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.AccentCyan);
            _gaugeHeatFill = heatGo.GetComponent<Image>();

            _gaugeStatusText = CreateText("GaugeStatus", _gaugeRoot.transform, "VÙNG XANH x2!", 13f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, new Vector2(0f, -22f), new Vector2(344f, 20f), new Vector2(0.5f, 1f));
            _gaugeRoot.SetActive(false);

            // Toast Notification
            _toastText = CreateText("Toast", _hudRoot.transform, "", 17f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -148f), new Vector2(760f, 32f), new Vector2(0.5f, 1f));
            _toastText.gameObject.SetActive(false);

            // Bottom Tool Hotbar ([1] Axe | [2] Shovel | [3] Sharpener)
            string[] toolLabels = { "[1] RÌU GỖ", "[2] XẺNG CHÌ", "[3] GỌT BÚT" };
            for (int i = 0; i < 3; i++)
            {
                float xOff = (i - 1) * 148f;
                var slot = CreatePanel($"ToolSlot_{i + 1}", _hudRoot.transform,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(xOff, 52f), new Vector2(138f, 34f),
                    new Color(0.11f, 0.15f, 0.23f, 0.90f));
                slot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
                _toolSlotBgs[i] = slot.GetComponent<Image>();
                _toolSlotTexts[i] = CreateText($"ToolTxt_{i + 1}", slot.transform, toolLabels[i], 14f, FontStyles.Bold, Palette.UiTextMain,
                    TextAlignmentOptions.Center, Vector2.zero, new Vector2(130f, 28f), new Vector2(0.5f, 0.5f));
            }

            // Bottom Bar
            var bottomBar = CreatePanel("BottomBar", _hudRoot.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(980f, 32f),
                new Color(0.08f, 0.11f, 0.18f, 0.86f));
            bottomBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            CreateText("ControlsHint", bottomBar.transform,
                "WASD: Đi   |   1/2/3: Rìu / Xẻng / Gọt   |   F: Đèn hang   |   O: Bảng Đơn   |   Q: Đổi Ruột   |   B: Nâng cấp",
                13f, FontStyles.Normal, Palette.UiTextMuted, TextAlignmentOptions.Center, Vector2.zero, new Vector2(964f, 28f), new Vector2(0.5f, 0.5f));
        }

        private void BuildTitleLayer()
        {
            _titleRoot = CreateFullRect("Title_Layer", transform);

            var card = CreatePanel("TitleCard", _titleRoot.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, -10f), new Vector2(510f, 366f),
                new Color(0.09f, 0.13f, 0.21f, 0.93f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

            CreateText("Tagline", card.transform, "CHƯƠNG 1: DI SẢN CĂN KHO TRỐNG VS MEGAPEN CORP", 13.5f, FontStyles.Bold, Palette.AccentCyan,
                TextAlignmentOptions.Left, new Vector2(28f, -24f), new Vector2(454f, 22f), new Vector2(0f, 1f));
            CreateText("GameTitle", card.transform, "PENCIL FACTORY\nINCREMENTAL", 38f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Left, new Vector2(28f, -48f), new Vector2(450f, 96f), new Vector2(0f, 1f));
            CreateText("Desc", card.transform,
                "Ông nội để lại căn kho trống và khoản nợ $5.000 từ MegaPen Corp!\nRa rừng chặt gỗ vác về, tiến sâu vào Hang Than Chì 3 tầng xúc khoáng, làm bút & gọt ASMR để trả nợ và dựng Siêu Nhà Máy!",
                15.0f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(28f, -154f), new Vector2(454f, 102f), new Vector2(0f, 1f));

            var playBtn = CreateButton("PlayBtn", card.transform, "BẮT ĐẦU CỨU XƯỞNG",
                new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(450f, 56f),
                Palette.AccentGreen, Palette.UiPanelBg, 22f, () => GameLoop.Instance?.StartGame());
            playBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        }

        private void BuildShopLayer()
        {
            _shopRoot = CreateFullRect("Shop_Layer", transform);
            var backdrop = _shopRoot.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.07f, 0.12f, 0.72f);

            var panel = CreatePanel("ShopPanel", _shopRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 606f),
                Palette.UiPanelBg);

            CreateText("ShopTitle", panel.transform, "CÂY NÂNG CẤP NHÀ MÁY BÚT CHÌ", 24f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(780f, 34f), new Vector2(0.5f, 1f));

            _shopHeaderText = CreateText("ShopHeader", panel.transform, "TIỀN: $ 0", 18f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -54f), new Vector2(790f, 26f), new Vector2(0.5f, 1f));

            // Recipe Switcher Bar
            var recipeRow = CreatePanel("RecipeRow", panel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(760f, 38f),
                new Color(0.11f, 0.16f, 0.25f, 0.96f));
            recipeRow.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            CreateButton("PrevRec", recipeRow.transform, "< Công thức",
                new Vector2(0f, 0.5f), new Vector2(74f, 0f), new Vector2(132f, 28f),
                Palette.UiPanelBorder, Palette.UiTextMain, 13.5f, () => GameLoop.Instance?.CycleRecipe(-1));
            _recipeRowText = CreateText("RecipeTxt", recipeRow.transform, "Công thức: HB", 15f, FontStyles.Bold, Palette.AccentCyan,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(460f, 28f), new Vector2(0.5f, 0.5f));
            CreateButton("NextRec", recipeRow.transform, "Công thức >",
                new Vector2(1f, 0.5f), new Vector2(-74f, 0f), new Vector2(132f, 28f),
                Palette.UiPanelBorder, Palette.UiTextMain, 13.5f, () => GameLoop.Instance?.CycleRecipe(1));

            _cardSharpener = CreateUpgradeCard(panel.transform, "CardSharpener", -138f, () => GameLoop.Instance?.TryUpgradeGatherTools());
            _cardStability = CreateUpgradeCard(panel.transform, "CardStability", -218f, () => GameLoop.Instance?.TryUpgradeSharpener());
            _cardMachinery = CreateUpgradeCard(panel.transform, "CardMachinery", -298f, () => GameLoop.Instance?.TryUpgradeMachineryStep());
            _cardAutomation = CreateUpgradeCard(panel.transform, "CardAutomation", -378f, () => GameLoop.Instance?.TryUpgradeAutomationStep());

            CreateText("MusicLbl", panel.transform, "Nhạc nền:", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(38f, -474f), new Vector2(100f, 26f), new Vector2(0f, 1f));
            _musicSlider = CreateSlider("MusicSlider", panel.transform, new Vector2(134f, -474f), 190f,
                v => SynthAudio.Instance?.SetMusicVolume(v));

            CreateText("SfxLbl", panel.transform, "Hiệu ứng:", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(368f, -474f), new Vector2(100f, 26f), new Vector2(0f, 1f));
            _sfxSlider = CreateSlider("SfxSlider", panel.transform, new Vector2(462f, -474f), 190f,
                v => SynthAudio.Instance?.SetSFXVolume(v));

            var resumeBtn = CreateButton("ResumeBtn", panel.transform, "TIẾP TỤC SẢN XUẤT [B]",
                new Vector2(0.5f, 0f), new Vector2(-115f, 22f), new Vector2(320f, 48f),
                Palette.AccentCyan, Palette.UiPanelBg, 19f, () => GameLoop.Instance?.ResumePlaying());
            resumeBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            var resetBtn = CreateButton("ResetBtn", panel.transform, "CHƠI LẠI TỪ ĐẦU",
                new Vector2(0.5f, 0f), new Vector2(190f, 22f), new Vector2(220f, 48f),
                Palette.UiPanelBorder, Palette.UiTextMain, 16f, () => GameLoop.Instance?.ResetSaveAndRestart());
            resetBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        }

        private UpgradeCardRefs CreateUpgradeCard(Transform parent, string name, float yOffset, UnityEngine.Events.UnityAction onClick)
        {
            var cardGo = CreatePanel(name, parent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset), new Vector2(760f, 70f),
                Palette.UiPanelHeader);
            cardGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = cardGo.GetComponent<Image>();
            btn.onClick.AddListener(onClick);

            var title = CreateText("Title", cardGo.transform, "Title", 17f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(18f, -9f), new Vector2(545f, 24f), new Vector2(0f, 1f));
            var desc = CreateText("Desc", cardGo.transform, "Desc", 14.5f, FontStyles.Normal, Palette.UiTextMuted,
                TextAlignmentOptions.Left, new Vector2(18f, -36f), new Vector2(555f, 24f), new Vector2(0f, 1f));

            var costBox = CreatePanel("CostBox", cardGo.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(154f, 46f),
                Palette.AccentGreen);
            costBox.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            var costText = CreateText("CostText", costBox.transform, "$ 100", 18f, FontStyles.Bold, Palette.UiPanelBg,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(144f, 38f), new Vector2(0.5f, 0.5f));

            return new UpgradeCardRefs
            {
                Bg = cardGo.GetComponent<Image>(),
                Title = title,
                Desc = desc,
                CostText = costText,
                CostBg = costBox.GetComponent<Image>()
            };
        }

        private void BuildStoryLayer()
        {
            _storyRoot = CreateFullRect("Story_Layer", transform);
            var bg = _storyRoot.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.06f, 0.11f, 0.72f);

            var card = CreatePanel("StoryCard", _storyRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(690f, 360f),
                Palette.UiPanelBg);

            _storyTitleText = CreateText("StoryTitle", card.transform, "CHƯƠNG 1", 22f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -24f), new Vector2(640f, 36f), new Vector2(0.5f, 1f));
            _storyBodyText = CreateText("StoryBody", card.transform, "...", 16.5f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.TopLeft, new Vector2(0f, -74f), new Vector2(620f, 196f), new Vector2(0.5f, 1f));

            var okBtn = CreateButton("StoryOkBtn", card.transform, "TIẾP TỤC [SPACE / E]",
                new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(360f, 50f),
                Palette.AccentGreen, Palette.UiPanelBg, 19f, () => GameLoop.Instance?.DismissStoryPopup());
            okBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _storyRoot.SetActive(false);
        }

        private void BuildVictoryLayer()
        {
            _victoryRoot = CreateFullRect("Victory_Layer", transform);
            var bg = _victoryRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.09f, 0.14f, 0.70f);

            var card = CreatePanel("VictoryCard", _victoryRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(670f, 320f),
                Palette.UiPanelBg);

            CreateText("VicTitle", card.transform, "HOÀN THÀNH SIÊU NHÀ MÁY 1.000.000 BÚT CHÌ!", 26f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -28f), new Vector2(630f, 42f), new Vector2(0.5f, 1f));
            _victoryStatsText = CreateText("VicStats", card.transform, "", 18f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Center, new Vector2(0f, -92f), new Vector2(600f, 100f), new Vector2(0.5f, 1f));

            var restartBtn = CreateButton("RestartBtn", card.transform, "XÂY LẠI NHÀ MÁY MỚI [R]",
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(460f, 58f),
                Palette.AccentAmber, Palette.UiPanelBg, 20f, () => GameLoop.Instance?.ResetSaveAndRestart());
            restartBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        }

        private static GameObject CreateFullRect(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bg;
            return go;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, FontStyles style, Color col,
            TextAlignmentOptions align, Vector2 pos, Vector2 boxSize, Vector2 anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_vnFontAsset != null) tmp.font = _vnFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static GameObject CreateButton(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size,
            Color bgCol, Color textCol, float fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(name, parent, anchor, anchor, pos, size, bgCol);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, textCol,
                TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(12f, 6f), new Vector2(0.5f, 0.5f));
            return go;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 pos, float width, UnityEngine.Events.UnityAction<float> onVal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 22f);

            var bg = CreatePanel("Bg", go.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 8f), Palette.UiPanelBorder);
            var fillArea = CreateFullRect("FillArea", bg.transform);
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Palette.AccentCyan);

            var handleArea = CreateFullRect("HandleArea", go.transform);
            var handle = CreatePanel("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 22f), Palette.UiTextMain);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.65f;
            slider.onValueChanged.AddListener(onVal);
            return slider;
        }
    }
}

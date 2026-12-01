using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TangleUntangler
{
    /// <summary>
    /// Sleek 3-second-hook HUD + 1-click Incremental Upgrade Shop + Prestige Celebration Shell.
    /// Programmatically constructs crisp TMP UI panels so font metrics, colors, and contrast stay consistent.
    /// </summary>
    public class GameHudAndShell : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _hudRoot;
        private GameObject _titleRoot;
        private GameObject _shopRoot;
        private GameObject _clearRoot;

        // HUD Elements
        private TextMeshProUGUI _coinsText;
        private TextMeshProUGUI _statsLineText;
        private TextMeshProUGUI _towerTitleText;
        private TextMeshProUGUI _towerProgressText;
        private Image _towerBarFill;
        private Image _crosshairDot;
        private TextMeshProUGUI _aimPromptText;
        private Image _shopBadgeBg;
        private TextMeshProUGUI _shopBadgeText;
        private TextMeshProUGUI _bottomControlsText;

        // Floating Coin Feed
        private readonly List<TextMeshProUGUI> _coinPopups = new List<TextMeshProUGUI>();
        private readonly List<float> _coinPopupTimers = new List<float>();
        private Transform _popupAnchor;

        // Shop Cards
        private TextMeshProUGUI _shopCoinsHeader;
        private UpgradeCardRefs _toolCard;
        private UpgradeCardRefs _magnetCard;
        private UpgradeCardRefs _valueCard;
        private UpgradeCardRefs _droneCard;
        private Slider _musicSlider;
        private Slider _sfxSlider;

        // Clear Banner
        private TextMeshProUGUI _clearTitleText;
        private TextMeshProUGUI _clearDetailsText;
        private TextMeshProUGUI _nextTowerBtnText;
        private long _lastClearBonus;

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
            BuildUiHierarchy();
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (g.State == GameState.Playing)
            {
                UpdatePlayingHud(g);
            }
            UpdateCoinPopups();
        }

        public void RefreshAll()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (_titleRoot != null) _titleRoot.SetActive(g.State == GameState.Title);
            if (_hudRoot != null) _hudRoot.SetActive(g.State == GameState.Playing);
            if (_shopRoot != null) _shopRoot.SetActive(g.State == GameState.ShopPaused);
            if (_clearRoot != null) _clearRoot.SetActive(g.State == GameState.TowerCleared);

            if (g.State == GameState.Playing)
                UpdatePlayingHud(g);
            else if (g.State == GameState.ShopPaused)
                UpdateShopUi(g);
            else if (g.State == GameState.TowerCleared)
                UpdateClearBanner(g);
        }

        public void PushFloatingCoin(long amount)
        {
            if (_popupAnchor == null) return;

            // Keep max 5 floating lines cleanly stacked
            if (_coinPopups.Count >= 5)
            {
                var oldest = _coinPopups[0];
                _coinPopups.RemoveAt(0);
                _coinPopupTimers.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            var go = new GameObject("CoinPopup");
            go.transform.SetParent(_popupAnchor, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(220f, 30f);
            rt.anchoredPosition = new Vector2(Random.Range(0f, 22f), -_coinPopups.Count * 24f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = "+$" + GameLoop.FormatCoins(amount);
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Palette.AccentGreen;
            tmp.alignment = TextAlignmentOptions.Left;

            _coinPopups.Add(tmp);
            _coinPopupTimers.Add(0.95f);
        }

        private void UpdateCoinPopups()
        {
            for (int i = _coinPopups.Count - 1; i >= 0; i--)
            {
                _coinPopupTimers[i] -= Time.deltaTime;
                var tmp = _coinPopups[i];
                if (tmp == null || _coinPopupTimers[i] <= 0f)
                {
                    if (tmp != null) Destroy(tmp.gameObject);
                    _coinPopups.RemoveAt(i);
                    _coinPopupTimers.RemoveAt(i);
                    continue;
                }

                var rt = tmp.rectTransform;
                rt.anchoredPosition += Vector2.up * (36f * Time.deltaTime);
                Color c = tmp.color;
                c.a = Mathf.Clamp01(_coinPopupTimers[i] / 0.55f);
                tmp.color = c;
            }
        }

        public void ShowTowerClearBanner(long bonusCoins)
        {
            _lastClearBonus = bonusCoins;
            RefreshAll();
        }

        private void UpdatePlayingHud(GameLoop g)
        {
            var p = g.Profile;
            _coinsText.text = "$ " + GameLoop.FormatCoins(p.Coins);
            _statsLineText.text = $"Công cụ: {g.GetToolName(p.ToolTier)}  |  Nam châm: {g.GetMagnetRadius():0.#}m  |  Giá: x{g.GetValueMultiplier()}  |  Drone: {p.DroneCount}/{GameLoop.MaxDroneCount}";

            if (g.MegaTower != null)
            {
                int cleared = g.MegaTower.ClearedStrands;
                int total = Mathf.Max(1, g.MegaTower.TotalStrands);
                float ratio = Mathf.Clamp01((float)cleared / total);
                int pct = Mathf.RoundToInt(ratio * 100f);

                string multBadge = p.TowerRank > 1 ? $"  (x{g.GetTowerMultiplier():0.#} TIỀN)" : "";
                _towerTitleText.text = $"THÁP DÂY RỐI CẤP {p.TowerRank}{multBadge}";
                _towerProgressText.text = $"ĐÃ GỠ: {cleared} / {total} SỢI  ({pct}%)";
                _towerBarFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            }

            // Pulse Upgrade badge green when player can afford at least one upgrade
            bool canBuyAny = CanAffordAny(g);
            if (_shopBadgeBg != null)
            {
                float pulse = canBuyAny ? (0.85f + Mathf.Sin(Time.time * 6f) * 0.15f) : 1f;
                Color targetBg = canBuyAny ? Palette.AccentGreen * pulse : Palette.UiPanelHeader;
                targetBg.a = 0.94f;
                _shopBadgeBg.color = targetBg;
                _shopBadgeText.color = canBuyAny ? Palette.UiPanelBg : Palette.UiTextMain;
                _shopBadgeText.text = canBuyAny ? "CÓ NÂNG CẤP MỚI! [B]" : "CỬA HÀNG NÂNG CẤP [B]";
            }

            // Crosshair & aim prompt
            var player = g.Player;
            if (player != null)
            {
                bool aiming = player.IsAimingAtWire;
                if (_crosshairDot != null)
                {
                    _crosshairDot.color = aiming ? Palette.AccentCyan : new Color(1f, 1f, 1f, 0.72f);
                    _crosshairDot.rectTransform.localScale = Vector3.one * (aiming ? 1.45f : 1f);
                }

                if (player.CarriedLadder != null)
                    _aimPromptText.text = "[E] Đặt Thang xuống trước mặt";
                else if (player.IsClimbing)
                    _aimPromptText.text = "Đang leo thang  |  [Space] Nhảy ra";
                else if (player.NearbyLadder != null && !aiming)
                    _aimPromptText.text = "[W] Leo Thang  |  [E] Nhặt Thang";
                else if (aiming)
                    _aimPromptText.text = $"[Giữ Chuột Trái] GỠ & HÚT DÂY  (Bán kính {player.CurrentRipRadius:0.0}m)";
                else
                    _aimPromptText.text = "Hướng vào Tháp Dây Rối để gỡ";
            }
        }

        private bool CanAffordAny(GameLoop g)
        {
            var p = g.Profile;
            if (p.ToolTier < GameLoop.MaxToolTier && p.Coins >= g.GetToolCost(p.ToolTier + 1)) return true;
            if (p.MagnetLevel < GameLoop.MaxMagnetLevel && p.Coins >= g.GetMagnetCost(p.MagnetLevel + 1)) return true;
            if (p.ValueLevel < GameLoop.MaxValueLevel && p.Coins >= g.GetValueCost(p.ValueLevel + 1)) return true;
            if (p.DroneCount < GameLoop.MaxDroneCount && p.Coins >= g.GetDroneCost(p.DroneCount + 1)) return true;
            return false;
        }

        private void UpdateShopUi(GameLoop g)
        {
            var p = g.Profile;
            _shopCoinsHeader.text = $"TIỀN HIỆN CÓ:  $ {GameLoop.FormatCoins(p.Coins)}   |   ĐÃ GỠ: {p.TotalWiresCleared:N0} SỢI";

            // 1. Tool Tier
            bool toolMax = p.ToolTier >= GameLoop.MaxToolTier;
            long toolCost = toolMax ? 0 : g.GetToolCost(p.ToolTier + 1);
            string toolDesc = toolMax
                ? $"Hiện tại: {g.GetToolName(p.ToolTier)} (Bán kính {g.GetToolRadius(p.ToolTier):0.0}m) — ĐÃ TỐI ĐA!"
                : $"{g.GetToolName(p.ToolTier)} ({g.GetToolRadius(p.ToolTier):0.0}m)  ->  {g.GetToolName(p.ToolTier + 1)} ({g.GetToolRadius(p.ToolTier + 1):0.0}m)";
            SetCardState(_toolCard, $"[1] CÔNG CỤ GỠ DÂY (Cấp {p.ToolTier}/{GameLoop.MaxToolTier})", toolDesc, toolMax, toolCost, p.Coins >= toolCost);

            // 2. Magnet
            bool magMax = p.MagnetLevel >= GameLoop.MaxMagnetLevel;
            long magCost = magMax ? 0 : g.GetMagnetCost(p.MagnetLevel + 1);
            string magDesc = magMax
                ? $"Phạm vi hút: {g.GetMagnetRadius():0.#}m — ĐÃ TỐI ĐA!"
                : $"Tầm hút cuộn dây: {g.GetMagnetRadius():0.#}m  ->  {g.GetMagnetRadiusForLevel(p.MagnetLevel + 1):0.#}m";
            SetCardState(_magnetCard, $"[2] NAM CHÂM HÚT DÂY (Cấp {p.MagnetLevel}/{GameLoop.MaxMagnetLevel})", magDesc, magMax, magCost, p.Coins >= magCost);

            // 3. Value Multiplier
            bool valMax = p.ValueLevel >= GameLoop.MaxValueLevel;
            long valCost = valMax ? 0 : g.GetValueCost(p.ValueLevel + 1);
            string valDesc = valMax
                ? $"Giá trị cuộn dây: x{g.GetValueMultiplier()} — ĐÃ TỐI ĐA!"
                : $"Tiền mỗi cuộn dây: x{g.GetValueMultiplier()}  ->  x{g.GetValueMultForLevel(p.ValueLevel + 1)}";
            SetCardState(_valueCard, $"[3] TĂNG GIÁ TRỊ DÂY (Cấp {p.ValueLevel}/{GameLoop.MaxValueLevel})", valDesc, valMax, valCost, p.Coins >= valCost);

            // 4. Drones
            bool droneMax = p.DroneCount >= GameLoop.MaxDroneCount;
            long droneCost = droneMax ? 0 : g.GetDroneCost(p.DroneCount + 1);
            string droneDesc = droneMax
                ? $"Đội bay: {p.DroneCount}/{GameLoop.MaxDroneCount} Drone tự động — ĐÃ TỐI ĐA!"
                : $"Thêm Drone tự động bắn tia Laser quanh tháp ({p.DroneCount}/{GameLoop.MaxDroneCount}  ->  {p.DroneCount + 1}/{GameLoop.MaxDroneCount})";
            SetCardState(_droneCard, $"[4] DRONE TỰ ĐỘNG (Đang có {p.DroneCount}/{GameLoop.MaxDroneCount})", droneDesc, droneMax, droneCost, p.Coins >= droneCost);

            if (SynthAudio.Instance != null)
            {
                if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(SynthAudio.Instance.MusicVolume);
                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(SynthAudio.Instance.SFXVolume);
            }
        }

        private void SetCardState(UpgradeCardRefs card, string title, string desc, bool isMax, long cost, bool affordable)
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

        private void UpdateClearBanner(GameLoop g)
        {
            var p = g.Profile;
            _clearTitleText.text = $"ĐÃ DỌN SẠCH THÁP CẤP {p.TowerRank}!";
            float nextMult = Mathf.Pow(2.5f, p.TowerRank);
            _clearDetailsText.text =
                $"Thưởng hoàn thành tháp: +$ {GameLoop.FormatCoins(_lastClearBonus)}\n" +
                $"Đèn đường Wiretown đã bừng sáng!  Tổng dây đã gỡ: {p.TotalWiresCleared:N0}\n" +
                $"Triệu hồi Tháp Cấp {p.TowerRank + 1} để nhận hệ số giá trị x{nextMult:0.#}!";
            _nextTowerBtnText.text = $"TRIỆU HỒI THÁP CẤP {p.TowerRank + 1} (x{nextMult:0.#} TIỀN) [R]";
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

            // Clear any stale children when rebuilding
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            BuildHudLayer();
            BuildTitleLayer();
            BuildShopLayer();
            BuildClearLayer();
        }

        private void BuildHudLayer()
        {
            _hudRoot = CreateFullRect("HUD_Layer", transform);

            // Top-Left Coins Card
            var coinsCard = CreatePanel("CoinsCard", _hudRoot.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(416f, 82f),
                new Color(0.09f, 0.13f, 0.20f, 0.88f));
            coinsCard.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            _coinsText = CreateText("CoinsValue", coinsCard.transform, "$ 0", 34f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Left, new Vector2(14f, -6f), new Vector2(388f, 40f), new Vector2(0f, 1f));
            _statsLineText = CreateText("StatsLine", coinsCard.transform, "Công cụ: Tay không", 13.5f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(14f, -48f), new Vector2(390f, 26f), new Vector2(0f, 1f));

            // Floating Coin Popup Anchor below CoinsCard
            var popGo = new GameObject("CoinPopupAnchor");
            popGo.transform.SetParent(_hudRoot.transform, false);
            var popRt = popGo.AddComponent<RectTransform>();
            popRt.anchorMin = new Vector2(0f, 1f);
            popRt.anchorMax = new Vector2(0f, 1f);
            popRt.pivot = new Vector2(0f, 1f);
            popRt.anchoredPosition = new Vector2(24f, -104f);
            _popupAnchor = popGo.transform;

            // Top-Center Tower Progress Bar (3-second hook!)
            var towerCard = CreatePanel("TowerCard", _hudRoot.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(20f, -16f), new Vector2(420f, 74f),
                new Color(0.09f, 0.13f, 0.20f, 0.88f));
            towerCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            _towerTitleText = CreateText("TowerTitle", towerCard.transform, "THÁP DÂY RỐI CẤP 1", 17f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -6f), new Vector2(400f, 24f), new Vector2(0.5f, 1f));

            var barBg = CreatePanel("BarBg", towerCard.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(396f, 28f),
                Palette.UiPanelBorder);
            barBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var barFillGo = new GameObject("BarFill");
            barFillGo.transform.SetParent(barBg.transform, false);
            var fillRt = barFillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            _towerBarFill = barFillGo.AddComponent<Image>();
            _towerBarFill.color = Palette.AccentCyan;

            _towerProgressText = CreateText("TowerProgress", barBg.transform, "ĐÃ GỠ: 0 / 160 SỢI (0%)", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(390f, 26f), new Vector2(0.5f, 0.5f));

            // Top-Right Upgrade Shop Button Badge
            var shopBtn = CreateButton("ShopBtn", _hudRoot.transform, "CỬA HÀNG NÂNG CẤP [B]",
                new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(250f, 52f),
                Palette.UiPanelHeader, Palette.UiTextMain, 17f, () => GameLoop.Instance?.ToggleShopPause());
            shopBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            _shopBadgeBg = shopBtn.GetComponent<Image>();
            _shopBadgeText = shopBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Center Crosshair
            var crossGo = new GameObject("Crosshair");
            crossGo.transform.SetParent(_hudRoot.transform, false);
            var crossRt = crossGo.AddComponent<RectTransform>();
            crossRt.anchorMin = new Vector2(0.5f, 0.5f);
            crossRt.anchorMax = new Vector2(0.5f, 0.5f);
            crossRt.sizeDelta = new Vector2(12f, 12f);
            _crosshairDot = crossGo.AddComponent<Image>();
            _crosshairDot.color = new Color(1f, 1f, 1f, 0.8f);

            _aimPromptText = CreateText("AimPrompt", _hudRoot.transform, "", 17f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(560f, 30f), new Vector2(0.5f, 0.5f));

            // Bottom Control Bar
            var bottomBar = CreatePanel("BottomBar", _hudRoot.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(920f, 34f),
                new Color(0.08f, 0.11f, 0.18f, 0.82f));
            bottomBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _bottomControlsText = CreateText("ControlsHint", bottomBar.transform,
                "WASD: Di chuyển   |   Space: Nhảy   |   Giữ Chuột Trái: Phá & Hút dây hàng loạt   |   E: Nhặt / Đặt Thang   |   B / Tab: Cửa hàng Nâng cấp",
                14f, FontStyles.Normal, Palette.UiTextMuted, TextAlignmentOptions.Center, Vector2.zero, new Vector2(900f, 30f), new Vector2(0.5f, 0.5f));
        }

        private void BuildTitleLayer()
        {
            _titleRoot = CreateFullRect("Title_Layer", transform);

            // Offset low-left card so the towering tangled Wiretown Spire shines center-right in background
            var card = CreatePanel("TitleCard", _titleRoot.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, -18f), new Vector2(470f, 340f),
                new Color(0.09f, 0.13f, 0.21f, 0.93f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

            CreateText("Tagline", card.transform, "3D FIRST-PERSON INCREMENTAL", 14f, FontStyles.Bold, Palette.AccentCyan,
                TextAlignmentOptions.Left, new Vector2(28f, -24f), new Vector2(410f, 22f), new Vector2(0f, 1f));
            CreateText("GameTitle", card.transform, "TANGLE\nUNTANGLER", 44f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Left, new Vector2(28f, -48f), new Vector2(410f, 102f), new Vector2(0f, 1f));
            CreateText("Desc", card.transform,
                "Gỡ sạch Tháp Dây Rối khổng lồ bằng thao tác đã tay!\nHút cuộn dây kiếm tiền, mở khóa từ Tay Không lên Máy Hút Lốc Xoáy, Súng Laser, Đại Bác Plasma và đàn Drone tự động!",
                16f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(28f, -162f), new Vector2(416f, 84f), new Vector2(0f, 1f));

            var playBtn = CreateButton("PlayBtn", card.transform, "BẮT ĐẦU GỠ DÂY",
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(410f, 56f),
                Palette.AccentGreen, Palette.UiPanelBg, 22f, () => GameLoop.Instance?.StartGame());
            playBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        }

        private void BuildShopLayer()
        {
            _shopRoot = CreateFullRect("Shop_Layer", transform);
            var backdrop = _shopRoot.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.07f, 0.12f, 0.72f);

            var panel = CreatePanel("ShopPanel", _shopRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 560f),
                Palette.UiPanelBg);

            CreateText("ShopTitle", panel.transform, "CỬA HÀNG NÂNG CẤP CÔNG NGHỆ GỠ DÂY", 24f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -20f), new Vector2(760f, 34f), new Vector2(0.5f, 1f));

            _shopCoinsHeader = CreateText("ShopCoins", panel.transform, "TIỀN HIỆN CÓ: $ 0", 19f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -58f), new Vector2(760f, 28f), new Vector2(0.5f, 1f));

            _toolCard = CreateUpgradeCard(panel.transform, "CardTool", -102f, () => GameLoop.Instance?.TryUpgradeToolTier());
            _magnetCard = CreateUpgradeCard(panel.transform, "CardMagnet", -184f, () => GameLoop.Instance?.TryUpgradeMagnet());
            _valueCard = CreateUpgradeCard(panel.transform, "CardValue", -266f, () => GameLoop.Instance?.TryUpgradeValue());
            _droneCard = CreateUpgradeCard(panel.transform, "CardDrone", -348f, () => GameLoop.Instance?.TryBuyDrone());

            // Audio Sliders Row
            CreateText("MusicLbl", panel.transform, "Nhạc nền:", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(36f, -440f), new Vector2(100f, 26f), new Vector2(0f, 1f));
            _musicSlider = CreateSlider("MusicSlider", panel.transform, new Vector2(130f, -440f), 190f,
                v => SynthAudio.Instance?.SetMusicVolume(v));

            CreateText("SfxLbl", panel.transform, "Hiệu ứng:", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(360f, -440f), new Vector2(100f, 26f), new Vector2(0f, 1f));
            _sfxSlider = CreateSlider("SfxSlider", panel.transform, new Vector2(455f, -440f), 190f,
                v => SynthAudio.Instance?.SetSFXVolume(v));

            // Bottom Action Buttons
            var resumeBtn = CreateButton("ResumeBtn", panel.transform, "TIẾP TỤC GỠ DÂY [B]",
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
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset), new Vector2(756f, 72f),
                Palette.UiPanelHeader);
            cardGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = cardGo.GetComponent<Image>();
            btn.onClick.AddListener(onClick);

            var title = CreateText("Title", cardGo.transform, "Title", 18f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(18f, -10f), new Vector2(540f, 24f), new Vector2(0f, 1f));
            var desc = CreateText("Desc", cardGo.transform, "Desc", 15f, FontStyles.Normal, Palette.UiTextMuted,
                TextAlignmentOptions.Left, new Vector2(18f, -38f), new Vector2(550f, 24f), new Vector2(0f, 1f));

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

        private void BuildClearLayer()
        {
            _clearRoot = CreateFullRect("Clear_Layer", transform);
            var bg = _clearRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.09f, 0.14f, 0.65f);

            var card = CreatePanel("ClearCard", _clearRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 320f),
                Palette.UiPanelBg);

            _clearTitleText = CreateText("ClearTitle", card.transform, "ĐÃ DỌN SẠCH THÁP!", 30f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(600f, 40f), new Vector2(0.5f, 1f));
            _clearDetailsText = CreateText("ClearDetails", card.transform, "", 18f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Center, new Vector2(0f, -86f), new Vector2(590f, 110f), new Vector2(0.5f, 1f));

            var nextBtn = CreateButton("NextTowerBtn", card.transform, "TRIỆU HỒI THÁP MỚI [R]",
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(520f, 60f),
                Palette.AccentAmber, Palette.UiPanelBg, 21f, () => GameLoop.Instance?.SummonNextTower());
            nextBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _nextTowerBtnText = nextBtn.GetComponentInChildren<TextMeshProUGUI>();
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
                TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(16f, 8f), new Vector2(0.5f, 0.5f));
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

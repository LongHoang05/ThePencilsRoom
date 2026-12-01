using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TangleUntangler
{
    /// <summary>
    /// 3-second hook HUD for Flatten Everest:
    /// - Giant summit altitude tracker (8,848m -> 0m) &amp; % flattened bar
    /// - Floating $ coins &amp; 6-tier tool switcher (allowing Plastic Spoon challenge runs!)
    /// - Sleek 1-click Shop &amp; Prestige victory celebration banner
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
        private TextMeshProUGUI _mountainTitleText;
        private TextMeshProUGUI _mountainProgressText;
        private Image _mountainBarFill;
        private Image _crosshairDot;
        private TextMeshProUGUI _aimPromptText;
        private Image _shopBadgeBg;
        private TextMeshProUGUI _shopBadgeText;

        // Floating Coin Feed
        private readonly List<TextMeshProUGUI> _coinPopups = new List<TextMeshProUGUI>();
        private readonly List<float> _coinPopupTimers = new List<float>();
        private Transform _popupAnchor;

        // Shop Elements
        private TextMeshProUGUI _shopCoinsHeader;
        private TextMeshProUGUI _equippedLabelText;
        private GameObject _equipSwitchRow;
        private UpgradeCardRefs _toolCard;
        private UpgradeCardRefs _magnetCard;
        private UpgradeCardRefs _valueCard;
        private UpgradeCardRefs _droneCard;
        private Slider _musicSlider;
        private Slider _sfxSlider;

        // Clear Banner
        private TextMeshProUGUI _clearTitleText;
        private TextMeshProUGUI _clearDetailsText;
        private TextMeshProUGUI _nextMountainBtnText;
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
                UpdatePlayingHud(g);

            UpdateCoinPopups();
        }

        public void RefreshAll()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (_titleRoot != null) _titleRoot.SetActive(g.State == GameState.Title);
            if (_hudRoot != null) _hudRoot.SetActive(g.State == GameState.Playing);
            if (_shopRoot != null) _shopRoot.SetActive(g.State == GameState.ShopPaused);
            if (_clearRoot != null) _clearRoot.SetActive(g.State == GameState.MountainCleared);

            if (g.State == GameState.Playing)
                UpdatePlayingHud(g);
            else if (g.State == GameState.ShopPaused)
                UpdateShopUi(g);
            else if (g.State == GameState.MountainCleared)
                UpdateClearBanner(g);
        }

        public void PushFloatingCoin(long amount)
        {
            if (_popupAnchor == null) return;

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

        public void ShowMountainClearBanner(long bonusCoins)
        {
            _lastClearBonus = bonusCoins;
            RefreshAll();
        }

        private void UpdatePlayingHud(GameLoop g)
        {
            var p = g.Profile;
            _coinsText.text = "$ " + GameLoop.FormatCoins(p.Coins);
            _statsLineText.text = $"Đang cầm: {g.GetToolName(p.EquippedToolTier)}  |  Nam châm: {g.GetMagnetRadius():0.#}m  |  Giá: x{g.GetValueMultiplier()}  |  Drone: {p.DroneCount}/{GameLoop.MaxDroneCount}";

            if (g.Everest != null)
            {
                float pct = g.Everest.ClearedPercent;
                int peakM = Mathf.RoundToInt(g.Everest.CurrentPeakMeters);
                string multBadge = p.MountainRank > 1 ? $"  (x{g.GetMountainMultiplier():0.#} TIỀN)" : "";
                string peakName = p.MountainRank == 1 ? "ĐỈNH EVEREST" : $"SIÊU ĐỈNH K{p.MountainRank}";
                _mountainTitleText.text = $"{peakName}{multBadge}   —   ĐỘ CAO: {peakM:N0} m";
                _mountainProgressText.text = $"ĐÃ SAN PHẲNG: {pct:0.0}%";
                _mountainBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(pct / 100f), 1f);
            }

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

            var player = g.Player;
            if (player != null)
            {
                bool aiming = player.IsAimingAtMountain;
                if (_crosshairDot != null)
                {
                    _crosshairDot.color = aiming ? Palette.AccentCyan : new Color(1f, 1f, 1f, 0.78f);
                    _crosshairDot.rectTransform.localScale = Vector3.one * (aiming ? 1.45f : 1f);
                }

                if (player.CarriedLadder != null)
                    _aimPromptText.text = "[E] Đặt Thang xuống trước mặt";
                else if (player.IsClimbing)
                    _aimPromptText.text = "Đang leo thang  |  [Space] Nhảy ra";
                else if (player.NearbyLadder != null && !aiming)
                    _aimPromptText.text = "[W] Leo Thang  |  [E] Nhặt Thang";
                else if (aiming)
                    _aimPromptText.text = $"[Giữ Chuột Trái] {g.GetToolName(p.EquippedToolTier).ToUpper()}  (Bán kính {player.CurrentDigRadius:0.0}m)";
                else
                    _aimPromptText.text = "Hướng vào sườn núi Everest để san phẳng";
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
            _shopCoinsHeader.text = $"TIỀN HIỆN CÓ:  $ {GameLoop.FormatCoins(p.Coins)}   |   KHỐI ĐẤT ĐÁ ĐÃ ĐÀO: {p.TotalChunksCleared:N0}";

            // 1. Tool Tier
            bool toolMax = p.ToolTier >= GameLoop.MaxToolTier;
            long toolCost = toolMax ? 0 : g.GetToolCost(p.ToolTier + 1);
            string toolDesc = toolMax
                ? $"Đã mở khóa tối đa: {g.GetToolName(p.ToolTier)} (Bán kính {g.GetToolRadius(p.ToolTier):0.0}m)!"
                : $"{g.GetToolName(p.ToolTier)} ({g.GetToolRadius(p.ToolTier):0.0}m)  ->  {g.GetToolName(p.ToolTier + 1)} ({g.GetToolRadius(p.ToolTier + 1):0.0}m)";
            SetCardState(_toolCard, $"[1] CÔNG CỤ PHÁ NÚI (Đã mở Cấp {p.ToolTier}/{GameLoop.MaxToolTier})", toolDesc, toolMax, toolCost, p.Coins >= toolCost);

            if (_equipSwitchRow != null)
                _equipSwitchRow.SetActive(p.ToolTier > 1);
            if (_equippedLabelText != null)
                _equippedLabelText.text = $"Đang cầm: {g.GetToolName(p.EquippedToolTier)} ({p.EquippedToolTier}/{p.ToolTier})  [Q]";

            // 2. Magnet
            bool magMax = p.MagnetLevel >= GameLoop.MaxMagnetLevel;
            long magCost = magMax ? 0 : g.GetMagnetCost(p.MagnetLevel + 1);
            string magDesc = magMax
                ? $"Phạm vi hút: {g.GetMagnetRadius():0.#}m — ĐÃ TỐI ĐA!"
                : $"Tầm hút tuyết & quặng: {g.GetMagnetRadius():0.#}m  ->  {g.GetMagnetRadiusForLevel(p.MagnetLevel + 1):0.#}m";
            SetCardState(_magnetCard, $"[2] NAM CHÂM HÚT ĐÁ/TUYẾT (Cấp {p.MagnetLevel}/{GameLoop.MaxMagnetLevel})", magDesc, magMax, magCost, p.Coins >= magCost);

            // 3. Value Multiplier
            bool valMax = p.ValueLevel >= GameLoop.MaxValueLevel;
            long valCost = valMax ? 0 : g.GetValueCost(p.ValueLevel + 1);
            string valDesc = valMax
                ? $"Giá trị khoáng sản: x{g.GetValueMultiplier()} — ĐÃ TỐI ĐA!"
                : $"Tiền mỗi mảnh tuyết/vàng: x{g.GetValueMultiplier()}  ->  x{g.GetValueMultForLevel(p.ValueLevel + 1)}";
            SetCardState(_valueCard, $"[3] TĂNG GIÁ TRỊ KHOÁNG SẢN (Cấp {p.ValueLevel}/{GameLoop.MaxValueLevel})", valDesc, valMax, valCost, p.Coins >= valCost);

            // 4. Drones
            bool droneMax = p.DroneCount >= GameLoop.MaxDroneCount;
            long droneCost = droneMax ? 0 : g.GetDroneCost(p.DroneCount + 1);
            string droneDesc = droneMax
                ? $"Đội bay: {p.DroneCount}/{GameLoop.MaxDroneCount} Drone khoan tự động — ĐÃ TỐI ĐA!"
                : $"Thêm Drone tự động bắn Laser vào đỉnh núi ({p.DroneCount}/{GameLoop.MaxDroneCount}  ->  {p.DroneCount + 1}/{GameLoop.MaxDroneCount})";
            SetCardState(_droneCard, $"[4] DRONE KHOAN TỰ ĐỘNG (Đang có {p.DroneCount}/{GameLoop.MaxDroneCount})", droneDesc, droneMax, droneCost, p.Coins >= droneCost);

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
            string name = p.MountainRank == 1 ? "ĐỈNH EVEREST" : $"SIÊU ĐỈNH K{p.MountainRank}";
            _clearTitleText.text = $"ĐÃ SAN PHẲNG {name} THÀNH ĐỒNG BẰNG!";
            float nextMult = Mathf.Pow(3.0f, p.MountainRank);
            _clearDetailsText.text =
                $"Thưởng san phẳng 100% độ cao (8.848m -> 0m): +$ {GameLoop.FormatCoins(_lastClearBonus)}\n" +
                $"Chân trời Himalaya đã mở toang thành đồng bằng xanh mướt!\n" +
                $"Triệu hồi Ngọn Núi Cấp {p.MountainRank + 1} để nhận hệ số giá trị x{nextMult:0.#}!";
            _nextMountainBtnText.text = $"TRIỆU HỒI NGỌN NÚI CẤP {p.MountainRank + 1} (x{nextMult:0.#} TIỀN) [R]";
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
            BuildClearLayer();
        }

        private void BuildHudLayer()
        {
            _hudRoot = CreateFullRect("HUD_Layer", transform);

            // Top-Left Coins Card
            var coinsCard = CreatePanel("CoinsCard", _hudRoot.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(408f, 82f),
                new Color(0.09f, 0.13f, 0.20f, 0.88f));
            coinsCard.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            _coinsText = CreateText("CoinsValue", coinsCard.transform, "$ 0", 34f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Left, new Vector2(14f, -6f), new Vector2(380f, 40f), new Vector2(0f, 1f));
            _statsLineText = CreateText("StatsLine", coinsCard.transform, "Đang cầm: Thìa Nhựa", 13f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(14f, -48f), new Vector2(382f, 26f), new Vector2(0f, 1f));

            var popGo = new GameObject("CoinPopupAnchor");
            popGo.transform.SetParent(_hudRoot.transform, false);
            var popRt = popGo.AddComponent<RectTransform>();
            popRt.anchorMin = new Vector2(0f, 1f);
            popRt.anchorMax = new Vector2(0f, 1f);
            popRt.pivot = new Vector2(0f, 1f);
            popRt.anchoredPosition = new Vector2(22f, -104f);
            _popupAnchor = popGo.transform;

            // Top-Center Mountain Altitude & Progress Bar
            var towerCard = CreatePanel("MountainCard", _hudRoot.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(18f, -16f), new Vector2(436f, 76f),
                new Color(0.09f, 0.13f, 0.20f, 0.88f));
            towerCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            _mountainTitleText = CreateText("MountainTitle", towerCard.transform, "ĐỈNH EVEREST   —   ĐỘ CAO: 8.848 m", 17f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -6f), new Vector2(416f, 24f), new Vector2(0.5f, 1f));

            var barBg = CreatePanel("BarBg", towerCard.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -35f), new Vector2(404f, 28f),
                Palette.UiPanelBorder);
            barBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var barFillGo = new GameObject("BarFill");
            barFillGo.transform.SetParent(barBg.transform, false);
            var fillRt = barFillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            _mountainBarFill = barFillGo.AddComponent<Image>();
            _mountainBarFill.color = Palette.AccentCyan;

            _mountainProgressText = CreateText("MountainProgress", barBg.transform, "ĐÃ SAN PHẲNG: 0,0%", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(396f, 26f), new Vector2(0.5f, 0.5f));

            // Top-Right Upgrade Shop Button
            var shopBtn = CreateButton("ShopBtn", _hudRoot.transform, "CỬA HÀNG NÂNG CẤP [B]",
                new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(246f, 52f),
                Palette.UiPanelHeader, Palette.UiTextMain, 16.5f, () => GameLoop.Instance?.ToggleShopPause());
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

            var promptPill = CreatePanel("AimPromptBg", _hudRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(540f, 32f),
                new Color(0.08f, 0.11f, 0.18f, 0.76f));
            _aimPromptText = CreateText("AimPrompt", promptPill.transform, "", 16f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(526f, 28f), new Vector2(0.5f, 0.5f));

            // Bottom Bar
            var bottomBar = CreatePanel("BottomBar", _hudRoot.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(960f, 34f),
                new Color(0.08f, 0.11f, 0.18f, 0.84f));
            bottomBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            CreateText("ControlsHint", bottomBar.transform,
                "WASD: Di chuyển   |   Space: Nhảy   |   Giữ Chuột Trái: Đào & San núi   |   Q: Đổi công cụ đã mở   |   E: Thang   |   B: Cửa hàng",
                14f, FontStyles.Normal, Palette.UiTextMuted, TextAlignmentOptions.Center, Vector2.zero, new Vector2(940f, 30f), new Vector2(0.5f, 0.5f));
        }

        private void BuildTitleLayer()
        {
            _titleRoot = CreateFullRect("Title_Layer", transform);

            var card = CreatePanel("TitleCard", _titleRoot.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, -12f), new Vector2(476f, 348f),
                new Color(0.09f, 0.13f, 0.21f, 0.92f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

            CreateText("Tagline", card.transform, "3D FIRST-PERSON INCREMENTAL", 14f, FontStyles.Bold, Palette.AccentCyan,
                TextAlignmentOptions.Left, new Vector2(28f, -24f), new Vector2(420f, 22f), new Vector2(0f, 1f));
            CreateText("GameTitle", card.transform, "SAN PHẲNG\nĐỈNH EVEREST", 40f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Left, new Vector2(28f, -48f), new Vector2(420f, 102f), new Vector2(0f, 1f));
            CreateText("Desc", card.transform,
                "Bắt đầu chỉ với một chiếc Thìa Nhựa giữa dãy Himalaya!\nXúc từng muỗng tuyết để nâng cấp lên Xẻng, Máy Khoan, Thuốc Nổ TNT, Xe Ủi Khổng Lồ và Tia Laser Vệ Tinh san ngọn núi 8.848m thành đồng bằng!",
                15.5f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(28f, -158f), new Vector2(420f, 92f), new Vector2(0f, 1f));

            var playBtn = CreateButton("PlayBtn", card.transform, "BẮT ĐẦU SAN NÚI",
                new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(416f, 56f),
                Palette.AccentGreen, Palette.UiPanelBg, 22f, () => GameLoop.Instance?.StartGame());
            playBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        }

        private void BuildShopLayer()
        {
            _shopRoot = CreateFullRect("Shop_Layer", transform);
            var backdrop = _shopRoot.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.07f, 0.12f, 0.72f);

            var panel = CreatePanel("ShopPanel", _shopRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(830f, 600f),
                Palette.UiPanelBg);

            CreateText("ShopTitle", panel.transform, "CỬA HÀNG CÔNG CỤ SAN PHẲNG EVEREST", 24f, FontStyles.Bold, Palette.AccentAmber,
                TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(780f, 34f), new Vector2(0.5f, 1f));

            _shopCoinsHeader = CreateText("ShopCoins", panel.transform, "TIỀN HIỆN CÓ: $ 0", 18.5f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -54f), new Vector2(780f, 28f), new Vector2(0.5f, 1f));

            _toolCard = CreateUpgradeCard(panel.transform, "CardTool", -94f, () => GameLoop.Instance?.TryUpgradeToolTier());

            // Tool Switcher Row right below CardTool (lets player re-equip Plastic Spoon for meme challenges!)
            _equipSwitchRow = CreatePanel("EquipSwitchRow", panel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(756f, 36f),
                new Color(0.10f, 0.15f, 0.24f, 0.95f));
            _equipSwitchRow.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            CreateButton("PrevToolBtn", _equipSwitchRow.transform, "< Đổi Thấp Hơn",
                new Vector2(0f, 0.5f), new Vector2(86f, 0f), new Vector2(156f, 28f),
                Palette.UiPanelBorder, Palette.UiTextMain, 13.5f, () => GameLoop.Instance?.CycleEquippedTool(-1));

            _equippedLabelText = CreateText("EquippedLbl", _equipSwitchRow.transform, "Đang cầm: Thìa Nhựa", 14.5f, FontStyles.Bold, Palette.AccentCyan,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(400f, 28f), new Vector2(0.5f, 0.5f));

            CreateButton("NextToolBtn", _equipSwitchRow.transform, "Đổi Cao Hơn >",
                new Vector2(1f, 0.5f), new Vector2(-86f, 0f), new Vector2(156f, 28f),
                Palette.UiPanelBorder, Palette.UiTextMain, 13.5f, () => GameLoop.Instance?.CycleEquippedTool(1));

            _magnetCard = CreateUpgradeCard(panel.transform, "CardMagnet", -218f, () => GameLoop.Instance?.TryUpgradeMagnet());
            _valueCard = CreateUpgradeCard(panel.transform, "CardValue", -298f, () => GameLoop.Instance?.TryUpgradeValue());
            _droneCard = CreateUpgradeCard(panel.transform, "CardDrone", -378f, () => GameLoop.Instance?.TryBuyDrone());

            CreateText("MusicLbl", panel.transform, "Nhạc nền:", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(36f, -472f), new Vector2(100f, 26f), new Vector2(0f, 1f));
            _musicSlider = CreateSlider("MusicSlider", panel.transform, new Vector2(132f, -472f), 190f,
                v => SynthAudio.Instance?.SetMusicVolume(v));

            CreateText("SfxLbl", panel.transform, "Hiệu ứng:", 15f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(365f, -472f), new Vector2(100f, 26f), new Vector2(0f, 1f));
            _sfxSlider = CreateSlider("SfxSlider", panel.transform, new Vector2(460f, -472f), 190f,
                v => SynthAudio.Instance?.SetSFXVolume(v));

            var resumeBtn = CreateButton("ResumeBtn", panel.transform, "TIẾP TỤC SAN NÚI [B]",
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
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset), new Vector2(756f, 70f),
                Palette.UiPanelHeader);
            cardGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = cardGo.GetComponent<Image>();
            btn.onClick.AddListener(onClick);

            var title = CreateText("Title", cardGo.transform, "Title", 17.5f, FontStyles.Bold, Palette.UiTextMain,
                TextAlignmentOptions.Left, new Vector2(18f, -9f), new Vector2(540f, 24f), new Vector2(0f, 1f));
            var desc = CreateText("Desc", cardGo.transform, "Desc", 14.5f, FontStyles.Normal, Palette.UiTextMuted,
                TextAlignmentOptions.Left, new Vector2(18f, -36f), new Vector2(550f, 24f), new Vector2(0f, 1f));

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
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(670f, 330f),
                Palette.UiPanelBg);

            _clearTitleText = CreateText("ClearTitle", card.transform, "ĐÃ SAN PHẲNG ĐỈNH EVEREST!", 28f, FontStyles.Bold, Palette.AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(630f, 42f), new Vector2(0.5f, 1f));
            _clearDetailsText = CreateText("ClearDetails", card.transform, "", 17.5f, FontStyles.Normal, Palette.UiTextMain,
                TextAlignmentOptions.Center, new Vector2(0f, -86f), new Vector2(610f, 118f), new Vector2(0.5f, 1f));

            var nextBtn = CreateButton("NextMountainBtn", card.transform, "TRIỆU HỒI NGỌN NÚI MỚI [R]",
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(540f, 60f),
                Palette.AccentAmber, Palette.UiPanelBg, 20f, () => GameLoop.Instance?.SummonNextMountain());
            nextBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _nextMountainBtnText = nextBtn.GetComponentInChildren<TextMeshProUGUI>();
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

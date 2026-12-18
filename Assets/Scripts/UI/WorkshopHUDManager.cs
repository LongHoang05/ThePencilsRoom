using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThePencilRoom.UI
{
    /// <summary>
    /// Quản lý toàn bộ HUD tương tác góc nhìn thứ nhất (FPS) cho xưởng chế tác:
    /// 1. PromptPanel     : Hộp gợi ý phím [E] + tên hành động + đường chỉ thị CalloutLine.
    /// 2. ProgressPanel   : Thanh tiến trình công đoạn (nhãn trái, %/giây phải, thanh fill hổ phách #F59E0B).
    /// 3. SkillCheckPanel : Thanh căn lực / căn nhịp với vùng xanh mục tiêu và kim trượt qua lại.
    /// Thiết kế tách biệt hoàn toàn UI với logic trạm (Singleton + Events), fade mượt bằng CanvasGroup.
    /// </summary>
    public class WorkshopHUDManager : MonoBehaviour
    {
        public static WorkshopHUDManager Instance { get; private set; }

        [Header("1. Interaction Prompt (PromptPanel)")]
        [SerializeField] private CanvasGroup promptCanvasGroup;
        [SerializeField] private RectTransform promptBoxRect;
        [SerializeField] private TextMeshProUGUI keyBadgeText;
        [SerializeField] private TextMeshProUGUI actionLabelText;
        [SerializeField] private GameObject calloutGroup;

        [Header("2. Progress Bar (ProgressPanel)")]
        [SerializeField] private CanvasGroup progressCanvasGroup;
        [SerializeField] private TextMeshProUGUI progressLeftLabel;
        [SerializeField] private TextMeshProUGUI progressRightLabel;
        [SerializeField] private Image progressFillImage;

        [Header("3. Skill Check / Tension Gauge (SkillCheckPanel)")]
        [SerializeField] private CanvasGroup skillCheckCanvasGroup;
        [SerializeField] private Image skillCheckTrackImage;
        [SerializeField] private RectTransform successZoneRect;
        [SerializeField] private Image successZoneImage;
        [SerializeField] private RectTransform needleRect;
        [SerializeField] private Image needleImage;

        [Header("Hiệu ứng chuyển động & Màu sắc")]
        [Tooltip("Tốc độ làm mượt fade in/out của CanvasGroup.")]
        [SerializeField] private float fadeSpeed = 12f;
        [Tooltip("Thời gian nháy màu xanh/đỏ sau khi xác nhận Skill Check (giây).")]
        [SerializeField] private float skillCheckFlashDuration = 0.3f;

        [SerializeField] private Color trackDefaultColor = new Color(0.06f, 0.06f, 0.08f, 0.88f);
        [SerializeField] private Color successZoneDefaultColor = new Color(0.133f, 0.773f, 0.369f, 0.85f); // #22C55E
        [SerializeField] private Color flashSuccessColor = new Color(0.20f, 0.95f, 0.45f, 1f);
        [SerializeField] private Color flashFailColor = new Color(0.94f, 0.27f, 0.27f, 1f);
        [SerializeField] private Color needleDefaultColor = Color.white;

        // Sự kiện (Event-driven) cho các hệ thống khác lắng nghe nếu cần (Audio, Camera Shake, Trạm...)
        public event Action<bool> OnSkillCheckCompleted;
        public event Action<bool> OnPromptVisibilityChanged;

        /// <summary>Đang có một phiên Skill Check chờ người chơi bấm xác nhận hay không.</summary>
        public bool IsSkillCheckActive => _skillCheckRunning;

        /// <summary>Vị trí hiện tại của kim chỉ thị trên thanh Skill Check (0..1).</summary>
        public float CurrentNeedlePosition => _needlePos;

        // Trạng thái mục tiêu fade (0 = ẩn, 1 = hiện)
        private float _promptTargetAlpha;
        private float _progressTargetAlpha;
        private float _skillCheckTargetAlpha;

        // Trạng thái nội bộ của Skill Check
        private bool _skillCheckRunning;
        private float _zoneMin;
        private float _zoneMax;
        private float _needlePos;
        private float _needleSpeed;
        private int _needleDir = 1;
        private Coroutine _skillFlashRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Đồng bộ 1 font chung từ UIManager cho toàn bộ chữ trên HUD
            var sharedFont = UIManager.SharedFont;
            if (sharedFont != null)
            {
                if (keyBadgeText != null) keyBadgeText.font = sharedFont;
                if (actionLabelText != null) actionLabelText.font = sharedFont;
                if (progressLeftLabel != null) progressLeftLabel.font = sharedFont;
                if (progressRightLabel != null) progressRightLabel.font = sharedFont;
            }

            // Khởi tạo ẩn sạch cả 3 cụm UI ngay khung hình đầu tiên
            SetCanvasGroupImmediate(promptCanvasGroup, 0f);
            SetCanvasGroupImmediate(progressCanvasGroup, 0f);
            SetCanvasGroupImmediate(skillCheckCanvasGroup, 0f);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // 1. Làm mượt fade in/out cho cả 3 cụm bằng CanvasGroup (không dùng SetActive giật cục)
            UpdateCanvasFade(promptCanvasGroup, _promptTargetAlpha, dt);
            UpdateCanvasFade(progressCanvasGroup, _progressTargetAlpha, dt);
            UpdateCanvasFade(skillCheckCanvasGroup, _skillCheckTargetAlpha, dt);

            // 2. Di chuyển kim chỉ thị qua lại khi Skill Check đang hoạt động
            if (_skillCheckRunning)
            {
                _needlePos += _needleDir * _needleSpeed * dt;
                if (_needlePos >= 1f)
                {
                    _needlePos = 1f;
                    _needleDir = -1;
                }
                else if (_needlePos <= 0f)
                {
                    _needlePos = 0f;
                    _needleDir = 1;
                }
                ApplyNeedleVisual(_needlePos);
            }
        }

        // =========================================================================
        // API CÔNG KHAI — 1. INTERACTION PROMPT
        // =========================================================================

        /// <summary>
        /// Hiển thị hộp gợi ý tương tác (nút phím + hành động + đường chỉ thị CalloutLine).
        /// </summary>
        public void ShowPrompt(string keyText, string actionText, bool showCallout = true)
        {
            // Nếu UIManager tập trung đang hoạt động, định tuyến qua Kênh 1 để tránh hiện 2 prompt chồng nhau
            if (UIManager.Instance != null)
            {
                SetCanvasGroupImmediate(promptCanvasGroup, 0f);
                _promptTargetAlpha = 0f;
                UIManager.Instance.ShowInteractPrompt(keyText, actionText);
                return;
            }

            if (keyBadgeText != null)
                keyBadgeText.text = string.IsNullOrEmpty(keyText) ? "E" : keyText;

            if (actionLabelText != null)
                actionLabelText.text = actionText ?? string.Empty;

            if (calloutGroup != null && calloutGroup.activeSelf != showCallout)
                calloutGroup.SetActive(showCallout);

            // Ép cập nhật lại LayoutGroup + ContentSizeFitter ngay lập tức để viền ôm khít chữ mới
            if (promptBoxRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(promptBoxRect);

            bool wasHidden = _promptTargetAlpha < 0.5f;
            _promptTargetAlpha = 1f;
            if (wasHidden)
                OnPromptVisibilityChanged?.Invoke(true);
        }

        /// <summary>
        /// Ẩn mượt hộp gợi ý tương tác.
        /// </summary>
        public void HidePrompt()
        {
            if (UIManager.Instance != null)
            {
                _promptTargetAlpha = 0f;
                UIManager.Instance.HideInteractPrompt();
                return;
            }

            bool wasVisible = _promptTargetAlpha > 0.5f;
            _promptTargetAlpha = 0f;
            if (wasVisible)
                OnPromptVisibilityChanged?.Invoke(false);
        }

        // =========================================================================
        // API CÔNG KHAI — 2. PROGRESS BAR
        // =========================================================================

        /// <summary>
        /// Hiện và cập nhật thanh tiến trình công đoạn (normalizedValue trong khoảng 0..1).
        /// Nếu để trống rightText, hệ thống tự hiển thị phần trăm (VD: "75%").
        /// </summary>
        public void UpdateProgress(string label, float normalizedValue, string rightText = "")
        {
            float clamped = Mathf.Clamp01(normalizedValue);

            if (progressLeftLabel != null)
                progressLeftLabel.text = label ?? string.Empty;

            if (progressRightLabel != null)
            {
                progressRightLabel.text = string.IsNullOrEmpty(rightText)
                    ? $"{Mathf.RoundToInt(clamped * 100f)}%"
                    : rightText;
            }

            if (progressFillImage != null)
                progressFillImage.fillAmount = clamped;

            _progressTargetAlpha = 1f;
        }

        /// <summary>
        /// Ẩn mượt thanh tiến trình.
        /// </summary>
        public void HideProgress()
        {
            _progressTargetAlpha = 0f;
        }

        // =========================================================================
        // API CÔNG KHAI — 3. SKILL CHECK / TENSION GAUGE
        // =========================================================================

        /// <summary>
        /// Bắt đầu một lượt căn lực / căn nhịp (Skill Check).
        /// zoneCenter: tâm vùng xanh (0..1), zoneWidth: độ rộng vùng xanh (0.05..0.8),
        /// needleSpeed: tốc độ kim chạy (đơn vị chuẩn hóa/giây, VD: 1.2f).
        /// </summary>
        public void StartSkillCheck(float zoneCenter, float zoneWidth, float needleSpeed)
        {
            if (_skillFlashRoutine != null)
            {
                StopCoroutine(_skillFlashRoutine);
                _skillFlashRoutine = null;
            }

            float halfWidth = Mathf.Clamp(zoneWidth, 0.05f, 0.85f) * 0.5f;
            float clampedCenter = Mathf.Clamp(zoneCenter, halfWidth, 1f - halfWidth);
            _zoneMin = clampedCenter - halfWidth;
            _zoneMax = clampedCenter + halfWidth;

            _needleSpeed = Mathf.Max(0.15f, needleSpeed);
            _needlePos = 0f;
            _needleDir = 1;
            _skillCheckRunning = true;

            // Khôi phục màu mặc định và căn vị trí vùng mục tiêu màu xanh lá
            if (skillCheckTrackImage != null) skillCheckTrackImage.color = trackDefaultColor;
            if (successZoneImage != null) successZoneImage.color = successZoneDefaultColor;
            if (needleImage != null) needleImage.color = needleDefaultColor;

            if (successZoneRect != null)
            {
                successZoneRect.anchorMin = new Vector2(_zoneMin, 0f);
                successZoneRect.anchorMax = new Vector2(_zoneMax, 1f);
                successZoneRect.offsetMin = Vector2.zero;
                successZoneRect.offsetMax = Vector2.zero;
            }

            ApplyNeedleVisual(_needlePos);
            _skillCheckTargetAlpha = 1f;
        }

        /// <summary>
        /// Gọi khi người chơi bấm phím xác nhận (VD: Space hoặc Click trái).
        /// Trả về true nếu kim nằm trong vùng xanh, đồng thời nháy màu xanh/đỏ trong 0.3s rồi ẩn dần.
        /// </summary>
        public bool EvaluateSkillCheck()
        {
            if (!_skillCheckRunning)
                return false;

            _skillCheckRunning = false;
            bool isSuccess = _needlePos >= _zoneMin && _needlePos <= _zoneMax;

            if (_skillFlashRoutine != null)
                StopCoroutine(_skillFlashRoutine);

            _skillFlashRoutine = StartCoroutine(CoSkillCheckFeedback(isSuccess));
            OnSkillCheckCompleted?.Invoke(isSuccess);
            return isSuccess;
        }

        /// <summary>
        /// Hủy Skill Check ngay lập tức (khi người chơi rời khỏi trạm giữa chừng).
        /// </summary>
        public void CancelSkillCheck()
        {
            _skillCheckRunning = false;
            if (_skillFlashRoutine != null)
            {
                StopCoroutine(_skillFlashRoutine);
                _skillFlashRoutine = null;
            }
            _skillCheckTargetAlpha = 0f;
        }

        // =========================================================================
        // HÀM NỘI BỘ & HỖ TRỢ BUILDER
        // =========================================================================

        private IEnumerator CoSkillCheckFeedback(bool isSuccess)
        {
            Color flashCol = isSuccess ? flashSuccessColor : flashFailColor;

            if (successZoneImage != null)
                successZoneImage.color = flashCol;
            if (needleImage != null)
                needleImage.color = flashCol;
            if (skillCheckTrackImage != null)
                skillCheckTrackImage.color = Color.Lerp(trackDefaultColor, flashCol, 0.32f);

            yield return new WaitForSecondsRealtime(skillCheckFlashDuration);

            // Ẩn mượt sau 0.3s flash
            _skillCheckTargetAlpha = 0f;
            _skillFlashRoutine = null;
        }

        private void ApplyNeedleVisual(float normalizedX)
        {
            if (needleRect == null) return;
            needleRect.anchorMin = new Vector2(normalizedX, 0f);
            needleRect.anchorMax = new Vector2(normalizedX, 1f);
            needleRect.anchoredPosition = Vector2.zero;
        }

        private void UpdateCanvasFade(CanvasGroup cg, float targetAlpha, float dt)
        {
            if (cg == null) return;
            if (Mathf.Approximately(cg.alpha, targetAlpha)) return;

            cg.alpha = Mathf.Lerp(cg.alpha, targetAlpha, 1f - Mathf.Exp(-fadeSpeed * dt));
            if (Mathf.Abs(cg.alpha - targetAlpha) < 0.005f)
                cg.alpha = targetAlpha;
        }

        private static void SetCanvasGroupImmediate(CanvasGroup cg, float alpha)
        {
            if (cg == null) return;
            cg.alpha = alpha;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Gán toàn bộ tham chiếu UI tự động từ WorkshopHUDBuilder trong Editor.
        /// </summary>
        public void BindReferencesFromBuilder(
            CanvasGroup promptCg, RectTransform promptBox, TextMeshProUGUI keyTxt, TextMeshProUGUI actionTxt, GameObject callout,
            CanvasGroup progressCg, TextMeshProUGUI progLeft, TextMeshProUGUI progRight, Image progFill,
            CanvasGroup skillCg, Image skillTrack, RectTransform zoneRect, Image zoneImg, RectTransform needle, Image needleImg)
        {
            promptCanvasGroup = promptCg;
            promptBoxRect = promptBox;
            keyBadgeText = keyTxt;
            actionLabelText = actionTxt;
            calloutGroup = callout;

            progressCanvasGroup = progressCg;
            progressLeftLabel = progLeft;
            progressRightLabel = progRight;
            progressFillImage = progFill;

            skillCheckCanvasGroup = skillCg;
            skillCheckTrackImage = skillTrack;
            successZoneRect = zoneRect;
            successZoneImage = zoneImg;
            needleRect = needle;
            needleImage = needleImg;
        }
#endif
    }
}

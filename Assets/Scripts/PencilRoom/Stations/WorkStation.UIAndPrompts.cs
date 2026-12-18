using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void PlaySupplyScoopFeedback(PencilRoomGameManager gm, Color dustCol, float squishPitch)
        {
            CaptureToolOrigin();
            PencilRoomAudio.Instance?.PlayMixSquish(squishPitch);
            EmitColoredParticles(dustCol, 14);
            gm?.Player?.AddCameraImpulse(0.005f);

            // 1. Plunge & lift the resting scoop/ladle on the barrel rim using smooth OutCubic / OutBack tweens!
            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                Vector3 dipPos = _baseToolLocalPos + new Vector3(-0.04f, -0.14f, 0.04f);
                Vector3 baseEul = _baseToolLocalRot.eulerAngles;
                Vector3 dipEul = new Vector3(baseEul.x + 38f, baseEul.y, baseEul.z - 14f);
                AnimatedLeverOrHead.DOLocalMove(dipPos, 0.22f).SetEase(TweenEase.OutCubic).OnComplete(() =>
                {
                    if (AnimatedLeverOrHead != null)
                        AnimatedLeverOrHead.DOLocalMove(_baseToolLocalPos, 0.28f).SetEase(TweenEase.OutBack);
                });
                AnimatedLeverOrHead.DOLocalRotate(dipEul, 0.22f).SetEase(TweenEase.OutCubic).OnComplete(() =>
                {
                    if (AnimatedLeverOrHead != null)
                        AnimatedLeverOrHead.DOLocalRotate(baseEul, 0.28f).SetEase(TweenEase.OutBack);
                });
            }

            // 2. Smoothly lower the Water_Surface / Graphite_Level / Clay_Level on each scoop (refills cleanly after 6 scoops)
            if (SecondaryAnimatedPart != null && _capturedSecondaryOrigin)
            {
                _supplyScoopCount = (_supplyScoopCount + 1) % 7;
                float dropY = _supplyScoopCount * 0.026f;
                SecondaryAnimatedPart.DOLocalMoveY(_baseSecondaryPos.y - dropY, 0.35f).SetEase(TweenEase.OutCubic);
            }
        }

        private void EmitColoredParticles(Color col, int count)
        {
            if (DustParticles == null || count <= 0) return;
            var pr = DustParticles.GetComponent<ParticleSystemRenderer>();
            if (pr != null && (pr.sharedMaterial == null || pr.sharedMaterial.shader == null
                || !pr.sharedMaterial.shader.isSupported
                || pr.sharedMaterial.shader.name.Contains("Error")
                || !pr.sharedMaterial.shader.name.Contains("Universal Render Pipeline")))
            {
                if (_urpParticleMat == null)
                {
                    Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Standard");
                    _urpParticleMat = new Material(psShader);
                    if (_urpParticleMat.HasProperty("_BaseColor")) _urpParticleMat.SetColor("_BaseColor", Color.white);
                    if (_urpParticleMat.HasProperty("_Color")) _urpParticleMat.SetColor("_Color", Color.white);
                }
                pr.sharedMaterial = _urpParticleMat;
            }
            var main = DustParticles.main;
            if (Kind == StationKind.ViseAndGroove && SlotAnchor != null)
            {
                DustParticles.transform.position = SlotAnchor.TransformPoint(new Vector3(_knifePosX, 0.015f, _knifePosZ));
                main.startSize = 0.008f;
                main.startSpeed = 0.28f;
            }
            main.startColor = col;
            DustParticles.Emit(count);
        }

        public StationHudFeedback GetHudFeedback(PencilRoomGameManager gm)
        {
            var fb = new StationHudFeedback();
            if (SlottedItem == null || gm == null) return fb;

            if (Kind == StationKind.ViseAndGroove && (SlottedItem.Stage == PencilStage.RawBlock || (SlottedItem.Stage == PencilStage.Grooved && _viseClamped)))
            {
                var bv = GetBenchVise();
                float clampP = bv != null ? bv.ClampProgress01 : (_viseClamped ? 1f : 0f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PhysicalChisel;
                if (SlottedItem.Stage == PencilStage.RawBlock && !_viseClamped)
                {
                    fb.Title = "1. VẶN Ê-TÔ KẸP GỖ";
                    fb.VerbHint = "Giữ [Chuột trái] hoặc [D] để vặn tay quay siết chặt phôi gỗ | [Esc] Thoát";
                    fb.GaugeValue = clampP;
                    fb.PrimaryProgress = clampP;
                    fb.ExtraWoodInfo = $"Độ siết ê-tô: {Mathf.RoundToInt(clampP * 100)}%";
                }
                else if (SlottedItem.Stage == PencilStage.Grooved && _viseClamped)
                {
                    fb.Title = "3. NỚI LỎNG Ê-TÔ";
                    fb.VerbHint = "Giữ [Chuột trái] hoặc [A] để xoay mở ngàm kẹp lấy gỗ ra | [Esc] Thoát";
                    fb.GaugeValue = 1f - clampP;
                    fb.PrimaryProgress = 1f - clampP;
                    fb.ExtraWoodInfo = $"Đang mở kẹp: {Mathf.RoundToInt((1f - clampP) * 100)}%";
                }
                else
                {
                    fb.Title = "2. ĐỤC RÃNH PHÔI GỖ";
                    fb.VerbHint = "Giữ [Chuột trái] để đục rãnh dọc thanh gỗ | [Space] Rút dao | [Esc] Thoát";
                    fb.GaugeValue = _pressure;
                    fb.PrimaryProgress = _workProgress;
                    fb.ExtraWoodInfo = $"Tiến độ đục: {Mathf.RoundToInt(_workProgress * 100)}%";
                }
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.TrackDeviation = 0f;
                fb.ExtraAngleDeg = 0f;
                fb.IsInSweetSpot = true;
                fb.KnotAlert = false;
                fb.StatusWarning = SlottedItem.IsWoodRuined
                    ? "PHÔI ĐÃ NỨT VỠ — [E] VỨT THÙNG PHẾ LIỆU!"
                    : _liveWarning;
            }
            else if (Kind == StationKind.GraphiteCutter && SlottedItem.PartKind == RawPartKind.PowderPouch)
            {
                bool calib = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
                float wMin = calib ? 0.38f : 0.42f;
                float wMax = calib ? 0.76f : 0.72f;
                float rTol = calib ? 0.085f : 0.055f;
                float targetR = GetTargetRatioForGrade(_selectedGrade);
                int gPct = Mathf.RoundToInt(_mixGraphiteRatio * 100f);
                int cPct = 100 - gPct;
                int mPct = Mathf.RoundToInt(_mixMoisture * 100f);
                int hPct = Mathf.RoundToInt(_kneadHomogeneity * 100f);
                int rPct = Mathf.RoundToInt(_rollProgress * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.KneadAndExtrude;
                if (_bakeryStage == 0)
                {
                    int gSc = SlottedItem.GraphiteScoops;
                    int cSc = SlottedItem.ClayScoops;
                    bool moistOk = _mixMoisture >= 0.35f && _mixMoisture <= 0.75f;
                    string moistState = _mixMoisture < 0.35f ? "KHÔ" : (_mixMoisture <= 0.75f ? "CHUẨN" : "NHÃO");
                    fb.Title = $"GIAI ĐOẠN 1 — NHÀO BỘT ({gSc} THAN : {cSc} SÉT | ẨM {mPct}% {moistState}) — Mịn: {hPct}%";
                    fb.VerbHint = _mixMoisture < 0.35f
                        ? "THIẾU NƯỚC! Bấm [Esc], cầm Can nước [E] rồi giữ [Chuột trái] đổ nước vào bát"
                        : (_mixMoisture > 0.75f
                            ? "QUÁ NHÃO! Bấm [Esc], múc thêm bột Than chì hoặc Đất sét khô vào bát chữa cháy"
                            : "Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột để nhào bột | [Esc] Thoát");
                    fb.GaugeValue = _mixMoisture;
                    fb.PrimaryProgress = _kneadHomogeneity;
                    fb.SweetMin = 0.35f;
                    fb.SweetMax = 0.75f;
                    fb.DangerMin = 0.76f;
                    fb.TrackDeviation = 0f;
                    fb.IsInSweetSpot = moistOk;
                    fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                        ? _liveWarning
                        : $"Độ ẩm {mPct}% ({moistState}) | Độ mịn nhào: {hPct}% — Nhuyễn sẽ nạp vào Máy Ép!";
                }
                else
                {
                    if (_doughTransferT < 1f)
                    {
                        fb.Title = "ĐANG NẠP KHỐI BỘT DẺO VÀO PHỄU MÁY ÉP...";
                        fb.VerbHint = "Chờ khối bột rơi vào phễu xong rồi giữ [E] hoặc giữ [LMB] + Xoay chuột!";
                        fb.GaugeValue = _doughTransferT;
                        fb.PrimaryProgress = _doughTransferT;
                        fb.SweetMin = 0f;
                        fb.SweetMax = 1f;
                        fb.DangerMin = 1f;
                        fb.IsInSweetSpot = true;
                        fb.StatusWarning = "Đang nạp bột vào phễu máy ép...";
                    }
                    else
                    {
                        fb.Title = $"GIAI ĐOẠN 2 — ÉP KHUÔN RUỘT CHÌ ({SlottedItem.GraphiteScoops} THAN : {SlottedItem.ClayScoops} SÉT) — {rPct}%";
                        fb.VerbHint = "Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột để quay trục ép sợi ruột chì ra khay!";
                        fb.GaugeValue = _rollProgress;
                        fb.PrimaryProgress = _rollProgress;
                        fb.SweetMin = 0.85f;
                        fb.SweetMax = 1.00f;
                        fb.DangerMin = 1.0f;
                        fb.TrackDeviation = Mathf.Sin(_rollPinPhase) * 0.45f;
                        fb.IsInSweetSpot = true;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Đang ép khuôn ruột chì... {rPct}%";
                    }
                }
            }
            else if (Kind == StationKind.LeadKiln && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
            {
                // Diegetic 3D rotary knob rings & green start lamp handle Furnace UI cleanly without cluttering the bottom of the screen!
                fb.Active = false;
                return fb;
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.LeadFitted)
            {
                if (gm != null && gm.Player != null && !IsPlayerOnFrontWorkSide(gm.Player))
                    return fb;
                int covCount = CountBits(_glueSegMask);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.GlueJustRight;
                fb.Title = _leadFitAnimActive
                    ? "PHA 1 — ĐANG LẮP LÕI CHÌ VÀO RÃNH GỖ..."
                    : $"PHA 2 — RẢI HẠT KEO DỌC RÃNH ({covCount}/10 ĐỐT)";
                fb.VerbHint = _leadFitAnimActive
                    ? "Đang hạ ruột chì vào rãnh..."
                    : (!_isHoldingGlueBottle
                        ? "Click [Chuột trái] vào LỌ KEO đặt trên bàn bên trái để cầm lên!"
                        : "Di chuột dọc các CHẤM VÀNG + Giữ [Chuột phải / F] để BÓP KEO! ([Chuột trái] đặt lọ xuống)");
                fb.PrimaryProgress = _glueCoverage;
                fb.GaugeValue = _glueCoverage;
                fb.SweetMin = 0.70f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = covCount >= 7;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Đã rải keo {covCount}/10 đốt dọc rãnh";
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.ScrewPressClamp;
                fb.Title = _lidDropT < 1f
                    ? "PHA 3 — ĐANG ÚP NỬA NẮP GỖ LÊN RÃNH..."
                    : "PHA 3 — QUAY TRỤC VÍT ÉP VÀO VÙNG XANH (65–88%)";
                fb.VerbHint = _lidDropT < 1f
                    ? "Chờ nắp gỗ hạ khít..."
                    : "Đưa chuột NẮM TAY CẦM trên máy ép + giữ [LMB] xoay theo chiều kim đồng hồ -> THẢ ở VÙNG XANH!";
                fb.PrimaryProgress = _pressClampProgress;
                fb.GaugeValue = _pressClampProgress;
                fb.SweetMin = 0.65f;
                fb.SweetMax = 0.88f;
                fb.DangerMin = 0.92f;
                fb.IsInSweetSpot = _pressClampProgress >= 0.65f && _pressClampProgress <= 0.88f;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : (_pressClampProgress >= 0.65f && _pressClampProgress <= 0.88f
                        ? "VÙNG XANH! THẢ CHUỘT / BẤM [SPACE] NGAY!"
                        : $"Áp lực ép: {Mathf.RoundToInt(_pressClampProgress * 100)}%");
            }
            else if (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
            {
                int roundedSegs = 0;
                for (int i = 0; i < 16; i++) if (SlottedItem.LatheSegRound[i] >= 0.88f) roundedSegs++;
                bool drumReady = _sanderRpm01 >= 0.55f;
                fb.Active = true;
                fb.Mode = MiniMechanicMode.RotateSand360;
                fb.Title = drumReady
                    ? $"TRẠM 4: TIỆN TRÒN THÂN BÚT ({roundedSegs}/16 ĐOẠN)"
                    : "TRẠM 4: BẬT TRỤC MÁY MÀI [F]";
                fb.VerbHint = drumReady
                    ? "Giữ [Chuột trái] áp vào trống mài + Di chuột Trái/Phải (hoặc [A/D]) bào tròn hết thân gỗ | [F] Tắt máy"
                    : "Bấm [F] bật công tắc cho trục mài xoay tròn trước khi giữ [Chuột trái] mài bút!";
                fb.PrimaryProgress = drumReady ? _workProgress : _sanderRpm01;
                fb.GaugeValue = drumReady ? _workProgress : _sanderRpm01;
                fb.SweetMin = 0.85f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = drumReady;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : (drumReady
                        ? $"Trục đang quay — đã tiện tròn {roundedSegs}/16 đoạn thân gỗ"
                        : (_sanderMotorOn ? "Trục đang tăng tốc..." : "Máy đang TẮT — bấm [F] để bật trục xoay!"));
            }
            else if (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
            {
                int paintPct = Mathf.RoundToInt(_paintLoad * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PaintRotateTiming;
                fb.Title = $"TRẠM 5: SƠN MÀU [{PencilItem.GetColorName(_selectedPaint).ToUpper()}] ({paintPct}%)";
                fb.VerbHint = "[F / Scroll] Đổi màu sơn | Giữ [Chuột trái] + Kéo chuột Trái/Phải quét cọ đều dọc thân bút!";
                fb.PrimaryProgress = _paintLoad;
                fb.GaugeValue = _paintLoad;
                fb.SweetMin = 0.85f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = true;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Độ phủ sơn bóng: {paintPct}%";
            }
            else if (Kind == StationKind.InspectionTray && SlottedItem.Stage >= PencilStage.Sanded)
            {
                if (SlottedItem.Stage == PencilStage.Painted)
                {
                    fb.Active = true;
                    fb.Mode = MiniMechanicMode.FerruleCrimp;
                    fb.Title = "BÀN 6: GẮN TẨY & VÒNG ĐỒNG TRƯỚC KHI CHUỐT";
                    fb.VerbHint = "Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào đuôi bút rồi chuốt nhọn!";
                    fb.PrimaryProgress = 0f;
                    fb.GaugeValue = 0f;
                    fb.IsInSweetSpot = true;
                    fb.StatusWarning = "Chưa gắn tẩy & vòng đồng!";
                }
                else if (IsSharpenerPhase)
                {
                    fb.Active = true;
                    fb.Mode = MiniMechanicMode.SharpenTip;
                    if (_sharpenerInserted)
                    {
                        fb.Title = $"BÀN 6: GỌT BÚT THỦ CÔNG — Dài: {SlottedItem.CurrentLengthCm:0.0} cm";
                        fb.VerbHint = "Giữ [LMB] xoay tay cầm / [A-D] gọt | [Scroll] Lực đẩy 38–68% | [Space / RMB] Rút ra soi | [F] Xong";
                        // No cheat % spoiler while tip is inside the steel housing — show blade stress vs feed force!
                        fb.PrimaryProgress = 1f - Mathf.Clamp01(SlottedItem.SharpenedLengthLoss / 0.58f);
                        fb.GaugeValue = _pressure;
                        fb.SweetMin = 0.38f;
                        fb.SweetMax = 0.68f;
                        fb.DangerMin = 0.78f;
                        fb.IsInSweetSpot = _pressure >= 0.38f && _pressure <= 0.68f && _sharpenerTipStress < 0.45f;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                            ? _liveWarning
                            : (!string.IsNullOrEmpty(_sharpenerFeelCue) ? _sharpenerFeelCue : "Quay đều tay & lắng nghe tiếng lưỡi cắt...");
                    }
                    else
                    {
                        fb.Title = $"BÀN 6: SOI ĐẦU BÚT — Dài: {SlottedItem.CurrentLengthCm:0.0} cm";
                        fb.VerbHint = "Click [LMB / Space] Đút vào gọt tiếp | Giữ [RMB] Xoay soi đầu chì 360° | [F] Xong & Nghiệm thu";
                        fb.PrimaryProgress = 1f - Mathf.Clamp01(SlottedItem.SharpenedLengthLoss / 0.58f);
                        fb.GaugeValue = _pressure;
                        fb.SweetMin = 0.38f;
                        fb.SweetMax = 0.68f;
                        fb.DangerMin = 0.78f;
                        fb.IsInSweetSpot = !SlottedItem.LeadTipSnapped && SlottedItem.TipSharpness >= 0.92f;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Quan sát thực tế: {GetSharpenerVisualTipLabel()}";
                    }
                }
            }

            return fb;
        }

        public void OnInteractKeyF(PlayerController player, PencilRoomGameManager gm)
        {
            switch (Kind)
            {
                case StationKind.SupplyGraphite:
                    gm.NotifyToast("Bấm [E] múc 1 muỗng Bột Than Chì đổ vào Cối Trạm 2! Xem bảng công thức trên tường để trộn đúng tỷ lệ Than + Đất Sét.", new Color(0.45f, 0.88f, 0.98f));
                    break;
                case StationKind.SupplyClay:
                    gm.NotifyToast("Bấm [E] múc 1 muỗng Bột Đất Sét Trắng đổ vào Cối Trạm 2! Xem bảng công thức trên tường.", new Color(0.95f, 0.92f, 0.82f));
                    break;
                case StationKind.SupplyWater:
                    var waterCap = GetComponentInChildren<WaterCanCapAnimator>(true);
                    if (waterCap != null) waterCap.PlayOpenCapAnimation();
                    UIManager.GetOrCreate().ShowNotification("Đã bật nắp can nước! Bấm [E] lấy nước đổ vào Cối Trạm 2.", ToastType.Info);
                    break;
                case StationKind.TrimAndSand:
                    _sanderMotorOn = !_sanderMotorOn;
                    PencilRoomAudio.Instance?.PlayConfirmSpace();
                    if (_sanderMotorOn)
                    {
                        if (SlottedItem != null && SlottedItem.Stage < PencilStage.Sanded)
                            player?.EnterFocusMode(this);
                        gm.NotifyToast("ĐÃ BẬT MÁY MÀI — Trục đang xoay tròn! Giữ [Chuột trái] + Di chuột Trái/Phải để mài tròn bút.", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        gm.NotifyToast("Đã tắt công tắc máy mài.", new Color(0.84f, 0.84f, 0.78f));
                    }
                    break;
                case StationKind.GraphiteCutter:
                    if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch)
                        player?.EnterFocusMode(this);
                    else
                        gm.NotifyToast("Hãy múc bột than từ thùng bên cạnh [E] đổ vào cối trước!", new Color(0.95f, 0.72f, 0.28f));
                    break;
                case StationKind.GlueAndPress:
                    if (SlottedItem != null && (SlottedItem.Stage == PencilStage.LeadFitted || (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)))
                    {
                        if (IsPlayerOnFrontWorkSide(player))
                            player?.EnterFocusMode(this);
                        else
                            gm.NotifyToast("Bạn đang đứng ngược phía bàn! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để tra keo / ép nắp!", new Color(0.95f, 0.72f, 0.25f));
                    }
                    else if (SlottedItem == null)
                        gm.NotifyToast("Hãy đặt thanh gỗ đã đục rãnh lên Trạm 3 bằng [E] trước!", new Color(0.95f, 0.72f, 0.28f));
                    break;
                case StationKind.LeadKiln:
                    var kilnCtrl = GetComponentInChildren<FurnaceController>(true);
                    if (kilnCtrl != null)
                    {
                        if (!kilnCtrl.CheckGloveSafetyForHotTouch(player)) break;
                        kilnCtrl.ToggleDoor();
                        break;
                    }
                    break;
                case StationKind.PaintAndFerrule:
                    if (SlottedItem != null && SlottedItem.Stage == PencilStage.Sanded)
                        player?.EnterFocusMode(this);
                    else if (SlottedItem == null)
                        gm.NotifyToast("Hãy đặt thân bút đã tiện tròn lên Trạm 5 bằng [E] trước khi sơn!", new Color(0.95f, 0.72f, 0.28f));
                    break;
                case StationKind.DeliveryHatch:
                    var hatch = GetComponentInChildren<ServiceHatchController>(true);
                    if (hatch != null)
                    {
                        hatch.TriggerDeliverySequence(() =>
                        {
                            if (TrayItems.Count > 0)
                                gm.SubmitDeliveryCrate(TrayItems);
                        });
                    }
                    else if (TrayItems.Count > 0)
                    {
                        gm.SubmitDeliveryCrate(TrayItems);
                    }
                    break;
                case StationKind.GrooveMachine:
                    if (!gm.Profile.HasGrooveMachine) gm.NotifyToast("Chưa mua Máy Cắt Rãnh (800 Cr trong [Tab]).", new Color(0.95f, 0.72f, 0.25f));
                    else if (gm.Profile.Day == 5 && gm.Profile.Day5Processing3Paused && !gm.Profile.InterruptedMachine_Day5)
                    {
                        gm.Profile.InterruptedMachine_Day5 = true;
                        gm.Profile.Day5Processing3Paused = false;
                        gm.Profile.BasementHatchOpen = true;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.BroadcastForeman("Công nhân #04. Ông vừa làm gián đoạn quy trình #03. Ông có biết mình vừa làm chậm điều gì không? Đó là lý do ông vẫn an toàn.", 9.5f);
                        gm.NotifyToast("Đã ngắt quy trình #03! Nghe thấy chốt Hầm Tầng Dưới bật mở...", new Color(0.95f, 0.55f, 0.30f));
                    }
                    else
                    {
                        gm.Profile.GrooveMachineJammed = false;
                        gm.Profile.MachineDustLevel = 0;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã dọn mạt gỗ & thông kẹt Máy Cắt Rãnh!", new Color(0.32f, 0.92f, 0.55f));
                    }
                    break;
                case StationKind.ViseAndGroove:
                    break;
                case StationKind.InspectionTray:
                    if (CanUseSharpener)
                    {
                        if (player != null && player.IsFocusMode && player.FocusedStation == this)
                        {
                            OnSharpenerFocusExited(gm);
                            player.ExitFocusMode();
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                        }
                        else if (player != null)
                        {
                            _sharpenerInserted = false;
                            _sharpenerDragActive = false;
                            _sharpenerTipStress = 0f;
                            CaptureSharpenerBaseline(SlottedItem);
                            player.EnterFocusMode(this);
                            gm.NotifyToast("Vào máy gọt! [LMB/Space] Đút bút vào lỗ | Quay tay gọt | [Space/RMB] Rút ra soi | [F] Xong!", new Color(0.40f, 0.90f, 0.98f));
                        }
                    }
                    break;
                case StationKind.RedTapeDrawer:
                    gm.InteractArchiveDiary(transform.position);
                    break;
                case StationKind.GraphiteMachine:
                    if (!gm.Profile.HasGraphiteMachine) gm.NotifyToast("Chưa mua Máy Cắt Graphite (650 Cr trong [Tab]).", new Color(0.95f, 0.72f, 0.25f));
                    else
                    {
                        gm.Profile.GraphiteMachineJammed = false;
                        gm.Profile.MachineDustLevel = 0;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã vệ sinh Máy Cắt Graphite!", new Color(0.32f, 0.92f, 0.55f));
                    }
                    break;
                case StationKind.WallBreaker:
                    gm.ToggleMasterPowerBreaker();
                    break;
                case StationKind.SleepBunk:
                    gm.SleepAndAdvanceDay();
                    break;
                case StationKind.LockedCorridorDoor:
                    gm.TryOpenLockedCorridor();
                    break;
                case StationKind.BasementHatch:
                    gm.TryEnterBasementEnding();
                    break;
                case StationKind.LoreClueProp:
                    gm.InteractLoreClue(LoreIndex);
                    break;
                case StationKind.ArchiveBreakerKey:
                    gm.CollectArchiveBreakerKey(gameObject);
                    break;
                case StationKind.ArchiveFile06:
                    gm.CollectArchiveFile06(gameObject);
                    break;
                case StationKind.ArchiveEmotionSlot:
                    gm.InspectArchiveEmotionShelf();
                    break;
                case StationKind.ArchiveHideSpot:
                    gm.ToggleArchiveHideSpot(transform.position);
                    break;
                case StationKind.ChaseGlueObstacle:
                    gm.TriggerChaseGlueSpill(gameObject);
                    break;
                case StationKind.ChaseGraphiteObstacle:
                    gm.TriggerChaseGraphiteThrow(gameObject);
                    break;
                case StationKind.BasementBadge06:
                    gm.InspectBasementBadge06();
                    break;
                case StationKind.BasementChainedSon:
                    gm.InteractBasementSon();
                    break;
                case StationKind.BasementExitDoor:
                    gm.TryUseBasementExitDoor();
                    break;
            }
        }

        public void OnInteractKeyR(PlayerController player, PencilRoomGameManager gm)
        {
            if (Kind != StationKind.LeadKiln) return;
            if (_kilnAutoBaking)
            {
                gm.NotifyToast("Lò đang nung! Chờ nung xong rồi mới đổi thời gian.", new Color(0.95f, 0.65f, 0.25f));
                return;
            }
            _kilnTimeLevel = (_kilnTimeLevel % 3) + 1;
            PencilRoomAudio.Instance?.PlayPressClank();
            gm.Player?.AddCameraImpulse(0.005f);
            string tLabel = _kilnTimeLevel == 1 ? "NGẮN (3 giây — 4B)" : (_kilnTimeLevel == 2 ? "VỪA (4 giây — 2B)" : "DÀI (6 giây — HB)");
            gm.NotifyToast($"Đã vặn núm Thời Gian Lò Nung sang: {tLabel}!", new Color(0.42f, 0.90f, 0.98f));
        }

        public string GetPromptText(PlayerController player, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.SupplyWood => "[E] Lấy Thanh Gỗ Cedar thô",
                StationKind.SupplyGraphite => "[E] Múc 1 muỗng Bột Than Chì (Thùng đen)",
                StationKind.SupplyClay => "[E] Múc 1 muỗng Bột Đất Sét Trắng (Hũ trắng)",
                StationKind.SupplyWater => "[E] Cầm Can nước xanh (Giữ [LMB] đổ vào Bát trộn) | [F] Bật nắp",
                StationKind.SupplyFerrule => "[E] Lấy Bộ Vòng Kim Loại & Tẩy",
                StationKind.SealedBox7 => gm.Profile.Day >= 7
                    ? "[E] Mở HỘP #07 lấy lõi Graphite Đen 4B đặc biệt"
                    : "Hộp Graphite #07 (Niêm phong băng đen: 'Đã xử lý. Đừng mở.')",
                StationKind.RedTapeDrawer => gm.Profile.Day >= 6
                    ? (gm.Profile.HasDiary
                        ? "[E / F] Đọc lại Nhật Ký Giáo Sư (Ngăn kéo tem đỏ)"
                        : "[E / F] Lục Ngăn Kéo Tem Đỏ — Nhật Ký Giáo Sư (Gây tiếng động!)")
                    : "Ngăn Kéo Tem Đỏ (Đang khóa)",
                StationKind.ArchiveBreakerKey => gm.Profile.HasBreakerKey
                    ? "Chìa Khóa Hộp Cầu Dao (Đã nhặt)"
                    : "[E / F] Nhặt Chìa Khóa Hộp Cầu Dao (Bắt buộc cho Ngày 7!)",
                StationKind.ArchiveFile06 => gm.Profile.HasFile06
                    ? "[E / F] Xem lại Hồ Sơ #06 (Đã thu thập)"
                    : "[E / F] Thu thập Hồ Sơ #06 (Bằng chứng — Gây tiếng động!)",
                StationKind.ArchiveEmotionSlot => "[E / F] Kiểm tra Kệ 6 Hộp Cảm Xúc (#01–#06) & Ô Trống #07 — ÂN HẬN",
                StationKind.ArchiveHideSpot => gm.IsPlayerHidingInArchive
                    ? "[F / Ctrl] Bước ra khỏi chỗ nấp"
                    : "[F / Ctrl] Nấp sau tủ hồ sơ (Tránh tầm nhìn Giáo sư)",
                StationKind.ChaseGlueObstacle => gm.IsDay7ChaseActive
                    ? (gm.IsChaseGlueSpilled ? "Vũng keo đã đổ tràn sàn!" : "[E / F] ĐÁ ĐỔ THÙNG KEO — Làm chậm Giáo sư!")
                    : "Thùng Keo Công Nghiệp",
                StationKind.ChaseGraphiteObstacle => gm.IsDay7ChaseActive
                    ? (gm.IsChaseGraphiteThrown ? "Đám mây bụi than chì đã tung ra!" : "[E / F] HẤT BỘT THAN CHÌ — Làm mù Giáo sư!")
                    : "Bao Bột Than Chì Dự Phòng",
                StationKind.BasementBadge06 => "[E / F] Kiểm tra Thẻ Công Nhân #06 bị nứt vỡ trên sàn",
                StationKind.BasementChainedSon => !gm.HasSnappedPencil07
                    ? "Cậu thiếu niên đang run rẩy — [GIỮ CHUỘT TRÁI 2 GIÂY] để tự tay BẺ GÃY ĐÔI cây bút #07!"
                    : (!gm.HasUnlockedSonChains
                        ? "[E / F] Mở khóa xích sắt giải thoát cho cậu thiếu niên"
                        : "Cậu thiếu niên đã được mở xích — Chạy ra Cửa Thoát Hiểm bên phải!"),
                StationKind.BasementExitDoor => !gm.HasSnappedPencil07
                    ? "Cửa Thoát Hiểm — Hãy giữ [Chuột Trái] bẻ gãy cây bút #07 trước!"
                    : (!gm.HasUnlockedSonChains
                        ? "Cửa Thoát Hiểm — Hãy mở khóa xích cho cậu thiếu niên trước khi rời đi!"
                        : "[E / F] MỞ CỬA THOÁT HIỂM — Chạy đi báo cảnh sát (TRUE ENDING: ĐỐI DIỆN)"),
                StationKind.ViseAndGroove => SlottedItem == null
                    ? (player.HeldItem != null ? "[E] Đặt gỗ vào hàm kẹp Ê-tô" : "Trạm 1: Kẹp & Đục Rãnh Vật Lý (Cầm thanh gỗ tới [E])")
                    : (SlottedItem.IsWoodRuined
                        ? "[E] PHÔI ĐÃ NỨT VỠ — Lấy ra vứt vào Thùng Phế Liệu"
                        : (SlottedItem.Stage == PencilStage.RawBlock
                            ? $"Giữ [Chuột trái] để tự đục hết thanh gỗ ({Mathf.RoundToInt(_workProgress * 100)}%) | [Space] Rút dao | [Esc] Thoát"
                            : "[E] Nhấc phôi gỗ ra khỏi Kẹp")),
                StationKind.GraphiteCutter => SlottedItem == null
                    ? (_catchTrayItem != null
                        ? (_catchTrayItem.RemainingLeads >= 4
                            ? "Khay chì đã đầy! Tay không bấm [E] nhấc Khay Ruột Chì đưa vào [Lò Nung]"
                            : $"Khay có {_catchTrayItem.RemainingLeads} sợi chì sống — [E] Lấy khay đem nung  |  hoặc đổ thêm bột ép tiếp!")
                        : "Trạm 2: Bát Trộn & Máy Ép Ruột Chì ([E] đổ Than chì, Đất sét & cầm Can nước giữ [LMB] đổ nước)")
                    : (SlottedItem.PartKind == RawPartKind.PowderPouch
                        ? (_bakeryStage == 0
                            ? $"[Bát: {SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét | Ẩm: {Mathf.RoundToInt(_mixMoisture * 100)}%] [E] Đổ thêm  |  [F / LMB] Nhào ({Mathf.RoundToInt(_kneadHomogeneity * 100)}%)"
                            : $"[Máy Ép Ruột Chì: {Mathf.RoundToInt(_rollProgress * 100)}%] Giữ [E] hoặc [LMB]+Xoay chuột để ép khuôn")
                        : $"[E] Lấy Khay Chì Sống ({SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét) đem vào [Lò Nung]"),
                StationKind.LeadKiln => GetLeadKilnPromptText(player),
                StationKind.GlueAndPress => SlottedItem == null
                    ? $"Trạm 3: Lắp Chì, Bôi Keo & Máy Ép (Keo còn: {gm.Profile.GlueStock})"
                    : SlottedItem.Stage switch
                    {
                        PencilStage.Grooved => "Gỗ đã đục rãnh — Cầm [Lõi Chì đã nung] bấm [E] gắn vào rãnh!",
                        PencilStage.LeadFitted => !IsPlayerOnFrontWorkSide(player)
                            ? "Đang đứng ngược phía bàn — Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để tra keo!"
                            : (player != null && player.IsFocusMode && player.FocusedStation == this
                                ? (!_isHoldingGlueBottle
                                    ? "[Pha 2] Click [Chuột trái] cầm LỌ KEO đặt trên bàn bên trái!"
                                    : $"[Pha 2: Bôi keo {CountBits(_glueSegMask)}/10 đốt] Giữ [Chuột phải / F] bóp keo | [Chuột trái] đặt lọ xuống")
                                : "[F / Chuột trái] Vào bàn để cầm lọ keo & tra keo dọc rãnh"),
                        PencilStage.Glued => "Đã bôi keo — Lấy thêm 1 [Gỗ đã đục rãnh] mang lại bấm [E] úp làm nắp trên!",
                        PencilStage.Assembled => SlottedItem.IsWoodRuined
                            ? "[E] PHÔI ĐÃ ÉP NÁT VỠ — Lấy ra vứt vào Thùng Phế Liệu (màu xanh)!"
                            : (_pressClampPending
                                ? (!IsPlayerOnFrontWorkSide(player)
                                    ? (_pressState == PressCycleState.CuringGlue
                                        ? $"Đang kẹp chờ keo khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%) — Ra MẶT TRƯỚC BÀN để mở kẹp khi khô!"
                                        : (_pressState == PressCycleState.Unclamping
                                            ? "KEO ĐÃ KHÔ! Ra MẶT TRƯỚC BÀN (phía ghế ngồi) bấm [F / LMB] xoay NGƯỢC mở kẹp!"
                                            : "Đang đứng ngược phía bàn — Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để quay tay cầm ép!"))
                                    : (player != null && player.IsFocusMode && player.FocusedStation == this
                                        ? (_pressState == PressCycleState.CuringGlue
                                            ? $"⏳ Đang chờ keo khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%) — [Esc] đi làm việc khác, hoặc ↺ xoay ngược mở sớm"
                                            : (_pressState == PressCycleState.Unclamping
                                                ? "KEO ĐÃ KHÔ! Nắm TAY CẦM xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp ra!"
                                                : "Nắm TAY CẦM xoay thuận chiều (↻) -> thấy NẶNG CHẮC TAY bấm [Space] khóa kẹp!"))
                                        : (_pressState == PressCycleState.CuringGlue
                                            ? $"⏳ Đang kẹp chờ keo khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%)... | [F / Chuột trái] Xem / Mở kẹp"
                                            : (_pressState == PressCycleState.Unclamping
                                                ? "✓ KEO ĐÃ KHÔ! [F / Chuột trái] Vào bàn xoay NGƯỢC tay cầm mở kẹp!"
                                                : "[F / Chuột trái] Vào bàn ép để quay tay cầm ép nắp gỗ"))))
                                : "ĐÃ ÉP & MỞ KẸP XONG!  |  Tay không bấm [E] lấy qua Trạm 4 (Tiện tròn)"),
                        _ => "[E] Nhấc phôi ra"
                    },
                StationKind.TrimAndSand => SlottedItem == null
                    ? "Trạm 4: Máy Tiện Tròn Thân Bút ([E] đặt phôi mới ép)"
                    : (SlottedItem.Stage < PencilStage.Sanded
                        ? $"[Tiện tròn {Mathf.RoundToInt(_workProgress * 100)}%] Giữ [Chuột trái] + Di chuột Trái/Phải bào tròn thân gỗ"
                        : "[E] Thân bút đã tiện tròn mượt — Lấy ra mang đi Sơn"),
                StationKind.PaintAndFerrule => SlottedItem == null
                    ? "Trạm 5: Bàn Sơn Bút Chì ([E] đặt thân bút đã tiện tròn lên giá)"
                    : (SlottedItem.Stage == PencilStage.Sanded
                        ? (player != null && player.IsFocusMode && player.FocusedStation == this
                            ? (!_isHoldingPaintBrush
                                ? "Click [Chuột trái] vào CỌ SƠN bên phải bàn để cầm cọ lên!"
                                : (_brushInkAmount <= 0.05f
                                    ? $"[Cọ hết sơn | Đã phủ {Mathf.RoundToInt(_paintLoad * 100)}%] Nhúng 6 LON MÀU hoặc Ô PHA MÀU bên trái!"
                                    : (_brushInkAmount > 1.03f
                                        ? $"[CỌ ĐẪM SƠN! | Phủ {Mathf.RoundToInt(_paintLoad * 100)}%] Gạt nhẹ vào Ô GIẺ khỏi chảy giọt | [C] Nét {BrushSizeLabel}"
                                        : $"[Phủ {Mathf.RoundToInt(_paintLoad * 100)}% | Mực {Mathf.RoundToInt(_brushInkAmount * 100)}% | Nét {BrushSizeLabel}] Giữ [LMB] tô + [W/S] vẽ xoắn ốc | [C] đổi nét")))
                            : "[F / Chuột trái] Vào bàn để cầm cọ, pha màu & sơn thân bút")
                        : "[E] Lấy bút đã sơn mang sang Bàn 6 (Gắn Tẩy & Chuốt Nhọn)"),
                StationKind.InspectionTray => SlottedItem == null
                    ? "Bàn 6: Gắn Tẩy, Chuốt Nhọn & Soi Chất Lượng ([E] đặt bút vào)"
                    : (SlottedItem.Stage == PencilStage.Painted
                        ? "Bàn 6: Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào đuôi bút trước khi gọt!"
                        : (IsSharpenerPhase
                            ? (_sharpenerInserted
                                ? $"[Giữ LMB + Xoay / A-D] Gọt tự do (Dài {SlottedItem.CurrentLengthCm:0.0}cm) | [Space / RMB] Rút ra soi | [F] Xong"
                                : $"[LMB / Space] Đút bút vào lỗ gọt | [RMB] Xoay soi đầu chì | [F] Xong & Nghiệm thu")
                            : $"[F] Gọt bút thêm ({SlottedItem.CurrentLengthCm:0.0}cm)  |  [E] Lấy bút: {SlottedItem.Quality.TotalScore}/100 (Hạng {SlottedItem.Quality.Grade})")),
                StationKind.DeliveryHatch => $"Cửa Giao Hàng (Trên khay: {TrayItems.Count} bút)  |  [E] Đặt/Lấy  |  [F] KÉO CẦN GỬI ĐƠN",
                StationKind.ScrapBin => "[E] Vứt phôi hỏng vào Thùng Phế Liệu",
                StationKind.GrooveMachine => !gm.Profile.HasGrooveMachine
                    ? "Vị trí Máy Cắt Rãnh (Mở trong [Tab] giá 800 Cr)"
                    : (gm.Profile.Day5Processing3Paused ? "[F] MÁY DỪNG: ĐANG XỬ LÝ #03 (62%) — Bấm [F] ngắt quy trình!"
                        : (gm.Profile.GrooveMachineJammed ? "[F] MÁY KẸT! Dọn mạt gỗ ngay!" : $"Máy Cắt Rãnh [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp gỗ thô  |  [F] Dọn bụi")),
                StationKind.GraphiteMachine => !gm.Profile.HasGraphiteMachine
                    ? "Vị trí Máy Ép & Nung Chì (Mở trong [Tab] giá 650 Cr)"
                    : (gm.Profile.GraphiteMachineJammed ? "[F] MÁY KẸT! Sửa ngay!" : $"Máy Ép & Nung Chì [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp bột / chì sống  |  [F] Dọn bụi"),
                StationKind.SleepBunk => $"Giường Công Nhân  |  [F] Ngủ & Sang Ngày Mới (Ngày {gm.Profile.Day} -> {Mathf.Min(7, gm.Profile.Day + 1)})",
                StationKind.WallBreaker => gm.Profile.Day >= 7
                    ? (gm.Profile.HasBreakerKey
                        ? (gm.Profile.PowerBreakerOn
                            ? "[F] DÙNG CHÌA KHÓA NGẮT CẦU DAO TỔNG (Mở khóa Hầm Tầng Dưới!)"
                            : "Cầu Dao Tổng ĐÃ NGẮT — Đèn khẩn cấp bật đỏ, Hầm Tầng Dưới đã mở!")
                        : "Hộp Cầu Dao Tổng ĐANG KHÓA! (Cần Chìa Khóa Cầu Dao từ Kho Lưu Trữ)")
                    : $"Cầu Dao Tổng Phòng Máy ({(gm.Profile.PowerBreakerOn ? "ĐANG BẬT" : "ĐÃ NGẮT")})  |  [F] Gạt cầu dao",
                StationKind.LockedCorridorDoor => gm.Profile.Day >= 6
                    ? (gm.Profile.LockedCorridorOpen
                        ? "[F] Khép cửa Kho Lưu Trữ (Có vết cạy mới từ #06)"
                        : "[F] Đẩy mở cửa Kho Lưu Trữ (Ổ khóa bị #06 cạy hỏng!)")
                    : "Cửa Kho Lưu Trữ (Bị khóa chặt từ bên trong...)",
                StationKind.BasementHatch => gm.Profile.BasementHatchOpen
                    ? "[F] NHẢY XUỐNG HẦM TẦNG DƯỚI & GẠT CHỐT KHÓA NẮP TỪ BÊN TRONG!"
                    : "Nắp Hầm Tầng Dưới (Khóa chốt điện — Cần ngắt Cầu Dao Tổng vào Ngày 7)",
                StationKind.LoreClueProp => "[E / F] Kiểm tra hiện vật & Manh mối",
                _ => ""
            };
        }
    }
}

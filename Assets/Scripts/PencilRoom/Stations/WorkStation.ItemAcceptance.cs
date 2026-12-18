using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        public bool TryAcceptHeldItem(PencilItem item, PencilRoomGameManager gm)
        {
            if (item == null) return false;

            if (Kind == StationKind.ScrapBin)
            {
                if (item.IsReturnedEvidence && gm.Profile.Day >= 5)
                {
                    gm.TriggerDay5ScrapDiscovery();
                }
                else if (item.IsReturnedEvidence && gm.Profile.Day == 2)
                {
                    gm.NotifyToast("Đã vứt bức vẽ nguệch ngoạc vô hồn vào Thùng Phế Liệu.", new Color(0.85f, 0.68f, 0.30f));
                }
                else if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = false;
                    gm.BroadcastForeman("Tốt lắm, #07. Sản phẩm lỗi đã được tiêu hủy. Tiếp tục ca làm việc.", 5.5f);
                }
                else
                {
                    gm.NotifyToast("Đã vứt phôi hỏng vào thùng phế liệu.", new Color(0.85f, 0.68f, 0.30f));
                }
                Destroy(item.gameObject);
                PencilRoomAudio.Instance?.PlayWoodBump(0.8f);
                return true;
            }

            if (Kind == StationKind.DeliveryHatch)
            {
                var ord = gm.GetCurrentOrder();
                bool readyForNatural = ord.RequiredColor == PencilColor.Natural && item.Stage >= PencilStage.Sanded && item.Color == PencilColor.Natural;
                if (item.PartKind != RawPartKind.PencilWorkpiece || (item.Stage < PencilStage.Completed && !readyForNatural))
                {
                    gm.NotifyToast(ord.RequiredColor == PencilColor.Natural
                        ? "Đơn Ngày 1 cần bút đã mài nhẵn [Mài xong ở Trạm 4]!"
                        : "Chỉ bút chì đã hoàn thiện mới đặt vào cửa giao hàng!", new Color(0.95f, 0.50f, 0.28f));
                    return false;
                }
                if (item.TipSharpness < 0.15f)
                {
                    gm.NotifyToast("Đầu bút chưa gọt! Mang qua Bàn 6 (Gọt & Soi) [E] gọt nhọn trước khi giao!", new Color(0.95f, 0.52f, 0.28f));
                    return false;
                }
                if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = true;
                    UIManager.GetOrCreate().ShowSubtitle("Quản đốc không phản ứng... nhưng tiếng gõ dưới sàn lại dồn dập hơn.", 4.2f, "#07");
                }
                PlaceOnDeliveryTray(item);
                if (!item.IsTipSharpened)
                    gm.NotifyToast($"Đã xếp lên khay ({TrayItems.Count} cây) — LƯU Ý: đầu chì {(item.LeadTipSnapped ? "bị gãy ngòi" : "còn cùn")} dễ bị từ chối! [F] Gửi đơn", new Color(0.96f, 0.72f, 0.28f));
                else
                    gm.NotifyToast($"Đã xếp lên khay giao hàng ({TrayItems.Count} cây). Bấm [F] kéo cần gạt để gửi!", new Color(0.32f, 0.90f, 0.58f));
                return true;
            }

            // Allow scooping multiple graphite, white clay, and water scoops into the Station 2 mortar before kneading!
            if (Kind == StationKind.GraphiteCutter && SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && item.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0)
            {
                bool addingWaterOnly = item.WaterScoops > 0 && item.GraphiteScoops == 0 && item.ClayScoops == 0;
                if (addingWaterOnly && SlottedItem.WaterScoops >= 2)
                {
                    gm.NotifyToast("Cối đã đủ nước rồi! Bấm [F] hoặc giữ [LMB] để nhào bột trong cối.", new Color(0.45f, 0.88f, 0.98f));
                    return false;
                }
                int dryScoops = SlottedItem.GraphiteScoops + SlottedItem.ClayScoops;
                if (!addingWaterOnly && dryScoops >= 6)
                {
                    gm.NotifyToast("Cối đã đầy 6 muỗng bột! Đổ thêm nước [E] (nếu chưa có) rồi bấm [F] / giữ [LMB] nhào.", new Color(0.95f, 0.72f, 0.28f));
                    return false;
                }
                SlottedItem.GraphiteScoops += Mathf.Max(0, item.GraphiteScoops);
                SlottedItem.ClayScoops += Mathf.Max(0, item.ClayScoops);
                SlottedItem.WaterScoops += Mathf.Max(0, item.WaterScoops);
                SlottedItem.IsFromBox7 = SlottedItem.IsFromBox7 || item.IsFromBox7;
                float gRatio = SlottedItem.GraphiteScoops / (float)Mathf.Max(1, SlottedItem.GraphiteScoops + SlottedItem.ClayScoops);
                SlottedItem.GraphiteRatio = Mathf.Clamp(gRatio, 0.15f, 0.92f);
                _mixGraphiteRatio = SlottedItem.GraphiteRatio;
                bool rescuedWet = false;
                if (addingWaterOnly)
                {
                    _mixMoisture = Mathf.Clamp01(_mixMoisture + 0.34f);
                }
                else
                {
                    if (_mixMoisture > 0.75f)
                    {
                        _mixMoisture = Mathf.Max(0.45f, _mixMoisture - 0.18f);
                        rescuedWet = true;
                    }
                    else if (_mixMoisture > 0.22f)
                    {
                        _mixMoisture = Mathf.Max(0.18f, _mixMoisture - 0.04f);
                    }
                }
                SlottedItem.MixMoisture = _mixMoisture;
                SlottedItem.RefreshVisuals();
                UpdateBowlWaterVisual();
                bool addedClay = item.ClayScoops > 0 && item.GraphiteScoops == 0;
                Destroy(item.gameObject);
                PencilRoomAudio.Instance?.PlayMixSquish(addingWaterOnly ? 0.85f : 0.55f);
                EmitColoredParticles(addingWaterOnly ? new Color(0.32f, 0.72f, 0.88f) : (addedClay ? new Color(0.90f, 0.88f, 0.82f) : new Color(0.15f, 0.15f, 0.17f)), addingWaterOnly ? 9 : 6);
                string whatAdded = addingWaterOnly ? "Nước" : (addedClay ? "Đất Sét" : "Than Chì");
                int mPctNow = Mathf.RoundToInt(_mixMoisture * 100f);
                if (rescuedWet)
                    gm.NotifyToast($"Đã thêm {whatAdded} khô chữa nhão! Độ ẩm giảm còn {mPctNow}% ({SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét).", new Color(0.32f, 0.94f, 0.62f));
                else
                    gm.NotifyToast($"Đã đổ thêm {whatAdded} vào bát! ({SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét | Ẩm: {mPctNow}%) — [F / LMB] Nhào!", new Color(0.32f, 0.90f, 0.95f));
                return true;
            }

            if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.PencilWorkpiece)
            {
                if (item.PartKind == RawPartKind.GraphiteRod && SlottedItem.Stage == PencilStage.Grooved)
                {
                    if (Kind == StationKind.ViseAndGroove)
                    {
                        gm.NotifyToast("Hãy bấm [E] lấy gỗ đã đục mang sang Trạm 3 (Keo & Ép) đặt trước rồi mới gắn ruột chì!", new Color(0.96f, 0.72f, 0.28f));
                        return false;
                    }
                    if (SlottedItem.IsWoodRuined)
                    {
                        gm.NotifyToast("Phôi gỗ đã nứt vỡ — hãy lấy ra vứt vào Thùng Phế Liệu [E]!", new Color(0.95f, 0.30f, 0.25f));
                        return false;
                    }
                    if (item.IsLeadBrittle)
                    {
                        item.RemainingLeads = Mathf.Max(0, item.RemainingLeads - 1);
                        bool trayEmpty = item.RemainingLeads <= 0;
                        if (trayEmpty) Destroy(item.gameObject);
                        else item.RefreshVisuals();
                        PencilRoomAudio.Instance?.PlayCrackError();
                        gm.Player?.AddCameraImpulse(0.015f);
                        EmitColoredParticles(item.BakeOutcome == LeadBakeOutcome.Underbaked ? new Color(0.45f, 0.45f, 0.48f) : new Color(0.08f, 0.08f, 0.10f), 14);
                        if (item.BakeOutcome == LeadBakeOutcome.Underbaked)
                        {
                            gm.TriggerImpactStamp("CHÌ BỞ NÁT VỤN! (THIẾU NHIỆT/GIỜ)", new Color(0.96f, 0.42f, 0.22f), false, true);
                            gm.NotifyToast($"Chì nung thiếu nhiệt hoặc thiếu giờ nên bở nát vụn! {(trayEmpty ? "Khay đã hết chì." : $"Còn {item.RemainingLeads}/4 sợi trên khay — vứt thùng phế liệu [E]!")}", new Color(0.98f, 0.45f, 0.26f));
                        }
                        else
                        {
                            gm.TriggerImpactStamp("RẮC!! CHÌ CHÁY GIÒN GÃY VỤN!", new Color(0.96f, 0.24f, 0.20f), false, true);
                            gm.NotifyToast($"Chì bị quá nhiệt / quá giờ hoặc sai tỷ lệ nên giòn gãy! {(trayEmpty ? "Khay đã hết chì." : $"Còn {item.RemainingLeads}/4 sợi — vứt thùng phế liệu [E]!")}", new Color(0.98f, 0.36f, 0.26f));
                        }
                        return trayEmpty;
                    }
                    float diff = Mathf.Abs(item.CutLengthRatio - 0.80f);
                    bool badGroove = SlottedItem.Quality.Straightness < 14 || SlottedItem.Quality.WoodCracked;
                    SlottedItem.Quality.LengthAccuracy = Mathf.Clamp(Mathf.RoundToInt(10f - diff * 24f), 2, 10);
                    SlottedItem.Quality.LeadMisaligned = diff > 0.14f || badGroove;
                    SlottedItem.Quality.CoreAlignment = badGroove
                        ? Mathf.Min(12, SlottedItem.Quality.CoreAlignment)
                        : (SlottedItem.Quality.LeadMisaligned ? 11 : 19);
                    SlottedItem.Grade = item.Grade;
                    SlottedItem.IsFromBox7 = SlottedItem.IsFromBox7 || item.IsFromBox7;
                    SlottedItem.Stage = PencilStage.LeadFitted;
                    SlottedItem.ResetGlueSegs();
                    SlottedItem.RefreshVisuals();
                    SlottedItem.SetLeadCoreAnimOffset(0.055f, 0f, 5f);
                    item.RemainingLeads = Mathf.Max(0, item.RemainingLeads - 1);
                    bool consumedAllLeads = item.RemainingLeads <= 0;
                    if (consumedAllLeads) Destroy(item.gameObject);
                    else item.RefreshVisuals();
                    _leadFitAnimActive = true;
                    _leadFitAnimT = 0f;
                    _leadFitSnapped = false;
                    _leadFitBadGroove = badGroove;
                    _glueLevel = 0f;
                    _glueCoverage = 0f;
                    _glueNozzleX = -0.12f;
                    _glueSegMask = 0;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.008f);
                    EmitColoredParticles(new Color(0.22f, 0.22f, 0.24f), 6);
                    bool onFrontSide = IsPlayerOnFrontWorkSide(gm.Player);
                    if (consumedAllLeads)
                    {
                        if (onFrontSide)
                        {
                            gm.NotifyToast("Đã rút sợi chì cuối cùng đặt vào rãnh gỗ! Bôi keo [LMB] rồi úp nắp.", new Color(0.32f, 0.90f, 0.62f));
                            gm.Player?.EnterFocusMode(this);
                        }
                        else
                        {
                            gm.NotifyToast("Đã lắp lõi chì vào rãnh! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để tra keo!", new Color(0.95f, 0.78f, 0.30f));
                        }
                    }
                    else
                    {
                        gm.NotifyToast($"Đã rút 1 sợi chì {SlottedItem.Grade} đặt vào rãnh gỗ! (Khay trên tay còn {item.RemainingLeads}/4 sợi)", new Color(0.32f, 0.90f, 0.62f));
                    }
                    return consumedAllLeads;
                }
                if (item.IsTopWoodHalf)
                {
                    if (SlottedItem.Stage == PencilStage.Glued)
                    {
                        Destroy(item.gameObject);
                        SlottedItem.Stage = PencilStage.Assembled;
                        if (gm.Profile.HasAutoClamp)
                        {
                            SlottedItem.LiveGlueFill = 0f;
                            SlottedItem.ResetGlueSegs();
                            SlottedItem.RefreshVisuals();
                            _pressClampPending = false;
                            _lidDropT = 1f;
                            _autoClampTimer = 0.55f;
                            SlottedItem.SetTopWoodAnimOffset(0f, 0f);
                            PencilRoomAudio.Instance?.PlayPressClank();
                            gm.Player?.AddCameraImpulse(0.015f);
                            EmitColoredParticles(new Color(0.92f, 0.90f, 0.82f), 10);
                            gm.TriggerImpactStamp("KẸP TỰ ĐỘNG ÉP KHÍT!", new Color(0.30f, 0.92f, 0.55f), true);
                            gm.NotifyToast("ÉP NẮP GỖ XONG! Lấy phôi [E] qua Trạm 4 (Tiện tròn bút chì).", new Color(0.30f, 0.92f, 0.55f));
                        }
                        else
                        {
                            // Keep white glue visible inside the unpressed gap until the player actually cranks the press down!
                            SlottedItem.LiveGlueFill = Mathf.Max(0.75f, SlottedItem.LiveGlueFill);
                            SlottedItem.RefreshVisuals();
                            SlottedItem.SetTopWoodAnimOffset(0.072f, 14f);
                            _pressClampPending = true;
                            _pressState = PressCycleState.Tightening;
                            _pressClampProgress = 0f;
                            _pressLockedForce = 0f;
                            _pressCureProgress = 0f;
                            _pressWasHeld = false;
                            _pressHeavyCuePlayed = false;
                            _pressCrackWarnPlayed = false;
                            _lidDropT = 0f;
                            _lidDroppedFx = false;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                            if (IsPlayerOnFrontWorkSide(gm.Player))
                            {
                                gm.TriggerImpactStamp("ÚP NẮP GỖ! QUAY TAY CẦM ÉP", new Color(0.32f, 0.92f, 0.58f), true);
                                gm.Player?.EnterFocusMode(this);
                                gm.NotifyToast("Pha 3: Nắm TAY CẦM xoay theo chiều kim đồng hồ -> thấy NẶNG CHẮC TAY thì bấm [Space] khóa kẹp chờ keo khô!", new Color(0.95f, 0.84f, 0.34f));
                            }
                            else
                            {
                                gm.TriggerImpactStamp("NẮP ĐẶT HỜ (CHƯA ÉP) — RA MẶT TRƯỚC!", new Color(0.96f, 0.72f, 0.24f), false);
                                gm.NotifyToast("2 nửa gỗ mới đặt hờ chưa ép! Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để quay tay cầm ép!", new Color(0.95f, 0.78f, 0.30f));
                            }
                        }
                        return true;
                    }
                    if (SlottedItem.Stage == PencilStage.LeadFitted)
                    {
                        gm.NotifyToast("Chưa bôi keo! Giữ [LMB] + Di chuột Trái/Phải rải keo dọc rãnh trước.", new Color(0.96f, 0.72f, 0.25f));
                        return false;
                    }
                }
                if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.Glued && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock)
                {
                    gm.NotifyToast("Khối gỗ chưa tạo rãnh! Đem lên Trạm 1 (Kẹp Ê-tô) cắt rãnh trước rồi mới úp lên!", new Color(0.95f, 0.55f, 0.25f));
                    return false;
                }
                if (item.PartKind == RawPartKind.FerruleKit && SlottedItem.Stage == PencilStage.Painted)
                {
                    if (Kind != StationKind.InspectionTray)
                    {
                        gm.NotifyToast("Đem bút đã sơn sang Bàn 6 (Gắn Tẩy, Chuốt & Soi) đặt trước rồi mới gắn vòng đồng & tẩy!", new Color(0.96f, 0.72f, 0.28f));
                        return false;
                    }
                    Destroy(item.gameObject);
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = 10;
                    SlottedItem.RefreshVisuals();
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.012f);
                    EmitColoredParticles(new Color(0.95f, 0.82f, 0.32f), 8);
                    gm.TriggerImpactStamp("GẮN TẨY & VÒNG ĐỒNG 10/10!", new Color(0.98f, 0.80f, 0.25f), true);
                    if (!SlottedItem.IsTipSharpened)
                    {
                        _sharpenerInserted = false;
                        _sharpenerInsertT = 0f;
                        _sharpenerDragActive = false;
                        _sharpenerTipStress = 0f;
                        _sharpenerRpmDeg = 0f;
                        _sharpenerBaseCaptured = false;
                        CaptureSharpenerBaseline(SlottedItem);
                        gm.Player?.EnterFocusMode(this);
                        gm.NotifyToast("Đã gắn tẩy xong! [LMB / Space] đút bút vào lỗ, quay tay gọt thỏa thích, [Space / RMB] rút ra soi, [F] Xong!", new Color(0.32f, 0.94f, 0.60f));
                    }
                    else
                    {
                        gm.InspectPencilItem(SlottedItem);
                    }
                    return true;
                }
            }

            if (SlottedItem != null)
            {
                gm.NotifyToast(BuildSlottedBusyMessage(SlottedItem), new Color(0.95f, 0.65f, 0.25f));
                return false;
            }

            if (Kind == StationKind.GraphiteCutter && item.PartKind == RawPartKind.PowderPouch && _catchTrayItem != null && _catchTrayItem.RemainingLeads >= 4)
            {
                gm.NotifyToast("Khay gốm đã đầy 4/4 thanh chì sống! Tay không bấm [E] nhấc khay 2 tay đem vào [Lò Nung] trước.", new Color(0.96f, 0.72f, 0.25f));
                return false;
            }

            if (!IsValidPartForStation(item, gm))
            {
                NotifyWrongStation(item, gm);
                return false;
            }

            // Stage 4: Putting Prop_LeadTray into Brick Furnace requires Heat-Resistant Gloves!
            if (Kind == StationKind.LeadKiln && item.PartKind == RawPartKind.UnfiredLeadRod)
            {
                if (gm != null && gm.Player != null && !gm.Player.IsWearingHeatGloves)
                {
                    FurnaceController.TriggerBurnHazard(gm.Player, "BỎNG TAY! Hãy đeo Bao tay chống nóng trên góc bàn inox trước khi đưa khay chì vào lò!");
                    return false;
                }
                var fCtrlPre = GetComponentInChildren<FurnaceController>(true);
                if (fCtrlPre != null && fCtrlPre.IsAnimating)
                    return false;
            }

            Vector3 trayStartWorldPos = item.transform.position;

            SlottedItem = item;
            item.IsClamped = true;
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            item.transform.SetParent(SlotAnchor, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            ResetMiniState();
            if (Kind == StationKind.GraphiteCutter && item.PartKind == RawPartKind.PowderPouch)
            {
                _selectedGrade = item.Grade;
                float gRatio = item.GraphiteScoops / (float)Mathf.Max(1, item.GraphiteScoops + item.ClayScoops);
                _mixGraphiteRatio = Mathf.Clamp(gRatio, 0.15f, 0.92f);
                item.GraphiteRatio = _mixGraphiteRatio;
                _mixMoisture = item.WaterScoops > 0 ? Mathf.Clamp(item.MixMoisture, 0.45f, 0.65f) : 0.14f;
                item.MixMoisture = _mixMoisture;
                _kneadHomogeneity = Mathf.Clamp01(item.MixHomogeneity);
                item.IsKneadingInBowl = true;
                item.LiveKneadSquish = 0.1f;
                item.RefreshVisuals();
                int mPctInit = Mathf.RoundToInt(_mixMoisture * 100f);
                gm.NotifyToast($"Đã đổ vào bát ({item.GraphiteScoops} Than : {item.ClayScoops} Sét | Ẩm: {mPctInit}%)! Cầm Can nước đổ đủ ẩm (35%–75%) rồi [F / LMB] nhào!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.LeadKiln && item.PartKind == RawPartKind.UnfiredLeadRod)
            {
                _kilnBakeProgress = 0f;
                _kilnBakeElapsed = 0f;
                _kilnInTargetZoneSec = 0f;
                _kilnOverheatSec = 0f;
                _kilnOverheat = 0f;
                _kilnDoneBellPlayed = false;
                var targetZone = FurnaceController.GetTargetZoneForFormula(item.GraphiteScoops, item.ClayScoops);
                var fCtrl = GetComponentInChildren<FurnaceController>(true);
                if (fCtrl != null)
                {
                    _kilnInsertingWithAnim = true;
                    _kilnAutoBaking = false;
                    item.transform.position = trayStartWorldPos;
                    fCtrl.StartChainedTrayInsert(item.transform, trayStartWorldPos, SlotAnchor, () =>
                    {
                        _kilnInsertingWithAnim = false;
                        _kilnDoorClosed = true;
                        _kilnAutoBaking = true;
                        UIManager.GetOrCreate().ShowNotification($"Đã đưa khay vào lò & chốt cửa! Giữ kim nhiệt trong vùng {FurnaceController.GetZoneLabel(targetZone)} trong 18 giây (≥70%)!", ToastType.Info, 3.8f);
                    });
                }
                else
                {
                    _kilnDoorClosed = true;
                    _kilnAutoBaking = true;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    UIManager.GetOrCreate().ShowNotification($"Bắt đầu nung 18s! Giữ kim nhiệt trong vùng {FurnaceController.GetZoneLabel(targetZone)}!", ToastType.Info, 3.5f);
                }
            }
            else if (Kind == StationKind.GlueAndPress && item.Stage == PencilStage.Grooved)
            {
                gm.NotifyToast("Đã đặt gỗ có rãnh lên Trạm 3! Mang [Lõi Chì đã nung] lại bấm [E] để gắn vào rãnh.", new Color(0.30f, 0.88f, 0.95f));
            }
            else if (Kind == StationKind.GlueAndPress && item.Stage == PencilStage.LeadFitted)
            {
                item.ResetGlueSegs();
                _glueNozzleX = -0.12f;
                if (IsPlayerOnFrontWorkSide(gm.Player))
                {
                    gm.Player?.EnterFocusMode(this);
                    gm.NotifyToast("Pha 2: Giữ [LMB] + Di chuột Trái/Phải rải keo phủ đủ 10/10 đốt!", new Color(0.95f, 0.84f, 0.34f));
                }
                else
                {
                    gm.NotifyToast("Đã đặt phôi lên Trạm 3! Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để tra keo!", new Color(0.95f, 0.78f, 0.30f));
                }
            }
            else if (Kind == StationKind.TrimAndSand && (item.Stage == PencilStage.Assembled || item.Stage == PencilStage.Trimmed))
            {
                item.IsLatheRounding = true;
                item.ResetLatheSegs();
                item.RefreshVisuals();
                _sandSlideX = -0.11f;
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Trạm 4 (Tiện tròn): Giữ [Chuột trái] quay bút + Di chuột Trái/Phải bào tròn hết thân gỗ!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.PaintAndFerrule && item.Stage == PencilStage.Sanded)
            {
                item.IsLivePainting = true;
                if (!item.HasCustomPaintedTexture)
                    item.ResetPaintCanvas();
                _paintLoad = item.LivePaintCoverage01;
                item.RefreshVisuals();
                _brushSweepX = 0f;
                _isHoldingPaintBrush = false;
                _brushInkAmount = 0f;
                _brushPress01 = 0f;
                _brushDippingNow = false;
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Trạm 5: Click [Chuột trái] cầm CỌ SƠN bên phải -> Nhúng vào 1 trong 6 LON MÀU bên trái rồi tô lên thân bút!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.ViseAndGroove)
            {
                if (!item.WoodPropsInitialized)
                    item.InitializeWoodPropertiesForDay(gm.Profile.Day);
                _viseClamped = false;
                item.IsClamped = false;
                var bv = GetBenchVise();
                if (bv != null) bv.SetClampProgress01(0f);
                item.WoodGrainAngleDeg = 0f;
                item.LiveViseYawOffset = 0f;
                item.RefreshVisuals();
                if (item.Stage == PencilStage.RawBlock)
                    gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Đã đặt gỗ ngang lên Ê-tô! Giữ [Chuột trái] (hoặc [D]) vặn tay quay siết chặt kẹp trước khi đục!", new Color(0.95f, 0.84f, 0.34f));
            }
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);

            if (Kind == StationKind.InspectionTray)
            {
                if (item.Stage == PencilStage.Painted)
                {
                    gm.NotifyToast("Đã đặt bút lên Bàn 6! Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào trước rồi chuốt nhọn!", new Color(0.96f, 0.84f, 0.34f));
                }
                else if (CanUseSharpener)
                {
                    _sharpenerInserted = false;
                    _sharpenerInsertT = 0f;
                    _sharpenerDragActive = false;
                    _sharpenerTipStress = 0f;
                    _sharpenerRpmDeg = 0f;
                    _sharpenerBaseCaptured = false;
                    CaptureSharpenerBaseline(item);
                    gm.Player?.EnterFocusMode(this);
                    gm.NotifyToast("Bàn 6: Click [LMB / Space] đút bút vào lỗ, quay tay gọt thỏa thích, [Space / RMB] rút ra soi, [F] Xong!", new Color(0.96f, 0.84f, 0.34f));
                }
                else
                {
                    gm.InspectPencilItem(item);
                }
            }

            return true;
        }

        private void ResetMiniState()
        {
            _workProgress = 0f;
            _pressure = 0.55f;
            _basePressure = 0.55f;
            _sharpenerInserted = false;
            _sharpenerInsertT = 0f;
            _sharpenerDragActive = false;
            _sharpenerVibeTimer = 0f;
            _sharpenerTipStress = 0f;
            _sharpenerRpmDeg = 0f;
            _sharpenerFeelCue = "";
            _sharpenerBaseCaptured = false;
            _knifePosX = 0.13f;
            _knifePosZ = 0f;
            _knifeDir = -1f;
            _carvePauseTimer = 0f;
            _bladeAngleDeg = 0f;
            _bladeSpeed = 0f;
            _bladeVibration = 0f;
            _warnedKnotSeg = -1;
            _lastKnotTickTime = 0f;
            _knotOverload = 0f;
            _weakOverload = 0f;
            _dampTearAccum = 0f;
            _slipWarnCooldown = 0f;
            _bladeStuck = false;
            _groovePassesDone = 0;
            _deviationCount = 0;
            _viseClamped = false;
            _activelyCuttingWood = false;
            _curlAccum = 0f;
            _knotPosX = Random.Range(-0.04f, 0.05f);

            _mixGraphiteRatio = 0.60f;
            _mixMoisture = 0.50f;
            _kneadHomogeneity = 0f;
            _bakeryStage = 0;
            _rollProgress = 0f;
            _rollPinPhase = 0f;
            _rollPinOffsetZ = 0f;
            _rollDropT = 0f;
            _doughTransferT = 1f;
            _doughLandedFxPlayed = false;
            _kilnAutoBaking = false;
            _kilnExtractActive = false;
            _kilnTraySlideT = 0f;
            _kilnBakeElapsed = 0f;
            _kilnInTargetZoneSec = 0f;
            _kilnOverheatSec = 0f;
            _kilnInsertingWithAnim = false;
            _kilnExtractingWithAnim = false;
            if (_bowlWaterDiscTr != null) _bowlWaterDiscTr.gameObject.SetActive(false);
            _leadFitAnimActive = false;
            _leadFitAnimT = 0f;
            _leadFitSnapped = false;
            _pestleAngle = 0f;
            _pestlePlunge = 0f;

            _kilnDoorClosed = false;
            _kilnTempC = 220f;
            _kilnPower = 0.35f;
            _kilnBakeProgress = 0f;
            _kilnOverheat = 0f;
            _kilnDoneBellPlayed = false;

            _glueLevel = 0f;
            _glueCoverage = 0f;
            _glueNozzleX = -0.10f;
            _glueNozzleZ = 0f;
            _glueSegMask = 0;
            _isHoldingGlueBottle = false;
            _isSqueezingGlue = false;
            _isSqueezingInAir = false;
            _glueStream01 = 0f;
            _pressClampPending = false;
            _pressState = PressCycleState.None;
            _pressClampProgress = 0f;
            _pressLockedForce = 0f;
            _pressCureProgress = 0f;
            _pressVisualProgress = 0f;
            _pressHoldImpactTimer = 0f;
            _autoClampTimer = 0f;
            _pressRumbleAmp = 0f;
            _isGrabbingPressHandle = false;
            _pressHeavyCuePlayed = false;
            _pressCrackWarnPlayed = false;
            _lidDropT = 1f;
            _lidDroppedFx = false;
            _pressWasHeld = false;

            _rollAngleDeg = 0f;
            _sectorMask = 0;
            _sandSlideX = 0f;
            _idleSpotTime = 0f;
            _sandTotalLoad = 0f;

            _paintLoad = 0f;
            _paintFlow = 0.80f;
            _brushSweepX = 0f;
            _dipAnimTimer = 0f;
            _isHoldingPaintBrush = false;
            _brushInkAmount = 0f;
            _brushPress01 = 0f;
            _brushVelX = 0f;
            _brushDippingNow = false;
            _brushDipPotIdx = -1;
            _brushActionMode = 0;
            _mixSessionActive = false;
            _brushUsingMixedColor = false;
            _usedCustomMixedPaint = false;
            _paintedSpiralTravel = 0f;
            _paintDripCount = 0;
            _paintDripCooldown = 0f;
            _hoveredPaintZoneLabel = "";
            _crimpPending = false;
            _crimpPos = 0f;
            _crankAngleDeg = 0f;
            _sharpenerInserted = false;
            _sharpenerInsertT = 0f;
            _sharpenerDragActive = false;
            _sharpenerVibeTimer = 0f;
            _liveWarning = "";
            _warningTimer = 0f;

            CaptureToolOrigin();
            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos;
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot;
            }
            if (PressScrewSpinPivot != null && _capturedScrewOrigin)
                PressScrewSpinPivot.localRotation = _baseScrewLocalRot;
        }

        private bool IsValidPartForStation(PencilItem item, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.ViseAndGroove => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GraphiteCutter => item.PartKind == RawPartKind.PowderPouch,
                StationKind.LeadKiln => item.PartKind == RawPartKind.UnfiredLeadRod,
                StationKind.GlueAndPress => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined && item.Stage >= PencilStage.Grooved,
                StationKind.TrimAndSand => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined && item.Stage >= PencilStage.Assembled,
                StationKind.PaintAndFerrule => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined && item.Stage >= PencilStage.Sanded,
                StationKind.InspectionTray => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined,
                StationKind.GrooveMachine => gm.Profile.HasGrooveMachine && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock,
                StationKind.GraphiteMachine => gm.Profile.HasGraphiteMachine && (item.PartKind == RawPartKind.PowderPouch || item.PartKind == RawPartKind.UnfiredLeadRod),
                _ => false
            };
        }

        private static string BuildSlottedBusyMessage(PencilItem slotted)
        {
            if (slotted == null) return "Trạm đang bận! Tay không bấm [E] nhấc ra trước.";
            if (slotted.PartKind == RawPartKind.PowderPouch)
                return "Cối đang có bột nhào! Nhào xong bấm [Space], hoặc tay không [E] lấy ra.";
            if (slotted.PartKind == RawPartKind.UnfiredLeadRod)
                return "Lò đang có Thanh Chì Sống! Bấm [F] đốt lò & nung chín 820–980°C!";
            if (slotted.PartKind != RawPartKind.PencilWorkpiece)
                return "Trạm đang có phôi! Tay không bấm [E] nhấc phôi ra trước.";

            return slotted.Stage switch
            {
                PencilStage.RawBlock => "Trên trạm đang có gỗ thô — Giữ [LMB] + Kéo chuột cắt 3 đường, hoặc [E] lấy ra.",
                PencilStage.Grooved => "Trên trạm đang có gỗ đã cắt rãnh — cần lắp Thanh Graphite [E]!",
                PencilStage.LeadFitted => "Trên trạm đang có phôi — Giữ [LMB] + Di chuột bôi keo!",
                PencilStage.Glued => "Phôi đã bôi keo — lấy [GỖ CEDAR], tạo rãnh ở Trạm 1 rồi úp lên!",
                PencilStage.Assembled or PencilStage.Trimmed => "Nắp gỗ ĐÃ ÉP XONG! Thả vật trên tay [E] rồi nhấc phôi qua Trạm 4.",
                PencilStage.Sanded => "Đã mài nhẵn 360° xong! Thả đồ rồi lấy phôi qua Trạm 5 (Sơn).",
                PencilStage.Painted => "Đã sơn xong — hãy lấy [TẨY & VÒNG] bấm [E] gắn vào đuôi bút!",
                _ => "Bút đã xong! Tay không bấm [E] lấy sang Khay Kiểm Tra."
            };
        }

        private void NotifyWrongStation(PencilItem item, PencilRoomGameManager gm)
        {
            string msg;
            if (item.IsWoodRuined)
                msg = "Phôi bút đã bị ép nát vỡ / hỏng! Hãy mang vứt vào Thùng Phế Liệu (màu xanh) bằng [E]!";
            else if (item.PartKind == RawPartKind.PowderPouch)
                msg = "Gói Bột Chì & Đất Sét: Đặt vào cối Trạm 2 (Nhào & Nặn Chì) bằng [E]!";
            else if (item.PartKind == RawPartKind.UnfiredLeadRod)
                msg = "Thanh Chì Sống chưa nung! Đặt vào [Lò Nung Chì] bên trái bàn để nung chín!";
            else if (item.PartKind == RawPartKind.GraphiteRod)
                msg = "Thanh Graphite đã nung: Lắp thẳng vào gỗ đã tạo rãnh ở Trạm 1 (hoặc cầm rãnh gỗ trên bàn)!";
            else if (item.PartKind == RawPartKind.FerruleKit)
                msg = "Bộ Tẩy & Ferrule: Sơn xong ở Trạm 5 rồi mới gắn vào đuôi bút!";
            else
            {
                msg = item.Stage switch
                {
                    PencilStage.RawBlock => "Khối gỗ thô: Cần cắt rãnh ở Trạm 1 (Kẹp Ê-tô) trước!",
                    PencilStage.Grooved => "Gỗ đã tạo rãnh: Lắp lõi chì vào đây HOẶC đem úp làm nắp lên phôi đã bôi keo ở Trạm 3!",
                    PencilStage.LeadFitted => "Đã lắp lõi chì: Mang qua Trạm 3 (Keo & Ép Nắp)!",
                    PencilStage.Glued => "Đã bôi keo: Lấy khối gỗ tạo rãnh ở Trạm 1 rồi đem úp lên ở Trạm 3!",
                    PencilStage.Assembled or PencilStage.Trimmed => "Thân bút mới ghép: Mang qua Trạm 4 (Mài 360°)!",
                    PencilStage.Sanded => "Thân bút đã mài nhẵn: Mang qua Trạm 5 (Sơn & Gắn Tẩy)!",
                    PencilStage.Painted => "Đã sơn xong: Lấy Bộ Tẩy & Vòng Kim Loại gắn vào Trạm 5!",
                    _ => "Không thể đặt vật phẩm này vào trạm hiện tại."
                };
            }
            gm.NotifyToast(msg, new Color(0.96f, 0.72f, 0.28f));
        }

        private void PlaceOnDeliveryTray(PencilItem item)
        {
            item.IsClamped = true;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            item.transform.SetParent(SlotAnchor, false);
            int idx = TrayItems.Count;
            // Pencils are 0.30m long along X -> arrange parallel side-by-side along Z so multiple finished pencils NEVER overlap!
            int row = idx % 6;
            int stack = idx / 6;
            item.transform.localPosition = new Vector3(0f, stack * 0.048f, -0.145f + row * 0.058f);
            item.transform.localRotation = Quaternion.identity;
            TrayItems.Add(item);
        }

    }
}

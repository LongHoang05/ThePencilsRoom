using UnityEngine;
using UnityEngine.InputSystem;
using ThePencilRoom.UI;

namespace ThePencilRoom
{
    public partial class PlayerController : MonoBehaviour
    {
        private void UpdateRaycast()
        {
            HoveredItem = null;
            HoveredStation = null;
            HoveredDrawer = null;
            HoveredFurnacePart = null;
            HoveredTongs = null;
            HoveredGloves = null;
            if (CameraTransform == null) return;

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, 3.8f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                var item = hit.collider.GetComponentInParent<PencilItem>();
                if (item != null)
                {
                    if (item == HeldItem) continue;
                    if (HoveredItem == null) HoveredItem = item;
                }

                var furnacePart = hit.collider.GetComponent<FurnaceInteractTrigger>();
                if (furnacePart != null && HoveredFurnacePart == null)
                {
                    HoveredFurnacePart = furnacePart;
                }

                var gloves = hit.collider.GetComponentInParent<FurnaceHeatGlovesPickup>();
                if (gloves != null && HoveredGloves == null)
                {
                    HoveredGloves = gloves;
                }

                var tongs = hit.collider.GetComponentInParent<FurnaceTongsAnimator>();
                if (tongs != null && HoveredTongs == null)
                {
                    HoveredTongs = tongs;
                }

                var drawer = hit.collider.GetComponentInParent<WorkshopDrawerController>();
                if (drawer != null && HoveredDrawer == null)
                {
                    HoveredDrawer = drawer;
                }

                var st = hit.collider.GetComponentInParent<WorkStation>();
                if (st != null && HoveredStation == null)
                {
                    HoveredStation = st;
                    HoveredHitPoint = hit.point;
                }

                // Stop raycast only at solid room walls/floor/door, not held items or workbench surface
                string n = hit.collider.name;
                if (n.StartsWith("Wall_") || n.StartsWith("Floor_") || n == "DoorLeaf")
                    break;
            }

            // Assistive spherecast fallback if crosshair slightly misses small loose parts on floor/desk
            if (HoveredItem == null && HoveredStation == null && HoveredFurnacePart == null && Physics.SphereCast(ray, 0.14f, out RaycastHit sHit, 3.6f))
            {
                var item = sHit.collider.GetComponentInParent<PencilItem>();
                if (item != null && item != HeldItem) HoveredItem = item;
                HoveredStation = sHit.collider.GetComponentInParent<WorkStation>();
                if (HoveredStation != null) HoveredHitPoint = sHit.point;
            }
        }

        private void HandleGrabAndInspect(Keyboard kb, Mouse mouse, PencilRoomGameManager gm)
        {
            IsInspecting = HeldItem != null && mouse != null && mouse.rightButton.isPressed && _cursorLocked;

            if (IsInspecting && mouse != null)
            {
                Vector2 md = mouse.delta.ReadValue();
                float rotMult = gm.Profile.AssistMode ? 0.28f : 0.45f;
                _inspectRotOffset = Quaternion.AngleAxis(-md.x * rotMult, CameraTransform.up)
                    * Quaternion.AngleAxis(md.y * rotMult, CameraTransform.right)
                    * _inspectRotOffset;
            }

            // Stage 1: Must open Blue Water Can cap ([F] or [RMB]) first before tilting & pouring into Station 2 Mixing Bowl ([Hold LMB])!
            if (!IsFocusMode && IsHoldingWaterCan)
            {
                bool openCapPressed = (kb != null && kb.fKey.wasPressedThisFrame)
                    || (mouse != null && mouse.rightButton.wasPressedThisFrame);
                if (openCapPressed && !IsHeldWaterCanCapOpen)
                {
                    CaptureWaterCanRefs();
                    IsHeldWaterCanCapOpen = true;
                    _waterCanCapOpenTime = Time.time;
                    _heldWaterCanCapAnim?.PlayOpenCapAnimation();
                    TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                    UIManager.GetOrCreate().ShowNotification("Đã vặn bật nắp can nước! Giữ [Chuột trái] lên Bát trộn Trạm 2 để đổ nước.", ToastType.Success, 3.0f);
                }
            }

            bool lookingAtStation2 = HoveredStation != null && HoveredStation.Kind == StationKind.GraphiteCutter;
            bool capReadyToPour = IsHeldWaterCanCapOpen && (Time.time - _waterCanCapOpenTime >= 0.32f);
            bool tryingPourClosed = !IsFocusMode && IsHoldingWaterCan && !IsHeldWaterCanCapOpen && mouse != null && mouse.leftButton.wasPressedThisFrame && lookingAtStation2;
            if (tryingPourClosed)
            {
                _waterCanBlockedShake = 1f;
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f);
                UIManager.GetOrCreate().ShowNotification("Can nước đang ĐÓNG NẮP! Bấm [F] hoặc [Chuột phải] để mở nắp trước khi đổ!", ToastType.Warning, 3.0f);
            }
            _waterCanBlockedShake = Mathf.MoveTowards(_waterCanBlockedShake, 0f, Time.deltaTime * 4.5f);

            bool pouringWaterNow = !IsFocusMode && IsHoldingWaterCan && capReadyToPour && mouse != null && mouse.leftButton.isPressed && lookingAtStation2;
            _waterPourTilt01 = Mathf.MoveTowards(_waterPourTilt01, pouringWaterNow ? 1f : 0f, Time.deltaTime * 5.8f);
            if (HeldWaterCanVisual != null && HeldWaterCanVisual.activeSelf && _waterCanBaseRotCaptured)
            {
                float slosh = pouringWaterNow ? Mathf.Sin(Time.time * 10.5f) * 3.2f : 0f;
                float shake = _waterCanBlockedShake > 0.01f ? Mathf.Sin(Time.time * 48f) * 9f * _waterCanBlockedShake : 0f;
                Vector3 pourOffset = new Vector3(-0.15f, 0.08f, 0.12f) * _waterPourTilt01;
                HeldWaterCanVisual.transform.localPosition = _waterCanBasePos + pourOffset;
                HeldWaterCanVisual.transform.localRotation = _waterCanBaseRot * Quaternion.Euler(20f * _waterPourTilt01, -18f * _waterPourTilt01, 78f * _waterPourTilt01 + slosh + shake);
            }
            if (pouringWaterNow)
            {
                HoveredStation.PourWaterContinuous(Time.deltaTime, gm);
                UpdateWaterPourStreamVisual(true, HoveredStation.GetStation2MortarWorldPos());
                float m01 = HoveredStation.Station2Moisture01;
                int mPct = Mathf.RoundToInt(m01 * 100f);
                string mTag = m01 < 0.35f ? $"{mPct}% (KHÔ)" : (m01 <= 0.75f ? $"{mPct}% (CHUẨN)" : $"{mPct}% (NHÃO!)");
                ThePencilRoom.UI.WorkshopHUDManager.Instance?.UpdateProgress("Đang đổ nước vào bát trộn...", m01, mTag);
                _wasShowingWaterHud = true;
            }
            else
            {
                UpdateWaterPourStreamVisual(false, Vector3.zero);
                if (_wasShowingWaterHud)
                {
                    _wasShowingWaterHud = false;
                    ThePencilRoom.UI.WorkshopHUDManager.Instance?.HideProgress();
                }
            }

            // Quick stow held tool (Tongs or Water Can) with [Q] so player never gets stuck!
            if (kb != null && kb.qKey.wasPressedThisFrame && !IsFocusMode)
            {
                if (IsHoldingWaterCan)
                {
                    SetHoldingWaterCan(false);
                    UIManager.GetOrCreate().ShowNotification("Đã đặt lại Can nước lên pallet.", ToastType.Info);
                    return;
                }
                if (IsHoldingTongs)
                {
                    SetHoldingTongs(false);
                    UIManager.GetOrCreate().ShowNotification("Đã đặt lại Kẹp sắt cạnh lò nung.", ToastType.Info);
                    return;
                }
            }

            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                // Never accidentally pick up / exit while actively inside Focus Mode! (Use [Esc] to exit Focus Mode.)
                if (IsFocusMode) return;

                // Heat Gloves pickup/toggle takes priority when looking directly at the leather gloves!
                if (HoveredGloves != null)
                {
                    HoveredGloves.Interact(this);
                    TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                    return;
                }

                // World Blacksmith Tongs stand pickup / put back!
                if (HoveredTongs != null && HoveredTongs.IsWorldStandTongs)
                {
                    HoveredTongs.InteractWorldPickup(this);
                    return;
                }

                // Prioritize Furnace per-part triggers (Door, Latch, AshDrawer, AshClue, Firebox, FirewoodPile)
                // unless the player is carrying an UnfiredLeadRod tray OR taking a baked GraphiteRod out of Station_LeadKiln.
                bool carryingLeadForKiln = HeldItem != null && HeldItem.PartKind == RawPartKind.UnfiredLeadRod;
                bool takingBakedTrayFromKiln = HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln
                    && HoveredStation.SlottedItem != null && HoveredStation.SlottedItem.PartKind == RawPartKind.GraphiteRod
                    && !IsHoldingFirewood && HeldItem == null;
                if (HoveredFurnacePart != null && !carryingLeadForKiln && !takingBakedTrayFromKiln)
                {
                    HoveredFurnacePart.InteractPrimary(this);
                    return;
                }

                if (IsHoldingFirewood)
                {
                    // Generous fallback: if looking anywhere at the Brick Furnace while carrying a firewood log with tongs, feed directly!
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln)
                    {
                        var fCtrl = HoveredStation.GetComponentInChildren<FurnaceController>(true);
                        if (fCtrl != null)
                        {
                            fCtrl.TryFeedFirewood(this);
                            return;
                        }
                    }
                    DropHeldFirewood();
                    return;
                }

                if (IsHoldingWaterCan)
                {
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.GraphiteCutter)
                    {
                        if (!IsHeldWaterCanCapOpen)
                            UIManager.GetOrCreate().ShowNotification("Can nước đang ĐÓNG NẮP! Bấm [F] hoặc [Chuột phải] để mở nắp trước khi đổ!", ToastType.Warning, 2.8f);
                        else
                            UIManager.GetOrCreate().ShowNotification("Giữ [Chuột trái] để nghiêng can đổ nước vào bát! (Bấm [Q] đặt lại can)", ToastType.Info, 2.5f);
                        return;
                    }
                    SetHoldingWaterCan(false);
                    UIManager.GetOrCreate().ShowNotification("Đã đặt lại Can nước lên pallet.", ToastType.Info);
                    return;
                }

                if (IsHoldingTongs)
                {
                    // Allow opening/closing the Brick Furnace door even if player aims at the outer furnace frame while holding tongs!
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln)
                    {
                        var fCtrlT = HoveredStation.GetComponentInChildren<FurnaceController>(true);
                        if (fCtrlT != null)
                        {
                            fCtrlT.InteractPart(FurnacePartType.Door, this);
                            return;
                        }
                    }
                    SetHoldingTongs(false);
                    UIManager.GetOrCreate().ShowNotification("Đã cất Kẹp sắt lại cạnh lò nung.", ToastType.Info);
                    return;
                }

                if (HeldItem != null)
                {
                    // Only combine directly on loose (unclamped) items; items inside a WorkStation MUST go through TryAcceptHeldItem
                    // so Station 3 always triggers Lead Fit / Glue / Screw Press and Station 6 triggers Ferrule Crimp!
                    if (HoveredItem != null && !HoveredItem.IsClamped && HoveredStation == null && TryCombineHeldOntoHovered(gm))
                        return;

                    // Check if placing held item cleanly into a hovered WorkStation slot!
                    if (HoveredStation != null && HoveredStation.TryAcceptHeldItem(HeldItem, gm))
                    {
                        bool isScrap = HoveredStation.Kind == StationKind.ScrapBin;
                        ReleaseHeldReference();
                        TriggerHandAction(isScrap ? HandActionAnimType.TossDrop : HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                        return;
                    }

                    // Otherwise release physically onto desk/floor
                    DropHeldItem();
                }
                else
                {
                    // Clamp/release non-stand tongs when looking directly at them
                    if (HoveredTongs != null && !HoveredTongs.IsWorldStandTongs && HoveredItem == null)
                    {
                        HoveredTongs.ToggleClamp();
                        TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                        return;
                    }

                    // Pick up Blue Water Can directly when interacting with Supply_Water (cap starts CLOSED — open with [F / RMB] before pouring!)
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.SupplyWater)
                    {
                        SetHoldingWaterCan(true);
                        PencilRoomAudio.Instance?.PlayWoodBump(0.65f);
                        UIManager.GetOrCreate().ShowNotification("Đã cầm Can nước xanh (Đang đóng nắp) — Bấm [F] hoặc [Chuột phải] mở nắp rồi giữ [Chuột trái] đổ vào bát!", ToastType.Info, 3.6f);
                        return;
                    }

                    // Open/close wooden workbench drawer when looking directly at it
                    if (HoveredDrawer != null && HoveredItem == null)
                    {
                        HoveredDrawer.ToggleDrawer();
                        TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                        return;
                    }

                    // Pick up loose physical item OR ask WorkStation.TryTakeItem (enforces clamp/kiln locks!)
                    if (HoveredItem != null && !HoveredItem.IsClamped)
                    {
                        GrabItem(HoveredItem);
                    }
                    else if (HoveredStation != null)
                    {
                        if (HoveredStation.Kind == StationKind.LeadKiln && HoveredStation.SlottedItem == null)
                        {
                            var fCtrlEmpty = HoveredStation.GetComponentInChildren<FurnaceController>(true);
                            if (fCtrlEmpty != null)
                            {
                                fCtrlEmpty.InteractPart(FurnacePartType.Door, this);
                                return;
                            }
                        }
                        if (HoveredStation.Kind == StationKind.LoreClueProp)
                        {
                            TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.Point);
                            gm.InteractLoreClue(HoveredStation.LoreIndex);
                            return;
                        }
                        bool isScoopSupply = HoveredStation.Kind == StationKind.SupplyGraphite
                            || HoveredStation.Kind == StationKind.SupplyClay
                            || HoveredStation.Kind == StationKind.SupplyWater;
                        var spawned = HoveredStation.TryTakeItem(gm);
                        if (spawned != null)
                            GrabItem(spawned, isScoopSupply ? HandActionAnimType.ScoopAction : HandActionAnimType.ReachGrab);
                    }
                }
            }
        }

        private bool TryCombineHeldOntoHovered(PencilRoomGameManager gm)
        {
            if (HeldItem == null || HoveredItem == null || HoveredItem.IsClamped) return false;
            if (HoveredItem.PartKind != RawPartKind.PencilWorkpiece) return false;

            if (HeldItem.PartKind == RawPartKind.GraphiteRod && HoveredItem.Stage == PencilStage.Grooved)
            {
                if (HoveredItem.IsWoodRuined)
                {
                    gm.NotifyToast("Phôi gỗ đã nứt vỡ hoàn toàn — hãy vứt vào Thùng Phế Liệu [E]!", new Color(0.95f, 0.32f, 0.25f));
                    return true;
                }
                if (HeldItem.IsLeadBrittle)
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    AddCameraImpulse(0.015f);
                    gm.TriggerImpactStamp("RẮC!! RUỘT CHÌ GIÒN GÃY VỤN!", new Color(0.96f, 0.24f, 0.20f), false, true);
                    gm.NotifyToast("Ruột chì bị GIÒN/BỞ do sai số muỗng than hoặc mức nhiệt lò! Xem bảng công thức trên tường sau Trạm 2.", new Color(0.98f, 0.36f, 0.26f));
                    Destroy(HeldItem.gameObject);
                    HeldItem = null;
                    return true;
                }
                float lenDiff = Mathf.Abs(HeldItem.CutLengthRatio - 0.80f);
                bool badGroove = HoveredItem.Quality.Straightness < 14 || HoveredItem.Quality.WoodCracked;
                HoveredItem.Quality.LengthAccuracy = Mathf.Clamp(Mathf.RoundToInt(10f - lenDiff * 24f), 2, 10);
                bool badLen = lenDiff > 0.14f || badGroove;
                HoveredItem.Quality.CoreAlignment = badGroove ? Mathf.Min(12, HoveredItem.Quality.CoreAlignment) : (badLen ? 11 : 19);
                HoveredItem.Quality.LeadMisaligned = badLen;
                HoveredItem.Grade = HeldItem.Grade;
                HoveredItem.IsFromBox7 = HoveredItem.IsFromBox7 || HeldItem.IsFromBox7;
                HoveredItem.Stage = PencilStage.LeadFitted;
                HoveredItem.RefreshVisuals();

                PencilRoomAudio.Instance?.PlayWoodBump(badGroove ? 0.85f : 0.6f);
                if (badGroove)
                    gm.NotifyToast("RÃNH BỊ LỆCH/NỨT — Lắp chì bị kênh & lỏng!", new Color(0.96f, 0.55f, 0.25f));
                else
                    gm.NotifyToast($"Đã lắp lõi Graphite {HoveredItem.Grade}! Giờ đem bôi keo & ghép nắp.", new Color(0.30f, 0.86f, 0.95f));
                Destroy(HeldItem.gameObject);
                HeldItem = null;
                TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                return true;
            }

            if (HeldItem.IsTopWoodHalf && HoveredItem.Stage == PencilStage.Glued)
            {
                HoveredItem.Stage = PencilStage.Assembled;
                HoveredItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.NotifyToast("Đã úp khối gỗ có rãnh lên thân bút! Bấm [E] đặt Trạm 3 ép chặt hoặc qua Trạm 4.", new Color(0.30f, 0.90f, 0.55f));
                Destroy(HeldItem.gameObject);
                HeldItem = null;
                TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                return true;
            }
            if (HeldItem.PartKind == RawPartKind.PencilWorkpiece && HeldItem.Stage == PencilStage.RawBlock && HoveredItem.Stage == PencilStage.Glued)
            {
                gm.NotifyToast("Khối gỗ chưa tạo rãnh! Mang qua Trạm 1 (Kẹp Ê-tô) cắt rãnh trước rồi mới úp lên!", new Color(0.95f, 0.65f, 0.28f));
                return true;
            }

            if (HeldItem.PartKind == RawPartKind.FerruleKit && HoveredItem.Stage == PencilStage.Painted)
            {
                HoveredItem.Stage = PencilStage.Completed;
                HoveredItem.Quality.FerruleAndEraser = gm.Profile.HasAutoClamp ? 10 : Random.Range(8, 11);
                HoveredItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.NotifyToast("HOÀN THÀNH BÚT CHÌ! Đem đặt lên Khay Kiểm Tra để chấm điểm.", new Color(0.98f, 0.78f, 0.24f));
                Destroy(HeldItem.gameObject);
                HeldItem = null;
                TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                return true;
            }

            return false;
        }

        private void HandleStationWork(Keyboard kb, Mouse mouse, PencilRoomGameManager gm)
        {
            bool gluingInFocus = IsFocusMode && FocusedStation != null && FocusedStation.IsGluingPhase;
            // While holding the Blue Water Can, [F] is dedicated to opening the cap (never jump into Station Focus Mode!)
            if (IsHoldingWaterCan)
            {
                IsWorkingStation = false;
                IsStationZooming = false;
                return;
            }
            if (kb != null && kb.fKey.wasPressedThisFrame && HoveredFurnacePart != null && !IsFocusMode)
            {
                HoveredFurnacePart.InteractSecondary(this);
                return;
            }
            if (kb != null && kb.fKey.wasPressedThisFrame && HoveredStation != null && !gluingInFocus)
            {
                if (!IsFocusMode)
                    TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.Point);
                HoveredStation.OnInteractKeyF(this, gm);
                return;
            }
            if (kb != null && kb.rKey.wasPressedThisFrame && HoveredStation != null && !IsFocusMode)
            {
                HoveredStation.OnInteractKeyR(this, gm);
                return;
            }

            if (kb != null && kb.qKey.wasPressedThisFrame)
            {
                if (HoveredStation != null && HoveredStation.SlottedItem != null)
                {
                    gm.InspectPencilItem(HoveredStation.SlottedItem);
                }
                else if (HeldItem != null)
                {
                    gm.InspectPencilItem(HeldItem);
                }
            }

            bool mouseActive = _cursorLocked || UsesFreeCursor;
            bool lmbHeld = mouse != null && mouse.leftButton.isPressed && mouseActive;
            bool lmbDown = mouse != null && mouse.leftButton.wasPressedThisFrame && mouseActive;
            bool lmbUp = mouse != null && mouse.leftButton.wasReleasedThisFrame && mouseActive;
            bool rmbHeld = HeldItem == null && mouse != null && mouse.rightButton.isPressed && mouseActive;
            bool rmbDown = HeldItem == null && mouse != null && mouse.rightButton.wasPressedThisFrame && mouseActive;
            float scrollY = mouse != null && mouseActive ? mouse.scroll.ReadValue().y : 0f;
            float scrollSteps = Mathf.Abs(scrollY) > 0.01f ? Mathf.Sign(scrollY) : 0f;
            Vector2 md = mouse != null && mouseActive ? mouse.delta.ReadValue() : Vector2.zero;

            float rotAxis = 0f;
            float pushAxis = 0f;
            if (kb != null)
            {
                if (kb.dKey.isPressed) rotAxis += 1f;
                if (kb.aKey.isPressed) rotAxis -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) pushAxis += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) pushAxis -= 1f;
            }
            MoveForwardAxis = pushAxis;
            ShiftHeld = kb != null && kb.leftShiftKey.isPressed;
            CtrlHeld = kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
            bool rDown = kb != null && kb.rKey.wasPressedThisFrame;
            bool spaceDown = kb != null && kb.spaceKey.wasPressedThisFrame;

            IsStationZooming = !IsFocusMode && rmbHeld && HoveredStation != null && HoveredStation.SlottedItem != null;
            IsWorkingStation = lmbHeld && HoveredStation != null && HoveredStation.SlottedItem != null;

            // Never hijack [LMB] into Station Focus Mode while player is holding Blue Water Can or Blacksmith Tongs!
            if (IsHoldingWaterCan || IsHoldingTongs)
            {
                IsWorkingStation = false;
                IsStationZooming = false;
                return;
            }

            var activeStation = IsFocusMode && FocusedStation != null ? FocusedStation : HoveredStation;
            if (activeStation != null)
            {
                activeStation.ProcessStationInput(
                    this, gm, HoveredHitPoint, md, scrollSteps, rotAxis,
                    lmbHeld, lmbDown, lmbUp, rmbHeld, rmbDown, rDown, spaceDown, Time.deltaTime);
            }
        }

        public string GetInteractionPrompt()
        {
            if (HeldItem != null && HoveredItem != null)
            {
                if (HeldItem.PartKind == RawPartKind.GraphiteRod && HoveredItem.Stage == PencilStage.Grooved)
                    return "[E] Nhét lõi Graphite vào rãnh gỗ";
                if (HeldItem.IsTopWoodHalf && HoveredItem.Stage == PencilStage.Glued)
                    return "[E] Úp khối gỗ có rãnh lên thân đã bôi keo";
                if (HeldItem.PartKind == RawPartKind.PencilWorkpiece && HeldItem.Stage == PencilStage.RawBlock && HoveredItem.Stage == PencilStage.Glued)
                    return "Gỗ thô chưa tạo rãnh — mang qua Trạm 1 cắt rãnh trước khi úp!";
                if (HeldItem.PartKind == RawPartKind.FerruleKit && HoveredItem.Stage == PencilStage.Painted)
                    return "[E] Gắn vòng kim loại & tẩy hoàn thiện bút";
            }

            if (HoveredGloves != null)
                return HoveredGloves.GetPromptText(this);

            if (HoveredTongs != null && HoveredTongs.IsWorldStandTongs)
                return HoveredTongs.GetPromptText(this);

            if (IsHoldingWaterCan)
            {
                if (!IsHeldWaterCanCapOpen)
                    return "[F / Chuột phải] Vặn mở nắp Can nước (Mở nắp mới đổ được)  |  [Q] Đặt lại can";
                if (HoveredStation != null && HoveredStation.Kind == StationKind.GraphiteCutter)
                    return HoveredStation.GetWaterPourPrompt();
                return "Can nước đã mở nắp — Nhìn Bát trộn giữ [Chuột trái] để đổ  |  [Q] Đặt lại can";
            }

            bool carryingLeadForKiln = HeldItem != null && HeldItem.PartKind == RawPartKind.UnfiredLeadRod;
            bool takingBakedTrayFromKiln = HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln
                && HoveredStation.SlottedItem != null && HoveredStation.SlottedItem.PartKind == RawPartKind.GraphiteRod
                && !IsHoldingFirewood && HeldItem == null;
            if (HoveredFurnacePart != null && !carryingLeadForKiln && !takingBakedTrayFromKiln)
            {
                string fPrompt = HoveredFurnacePart.GetPromptText(this);
                if (!string.IsNullOrEmpty(fPrompt))
                    return fPrompt;
            }

            if (HeldItem == null && HoveredTongs != null && !HoveredTongs.IsWorldStandTongs && HoveredItem == null)
                return HoveredTongs.GetPromptText(this);

            if (HeldItem == null && HoveredDrawer != null && HoveredItem == null)
                return HoveredDrawer.GetPromptText();

            if (HoveredStation != null)
                return HoveredStation.GetPromptText(this, PencilRoomGameManager.Instance);

            if (IsHoldingTongs)
                return IsHoldingFirewood ? "[E] Nhả củi | [Q] Cất Kẹp sắt" : "[Q] Cất Kẹp gắp củi";

            if (HeldItem == null && HoveredItem != null)
                return $"[E] Cầm: {HoveredItem.GetDisplayLabel()}";

            return string.Empty;
        }
    }
}

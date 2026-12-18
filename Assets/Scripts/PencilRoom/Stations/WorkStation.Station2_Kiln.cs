using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void StepLeadKiln(
            PencilRoomGameManager gm, PlayerController player, float scrollSteps,
            bool lmbHeld, bool lmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem == null || SlottedItem.PartKind != RawPartKind.UnfiredLeadRod) return;

            if (_kilnAutoBaking)
            {
                // Currently baking — player can watch the mechanical timer knob wind down or press [Esc] to do other work
                return;
            }

            var cam = Camera.main;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            Vector2 mousePos = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            bool clickedTemp = false;
            bool clickedTime = false;
            bool clickedDoor = false;
            int scrollDir = scrollSteps > 0.1f ? 1 : (scrollSteps < -0.1f ? -1 : 0);

            if (cam != null)
            {
                Vector3 spTemp = cam.WorldToScreenPoint(GetKilnTempKnobWorldPos());
                Vector3 spTime = cam.WorldToScreenPoint(GetKilnTimeKnobWorldPos());
                Vector3 spDoor = cam.WorldToScreenPoint(GetKilnDoorHandleWorldPos());

                float dTemp = spTemp.z > 0.05f ? Vector2.Distance(mousePos, new Vector2(spTemp.x, spTemp.y)) : 9999f;
                float dTime = spTime.z > 0.05f ? Vector2.Distance(mousePos, new Vector2(spTime.x, spTime.y)) : 9999f;
                float dDoor = spDoor.z > 0.05f ? Vector2.Distance(mousePos, new Vector2(spDoor.x, spDoor.y)) : 9999f;

                if (dTemp <= 78f && (lmbDown || scrollDir != 0)) clickedTemp = true;
                else if (dTime <= 78f && (lmbDown || scrollDir != 0)) clickedTime = true;
                else if (dDoor <= 72f && lmbDown) clickedDoor = true;
            }

            if (clickedTemp)
            {
                int step = scrollDir < 0 ? 2 : 1;
                _kilnHeatLevel = ((_kilnHeatLevel - 1 + step) % 3) + 1;
                _kilnTempC = _kilnHeatLevel == 1 ? 650f : (_kilnHeatLevel == 2 ? 850f : 1050f);
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.004f);
                string hLabel = _kilnHeatLevel == 1 ? "MỨC 1 (THẤP — 650°C)" : (_kilnHeatLevel == 2 ? "MỨC 2 (VỪA — 850°C)" : "MỨC 3 (CAO — 1050°C)");
                gm.NotifyToast($"Đã vặn Núm Nhiệt Độ sang {hLabel}!", new Color(0.98f, 0.74f, 0.30f));
                return;
            }

            if (clickedTime)
            {
                int step = scrollDir < 0 ? 2 : 1;
                _kilnTimeLevel = ((_kilnTimeLevel - 1 + step) % 3) + 1;
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.004f);
                string tLabel = _kilnTimeLevel == 1 ? "NGẮN (3s)" : (_kilnTimeLevel == 2 ? "VỪA (4s)" : "DÀI (6s)");
                gm.NotifyToast($"Đã vặn Núm Thời Gian sang {tLabel}!", new Color(0.42f, 0.90f, 0.98f));
                return;
            }

            if (spaceDown || clickedDoor)
            {
                _kilnDoorClosed = true;
                _kilnAutoBaking = true;
                _kilnTempC = _kilnHeatLevel == 1 ? 650f : (_kilnHeatLevel == 2 ? 850f : 1050f);
                _kilnPower = _kilnHeatLevel == 1 ? 0.35f : (_kilnHeatLevel == 2 ? 0.68f : 0.96f);
                _kilnBakeProgress = 0f;
                _kilnOverheat = 0f;
                _kilnDoneBellPlayed = false;
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.008f);
                string lvlName = _kilnHeatLevel == 1 ? "Mức 1 (Thấp)" : (_kilnHeatLevel == 2 ? "Mức 2 (Vừa)" : "Mức 3 (Cao)");
                string timeName = _kilnTimeLevel == 1 ? "3s" : (_kilnTimeLevel == 2 ? "4s" : "6s");
                gm.NotifyToast($"Đã đóng cửa & bật lò ở {lvlName} — {timeName}! ([Esc] có thể đi làm việc khác trong lúc chờ)", new Color(0.98f, 0.68f, 0.28f));
            }
        }

        private void CompleteKilnBaking(PencilRoomGameManager gm, PlayerController player)
        {
            _kilnDoorClosed = true;
            _kilnPower = 0.0f;
            int gScoops = SlottedItem.GraphiteScoops;
            int cScoops = SlottedItem.ClayScoops;

            // Classify resulting lead grade from Graphite : Clay ratio
            if (gScoops >= 3 && cScoops <= 1) SlottedItem.Grade = GraphiteGrade.B4;
            else if (gScoops > cScoops) SlottedItem.Grade = GraphiteGrade.B2;
            else SlottedItem.Grade = GraphiteGrade.HB; // 1:1 balanced (Yellow) or high-clay hard 2H (Orange)

            float totalTime = Mathf.Max(0.1f, _kilnBakeElapsed);
            float inZoneRatio = Mathf.Clamp01(_kilnInTargetZoneSec / totalTime);
            float overheatRatio = Mathf.Clamp01(_kilnOverheatSec / totalTime);
            int inZonePct = Mathf.RoundToInt(inZoneRatio * 100f);

            // Stage 4 Rule: Needle must stay inside matching color zone for >= 70% of bake time, and not overheat in Red (>=25%)!
            LeadBakeOutcome outcome;
            if (overheatRatio >= 0.25f)
                outcome = LeadBakeOutcome.Overbaked;
            else if (inZoneRatio >= 0.70f)
                outcome = LeadBakeOutcome.Ideal;
            else
                outcome = LeadBakeOutcome.Underbaked;

            bool passed = outcome == LeadBakeOutcome.Ideal;

            SlottedItem.PartKind = RawPartKind.GraphiteRod;
            SlottedItem.BakeOutcome = outcome;
            SlottedItem.RemainingLeads = Mathf.Max(1, SlottedItem.RemainingLeads);
            SlottedItem.IsLeadBrittle = !passed;
            SlottedItem.LeadBurnedOrCracked = !passed;
            SlottedItem.CutLengthRatio = passed ? 0.80f : 0.65f;
            SlottedItem.RefreshVisuals();

            _kilnExtractActive = false;
            _kilnTraySlideT = 0f;
            _kilnExtractIdeal = passed;

            PencilRoomAudio.Instance?.PlayInspectBell(passed);
            if (gm != null) gm.Player?.AddCameraImpulse(0.010f);
            if (outcome == LeadBakeOutcome.Overbaked)
                EmitColoredParticles(new Color(0.10f, 0.10f, 0.12f), 20);
            else
                EmitColoredParticles(new Color(0.86f, 0.88f, 0.92f), 10);

            if (gm != null)
            {
                if (outcome == LeadBakeOutcome.Ideal)
                    gm.TriggerImpactStamp($"NUNG HOÀN HẢO ({inZonePct}% ĐÚNG VÙNG) — CHÌ {SlottedItem.Grade}!", new Color(0.32f, 0.94f, 0.58f), true);
                else if (outcome == LeadBakeOutcome.Overbaked)
                    gm.TriggerImpactStamp("CHÌ QUÁ NHIỆT (>550°C) — CHÁY GIÒN GÃY VỤN!", new Color(0.95f, 0.24f, 0.20f), false, true);
                else
                    gm.TriggerImpactStamp($"THIẾU NHIỆT / LỆCH VÙNG ({inZonePct}% < 70%) — CHÌ CHƯA CHÍN!", new Color(0.95f, 0.62f, 0.26f), false, true);

                if (gm.Profile.Day == 3)
                    gm.TriggerDay3KilnWarning();
                else
                    UIManager.GetOrCreate().ShowNotification($"Chuông báo nung xong! ({inZonePct}% trong vùng mục tiêu) — Đeo Bao tay chống nóng và bấm [E] lấy khay chì ra!", passed ? ToastType.Success : ToastType.Warning, 4.0f);
            }
        }

        private string GetLeadKilnPromptText(PlayerController player)
        {
            var fCtrl = GetComponentInChildren<FurnaceController>(true);
            float tempC = fCtrl != null ? fCtrl.CurrentTemperatureC : _kilnTempC;
            int tempInt = Mathf.RoundToInt(tempC);
            var curZone = FurnaceController.GetZoneForTemp(tempC);
            bool gloves = player != null && player.IsWearingHeatGloves;

            if (_kilnInsertingWithAnim) return "Đang gạt chốt, mở cửa và đưa khay ruột chì vào lò...";
            if (_kilnExtractingWithAnim) return "Đang mở cửa lấy khay ruột chì đã nung ra khỏi lò...";

            if (SlottedItem == null)
            {
                bool holdingUnfired = player != null && player.HeldItem != null && player.HeldItem.PartKind == RawPartKind.UnfiredLeadRod;
                if (holdingUnfired)
                {
                    if (!gloves)
                        return $"[E] Đưa khay chì vào lò (Cần đeo Bao tay chống nóng trên bàn inox!) | Lò: {tempInt}°C";
                    return $"[E] Đưa khay chì vào lò ({tempInt}°C — {FurnaceController.GetZoneLabel(curZone)})";
                }
                return $"Lò Nung: {tempInt}°C — {FurnaceController.GetZoneLabel(curZone)}  |  [E / F] {(fCtrl != null && fCtrl.IsDoorOpen ? "Đóng" : "Mở")} cửa lò";
            }

            if (SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
            {
                if (_kilnAutoBaking)
                {
                    int pct = Mathf.RoundToInt(_kilnBakeProgress * 100f);
                    int rem = Mathf.CeilToInt(Mathf.Max(0f, _kilnBakeDurationSec - _kilnBakeElapsed));
                    int inZonePct = _kilnBakeElapsed > 0.2f ? Mathf.RoundToInt((_kilnInTargetZoneSec / _kilnBakeElapsed) * 100f) : 100;
                    var targetZone = FurnaceController.GetTargetZoneForFormula(SlottedItem.GraphiteScoops, SlottedItem.ClayScoops);
                    return $"ĐANG NUNG {pct}% (còn {rem}s) | Nhiệt: {tempInt}°C | Đúng vùng {FurnaceController.GetZoneLabel(targetZone)}: {inZonePct}%";
                }
                return $"Khay chì đang trong lò ({tempInt}°C)";
            }

            // Baked GraphiteRod ready to extract!
            if (!gloves)
                return $"[E] Lấy khay chì đã nung (NÓNG! Cần đeo Bao tay chống nóng trên góc bàn inox!)";
            return SlottedItem.IsLeadBrittle
                ? "[E] Lấy khay Ruột Chì đã nung (hỏng/giòn do sai nhiệt độ)"
                : $"[E] Lấy khay Ruột Chì {SlottedItem.Grade} đã nung ra khỏi lò";
        }
    }
}

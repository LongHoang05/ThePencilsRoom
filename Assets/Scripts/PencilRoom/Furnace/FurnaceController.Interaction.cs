using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ThePencilRoom
{
    public partial class FurnaceController : MonoBehaviour
    {
        // =========================================================================
        // GAMEPLAY INTERACTION & UIMANAGER PROMPTS
        // =========================================================================

        public string GetPromptForPart(FurnacePartType part, PlayerController player)
        {
            if (IsAnimating) return string.Empty;
            bool holdingTongs = player != null && player.IsHoldingTongs;
            bool holdingLog = player != null && player.IsHoldingFirewood;
            bool wearingGloves = player != null && player.IsWearingHeatGloves;
            int tempInt = Mathf.RoundToInt(CurrentTemperatureC);

            switch (part)
            {
                case FurnacePartType.WoodPile:
                    if (holdingLog)
                        return string.Empty;
                    if (player != null && player.HeldItem != null)
                        return "Cất vật phẩm trên tay trước khi lấy củi";
                    if (!holdingTongs)
                        return "[E] Cần lấy Kẹp sắt ở cạnh lò để gắp củi";
                    return "[E] Gắp thanh củi bằng kẹp";

                case FurnacePartType.Firebox:
                    if (!IsDoorOpen)
                    {
                        if (IsHotToTouch && !wearingGloves)
                            return $"[E / F] Mở cửa lò (NÓNG {tempInt}°C — Cần Bao tay chống nóng!)";
                        return $"[E / F] Mở cửa lò ({tempInt}°C)";
                    }
                    if (holdingLog)
                        return $"[E] Bỏ củi vào buồng đốt ({tempInt}°C)";
                    return $"Lò: {tempInt}°C ({GetZoneLabel(CurrentZone)}) | [F] Đóng cửa";

                case FurnacePartType.Door:
                    if (holdingLog)
                        return IsDoorOpen ? $"[E] Bỏ củi vào buồng đốt ({tempInt}°C)" : $"[E / F] Mở cửa lò để bỏ củi ({tempInt}°C)";
                    if (IsHotToTouch && !wearingGloves)
                        return $"[E / F] {(IsDoorOpen ? "Đóng" : "Mở")} cửa lò (NÓNG {tempInt}°C — Cần Bao tay chống nóng!)";
                    return IsDoorOpen ? $"[E / F] Đóng cửa lò ({tempInt}°C)" : $"[E / F] Mở cửa lò ({tempInt}°C)";

                case FurnacePartType.Latch:
                    if (holdingLog)
                        return IsDoorOpen ? $"[E] Bỏ củi vào buồng đốt ({tempInt}°C)" : $"[E / F] Mở cửa lò để bỏ củi ({tempInt}°C)";
                    if (IsHotToTouch && !wearingGloves)
                        return $"[E / F] Gạt chốt cửa lò (NÓNG {tempInt}°C — Cần Bao tay chống nóng!)";
                    return IsDoorOpen ? "[E / F] Đóng cửa lò" : "[E / F] Mở cửa lò";

                case FurnacePartType.AshDrawer:
                    return IsAshDrawerOpen ? "[E] Đẩy khay tro" : "[E] Kéo khay tro";

                case FurnacePartType.AshClue:
                    return IsAshDrawerOpen ? "[E] Kiểm tra khay tro" : string.Empty;

                default:
                    return string.Empty;
            }
        }

        public void InteractPart(FurnacePartType part, PlayerController player)
        {
            if (IsAnimating) return;
            bool holdingLog = player != null && player.IsHoldingFirewood;

            switch (part)
            {
                case FurnacePartType.WoodPile:
                    TryPickupFirewood(player);
                    break;

                case FurnacePartType.Firebox:
                    if (!IsDoorOpen)
                    {
                        if (!CheckGloveSafetyForHotTouch(player)) return;
                        OpenDoor();
                        return;
                    }
                    if (holdingLog)
                        TryFeedFirewood(player);
                    else
                        UIManager.GetOrCreate().ShowNotification($"Nhiệt lò hiện tại: {Mathf.RoundToInt(CurrentTemperatureC)}°C — {GetZoneLabel(CurrentZone)}", ToastType.Info);
                    break;

                case FurnacePartType.Door:
                    if (holdingLog && IsDoorOpen)
                    {
                        TryFeedFirewood(player);
                        return;
                    }
                    if (!CheckGloveSafetyForHotTouch(player)) return;
                    ToggleDoor();
                    break;

                case FurnacePartType.Latch:
                    if (holdingLog && IsDoorOpen)
                    {
                        TryFeedFirewood(player);
                        return;
                    }
                    if (!CheckGloveSafetyForHotTouch(player)) return;
                    ToggleDoor();
                    break;

                case FurnacePartType.AshDrawer:
                    ToggleAshDrawer();
                    break;

                case FurnacePartType.AshClue:
                    InspectAshClue();
                    break;
            }
        }

        /// <summary>
        /// Enforces heat-resistant gloves whenever touching the hot furnace door/latch/tray.
        /// If bare-handed, triggers crimson burn screen flash, camera recoil, and cancels interaction.
        /// </summary>
        public bool CheckGloveSafetyForHotTouch(PlayerController player, bool forceHot = false)
        {
            if (player == null) return true;
            if (player.IsWearingHeatGloves) return true;
            if (!forceHot && !IsHotToTouch) return true;

            TriggerBurnHazard(player, "BỎNG TAY! Hãy đeo Bao tay chống nóng trên góc bàn inox trước khi chạm lò nóng!");
            return false;
        }

        public static void TriggerBurnHazard(PlayerController player, string message)
        {
            UIManager.GetOrCreate().TriggerBurnFlash(0.55f);
            UIManager.GetOrCreate().ShowNotification(message, ToastType.Error, 3.2f);
            PencilRoomAudio.Instance?.PlayCrackError();
            if (player != null)
            {
                player.AddCameraImpulse(0.026f);
                player.TriggerHandAction(HandActionAnimType.TossDrop, HandPoseType.OpenReach);
            }
        }

        public void TryPickupFirewood(PlayerController player)
        {
            if (player == null) return;
            if (!player.IsHoldingTongs)
            {
                UIManager.GetOrCreate().ShowNotification("Không được dùng tay trần bốc củi! Hãy lấy Kẹp sắt dựng ở cạnh lò trước.", ToastType.Warning, 3.2f);
                PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
                return;
            }
            if (player.IsHoldingFirewood)
            {
                UIManager.GetOrCreate().ShowNotification("Kẹp sắt đang gắp sẵn một thanh củi rồi — hãy bỏ vào buồng đốt!", ToastType.Info);
                return;
            }
            if (player.HeldItem != null)
            {
                UIManager.GetOrCreate().ShowNotification("Hãy đặt vật phẩm đang cầm xuống trước khi gắp củi.", ToastType.Warning);
                return;
            }

            if (player.TryPickupFirewoodLog())
            {
                PlaySoundOrFallback(pickupLogClip, fallbackKind: 3);
                UIManager.GetOrCreate().ShowNotification("Đã gắp thanh củi bằng kẹp sắt — mở cửa lò rồi bỏ vào buồng đốt!", ToastType.Success);
            }
        }

        public void TryFeedFirewood(PlayerController player)
        {
            if (player == null || !player.IsHoldingFirewood) return;

            if (!IsDoorOpen)
            {
                UIManager.GetOrCreate().ShowNotification("Cần mở cửa lò trước khi bỏ củi vào (bấm [F] hoặc mở cửa lò).", ToastType.Warning);
                PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
                return;
            }

            player.ConsumeHeldFirewood();
            FuelTimeRemaining = Mathf.Min(maxFuelSeconds, FuelTimeRemaining + fuelSecondsPerLog);

            // Step target temperature cleanly up by tempStepPerLog (+140°C/log: 185°C Green -> 325°C Yellow -> 465°C Orange -> 605°C Red)
            // and hold rock-steady for full 20 seconds once reached before gradually cooling down!
            float baseTemp = Mathf.Max(CurrentTemperatureC, _targetHoldTempC);
            _targetHoldTempC = Mathf.Min(maxTempC, baseTemp + tempStepPerLog);
            _tempHoldTimer = tempHoldDurationSeconds;
            CurrentTemperatureC = Mathf.Min(_targetHoldTempC, CurrentTemperatureC + instantTempSurgePerLog);

            BurningLogCount = Mathf.Min(burningLogObjects != null ? burningLogObjects.Length : 3, Mathf.Max(1, BurningLogCount + 1));
            SetBurningLogsVisible(BurningLogCount);
            _flarePulse01 = 1f;

            // Burst hot sparks immediately when the log hits the coals
            if (fireFlameParticles != null) fireFlameParticles.Emit(22);
            if (fireEmberParticles != null) fireEmberParticles.Emit(35);

            PlaySoundOrFallback(fireFlareClip, fallbackKind: 4);
            OnFirewoodAdded?.Invoke();

            int targetInt = Mathf.RoundToInt(_targetHoldTempC);
            var targetZone = GetZoneForTemp(_targetHoldTempC);
            ToastType tt = targetZone == FurnaceTempZone.Overheat_Red ? ToastType.Error : ToastType.Success;
            UIManager.GetOrCreate().ShowNotification($"Đã tiếp củi! Nhiệt tăng lên {targetInt}°C — {GetZoneLabel(targetZone)} (giữ ổn định {Mathf.RoundToInt(tempHoldDurationSeconds)}s)", tt, 3.4f);
        }

        // =========================================================================
        // STAGE 4: CHAINED TRAY INSERT & EXTRACT ANIMATION SEQUENCES
        // =========================================================================

        public void StartChainedTrayInsert(Transform trayTransform, Vector3 startWorldPos, Transform slotAnchor, Action onInsertedAndClosed)
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            StartCoroutine(CoChainedTrayInsert(trayTransform, startWorldPos, slotAnchor, onInsertedAndClosed));
        }

        public void StartChainedTrayExtract(Transform trayTransform, Transform slotAnchor, Action onExtracted)
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            StartCoroutine(CoChainedTrayExtract(trayTransform, slotAnchor, onExtracted));
        }

        private IEnumerator CoChainedTrayInsert(Transform trayTr, Vector3 startWorldPos, Transform slotAnchor, Action onComplete)
        {
            IsAnimating = true;

            // 1. Open Latch & Door if currently closed
            if (!IsDoorOpen)
                yield return CoOpenDoorInternal();

            // 2. Gloved hands smoothly slide the lead tray from front of door right onto the 3 horizontal iron rack bars!
            if (trayTr != null && slotAnchor != null)
            {
                Vector3 outsidePos = slotAnchor.position + new Vector3(0f, 0.02f, -0.58f);
                Vector3 insidePos = slotAnchor.position + new Vector3(0f, 0.004f, 0.0f);
                float dur = 0.65f;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = u * u * (3f - 2f * u);
                    trayTr.position = Vector3.Lerp(Vector3.Lerp(startWorldPos, outsidePos, Mathf.Clamp01(u * 2.2f)), insidePos, ease);
                    yield return null;
                }
                trayTr.position = insidePos;
            }

            PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
            yield return new WaitForSeconds(0.10f);

            // 3. Close Door & Lock Latch cleanly
            yield return CoCloseDoorInternal();

            IsAnimating = false;
            onComplete?.Invoke();
        }

        private IEnumerator CoChainedTrayExtract(Transform trayTr, Transform slotAnchor, Action onComplete)
        {
            IsAnimating = true;

            // 1. Unlatch & Open Door
            if (!IsDoorOpen)
                yield return CoOpenDoorInternal();

            // 2. Gloved hands pull the baked lead tray smoothly out of firebox
            if (trayTr != null && slotAnchor != null)
            {
                Vector3 insidePos = trayTr.position;
                Vector3 outsidePos = slotAnchor.position + new Vector3(0f, 0.02f, -0.58f);
                PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
                float dur = 0.65f;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = 1f - Mathf.Pow(1f - u, 3f);
                    trayTr.position = Vector3.Lerp(insidePos, outsidePos, ease);
                    yield return null;
                }
                trayTr.position = outsidePos;
            }

            onComplete?.Invoke();
            yield return new WaitForSeconds(0.15f);

            // 3. Close Door & Lock Latch cleanly behind the tray
            yield return CoCloseDoorInternal();
            IsAnimating = false;
        }


        public void InspectAshClue()
        {
            if (!IsAshDrawerOpen) return;
            PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
            OnAshClueInspected?.Invoke();

            var gm = PencilRoomGameManager.Instance;
            if (gm != null && gm.Profile.Day >= 3)
            {
                gm.TriggerDay3KilnWarning();
                UIManager.GetOrCreate().ShowSubtitle("Dưới lớp tro nguội có dòng chữ cào vội bằng đinh sắt: \"Đừng giao cây cuối. Coi chừng lão. #06\"", 5.0f, "#07");
                _ashClueCheckedOnce = true;
            }
            else if (!_ashClueCheckedOnce)
            {
                _ashClueCheckedOnce = true;
                UIManager.GetOrCreate().ShowSubtitle("Khay tro đầy bụi than xám và vài mẩu lõi chì vỡ cháy dở... có vết cào mờ ở đáy khay.", 4.5f, "#07");
            }
            else
            {
                UIManager.GetOrCreate().ShowNotification("Đã cào gọn lớp tro trong khay lò nung.", ToastType.Info);
            }
        }

    }
}

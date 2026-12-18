using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private float ComputeViseCircularDragDelta(bool lmbHeld, bool lmbDown, bool tighten, float rotateAxis, float scrollSteps, float dt)
        {
            float deltaDeg = 0f;
            if (lmbHeld && UnityEngine.InputSystem.Mouse.current != null && Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(GetViseHandleWorldPos());
                Vector2 mPos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                Vector2 diff = mPos - new Vector2(sp.x, sp.y);
                if (diff.sqrMagnitude > 36f)
                {
                    float curAng = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                    if (!_viseDragActive || lmbDown)
                    {
                        _visePrevMouseAngle = curAng;
                        _viseDragActive = true;
                    }
                    else
                    {
                        float dAng = Mathf.DeltaAngle(_visePrevMouseAngle, curAng);
                        _visePrevMouseAngle = curAng;
                        // Clockwise = negative screen angle (tighten), counter-clockwise = positive (loosen)
                        float directed = tighten ? -dAng : dAng;
                        if (directed > 0.15f)
                            deltaDeg += Mathf.Clamp(directed * 1.35f, 0f, 38f);
                    }
                }
            }
            else
            {
                _viseDragActive = false;
            }

            // Optional keyboard / scroll fallback
            if (tighten && (rotateAxis > 0.1f || scrollSteps > 0.1f))
                deltaDeg += 260f * dt;
            else if (!tighten && (rotateAxis < -0.1f || scrollSteps < -0.1f))
                deltaDeg += 280f * dt;

            return deltaDeg;
        }

        private void StepViseAndGroove(
            PencilRoomGameManager gm, PlayerController player, Vector3 hitWorldPoint, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rDown, bool spaceDown, float dt)
        {
            var bv = GetBenchVise();

            // Phase 3: After carving 100%, player rotates the diegetic circle ring counter-clockwise to loosen vise!
            if (SlottedItem.Stage == PencilStage.Grooved && _viseClamped)
            {
                if (lmbDown && player != null && !player.IsFocusMode)
                    player.EnterFocusMode(this);

                float deltaDeg = ComputeViseCircularDragDelta(lmbHeld, lmbDown, tighten: false, rotateAxis, scrollSteps, dt);
                if (Mathf.Abs(deltaDeg) > 0.01f)
                {
                    if (bv != null)
                    {
                        bv.TurnHandleByDegrees(-Mathf.Abs(deltaDeg));
                        if (bv.ClampProgress01 <= 0.10f)
                        {
                            _viseClamped = false;
                            _viseDragActive = false;
                            SlottedItem.IsClamped = false;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.NotifyToast("Đã nới lỏng ê-tô! Bấm [E] lấy phôi gỗ đã đục rãnh.", new Color(0.35f, 0.92f, 0.58f));
                            player?.ExitFocusMode();
                        }
                    }
                    else
                    {
                        _viseClamped = false;
                        SlottedItem.IsClamped = false;
                        player?.ExitFocusMode();
                    }
                }
                return;
            }

            if (SlottedItem.Stage != PencilStage.RawBlock)
            {
                SlottedItem.SetKnotAlertVisual(false, -1, false);
                if (lmbDown)
                {
                    gm.NotifyToast(SlottedItem.IsWoodRuined
                        ? "Phôi gỗ đã nứt vỡ — bấm [E] nhấc vứt Thùng Phế Liệu!"
                        : (SlottedItem.Stage == PencilStage.Grooved
                            ? "Đã đục rãnh & mở kẹp xong! Bấm [E] lấy gỗ sang Trạm 3."
                            : "Phôi này xong bước Trạm 1 rồi! Bấm [E] lấy sang Trạm 3."), new Color(0.95f, 0.78f, 0.30f));
                }
                return;
            }

            if (SlottedItem.IsWoodRuined)
            {
                SlottedItem.SetKnotAlertVisual(false, -1, false);
                if (lmbDown)
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.NotifyToast("Phôi gỗ ĐÃ NỨT VỠ (mất nguyên liệu) — Bấm [E] lấy vứt Thùng Phế Liệu!", new Color(0.95f, 0.30f, 0.25f));
                }
                return;
            }

            if (lmbDown && player != null && !player.IsFocusMode)
                player.EnterFocusMode(this);

            // Phase 1: Mandatory Vise Cranking — rotate the diegetic circle ring clockwise to clamp wood tight!
            if (!_viseClamped)
            {
                float deltaDeg = ComputeViseCircularDragDelta(lmbHeld, lmbDown, tighten: true, rotateAxis, scrollSteps, dt);
                if (Mathf.Abs(deltaDeg) > 0.01f)
                {
                    if (bv != null)
                    {
                        bv.TurnHandleByDegrees(Mathf.Abs(deltaDeg));
                        if (bv.IsClamped)
                        {
                            _viseClamped = true;
                            _viseDragActive = false;
                            SlottedItem.IsClamped = true;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.NotifyToast("Đã siết chặt ê-tô! Giữ [Chuột trái] để đục rãnh phôi gỗ.", new Color(0.35f, 0.92f, 0.58f));
                        }
                    }
                    else
                    {
                        _viseClamped = true;
                        SlottedItem.IsClamped = true;
                    }
                }
                return;
            }

            // Adjust baseline pressure via Scroll, and temporary feathering via Shift / Ctrl
            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _basePressure = Mathf.Clamp(_basePressure + scrollSteps * 0.06f, 0.18f, 1.00f);
                _pressure = _basePressure;
                PencilRoomAudio.Instance?.PlayScrollTick(0.70f + _basePressure * 0.60f);
            }
            bool shiftHeld = player != null && player.ShiftHeld;
            bool ctrlHeld = player != null && player.CtrlHeld;
            float targetP = _basePressure;
            if (shiftHeld) targetP = Mathf.Clamp(targetP + 0.24f, 0.18f, 1.00f);
            if (ctrlHeld) targetP = Mathf.Clamp(targetP - 0.28f, 0.14f, 0.90f);
            _pressure = Mathf.MoveTowards(_pressure, targetP, dt * 3.6f);

            // Auto-aligned straight wood block — no manual [A/D] or [F] required
            SlottedItem.WoodGrainAngleDeg = 0f;
            SlottedItem.LiveViseYawOffset = 0f;

            // Compute carved segment count from real 20 physical segments
            int deepCount = 0;
            float depthSum = 0f;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
            {
                depthSum += Mathf.Min(1f, SlottedItem.SegDepth[i]);
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            }
            _workProgress = depthSum / PencilItem.CarveSegCount;

            // Wood knot mechanic removed — smooth uninterrupted carving across the entire cedar slat
            float segLen = 0.298f / PencilItem.CarveSegCount;
            int hoverSeg = Mathf.Clamp(Mathf.FloorToInt((_knifePosX + 0.149f) / segLen), 0, PencilItem.CarveSegCount - 1);
            int nearKnotSeg = -1;
            bool nearKnotZone = false;
            bool hittingKnot = false;
            bool nearWeakSpot = false;
            bool sharp = gm.Profile.HasSharpKnife;
            float knotDangerP = 1f;

            SlottedItem.SetKnotAlertVisual(false, -1, false);

            if (spaceDown)
            {
                PencilRoomAudio.Instance?.PlayBladeWithdraw();
                _bladeStuck = false;
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                    AnimatedLeverOrHead.localPosition = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y, _baseToolLocalPos.z - 0.024f);

                if (deepCount >= 14)
                {
                    CompleteViseGroove(gm, shallowFinish: deepCount < 18);
                    player?.ExitFocusMode();
                }
                else
                {
                    gm.NotifyToast($"Đã rút dao ('Shhk!'). Mới đạt {deepCount}/20 đoạn — giữ [LMB] đục thêm!", new Color(0.95f, 0.70f, 0.28f));
                }
                return;
            }

            // Idle when not holding LMB: hover smoothly ready at current position
            if (!lmbHeld)
            {
                _bladeStuck = false;
                _activelyCuttingWood = false;
                _bladeSpeed = Mathf.MoveTowards(_bladeSpeed, 0f, dt * 4f);
                _bladeVibration = Mathf.MoveTowards(_bladeVibration, 0f, dt * 6f);
                _bladeAngleDeg = Mathf.MoveTowards(_bladeAngleDeg, 0f, dt * 8f);
                _knifePosZ = Mathf.MoveTowards(_knifePosZ, 0f, dt * 0.25f);
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    Vector3 hoverPos = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y, _baseToolLocalPos.z - 0.012f);
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, hoverPos, dt * 14f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, dt * 14f);
                }
                return;
            }

            // Auto-clamp vise on LMB press so player can simply hold LMB right away!
            if (!_viseClamped)
            {
                _viseClamped = true;
                SlottedItem.LiveViseYawOffset = 0f;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.006f);
            }

            // One-direction carving pass (+0.135 -> -0.135), then rest ~1.0s while lifting & resetting to start, then carve the same direction again!
            _knifeDir = -1f;
            if (_carvePauseTimer > 0f)
            {
                _carvePauseTimer = Mathf.Max(0f, _carvePauseTimer - dt);
                _activelyCuttingWood = false;
                _bladeSpeed = 0f;
                _bladeVibration = 0f;

                if (AnimatedLeverOrHead != null && SlotAnchor != null)
                {
                    float pauseProgress = 1f - (_carvePauseTimer / 1.0f); // 0 -> 1 over 1.0s
                    // Smooth arc back above the wood billet without flipping the gouge orientation
                    float returnT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((pauseProgress - 0.15f) / 0.65f));
                    float liftArc = Mathf.Sin(Mathf.Clamp01(pauseProgress / 0.90f) * Mathf.PI) * 0.055f;
                    float visualX = Mathf.Lerp(-0.135f, 0.135f, returnT);
                    Vector3 slotPos = SlotAnchor.localPosition;
                    float handleTrailX = 0.095f;
                    Vector3 restHoverPos = new Vector3(
                        slotPos.x + visualX + handleTrailX,
                        slotPos.y + 0.058f + liftArc,
                        slotPos.z);
                    Quaternion restRot = Quaternion.Euler(18f, -90f, 0f);
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, restHoverPos, dt * 16f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, restRot, dt * 14f);
                }

                if (_carvePauseTimer <= 0f)
                    _knifePosX = 0.135f;
                return;
            }

            float sweepSpeed = 0.21f;
            float prevKnifeX = _knifePosX;
            _knifePosX += _knifeDir * sweepSpeed * dt;
            if (_knifePosX <= -0.135f)
            {
                _knifePosX = -0.135f;
                _carvePauseTimer = 1.0f;
            }
            float stepDist = Mathf.Abs(_knifePosX - prevKnifeX);
            _knifePosZ = 0f;
            _bladeAngleDeg = 0f;
            _bladeSpeed = sweepSpeed;
            _bladeStuck = false;
            _bladeVibration = 0.16f;

            if (AnimatedLeverOrHead != null && SlotAnchor != null)
            {
                float currentDepth = Mathf.Min(1f, SlottedItem.SegDepth[hoverSeg]);
                float vibY = Mathf.Sin(Time.time * 64f) * 0.0006f;
                // Position Woodcarving_Gouge so its steel Blade_Tip (+Z) digs DEAD-CENTER along the horizontal wood slat groove!
                Vector3 slotPos = SlotAnchor.localPosition;
                float handleTrailX = -_knifeDir * 0.095f;
                Vector3 targetPos = new Vector3(
                    slotPos.x + _knifePosX + handleTrailX,
                    slotPos.y + 0.052f - currentDepth * 0.005f + vibY,
                    slotPos.z);
                Quaternion targetRot = Quaternion.Euler(22f, _knifeDir < 0f ? -90f : 90f, 0f);
                AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, targetPos, dt * 24f);
                AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, targetRot, dt * 18f);
            }

            float carveAmount = Mathf.Clamp((stepDist / 0.042f) * Mathf.Lerp(0.85f, 1.35f, _pressure), 0.01f, 0.55f);
            bool meshDirty = false;
            if (SlottedItem.ApplyCarveBrush(_knifePosX, 0f, carveAmount, false))
            {
                _curlAccum = Mathf.Min(0.30f, _curlAccum + carveAmount * 1.45f);
                _activelyCuttingWood = true;
                meshDirty = true;
            }

            // Reward clean passing across knots automatically! (Day 1: hitting wood knot vibrates chains below floor!)
            if (nearKnotZone && SlottedItem.SegDepth[nearKnotSeg] >= 0.72f)
            {
                if (gm.Profile.Day == 1) gm.TriggerDay1KnotChains();
                if (nearKnotSeg == SlottedItem.KnotSeg && !SlottedItem.Knot1Cleared)
                {
                    SlottedItem.Knot1Cleared = true;
                    gm.Profile.Credits += 10;
                    PencilRoomAudio.Instance?.PlayKnotPop();
                    gm.TriggerImpactStamp("QUA MẮT GỖ ÊM! +10 Cr", new Color(0.32f, 0.92f, 0.56f), true);
                }
                else if (nearKnotSeg == SlottedItem.KnotSeg2 && !SlottedItem.Knot2Cleared)
                {
                    SlottedItem.Knot2Cleared = true;
                    gm.Profile.Credits += 10;
                    PencilRoomAudio.Instance?.PlayKnotPop();
                }
            }

            if (meshDirty)
            {
                SlottedItem.RebuildCarvedMesh();
                PencilRoomAudio.Instance?.PlayKnifeCarve(_pressure, SlottedItem.WoodMoisture, 0f);
                if (DustParticles != null && SlotAnchor != null)
                    DustParticles.transform.position = SlotAnchor.TransformPoint(new Vector3(_knifePosX, 0.016f, 0f));
                Color chipCol = new Color(0.74f, 0.52f, 0.28f);
                EmitColoredParticles(chipCol, 4);
                gm.Player?.AddCameraImpulse(0.0014f);
            }

            if (SlottedItem.IsWoodRuined) return;

            deepCount = 0;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            _groovePassesDone = Mathf.Clamp(Mathf.FloorToInt((deepCount / 20f) * 3f), 0, 3);

            if (deepCount >= PencilItem.CarveSegCount - 1)
            {
                CompleteViseGroove(gm, shallowFinish: false);
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.DOLocalMove(_baseToolLocalPos, 0.25f).SetEase(TweenEase.OutCubic);
                    AnimatedLeverOrHead.DOLocalRotate(_baseToolLocalRot.eulerAngles, 0.25f).SetEase(TweenEase.OutCubic);
                }
                if (!_viseClamped)
                    player?.ExitFocusMode();
            }
        }

        private void SpawnWoodCurlNearKnife()
        {
            if (WoodCurlPrefab == null || SlotAnchor == null) return;
            var go = Instantiate(WoodCurlPrefab, transform, false);
            float xOff = _capturedToolOrigin ? _baseToolLocalPos.x : 0.045f;
            go.transform.localPosition = new Vector3(
                Mathf.Clamp(xOff + _knifePosX + Random.Range(-0.04f, 0.04f), -0.35f, 0.35f),
                0.022f,
                Random.Range(-0.12f, 0.08f));
            go.transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
            go.transform.localScale = Vector3.one * Random.Range(0.9f, 1.35f);
            _curlPool.Enqueue(go);
            while (_curlPool.Count > 18)
            {
                var old = _curlPool.Dequeue();
                if (old != null) Destroy(old);
            }
        }

        private void CompleteViseGroove(PencilRoomGameManager gm, bool shallowFinish)
        {
            SlottedItem.SetKnotAlertVisual(false, -1, false);
            if (SlottedItem.IsWoodRuined)
            {
                gm.NotifyToast("Phôi gỗ ĐÃ NỨT VỠ — không thể hoàn tất! Lấy ra vứt Thùng Phế Liệu [E].", new Color(0.95f, 0.30f, 0.25f));
                return;
            }
            _workProgress = 1f;
            _viseClamped = false;
            SlottedItem.IsClamped = false;
            GetBenchVise()?.AnimateOpen(0.85f);
            float absOff = 0f;
            int carvedCount = 0;
            int splinters = 0;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
            {
                if (SlottedItem.SegDepth[i] >= 0.80f) carvedCount++;
                absOff += Mathf.Abs(SlottedItem.SegOffsetZ[i]);
                if (SlottedItem.SegSplintered[i]) splinters++;
            }
            float avgOff = absOff / PencilItem.CarveSegCount;
            int grainPenalty = Mathf.Abs(SlottedItem.WoodGrainAngleDeg) > 6.5f ? 2 : 0;
            int straightPts = Mathf.Clamp(20 - Mathf.RoundToInt(avgOff * 850f) - splinters * 2 - grainPenalty - (shallowFinish ? 2 : 0), 6, 20);
            int alignPts = Mathf.Clamp(20 - (PencilItem.CarveSegCount - carvedCount) - splinters * 2, 6, 20);

            bool cracked = SlottedItem.Quality.WoodCracked || splinters > 0;
            SlottedItem.Quality.Straightness = straightPts;
            SlottedItem.Quality.CoreAlignment = cracked ? Mathf.Min(14, alignPts) : alignPts;
            SlottedItem.Stage = PencilStage.Grooved;
            SlottedItem.LiveGrooveProgress = 1f;
            SlottedItem.WoodGrainAngleDeg = 0f;

            if (gm.Profile.Day == 3)
            {
                SlottedItem.HasResidualMemory = true;
                SlottedItem.HasSecretText = true;
                SlottedItem.SecretCarvedText = "TÔI KHÔNG MUỐN QUÊN.";
                gm.Profile.SavedMemoryPencil_Day3 = true;
                gm.Profile.SavedMemoryPencilCount++;
            }
            SlottedItem.RefreshVisuals();
            PencilRoomAudio.Instance?.PlayPressClank();

            if (!cracked && straightPts >= 18)
            {
                gm.Profile.Credits += 15;
                gm.TriggerImpactStamp("RÃNH HOÀN HẢO! +15 Cr", new Color(0.30f, 0.90f, 0.55f), true);
            }

            if (gm.Profile.Day == 3)
            {
                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
                gm.NotifyToast("[Mạt chì xếp thành chữ: 'TÔI KHÔNG MUỐN QUÊN.'] \"Con không cần nhớ đâu.\"", new Color(0.88f, 0.72f, 0.98f));
            }
            else if (cracked)
            {
                gm.TriggerMemoryReaction(SlottedItem.Color, true);
            }
            else
            {
                gm.NotifyToast($"Đã đục rãnh xong ({straightPts}/20 thẳng)! Bấm [E] lấy gỗ đặt sang Trạm 3 (Keo & Ép) trước rồi mới gắn ruột chì.", new Color(0.32f, 0.90f, 0.55f));
            }
        }
    }
}

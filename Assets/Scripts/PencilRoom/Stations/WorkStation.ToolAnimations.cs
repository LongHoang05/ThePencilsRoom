using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void StepToolAnimations()
        {
            if (Kind == StationKind.ViseAndGroove)
            {
                if (SecondaryAnimatedPart != null && _capturedSecondaryOrigin && GetComponentInChildren<BenchViseController>() == null)
                {
                    float targetJawDeg = (_viseClamped && SlottedItem != null) ? -2f : 16f;
                    SecondaryAnimatedPart.localRotation = Quaternion.Slerp(
                        SecondaryAnimatedPart.localRotation,
                        Quaternion.Euler(0f, 0f, targetJawDeg),
                        Time.deltaTime * 14f);
                }

                var gm = PencilRoomGameManager.Instance;
                var pl = gm != null ? gm.Player : null;
                bool inFocus = pl != null && pl.IsFocusMode && pl.FocusedStation == this && SlottedItem != null && SlottedItem.Stage == PencilStage.RawBlock;
                if (FocusGloveHand != null) FocusGloveHand.SetActive(inFocus);
                if (AnimatedLeverOrHead != null) AnimatedLeverOrHead.gameObject.SetActive(!_leadFitAnimActive && (SlottedItem == null || SlottedItem.Stage == PencilStage.RawBlock));
                if (StationSign != null) StationSign.SetActive(!inFocus && !_leadFitAnimActive);
                if (DiegeticBoardRoot != null) DiegeticBoardRoot.SetActive(SlottedItem != null && SlottedItem.Stage == PencilStage.RawBlock);

                if (_leadFitAnimActive && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted)
                {
                    _leadFitAnimT = Mathf.MoveTowards(_leadFitAnimT, 1f, Time.deltaTime / 1.15f);
                    float dropT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_leadFitAnimT / 0.55f));
                    SlottedItem.SetLeadCoreAnimOffset((1f - dropT) * 0.018f, -(1f - dropT) * 0.048f, (1f - dropT) * 4f);
                    if (!_leadFitSnapped && _leadFitAnimT >= 0.55f)
                    {
                        _leadFitSnapped = true;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        PencilRoomAudio.Instance?.PlayWoodBump(_leadFitBadGroove ? 0.85f : 0.6f);
                        gm?.Player?.AddCameraImpulse(0.006f);
                        EmitColoredParticles(new Color(0.24f, 0.25f, 0.27f), 5);
                        if (_leadFitBadGroove)
                            gm?.TriggerImpactStamp("LẮP CHÌ HƠI LỆCH!", new Color(0.96f, 0.55f, 0.25f), false);
                        else
                            gm?.TriggerImpactStamp("LẮP LÕI CHÌ KHÍT RÃNH!", new Color(0.30f, 0.88f, 0.95f), true);
                    }
                    if (_leadFitAnimT >= 1f)
                    {
                        _leadFitAnimActive = false;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        if (pl != null && pl.IsFocusMode && pl.FocusedStation == this)
                            pl.ExitFocusMode();
                    }
                }

                if (DiegeticAngleNeedle != null)
                    DiegeticAngleNeedle.localRotation = Quaternion.Euler(0f, 0f, -_bladeAngleDeg * 3.2f);
                if (DiegeticPressNeedle != null)
                    DiegeticPressNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(120f, -120f, _pressure));
                if (DiegeticDepthSlider != null)
                    DiegeticDepthSlider.localPosition = new Vector3(-0.03468f, Mathf.Lerp(-0.02176f, 0.02176f, Mathf.Clamp01(_workProgress)), 0f);

                if (LiveBladeCurl != null)
                {
                    if (!_activelyCuttingWood)
                        _curlAccum = Mathf.MoveTowards(_curlAccum, 0f, Time.deltaTime * 0.55f);
                    bool showCurl = inFocus && _curlAccum > 0.014f;
                    LiveBladeCurl.gameObject.SetActive(showCurl);
                    if (showCurl)
                    {
                        float s = Mathf.Lerp(0.42f, 1.15f, Mathf.Clamp01(_curlAccum / 0.24f));
                        LiveBladeCurl.localScale = Vector3.one * s;
                    }
                }
                _activelyCuttingWood = false;
            }

            if (Kind == StationKind.LeadKiln)
            {
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    // DOTween-style smooth OutCubic furnace door rotation (90° open in 0.55s, 0° closed in 0.42s)
                    int desiredState = _kilnDoorClosed ? 1 : 0;
                    if (_kilnDoorTweenState != desiredState)
                    {
                        bool wasClosed = _kilnDoorTweenState == 1;
                        _kilnDoorTweenState = desiredState;
                        Vector3 baseEul = _baseToolLocalRot.eulerAngles;
                        if (_kilnDoorClosed)
                        {
                            AnimatedLeverOrHead.DOLocalRotate(new Vector3(baseEul.x, baseEul.y, baseEul.z), 0.42f)
                                .SetEase(TweenEase.InOutQuad);
                        }
                        else
                        {
                            AnimatedLeverOrHead.DOLocalRotate(new Vector3(baseEul.x, baseEul.y + 90f, baseEul.z), 0.55f)
                                .SetEase(TweenEase.OutCubic);
                        }
                    }
                }
                if (KilnTempKnob != null)
                {
                    // Sculpted pointer rests at 7:30 (0°) = Level 1 (Lowest), rotates CLOCKWISE (-Z) to 12:00 (-135°) = Level 2, 4:30 (-270°) = Level 3!
                    float targetTempZ = _kilnHeatLevel == 1 ? 0f : (_kilnHeatLevel == 2 ? -135f : -270f);
                    _kilnTempAngleZ = Mathf.Lerp(_kilnTempAngleZ, targetTempZ, Time.deltaTime * 14f);
                    KilnTempKnob.localRotation = Quaternion.Euler(0f, 0f, _kilnTempAngleZ);
                }
                if (KilnTimeKnob != null)
                {
                    float setTimeZ = _kilnTimeLevel == 1 ? 0f : (_kilnTimeLevel == 2 ? -135f : -270f);
                    // While baking, timer knob winds counter-clockwise smoothly back to 0° (7:30 = OFF)!
                    float targetTimeZ = _kilnAutoBaking ? Mathf.Lerp(setTimeZ, 0f, _kilnBakeProgress) : setTimeZ;
                    _kilnTimeAngleZ = Mathf.Lerp(_kilnTimeAngleZ, targetTimeZ, Time.deltaTime * 14f);
                    KilnTimeKnob.localRotation = Quaternion.Euler(0f, 0f, _kilnTimeAngleZ);
                }
                if (SecondaryAnimatedPart != null)
                {
                    float temp01 = Mathf.InverseLerp(200f, 1200f, _kilnTempC);
                    SecondaryAnimatedPart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(125f, -125f, temp01));
                }
                if (KilnGlowLight != null)
                {
                    float heat01 = Mathf.InverseLerp(220f, 1100f, _kilnTempC);
                    KilnGlowLight.intensity = Mathf.Lerp(0.35f, 4.8f, heat01) + Mathf.Sin(Time.time * 14f) * (0.25f * heat01);
                    KilnGlowLight.color = Color.Lerp(new Color(0.85f, 0.35f, 0.12f), new Color(1.0f, 0.65f, 0.22f), heat01);
                }
                if (StatusLampRenderer != null)
                {
                    var smat = StatusLampRenderer.material;
                    if (_kilnAutoBaking)
                    {
                        Color greenCol = new Color(0.18f, 0.96f, 0.42f);
                        if (smat.HasProperty("_BaseColor")) smat.SetColor("_BaseColor", greenCol);
                        if (smat.HasProperty("_Color")) smat.SetColor("_Color", greenCol);
                        if (smat.HasProperty("_EmissionColor"))
                        {
                            smat.EnableKeyword("_EMISSION");
                            smat.SetColor("_EmissionColor", greenCol * 3.2f);
                        }
                    }
                    else
                    {
                        Color offCol = new Color(0.28f, 0.14f, 0.12f);
                        if (smat.HasProperty("_BaseColor")) smat.SetColor("_BaseColor", offCol);
                        if (smat.HasProperty("_Color")) smat.SetColor("_Color", offCol);
                        if (smat.HasProperty("_EmissionColor"))
                        {
                            smat.EnableKeyword("_EMISSION");
                            smat.SetColor("_EmissionColor", new Color(0.18f, 0.04f, 0.03f));
                        }
                    }
                }
                if (_kilnAutoBaking && SlottedItem != null && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
                {
                    _kilnDoorClosed = true;
                    var fCtrl = GetComponentInChildren<FurnaceController>(true);
                    float liveTemp = fCtrl != null ? fCtrl.CurrentTemperatureC : _kilnTempC;
                    _kilnTempC = liveTemp;
                    FurnaceTempZone targetZone = FurnaceController.GetTargetZoneForFormula(SlottedItem.GraphiteScoops, SlottedItem.ClayScoops);
                    FurnaceTempZone curZone = FurnaceController.GetZoneForTemp(liveTemp);

                    _kilnBakeElapsed += Time.deltaTime;
                    if (curZone == targetZone)
                        _kilnInTargetZoneSec += Time.deltaTime;
                    if (curZone == FurnaceTempZone.Overheat_Red)
                        _kilnOverheatSec += Time.deltaTime;

                    _kilnBakeProgress = Mathf.Clamp01(_kilnBakeElapsed / Mathf.Max(5f, _kilnBakeDurationSec));
                    if (_kilnBakeProgress >= 1f)
                    {
                        _kilnAutoBaking = false;
                        PencilRoomAudio.Instance?.PlayInspectBell(true);
                        CompleteKilnBaking(PencilRoomGameManager.Instance, null);
                    }
                }
                if (_kilnExtractActive)
                {
                    _kilnTraySlideT = Mathf.MoveTowards(_kilnTraySlideT, 1f, Time.deltaTime / 1.25f);
                    _kilnTempC = Mathf.MoveTowards(_kilnTempC, 230f, Time.deltaTime * 620f);
                    if (_kilnTraySlideT < 0.75f && Random.value < 0.28f)
                        EmitColoredParticles(new Color(0.84f, 0.86f, 0.90f), 2);
                    if (_kilnTraySlideT >= 1f)
                    {
                        _kilnExtractActive = false;
                        var gmK = PencilRoomGameManager.Instance;
                        if (gmK != null && gmK.Player != null && gmK.Player.IsFocusMode && gmK.Player.FocusedStation == this)
                            gmK.Player.ExitFocusMode();
                        if (gmK != null && SlottedItem != null)
                        {
                            if (_kilnExtractIdeal)
                                gmK.NotifyToast($"Lõi {SlottedItem.Grade} đã trượt ra cửa lò & hạ nhiệt! Bấm [E] lấy lắp vào Trạm 1.", new Color(0.32f, 0.94f, 0.58f));
                            else
                                gmK.NotifyToast($"Lõi {SlottedItem.Grade} đã ra ngoài (hơi giòn/cong do bột hoặc nhiệt lò). Bấm [E] lấy sang Trạm 1.", new Color(0.95f, 0.60f, 0.28f));
                        }
                    }
                }
                if (SlottedItem != null)
                {
                    bool slidOut = SlottedItem.PartKind == RawPartKind.GraphiteRod;
                    float slideAmt = slidOut ? Mathf.SmoothStep(0f, 1f, _kilnExtractActive ? _kilnTraySlideT : 1f) : 0f;
                    Vector3 rodPos = new Vector3(0f, Mathf.Lerp(0f, -0.015f, slideAmt), Mathf.Lerp(0f, -0.25f, slideAmt));
                    SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, rodPos, Time.deltaTime * 14f);
                }
            }

            if (Kind == StationKind.GraphiteCutter)
            {
                bool isPowder = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch;
                bool isRolling = isPowder && _bakeryStage == 1;
                if (isRolling && _doughTransferT < 1f)
                {
                    _doughTransferT = Mathf.MoveTowards(_doughTransferT, 1f, Time.deltaTime / 1.05f);
                    _pestlePlunge = 0f;
                }
                if (SlottedItem != null && isPowder)
                {
                    SlottedItem.transform.localScale = Vector3.one * 1.48f;
                    // SlottedItem is parented under SlotAnchor (-0.56, 0.170, 0.08).
                    // Phase 1: inside mortar bowl. Transfer: arcs visibly into top funnel hopper (0.282, 0.440, 0.280)!
                    Vector3 bowlPos = new Vector3(0f, 0.005f, 0f);
                    Vector3 hopperPos = new Vector3(0.842f, 0.270f, 0.200f);
                    Vector3 boardPos = hopperPos;

                    if (isRolling && _doughTransferT >= 1f)
                    {
                        float remain01 = Mathf.Clamp01(1f - (_extrudedRodsInBatch + _extrudeProgress) / 3f);
                        float hScale = Mathf.Lerp(0.18f, 1.25f, remain01);
                        SlottedItem.transform.localScale = new Vector3(hScale, hScale * 0.85f, hScale);
                        SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, hopperPos - Vector3.up * ((1f - remain01) * 0.10f), Time.deltaTime * 12f);
                    }

                    if (isRolling && _doughTransferT < 1f)
                    {
                        float arcT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_doughTransferT - 0.12f) / 0.74f));
                        Vector3 arcPos = Vector3.Lerp(bowlPos, boardPos, arcT);
                        arcPos.y += Mathf.Sin(arcT * Mathf.PI) * 0.18f;
                        SlottedItem.transform.localPosition = arcPos;
                        SlottedItem.transform.localRotation = Quaternion.Euler(0f, 0f, -arcT * 180f);
                        if (arcT >= 0.99f && !_doughLandedFxPlayed)
                        {
                            _doughLandedFxPlayed = true;
                            SlottedItem.transform.localRotation = Quaternion.identity;
                            SlottedItem.LiveKneadSquish = 0.72f;
                            SlottedItem.RefreshVisuals();
                            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                            EmitColoredParticles(new Color(0.92f, 0.92f, 0.90f), 8);
                        }
                    }
                    else
                    {
                        Vector3 doughTarget = isRolling ? boardPos : bowlPos;
                        SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, doughTarget, Time.deltaTime * 14f);
                        SlottedItem.transform.localRotation = Quaternion.Slerp(SlottedItem.transform.localRotation, Quaternion.identity, Time.deltaTime * 14f);
                    }
                }
                if (_catchTrayItem != null)
                {
                    _catchTrayItem.transform.localScale = Vector3.one;
                    _catchTrayItem.transform.localPosition = Vector3.Lerp(_catchTrayItem.transform.localPosition, new Vector3(0.842f, -0.170f, -0.420f), Time.deltaTime * 14f);
                }
                if (DiegeticBoardRoot != null)
                {
                    // Hide the empty static catch tray while the filled ceramic tray (1..4 rods) sits in its exact spot!
                    bool showEmptyCatch = _catchTrayItem == null;
                    if (DiegeticBoardRoot.activeSelf != showEmptyCatch) DiegeticBoardRoot.SetActive(showEmptyCatch);
                }
                if (SecondaryAnimatedPart != null)
                {
                    // Spin the separated Grinder gear wheel + hand crank smoothly around its true axle (local Z)!
                    SecondaryAnimatedPart.localRotation = Quaternion.Euler(0f, 0f, -_crankAngleDeg);
                }
            }
            if (Kind == StationKind.InspectionTray)
            {
                Transform sharpRoot = GetSharpenerRoot();
                if (sharpRoot != null)
                {
                    if (AnimatedLeverOrHead == null)
                        AnimatedLeverOrHead = sharpRoot.Find("CrankHandle");
                    if (SecondaryAnimatedPart == null)
                        SecondaryAnimatedPart = sharpRoot.Find("ShavingsTray");
                    if (!_capturedToolOrigin && AnimatedLeverOrHead != null)
                        CaptureToolOrigin();
                    if (!_sharpenerTrayCaptured && SecondaryAnimatedPart != null)
                    {
                        _sharpenerTrayBaseLocalPos = SecondaryAnimatedPart.localPosition;
                        _sharpenerTrayCaptured = true;
                    }
                }

                // Spin CrankHandle cleanly around its exact Blender local Z axle!
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    if (sharpRoot != null)
                        AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(0f, 0f, -_crankAngleDeg);
                    else
                        AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(_crankAngleDeg, 0f, 0f);
                }

                if (_sharpenerVibeTimer > 0f)
                {
                    _sharpenerVibeTimer = Mathf.Max(0f, _sharpenerVibeTimer - Time.deltaTime);
                    if (_sharpenerTrayCaptured && SecondaryAnimatedPart != null)
                    {
                        float j = _sharpenerVibeTimer > 0.01f ? Mathf.Sin(Time.time * 62f) * 0.008f : 0f;
                        SecondaryAnimatedPart.localPosition = _sharpenerTrayBaseLocalPos + new Vector3(j, 0f, j * 0.5f);
                    }
                }
                else if (_sharpenerTrayCaptured && SecondaryAnimatedPart != null)
                {
                    SecondaryAnimatedPart.localPosition = Vector3.Lerp(SecondaryAnimatedPart.localPosition, _sharpenerTrayBaseLocalPos, Time.deltaTime * 16f);
                }

                if (SlottedItem != null && SlottedItem.Stage >= PencilStage.Sanded)
                {
                    if (sharpRoot != null && IsSharpenerPhase)
                    {
                        // Smoothly animate pencil insertion into the real open circular hole on +Z face of SM_Station6_PencilSharpener!
                        float targetInsert = _sharpenerInserted ? 1f : 0f;
                        _sharpenerInsertT = Mathf.MoveTowards(_sharpenerInsertT, targetInsert, Time.deltaTime * 2.8f);
                        float eased = Mathf.SmoothStep(0f, 1f, _sharpenerInsertT);

                        Vector3 holeRimWorld = sharpRoot.TransformPoint(new Vector3(0.1273f, 0.2094f, 0.3577f));
                        Vector3 holeOutDir = sharpRoot.forward; // +Z extends outward from the circular pencil hole
                        Vector3 sharpUp = sharpRoot.up;

                        // Dynamic front-tip distance based on real physical shortening & cone length!
                        float itemScale = Mathf.Max(0.25f, SlottedItem.transform.lossyScale.x);
                        float frontTipAbsX = Mathf.Abs(SlottedItem.GetFrontTipLocalX());
                        float shortenX = Mathf.Clamp(SlottedItem.SharpenedLengthLoss, 0f, 0.58f) * 0.19f;
                        // Pulled out: real physical front tip hovers cleanly ~5.5cm outside the hole so player can visually inspect the freshly shaved cone & needle!
                        float outDistWaiting = (frontTipAbsX + 0.036f) * itemScale;
                        // Inserted: barrel feeds deeper inside the steel blades as wood is shaved off (ferrule visibly approaches the sharpener mouth!)
                        float outDistInserted = Mathf.Max(-0.075f, (0.090f - shortenX - 0.036f - SlottedItem.TipSharpness * 0.014f)) * itemScale;
                        float vibe = _sharpenerVibeTimer > 0.01f ? Mathf.Sin(Time.time * 58f) * (0.0018f + _sharpenerTipStress * 0.0024f) : 0f;
                        Vector3 targetWorldPos = holeRimWorld + holeOutDir * (Mathf.Lerp(outDistWaiting, outDistInserted, eased) + vibe) - sharpUp * (0.010f * itemScale);
                        Quaternion targetWorldRot = sharpRoot.rotation * Quaternion.Euler(0f, -90f, 0f);

                        SlottedItem.transform.position = Vector3.Lerp(SlottedItem.transform.position, targetWorldPos, Time.deltaTime * 16f);
                        SlottedItem.transform.rotation = Quaternion.Slerp(SlottedItem.transform.rotation, targetWorldRot, Time.deltaTime * 16f);
                        if (_sharpenerInserted)
                        {
                            // Tactile blade chatter while cranking (vibrates harder as stress climbs toward snapping!)
                            float chatterAmp = 2.4f + _sharpenerTipStress * 8.0f;
                            SlottedItem.VisualRollAngleDeg = _sharpenerVibeTimer > 0.01f ? Mathf.Sin(Time.time * 48f) * chatterAmp : 0f;
                        }
                        else
                        {
                            // Slow gentle rotation when pulled out so player can inspect 360 deg of the cone & lead tip (plus RMB drag!)
                            _sharpenerInspectRoll = (_sharpenerInspectRoll + Time.deltaTime * 28f) % 360f;
                            SlottedItem.VisualRollAngleDeg = _sharpenerInspectRoll;
                        }
                    }
                    else
                    {
                        // Resting horizontally on the inspection desk mat (waiting for FerruleKit OR freshly sharpened & pulled out!)
                        _sharpenerInsertT = Mathf.MoveTowards(_sharpenerInsertT, 0f, Time.deltaTime * 3.5f);
                        SlottedItem.VisualRollAngleDeg = Mathf.Lerp(SlottedItem.VisualRollAngleDeg, 0f, Time.deltaTime * 10f);
                        SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, Vector3.zero, Time.deltaTime * 10f);
                        SlottedItem.transform.localRotation = Quaternion.Slerp(SlottedItem.transform.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                    }
                }
            }
            if (Kind == StationKind.GlueAndPress)
            {
                if (_leadFitAnimActive && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted)
                {
                    _leadFitAnimT = Mathf.MoveTowards(_leadFitAnimT, 1f, Time.deltaTime / 1.05f);
                    float dropT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_leadFitAnimT / 0.58f));
                    SlottedItem.SetLeadCoreAnimOffset((1f - dropT) * 0.055f, 0f, (1f - dropT) * 5f);
                    if (!_leadFitSnapped && _leadFitAnimT >= 0.58f)
                    {
                        _leadFitSnapped = true;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        PencilRoomAudio.Instance?.PlayWoodBump(_leadFitBadGroove ? 0.85f : 0.6f);
                        var gmG = PencilRoomGameManager.Instance;
                        gmG?.Player?.AddCameraImpulse(0.006f);
                        EmitColoredParticles(new Color(0.24f, 0.25f, 0.27f), 5);
                        if (_leadFitBadGroove)
                            gmG?.TriggerImpactStamp("LẮP CHÌ HƠI LỆCH!", new Color(0.96f, 0.55f, 0.25f), false);
                        else
                            gmG?.TriggerImpactStamp("LẮP LÕI CHÌ KHÍT RÃNH!", new Color(0.30f, 0.88f, 0.95f), true);
                    }
                    if (_leadFitAnimT >= 1f)
                    {
                        _leadFitAnimActive = false;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        var gmEnd = PencilRoomGameManager.Instance;
                        if (gmEnd != null && !IsPlayerOnFrontWorkSide(gmEnd.Player))
                            gmEnd.NotifyToast("Đã lắp chì xong! Đi vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để tra keo!", new Color(0.95f, 0.78f, 0.30f));
                        else
                            gmEnd?.NotifyToast("Pha 2: Click [Chuột trái] cầm lọ keo trên bàn, rồi giữ [Chuột phải / F] bóp keo đủ 10/10 đốt!", new Color(0.95f, 0.84f, 0.34f));
                    }
                }
                if (_pressClampPending && SlottedItem != null && SlottedItem.Stage == PencilStage.Assembled)
                {
                    if (_lidDropT < 1f)
                    {
                        _lidDropT = Mathf.MoveTowards(_lidDropT, 1f, Time.deltaTime / 0.55f);
                        float ld = Mathf.SmoothStep(0f, 1f, _lidDropT);
                        // Drop onto a visibly UNPRESSED loose gap (liftY=0.018, tilt=4.2 deg) until the screw press physically crushes it shut!
                        SlottedItem.SetTopWoodAnimOffset(Mathf.Lerp(0.072f, 0.018f, ld), Mathf.Lerp(14f, 4.2f, ld));
                        if (_lidDropT >= 1f && !_lidDroppedFx)
                        {
                            _lidDroppedFx = true;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                            PencilRoomGameManager.Instance?.Player?.AddCameraImpulse(0.006f);
                            EmitColoredParticles(new Color(0.94f, 0.92f, 0.86f), 5);
                        }
                    }
                    else
                    {
                        // Physically close the unpressed wood gap as the PressPlate cranks down;
                        // once locked to cure / dry, keep the glued top wood seated shut while the metal plate rises off!
                        float effectiveClose = (_pressState == PressCycleState.CuringGlue || _pressState == PressCycleState.Unclamping)
                            ? Mathf.Max(_pressVisualProgress, _pressLockedForce)
                            : _pressVisualProgress;
                        float closeT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.82f, effectiveClose));
                        SlottedItem.SetTopWoodAnimOffset(Mathf.Lerp(0.018f, 0f, closeT), Mathf.Lerp(4.2f, 0f, closeT));
                    }
                }
                if (SecondaryAnimatedPart != null && _glueAnchorsInitialized)
                {
                    var gmNoz = PencilRoomGameManager.Instance;
                    bool focusedGlue = gmNoz != null && gmNoz.Player != null && gmNoz.Player.IsFocusMode && gmNoz.Player.FocusedStation == this
                        && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted && !_leadFitAnimActive;
                    if (!focusedGlue)
                    {
                        _isHoldingGlueBottle = false;
                        _isSqueezingGlue = false;
                        _isSqueezingInAir = false;
                    }

                    // Glue bottle ALWAYS stays physically visible on the workbench (never vanishes!)
                    if (!SecondaryAnimatedPart.gameObject.activeSelf)
                        SecondaryAnimatedPart.gameObject.SetActive(true);

                    bool activelySqueezing = _isHoldingGlueBottle && focusedGlue && (_isSqueezingGlue || _isSqueezingInAir);
                    _glueStream01 = Mathf.MoveTowards(_glueStream01, activelySqueezing ? 1f : 0f, Time.deltaTime * (activelySqueezing ? 12f : 9f));

                    if (_isHoldingGlueBottle && focusedGlue)
                    {
                        // Hover slightly higher when aiming, dip close & visibly squish bottle inward when squeezing glue out!
                        float liftY = activelySqueezing ? 0.008f : 0.032f;
                        Vector3 targetPos = new Vector3(
                            _glueWorkBaseLocalPos.x + _glueNozzleX,
                            _glueWorkBaseLocalPos.y + liftY,
                            _glueWorkBaseLocalPos.z + _glueNozzleZ);
                        float pulse = activelySqueezing ? Mathf.Sin(Time.time * 22f) * 0.025f : 0f;
                        Quaternion targetRot = activelySqueezing
                            ? Quaternion.Euler(9f + pulse * 40f, 0f, 10f)
                            : Quaternion.Euler(0f, 0f, 14f);
                        Vector3 targetScale = activelySqueezing
                            ? new Vector3(0.78f - pulse, 1.07f + pulse, 0.80f - pulse)
                            : Vector3.one;

                        SecondaryAnimatedPart.localPosition = Vector3.Lerp(SecondaryAnimatedPart.localPosition, targetPos, Time.deltaTime * 18f);
                        SecondaryAnimatedPart.localRotation = Quaternion.Slerp(SecondaryAnimatedPart.localRotation, targetRot, Time.deltaTime * 16f);
                        SecondaryAnimatedPart.localScale = Vector3.Lerp(SecondaryAnimatedPart.localScale, targetScale, Time.deltaTime * 18f);
                    }
                    else
                    {
                        // Smoothly return upright onto the workbench beside the glue press
                        SecondaryAnimatedPart.localPosition = Vector3.Lerp(SecondaryAnimatedPart.localPosition, _glueRestLocalPos, Time.deltaTime * 11f);
                        SecondaryAnimatedPart.localRotation = Quaternion.Slerp(SecondaryAnimatedPart.localRotation, _glueRestLocalRot, Time.deltaTime * 11f);
                        SecondaryAnimatedPart.localScale = Vector3.Lerp(SecondaryAnimatedPart.localScale, Vector3.one, Time.deltaTime * 12f);
                    }

                    UpdateGlueStreamVisuals(activelySqueezing, _isSqueezingGlue && focusedGlue);
                    _isSqueezingGlue = false;
                    _isSqueezingInAir = false;
                }
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    // Tick background glue curing timer even when player leaves Focus Mode to multitask!
                    if (_pressClampPending && _pressState == PressCycleState.CuringGlue && SlottedItem != null)
                    {
                        _pressCureProgress = Mathf.MoveTowards(_pressCureProgress, 1f, Time.deltaTime / PressCureDurationSec);
                        if (_pressCureProgress >= 1f)
                        {
                            _pressState = PressCycleState.Unclamping;
                            PencilRoomAudio.Instance?.PlayInspectBell(true);
                            PencilRoomGameManager.Instance?.NotifyToast("KEO ĐÃ KHÔ 100%! Vào Trạm 3 [F / Chuột trái] rồi xoay NGƯỢC chiều kim đồng hồ mở kẹp!", new Color(0.32f, 0.94f, 0.62f));
                        }
                    }

                    if (_pressClampPending && _lidDropT >= 1f)
                    {
                        _pressVisualProgress = Mathf.MoveTowards(_pressVisualProgress, _pressClampProgress, Time.deltaTime * 6.5f);
                    }
                    else if (_autoClampTimer > 0f)
                    {
                        _autoClampTimer = Mathf.Max(0f, _autoClampTimer - Time.deltaTime);
                        float norm = 1f - (_autoClampTimer / 0.55f); // 0..1
                        // Quick screw down (0..0.42), brief lock (0.42..0.58), smooth unscrew up (0.58..1.0)
                        if (norm < 0.42f)
                            _pressVisualProgress = Mathf.SmoothStep(0f, 0.80f, norm / 0.42f);
                        else if (norm < 0.58f)
                            _pressVisualProgress = 0.80f;
                        else
                            _pressVisualProgress = Mathf.SmoothStep(0.80f, 0f, (norm - 0.58f) / 0.42f);
                    }
                    else if (_pressHoldImpactTimer > 0f)
                    {
                        _pressHoldImpactTimer = Mathf.Max(0f, _pressHoldImpactTimer - Time.deltaTime);
                    }
                    else if (_pressVisualProgress > 0f)
                    {
                        // Smooth mechanical unscrew & lift back to resting open height
                        _pressVisualProgress = Mathf.MoveTowards(_pressVisualProgress, 0f, Time.deltaTime * 2.25f);
                    }

                    _pressRumbleAmp = Mathf.MoveTowards(_pressRumbleAmp, 0f, Time.deltaTime * 9f);
                    float stroke = PressStrokeDistance > 0.001f ? PressStrokeDistance : 0.072f;
                    float eased = Mathf.SmoothStep(0f, 1f, _pressVisualProgress);
                    float dropY = -stroke * eased;
                    float rumble = _pressRumbleAmp > 0.001f ? Mathf.Sin(Time.time * 48f) * 0.0024f * _pressRumbleAmp : 0f;
                    AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(rumble * 0.65f, dropY + rumble, 0f);

                    if (PressScrewSpinPivot != null && _capturedScrewOrigin)
                    {
                        // 2.5 full clockwise turns (900 deg) synced with vertical screw travel + tactile strain jitter when heavy
                        float strainJitter = _pressRumbleAmp > 0.55f ? Mathf.Sin(Time.time * 58f) * 1.4f * _pressRumbleAmp : 0f;
                        float screwSpinDeg = eased * 900f + strainJitter;
                        PressScrewSpinPivot.localRotation = _baseScrewLocalRot * Quaternion.Euler(0f, screwSpinDeg, 0f);
                    }
                }
            }
            if (Kind == StationKind.TrimAndSand)
            {
                float rpmTarget = _sanderMotorOn ? 1f : 0f;
                float rpmRate = _sanderMotorOn ? 1.55f : 0.90f;
                _sanderRpm01 = Mathf.MoveTowards(_sanderRpm01, rpmTarget, Time.deltaTime * rpmRate);
                if (_sanderRpm01 > 0.01f && AnimatedLeverOrHead != null)
                {
                    // Spin Sander_Drum smoothly around its true cylinder axis (local Z)!
                    AnimatedLeverOrHead.Rotate(0f, 0f, 1650f * _sanderRpm01 * Time.deltaTime, Space.Self);
                }

                if (SlottedItem != null && SlottedItem.Stage < PencilStage.Sanded)
                {
                    float zPush = _latheEngaged ? 0.036f : 0f;
                    SlottedItem.transform.localPosition = Vector3.Lerp(
                        SlottedItem.transform.localPosition,
                        new Vector3(_sandSlideX, 0f, zPush),
                        Time.deltaTime * 16f);
                    _latheEngaged = false;
                }
            }

            if (AnimatedLeverOrHead == null || !_capturedToolOrigin) return;

            if (Kind == StationKind.GraphiteCutter)
            {
                if (DiegeticAngleNeedle != null)
                {
                    float rPos = Mathf.Lerp(-0.044f, 0.044f, Mathf.InverseLerp(0.40f, 0.90f, _mixGraphiteRatio));
                    DiegeticAngleNeedle.localPosition = new Vector3(rPos, 0.015f, -0.002f);
                }
                if (DiegeticPressNeedle != null)
                {
                    float mPos = Mathf.Lerp(-0.044f, 0.044f, Mathf.InverseLerp(0.10f, 0.95f, _mixMoisture));
                    DiegeticPressNeedle.localPosition = new Vector3(mPos, -0.014f, -0.002f);
                }
                bool kneading = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0;
                if (kneading)
                {
                    float r = 0.032f * (1f - _pestlePlunge * 0.25f);
                    float px = Mathf.Cos(_pestleAngle) * r;
                    float pz = Mathf.Sin(_pestleAngle) * r;
                    float py = -_pestlePlunge * 0.026f;
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(px, py, pz), Time.deltaTime * 18f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot * Quaternion.Euler(Mathf.Sin(_pestleAngle) * 14f, 0f, -Mathf.Cos(_pestleAngle) * 14f), Time.deltaTime * 16f);
                }
                else
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(0f, 0.055f, 0f), Time.deltaTime * 10f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, Time.deltaTime * 10f);
                }
            }
            else if (Kind == StationKind.PaintAndFerrule)
            {
                var gmP = PencilRoomGameManager.Instance;
                bool focusedPaint = gmP != null && gmP.Player != null && gmP.Player.IsFocusMode && gmP.Player.FocusedStation == this
                    && SlottedItem != null && SlottedItem.Stage == PencilStage.Sanded;
                if (!focusedPaint)
                {
                    _isHoldingPaintBrush = false;
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, Time.deltaTime * 10f);
                    _brushDippingNow = false;
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, Time.deltaTime * 10f);
                }

                if (_paintRippleRing != null && _paintRippleRing.gameObject.activeSelf)
                {
                    _paintRippleT += Time.deltaTime * 2.2f;
                    if (_paintRippleT >= 1f)
                    {
                        _paintRippleRing.gameObject.SetActive(false);
                    }
                    else
                    {
                        float r = Mathf.Lerp(0.012f, 0.056f, Mathf.SmoothStep(0f, 1f, _paintRippleT));
                        _paintRippleRing.localScale = new Vector3(r, 0.0010f, r);
                        if (_paintRippleMat != null)
                        {
                            Color rc = _paintRippleColor;
                            rc.a = (1f - _paintRippleT) * 0.24f;
                            if (_paintRippleMat.HasProperty("_BaseColor")) _paintRippleMat.SetColor("_BaseColor", rc);
                            if (_paintRippleMat.HasProperty("_Color")) _paintRippleMat.SetColor("_Color", rc);
                        }
                    }
                }

                if (!_isHoldingPaintBrush && !_crimpPending)
                {
                    // Rest naturally beside the paint tray on the workbench
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _paintBrushRestLocalPos, Time.deltaTime * 10f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _paintBrushRestLocalRot, Time.deltaTime * 10f);
                }
                else if (_isHoldingPaintBrush && focusedPaint)
                {
                    Vector3 targetPos;
                    Quaternion targetRot;
                    if (_brushDippingNow && _brushActionMode > 0)
                    {
                        Vector3 actPos = _brushActionMode == 1 && _brushDipPotIdx >= 0 && _brushDipPotIdx < _paintPotLocalPos.Length
                            ? _paintPotLocalPos[_brushDipPotIdx]
                            : _brushActionLocalPos;
                        float freq = _brushActionMode == 3 ? 21f : (_brushActionMode == 2 ? 11f : 13f);
                        float rad = _brushActionMode == 2 ? 0.014f : (_brushActionMode == 4 ? 0.011f : 0.006f);
                        float depthY = _brushActionMode == 4 ? 0.002f : (_brushActionMode == 2 ? 0.001f : -0.012f);
                        float swirlX = Mathf.Cos(Time.time * freq) * rad;
                        float swirlZ = Mathf.Sin(Time.time * freq) * rad;
                        targetPos = new Vector3(actPos.x + swirlX, actPos.y + depthY, actPos.z + swirlZ);
                        float tilt = _brushActionMode == 4 ? 26f : 9f;
                        targetRot = Quaternion.Euler(tilt + Mathf.Sin(Time.time * freq) * 4f, 0f, -12f + Mathf.Cos(Time.time * freq) * 5f);
                    }
                    else
                    {
                        float hoverY = _brushPress01 > 0.1f
                            ? (SlotAnchor != null ? SlotAnchor.localPosition.y + 0.0175f : 0.080f)
                            : _brushCursorLocalPos.y;
                        targetPos = new Vector3(_brushCursorLocalPos.x, hoverY, _brushCursorLocalPos.z);
                        // Natural hand-held artist brush posture: leans with horizontal stroke drag!
                        float dragLeanZ = Mathf.Clamp(_brushVelX * 190f, -24f, 24f);
                        float pressPitch = Mathf.Lerp(22f, 34f, _brushPress01);
                        targetRot = Quaternion.Euler(pressPitch, -8f, -18f + dragLeanZ);
                    }
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, targetPos, Time.deltaTime * 22f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, targetRot, Time.deltaTime * 18f);
                }

                UpdatePaintBrushTipVisuals();
            }
        }
    }
}

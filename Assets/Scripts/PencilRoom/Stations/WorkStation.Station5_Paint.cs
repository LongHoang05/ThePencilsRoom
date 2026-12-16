using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void TriggerPaintPotRipple(int potIdx, Color col)
        {
            if (potIdx < 0 || potIdx >= _paintPotLocalPos.Length) return;
            TriggerPaintRippleAt(_paintPotLocalPos[potIdx] + new Vector3(0f, 0.002f, 0f), col);
        }

        private void TriggerPaintRippleAt(Vector3 localPos, Color col)
        {
            if (_paintRippleRing == null) return;
            _paintRippleRing.localPosition = localPos;
            _paintRippleRing.gameObject.SetActive(true);
            _paintRippleT = 0f;
            _paintRippleColor = Color.Lerp(col, Color.white, 0.35f);
        }

        private void UpdatePaintBrushTipVisuals()
        {
            Color pCol = _activeBrushColor;
            float ink = Mathf.Clamp01(_brushInkAmount);
            bool colChanged = Mathf.Abs(pCol.r - _lastBristleTexRgb.r) + Mathf.Abs(pCol.g - _lastBristleTexRgb.g) + Mathf.Abs(pCol.b - _lastBristleTexRgb.b) > 0.03f;

            if (_brushBristleTex != null && _brushBristlePixels != null
                && (Mathf.Abs(ink - _lastBristleTexInk) > 0.025f || colChanged))
            {
                _lastBristleTexInk = ink;
                _lastBristleTexRgb = pCol;

                // Crisp 128x128 organic horsehair bristle fibers with natural capillary paint wicking from tip (v=0) up toward ferrule (v=1)!
                const int w = 128;
                const int h = 128;
                Color dryRootCol = new Color(0.14f, 0.10f, 0.08f);
                Color dryTipCol = new Color(0.28f, 0.22f, 0.16f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float ang = u * Mathf.PI * 2f;
                    // Fine individual hair strands + clumps
                    float strand = 0.5f + 0.28f * Mathf.Sin(ang * 34f) + 0.16f * Mathf.Sin(ang * 79f + 1.1f) + 0.06f * Mathf.Sin(ang * 131f);
                    float clump = 0.5f * Mathf.Sin(ang * 6f + 0.5f) + 0.35f * Mathf.Sin(ang * 15f + 2.3f) + 0.15f * Mathf.Sin(ang * 31f);
                    // Height up the bristles that paint has soaked (0 = dry, ~0.68 = freshly dipped — always leaving natural dark hairs near ferrule!)
                    float dipHeight = ink > 0.01f
                        ? Mathf.Clamp01(0.14f + ink * 0.48f + clump * 0.12f)
                        : 0f;

                    for (int y = 0; y < h; y++)
                    {
                        float v = y / (float)(h - 1); // 0 = brush tip, 1 = ferrule root
                        float fineHair = 0.78f + strand * 0.34f + Mathf.Sin(v * 20f + ang * 23f) * 0.03f;
                        // Darken right under the ferrule collar for natural ambient occlusion
                        float rootAo = Mathf.Lerp(1.0f, 0.62f, Mathf.SmoothStep(0.75f, 1.0f, v));
                        Color dryC = Color.Lerp(dryTipCol, dryRootCol, Mathf.SmoothStep(0f, 0.85f, v)) * (fineHair * rootAo);

                        Color finalC = dryC;
                        if (dipHeight > 0.005f)
                        {
                            // Feathered capillary soak along individual hair fibers
                            float soak = 1f - Mathf.SmoothStep(dipHeight - 0.18f, dipHeight + 0.05f, v);
                            float paintGroove = Mathf.Lerp(0.78f, 1.04f, strand) * Mathf.Lerp(1.03f, 0.88f, v);
                            Color wetC = new Color(
                                Mathf.Clamp01(pCol.r * paintGroove),
                                Mathf.Clamp01(pCol.g * paintGroove),
                                Mathf.Clamp01(pCol.b * paintGroove),
                                1f);
                            float strength = soak * Mathf.Lerp(0.40f, 0.96f, Mathf.SmoothStep(0f, 0.35f, ink));
                            finalC = Color.Lerp(dryC, wetC, strength);
                        }

                        _brushBristlePixels[y * w + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.r * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.g * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.b * 255f), 0, 255),
                            255);
                    }
                }
                _brushBristleTex.SetPixels32(_brushBristlePixels);
                _brushBristleTex.Apply(false, false);
            }

            if (_brushBristleMat != null)
            {
                // Keep bristles realistic matte-to-soft-satin (NO harsh plastic specular glare!)
                SetGlbRoughness(_brushBristleMat, Mathf.Lerp(0.88f, 0.56f, ink));
            }

            // Show subtle hanging droplet right at the tip ONLY when brush is overloaded (>103% paint)
            if (_overloadDropTr != null)
            {
                bool showOverload = _isHoldingPaintBrush && _brushInkAmount > 1.03f && !_brushDippingNow && _brushPress01 < 0.15f;
                if (_overloadDropTr.gameObject.activeSelf != showOverload)
                    _overloadDropTr.gameObject.SetActive(showOverload);
                if (showOverload)
                {
                    float over01 = Mathf.Clamp01((_brushInkAmount - 1.03f) / 0.19f);
                    float bob = Mathf.Sin(Time.time * 6.5f) * 0.0012f;
                    float s = Mathf.Lerp(0.0034f, 0.0052f, over01);
                    _overloadDropTr.localPosition = new Vector3(_bristleBendX, -0.0016f + bob, _bristleBendZ);
                    _overloadDropTr.localScale = new Vector3(s, s * 1.45f, s);
                    if (_overloadDropMat != null)
                    {
                        if (_overloadDropMat.HasProperty("_BaseColor")) _overloadDropMat.SetColor("_BaseColor", pCol);
                        if (_overloadDropMat.HasProperty("_Color")) _overloadDropMat.SetColor("_Color", pCol);
                    }
                }
            }

            // Real-time physical bristle bending! The soft tip trails and curves naturally opposite to stroke motion when pressed!
            if (_softBristleMesh != null && _softBristleRestVerts != null && AnimatedLeverOrHead != null)
            {
                float dt = Mathf.Max(0.004f, Time.deltaTime);
                Vector3 curPos = AnimatedLeverOrHead.localPosition;
                float vx = (curPos.x - _lastBrushLocX) / dt;
                float vz = (curPos.z - _lastBrushLocZ) / dt;
                _lastBrushLocX = curPos.x;
                _lastBrushLocZ = curPos.z;

                float targetBendX = 0f;
                float targetBendZ = 0f;
                if (_brushPress01 > 0.05f)
                {
                    // Trailing drag opposite stroke direction + gentle natural forward-sweep flex when pressed on the cylinder!
                    targetBendX = Mathf.Clamp(-vx * 0.016f, -0.0105f, 0.0105f);
                    targetBendZ = Mathf.Clamp(-vz * 0.014f + 0.0055f * _brushPress01, -0.0095f, 0.0095f);
                }
                else if (_brushDippingNow)
                {
                    float freq = _brushActionMode == 3 ? 20f : 13f;
                    targetBendX = Mathf.Sin(Time.time * freq) * 0.0052f;
                    targetBendZ = Mathf.Cos(Time.time * freq) * 0.0052f;
                }

                // Spring-damped bristle memory: bends smoothly on stroke, rebounds softly when lifted
                float bendLerp = (_brushPress01 > 0.05f || _brushDippingNow) ? 16f : 11f;
                _bristleBendX = Mathf.Lerp(_bristleBendX, targetBendX, Time.deltaTime * bendLerp);
                _bristleBendZ = Mathf.Lerp(_bristleBendZ, targetBendZ, Time.deltaTime * bendLerp);

                float bendMagSq = _bristleBendX * _bristleBendX + _bristleBendZ * _bristleBendZ;
                float fineMult = _brushSizeMode == 2 ? 0.36f : (_brushSizeMode == 1 ? 0.62f : 1.0f);
                float fanSpread = (1f + _brushPress01 * 0.16f - ink * 0.06f) * fineMult;

                for (int i = 0; i < _softBristleRestVerts.Length; i++)
                {
                    Vector3 rv = _softBristleRestVerts[i];
                    float t = _softBristleT[i]; // 0 = root (fixed at ferrule), 1 = soft tip (maximum flex!)
                    float t2 = t * t;
                    // Arc preservation: bending sideways lifts tip slightly along a circular arc instead of stretching or squashing!
                    float arcLiftY = Mathf.Min(_softBristleLen * 0.30f, bendMagSq * 16f * t2 + _brushPress01 * 0.0022f * t2);
                    float x = rv.x * Mathf.Lerp(1f, fanSpread, t) + _bristleBendX * t2;
                    float z = rv.z * Mathf.Lerp(1f, 1f + _brushPress01 * 0.12f, t) + _bristleBendZ * t2;
                    float y = rv.y + arcLiftY;
                    _softBristleLiveVerts[i] = new Vector3(x, y, z);
                }

                _softBristleMesh.vertices = _softBristleLiveVerts;
                _softBristleMesh.RecalculateNormals();
            }
        }

        private void StepPaintAndFerrule(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool lmbUp, bool rmbHeld, bool spaceDown, float dt)
        {
            // Ferrule & Eraser Tail Crimp Micro-Interaction
            if (SlottedItem.Stage == PencilStage.Painted && _crimpPending)
            {
                float drift = Mathf.Sin(Time.time * 2.1f) * 0.22f * dt;
                _crimpPos = Mathf.Clamp(_crimpPos + md.x * 0.0024f + rotateAxis * 0.85f * dt + drift, -0.95f, 0.95f);

                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(
                        AnimatedLeverOrHead.localPosition,
                        new Vector3(0.14f + _crimpPos * 0.035f, 0.13f, 0.08f),
                        Time.deltaTime * 16f);
                }

                if (lmbDown || spaceDown)
                {
                    _crimpPending = false;
                    bool bullsEye = Mathf.Abs(_crimpPos) <= 0.22f;
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = bullsEye ? 10 : 6;
                    SlottedItem.RefreshVisuals();
                    player?.ExitFocusMode();
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.014f);
                    if (bullsEye)
                    {
                        gm.TriggerImpactStamp("DẬP KHÍT TẨY 10/10!", new Color(0.98f, 0.80f, 0.25f), true);
                        gm.NotifyToast("Dập vòng đồng & tẩy chuẩn 10/10! Đem qua Khay Kiểm Tra.", new Color(0.98f, 0.80f, 0.25f));
                    }
                    else
                    {
                        gm.TriggerImpactStamp("VÒNG ĐỒNG HƠI LỆCH!", new Color(0.95f, 0.55f, 0.28f), false, true);
                        gm.NotifyToast("Dập hơi lệch tâm (-4 điểm Tẩy)! Đem qua Khay Kiểm Tra.", new Color(0.95f, 0.55f, 0.28f));
                    }
                }
                return;
            }

            if (SlottedItem.Stage >= PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã sơn xong! Bấm [E] lấy mang sang Bàn 6 (Gắn Tẩy, Chuốt & Soi).", new Color(0.32f, 0.92f, 0.58f));
                return;
            }
            if (SlottedItem.Stage != PencilStage.Sanded) return;

            if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
            {
                if (lmbDown)
                    player.EnterFocusMode(this);
                return;
            }

            if (!SlottedItem.IsLivePainting)
            {
                SlottedItem.IsLivePainting = true;
                if (!SlottedItem.HasCustomPaintedTexture)
                    SlottedItem.ResetPaintCanvas();
                _paintLoad = SlottedItem.LivePaintCoverage01;
                SlottedItem.RefreshVisuals();
            }

            var paintCam = Camera.main;
            Vector2 mousePos = UnityEngine.InputSystem.Mouse.current != null
                ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // Allow clicking on-screen HUD buttons (e.g. Rotate Pencil Left/Right) without painting/dipping underneath!
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

            // Step A: Paint brush rests beside the front-right paint pots until player clicks it with [LMB] to pick it up!
            if (!_isHoldingPaintBrush)
            {
                if (lmbDown && !pointerOverUi)
                {
                    Vector3 brushWorld = GetPaintBrushWorldPos();
                    Vector3 brushScreen = paintCam != null
                        ? paintCam.WorldToScreenPoint(brushWorld)
                        : new Vector3(Screen.width * 0.65f, Screen.height * 0.5f, 1f);
                    float distPx = Vector2.Distance(mousePos, new Vector2(brushScreen.x, brushScreen.y));
                    float grabRadiusPx = Mathf.Max(150f, Screen.height * 0.24f);
                    if (brushScreen.z > 0f && distPx <= grabRadiusPx)
                    {
                        _isHoldingPaintBrush = true;
                        _brushCursorLocalPos = new Vector3(_paintBrushRestLocalPos.x, 0.135f, _paintBrushRestLocalPos.z);
                        PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
                        PencilRoomAudio.Instance?.PlayScrollTick(1.22f);
                        gm.NotifyToast("Đã cầm cọ! Nhúng vào 1 trong 6 LON MÀU bên trái + [Chuột trái] rồi quét lên thân bút! (Xoay bút: [W / S] hoặc nút trên màn hình)", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        SetWarning("Hãy đưa chuột CLICK [Chuột trái] vào cây CỌ SƠN đặt bên phải bàn để cầm lên!", 1.2f);
                    }
                }
                return;
            }

            // Toggle Fine-Tip brush mode cleanly with [C] key (for #5 stripes & spiral patterns!)
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.cKey.wasPressedThisFrame)
                ToggleFineTipBrush();

            // Rotate the pencil barrel cleanly with [W / S] (plus on-screen buttons, [Scroll], or [RMB]) — hold [W/S] while dragging to paint spirals!
            float manualRoll = 0f;
            if (player != null && Mathf.Abs(player.MoveForwardAxis) > 0.05f) manualRoll += player.MoveForwardAxis * 185f * dt;
            if (Mathf.Abs(scrollSteps) > 0.1f) manualRoll += scrollSteps * 32f;
            if (rmbHeld) manualRoll += 160f * dt;
            if (Mathf.Abs(manualRoll) > 0.01f)
            {
                _rollAngleDeg = (_rollAngleDeg + manualRoll + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                SlottedItem.RefreshVisuals();
            }

            if (spaceDown && _paintLoad >= 0.80f)
            {
                FinalizePaintStep(gm, player);
                return;
            }

            if (pointerOverUi)
            {
                _brushDippingNow = false;
                _brushActionMode = 0;
                _hoveredPaintZoneLabel = "";
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 14f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);
                return;
            }

            // Step B: Project mouse cursor 1:1 onto the workbench painting plane (covers left-tray zones, 6 paint cans & centered pencil!)
            Vector3 slotLoc = SlotAnchor != null ? SlotAnchor.localPosition : new Vector3(0.14f, 0.068f, 0.06f);
            float prevBrushX = _brushSweepX;
            float localX = _brushCursorLocalPos.x;
            float localZ = _brushCursorLocalPos.z;
            if (paintCam != null)
            {
                Ray mRay = paintCam.ScreenPointToRay(mousePos);
                Plane workPlane = new Plane(Vector3.up, transform.TransformPoint(new Vector3(0f, slotLoc.y + 0.025f, slotLoc.z)));
                if (workPlane.Raycast(mRay, out float enterDist))
                {
                    Vector3 hitLocal = transform.InverseTransformPoint(mRay.GetPoint(enterDist));
                    localX = Mathf.Clamp(hitLocal.x, -0.42f, 0.42f);
                    localZ = Mathf.Clamp(hitLocal.z, -0.22f, 0.26f);
                }
            }

            _hoveredPaintZoneLabel = "";

            // Step B2: Check the 3 interactive LEFT-TRAY crafting zones using an exact raycast onto the tray-floor height plane (zero parallax offset!)
            if (_paintZonesReady)
            {
                float trayX = localX;
                float trayZ = localZ;
                if (paintCam != null)
                {
                    Ray tRay = paintCam.ScreenPointToRay(mousePos);
                    Plane trayPlane = new Plane(Vector3.up, transform.TransformPoint(_mixBayLocalPos));
                    if (trayPlane.Raycast(tRay, out float tEnter))
                    {
                        Vector3 tHit = transform.InverseTransformPoint(tRay.GetPoint(tEnter));
                        trayX = tHit.x;
                        trayZ = tHit.z;
                    }
                }
                float dMix = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_mixBayLocalPos.x, _mixBayLocalPos.z));
                float dRinse = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_rinseWellLocalPos.x, _rinseWellLocalPos.z));
                float dWipe = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_wipePadLocalPos.x, _wipePadLocalPos.z));

                // 1) #2 RINSE WATER WELL (lower-left square well 1): washes brush clean; water clouds with washed color!
                if (dRinse <= 0.036f && dRinse <= dWipe && dRinse <= dMix)
                {
                    _hoveredPaintZoneLabel = "Ô NƯỚC RỬA CỌ [Giữ Chuột trái]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_rinseWellLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_rinseWellLocalPos.x, _rinseWellLocalPos.y + 0.034f, _rinseWellLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 3;
                        _brushActionLocalPos = _rinseWellLocalPos;
                        if (lmbDown)
                        {
                            PencilRoomAudio.Instance?.PlayPaintDip();
                            TriggerPaintRippleAt(_rinseWellLocalPos + Vector3.up * 0.004f, _rinseWaterColor);
                            if (_rinseWaterMat != null)
                            {
                                if (_rinseWaterMat.HasProperty("_DipTime")) _rinseWaterMat.SetFloat("_DipTime", Time.time);
                                if (_rinseWaterMat.HasProperty("_DipStrength")) _rinseWaterMat.SetFloat("_DipStrength", 1.25f);
                                if (_rinseWaterMat.HasProperty("_DipCenter")) _rinseWaterMat.SetVector("_DipCenter", new Vector4(0.5f, 0.5f, 0f, 0f));
                            }
                        }
                        if (_brushInkAmount > 0.01f)
                        {
                            // Tint rinse water murkier with the pigment being washed off & drive custom water shader swirls!
                            _rinseWaterMurkiness = Mathf.Clamp01(_rinseWaterMurkiness + dt * 0.24f);
                            _rinseWaterColor = Color.Lerp(_rinseWaterColor, new Color(_activeBrushColor.r, _activeBrushColor.g, _activeBrushColor.b, 0.84f), dt * 0.65f);
                            if (_rinseWaterMat != null)
                            {
                                if (_rinseWaterMat.HasProperty("_Murkiness")) _rinseWaterMat.SetFloat("_Murkiness", _rinseWaterMurkiness);
                                if (_rinseWaterMat.HasProperty("_DeepColor")) _rinseWaterMat.SetColor("_DeepColor", new Color(_rinseWaterColor.r, _rinseWaterColor.g, _rinseWaterColor.b, 0.86f));
                                if (_rinseWaterMat.HasProperty("_BaseColor")) _rinseWaterMat.SetColor("_BaseColor", _rinseWaterColor);
                                if (_rinseWaterMat.HasProperty("_Color")) _rinseWaterMat.SetColor("_Color", _rinseWaterColor);
                            }
                            _brushInkAmount = Mathf.MoveTowards(_brushInkAmount, 0f, dt * 3.8f);
                            if (Random.value < 0.08f)
                                EmitColoredParticles(_rinseWaterColor, 2);
                            if (_brushInkAmount <= 0.01f)
                            {
                                _brushUsingMixedColor = false;
                                gm.NotifyToast("Đã rửa sạch cọ! Giờ nhúng sang màu mới sẽ tinh khiết không bị dây màu.", new Color(0.55f, 0.90f, 0.98f));
                            }
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                    }
                    return;
                }

                // 2) #2 WIPE SPONGE PAD (lower-left square well 2): blots excess paint off overloaded brush (>100%) to prevent drips!
                if (dWipe <= 0.036f && dWipe <= dMix)
                {
                    _hoveredPaintZoneLabel = _brushInkAmount > 1.03f
                        ? "Ô GIẺ GẠT SƠN THỪA [Click gạt bớt!]"
                        : "Ô GIẺ GẠT SƠN THỪA [Chuột trái]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_wipePadLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_wipePadLocalPos.x, _wipePadLocalPos.y + 0.034f, _wipePadLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 4;
                        _brushActionLocalPos = _wipePadLocalPos;
                        if (lmbDown)
                        {
                            PencilRoomAudio.Instance?.PlayWoodBump(0.24f);
                            if (_brushInkAmount > 0.05f)
                            {
                                SmearColorOnWipePad(_activeBrushColor);
                                bool wasOverloaded = _brushInkAmount > 1.03f;
                                _brushInkAmount = wasOverloaded ? 0.95f : Mathf.Max(0.25f, _brushInkAmount - 0.20f);
                                if (wasOverloaded)
                                    gm.NotifyToast("Đã gạt bớt sơn thừa! Lượng sơn trên cọ vừa chuẩn mịn — tô lên bút sẽ không chảy giọt!", new Color(0.32f, 0.94f, 0.62f));
                            }
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                    }
                    return;
                }

                // 3) #1 COLOR MIXING BAY (rotation-invariant distance check so Image-2 rotated tray hits 100% accurately!)
                if (dMix <= 0.056f)
                {
                    _hoveredPaintZoneLabel = _hasMixedPaint
                        ? (_isMixMuddy
                            ? "MÀU BỊ XỈN BÙN! (Bấm [RỬA KHAY PHA] ở dưới)"
                            : (_brushInkAmount > 0.08f && !_brushUsingMixedColor
                                ? "Ô PHA MÀU [Giữ càng lâu càng đậm màu mới!]"
                                : "Ô PHA MÀU [Click lấy màu đã pha]"))
                        : "Ô PHA MÀU TRỐNG [Đưa cọ có sơn vào đổ màu 1]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_mixBayLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_mixBayLocalPos.x, _mixBayLocalPos.y + 0.036f, _mixBayLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 2;
                        _brushActionLocalPos = _mixBayLocalPos;

                        // Start a continuous hold-to-mix session on click when bringing a fresh color from a can!
                        if (lmbDown && _brushInkAmount > 0.08f && !_brushUsingMixedColor)
                        {
                            if (!_hasMixedPaint)
                            {
                                _hasMixedPaint = true;
                                _mixedColorCount = 1;
                                _isMixMuddy = false;
                                _mixedPaintColor = _activeBrushColor;
                                _mixedPrevColor = _activeBrushColor;
                                _mixSessionActive = false;
                                RefreshMixPuddleVisual();
                                PencilRoomAudio.Instance?.PlayPaintDip();
                                TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixedPaintColor);
                                gm.NotifyToast("Đã đổ màu 1 vào Ô PHA MÀU! Rửa cọ -> lấy màu 2 rồi GIỮ chuột khuấy (càng lâu càng đậm màu mới)!", _mixedPaintColor);
                            }
                            else
                            {
                                float diff = Mathf.Abs(_mixedPaintColor.r - _activeBrushColor.r)
                                           + Mathf.Abs(_mixedPaintColor.g - _activeBrushColor.g)
                                           + Mathf.Abs(_mixedPaintColor.b - _activeBrushColor.b);
                                if (diff > 0.12f)
                                {
                                    _mixSessionActive = true;
                                    _mixBaseColor = _mixedPaintColor;
                                    _mixIncomingColor = _activeBrushColor;
                                    _mixedPrevColor = _mixedPaintColor;
                                    _mixHoldRatio = 0.16f;
                                    _mixedColorCount++;

                                    PencilRoomAudio.Instance?.PlayPaintDip();
                                    TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixIncomingColor);
                                    EmitColoredParticles(_mixIncomingColor, 5);

                                    // Mixing 4+ colors into the same puddle degrades into muddy brown-gray just like real paint!
                                    if (_mixedColorCount >= 4)
                                    {
                                        _isMixMuddy = true;
                                        Color mudCol = new Color(0.31f, 0.27f, 0.22f);
                                        _mixedPaintColor = Color.Lerp(_mixBaseColor, mudCol, 0.68f);
                                        PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                                        gm.NotifyToast("PHA QUÁ 4 MÀU — SƠN BỊ XỈN BÙN! Bấm [RỬA KHAY PHA] ở phía dưới để pha lại màu tươi!", mudCol);
                                    }
                                    else
                                    {
                                        _mixedPaintColor = Color.Lerp(_mixBaseColor, _mixIncomingColor, _mixHoldRatio);
                                        gm.NotifyToast($"Đang khuấy pha màu ({Mathf.RoundToInt(_mixHoldRatio * 100)}% màu mới) — Giữ chuột khuấy thêm để đậm màu mới hơn!", _mixedPaintColor);
                                    }
                                    RefreshMixPuddleVisual();
                                }
                            }
                        }
                        else if (_mixSessionActive)
                        {
                            // Continuous stirring while holding [LMB]: smoothly deepens ratio of incoming color up to 88%!
                            _mixSwirlPhase += dt * 8.5f;
                            _mixHoldRatio = Mathf.MoveTowards(_mixHoldRatio, 0.88f, dt * 0.42f);
                            if (_isMixMuddy)
                            {
                                Color mudCol = new Color(0.28f, 0.24f, 0.20f);
                                _mixedPaintColor = Color.Lerp(_mixedPaintColor, mudCol, dt * 1.4f);
                            }
                            else
                            {
                                _mixedPaintColor = Color.Lerp(_mixBaseColor, _mixIncomingColor, _mixHoldRatio);
                            }
                            RefreshMixPuddleVisual();
                        }
                        else if (_hasMixedPaint)
                        {
                            // Reload already-mixed paint from the bay onto a clean/dry brush!
                            _mixSwirlPhase += dt * 5f;
                            if (lmbDown)
                            {
                                PencilRoomAudio.Instance?.PlayPaintDip();
                                TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixedPaintColor);
                                RefreshMixPuddleVisual();
                            }
                        }

                        if (_hasMixedPaint)
                        {
                            _activeBrushColor = _mixedPaintColor;
                            _brushUsingMixedColor = _mixedColorCount >= 2 && !_isMixMuddy;
                            _brushInkAmount = 0.96f;
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                        _mixSessionActive = false;
                    }
                    return;
                }
            }

            // Check if mouse/brush is hovering over any of the 6 Paint Cans (pinpoint radius so all 6 cans pick cleanly!)
            int hoveredPot = -1;
            float bestPotScore = float.MaxValue;
            float potScreenRadius = Mathf.Max(34f, Screen.height * 0.046f);
            for (int i = 0; i < _paintPotLocalPos.Length; i++)
            {
                Vector3 potLoc = _paintPotLocalPos[i];
                float dxz = Vector2.Distance(new Vector2(localX, localZ), new Vector2(potLoc.x, potLoc.z));
                float dScr = float.MaxValue;
                if (paintCam != null)
                {
                    Vector3 psp = paintCam.WorldToScreenPoint(transform.TransformPoint(potLoc));
                    if (psp.z > 0.05f) dScr = Vector2.Distance(mousePos, new Vector2(psp.x, psp.y));
                }
                if (dxz <= 0.028f || dScr <= potScreenRadius)
                {
                    float score = Mathf.Min(dxz / 0.028f, dScr / potScreenRadius);
                    if (score < bestPotScore)
                    {
                        bestPotScore = score;
                        hoveredPot = i;
                    }
                }
            }

            // Step C: Dipping into one of the 6 paint cans!
            if (hoveredPot >= 0)
            {
                Vector3 potTop = _paintPotLocalPos[hoveredPot];
                _hoveredPaintZoneLabel = $"LON MÀU {PencilItem.GetColorName(PaintPotOrder[hoveredPot]).ToUpper()} [Chuột trái]";
                _hoveredPaintZoneWorldPos = transform.TransformPoint(potTop + Vector3.up * 0.025f);
                _brushCursorLocalPos = new Vector3(potTop.x, potTop.y + 0.036f, potTop.z);
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                if (lmbHeld)
                {
                    if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
                    PencilColor chosen = PaintPotOrder[hoveredPot];
                    Color pureCanCol = PencilItem.GetUnityColor(chosen);
                    bool switchedColor = _selectedPaint != chosen;
                    _selectedPaint = chosen;
                    _brushDippingNow = true;
                    _brushActionMode = 1;
                    _brushDipPotIdx = hoveredPot;

                    if (lmbDown || switchedColor)
                    {
                        // #2 Dirty Brush Contamination: if switching to a DIFFERENT color while brush still carries old paint (>16%), muddy the color slightly!
                        float colorDiff = Mathf.Abs(pureCanCol.r - _activeBrushColor.r)
                                        + Mathf.Abs(pureCanCol.g - _activeBrushColor.g)
                                        + Mathf.Abs(pureCanCol.b - _activeBrushColor.b);
                        bool contaminated = _brushInkAmount > 0.16f && colorDiff > 0.30f;
                        _activeBrushColor = contaminated ? Color.Lerp(pureCanCol, _activeBrushColor, 0.32f) : pureCanCol;
                        _brushUsingMixedColor = false;

                        // Dipping loads rich paint (>1.08 = slightly overloaded so player can wipe excess on Wipe Pad for spotless strokes!)
                        _brushInkAmount = Mathf.Max(_brushInkAmount, 1.12f);
                        PencilRoomAudio.Instance?.PlayPaintDip();
                        TriggerPaintPotRipple(hoveredPot, _activeBrushColor);
                        EmitColoredParticles(_activeBrushColor, 6);

                        if (contaminated)
                            gm.NotifyToast($"Cọ còn dính màu cũ nên bị DÂY MÀU! Nhúng Ô NƯỚC RỬA (dưới-trái) trước khi đổi lon màu!", _activeBrushColor);
                        else
                            gm.NotifyToast($"Đã nhúng màu {PencilItem.GetColorName(chosen)} (đẫm sơn)! Gạt nhẹ vào Ô GIẺ (dưới-trái) cho khỏi chảy giọt, hoặc tô ngay!", _activeBrushColor);
                    }
                    else
                    {
                        _brushInkAmount = Mathf.MoveTowards(_brushInkAmount, 1.22f, dt * 1.4f);
                    }
                }
                else
                {
                    _brushDippingNow = false;
                    _brushActionMode = 0;
                }
                return;
            }

            _brushDippingNow = false;
            _brushActionMode = 0;
            bool nearLeftPots = localX < slotLoc.x - 0.17f;
            float idleHoverY = nearLeftPots ? (slotLoc.y + 0.068f) : (slotLoc.y + 0.048f);
            bool overPencil = Mathf.Abs(localX - slotLoc.x) <= 0.165f && Mathf.Abs(localZ - slotLoc.z) <= 0.072f;
            _brushSweepX = Mathf.Clamp(localX - slotLoc.x, -0.138f, 0.138f);
            float brushTravel = Mathf.Abs(_brushSweepX - prevBrushX);

            if (!lmbHeld || !overPencil)
            {
                _brushCursorLocalPos = new Vector3(localX, idleHoverY, localZ);
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 14f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);
                return;
            }

            // Step D: Actively stroking the pencil barrel with the held brush!
            _brushCursorLocalPos = new Vector3(slotLoc.x + _brushSweepX, slotLoc.y + 0.021f, Mathf.Lerp(localZ, slotLoc.z, 0.72f));
            _brushPress01 = Mathf.MoveTowards(_brushPress01, 1f, dt * 18f);
            _brushVelX = Mathf.Lerp(_brushVelX, (_brushSweepX - prevBrushX) / Mathf.Max(0.005f, dt), dt * 18f);

            if (_brushInkAmount <= 0.01f)
            {
                _brushDryWarnCooldown -= dt;
                if (_brushDryWarnCooldown <= 0f)
                {
                    _brushDryWarnCooldown = 0.85f;
                    PencilRoomAudio.Instance?.PlayWoodBump(0.18f);
                    SetWarning("Cọ đang KHÔ SƠN! Đưa cọ sang 1 trong 6 LON MÀU (hoặc Ô PHA MÀU) bên trái rồi bấm [Chuột trái]!", 1.4f);
                }
                return;
            }

            float u01 = Mathf.InverseLerp(-0.138f, 0.138f, _brushSweepX);

            // #2 Overload Drip: if brush is overloaded (>103%) and player didn't blot it on the Wipe Pad first, drop a paint drip run!
            if (_paintDripCooldown > 0f) _paintDripCooldown -= dt;
            if (_brushInkAmount > 1.03f && _paintDripCooldown <= 0f)
            {
                _paintDripCooldown = 0.55f;
                _paintDripCount++;
                SlottedItem.PaintDripBlobAt(u01, _rollAngleDeg, _activeBrushColor);
                _brushInkAmount = 0.94f; // Excess glob fell off onto the wood; remaining paint strokes smoothly!
                PencilRoomAudio.Instance?.PlayPaintDrip();
                EmitColoredParticles(_activeBrushColor, 5);
                SetWarning("Cọ quá đẫm làm CHẢY GIỌT SƠN! Lần sau gạt nhẹ vào Ô GIẺ (dưới-trái) trước khi tô!", 1.6f);
            }

            // #5 Spiral Pattern detection: stroking horizontally WHILE spinning the pencil with [W/S] draws crisp helix stripes!
            if (Mathf.Abs(manualRoll) > 0.05f && brushTravel > 0.0002f)
                _paintedSpiralTravel += brushTravel;
            if (_brushUsingMixedColor)
                _usedCustomMixedPaint = true;

            SlottedItem.PaintBrushAt(u01, _rollAngleDeg, _activeBrushColor, Mathf.Clamp01(_brushInkAmount), _brushSizeMode);
            float drainMult = _brushSizeMode == 2 ? 0.50f : (_brushSizeMode == 1 ? 0.85f : 1.38f);
            _brushInkAmount = Mathf.Max(0f, _brushInkAmount - (brushTravel * drainMult + dt * 0.042f));

            _paintLoad = SlottedItem.LivePaintCoverage01;
            _workProgress = _paintLoad;

            if (brushTravel > 0.0005f && _brushInkAmount > 0.18f)
                EmitColoredParticles(_activeBrushColor, 2);

            SlottedItem.Color = SlottedItem.GetDominantPaintedColor(_selectedPaint);
            SlottedItem.LivePaintFill = _paintLoad;
            SlottedItem.RefreshVisuals();

            if (_paintLoad >= 0.92f || (spaceDown && _paintLoad >= 0.80f))
                FinalizePaintStep(gm, player);
        }

        private void FinalizePaintStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
            gm.Profile.PaintStock--;
            _isHoldingPaintBrush = false;
            _brushDippingNow = false;
            _brushActionMode = 0;
            _brushPress01 = 0f;
            _hoveredPaintZoneLabel = "";
            SlottedItem.IsLivePainting = false;
            player?.ExitFocusMode();

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                AnimatedLeverOrHead.localPosition = _paintBrushRestLocalPos;
                AnimatedLeverOrHead.localRotation = _paintBrushRestLocalRot;
            }

            PencilColor dominantCol = SlottedItem.GetDominantPaintedColor(_selectedPaint);
            int distinctColors = SlottedItem.GetDistinctPaintedColorCount();
            bool isSpiral = _paintedSpiralTravel >= 0.12f;
            bool isCustomMix = _usedCustomMixedPaint;
            bool drippedALot = _paintDripCount >= 3;

            _selectedPaint = dominantCol;
            SlottedItem.Color = dominantCol;
            SlottedItem.Stage = PencilStage.Painted;
            SlottedItem.LivePaintFill = 1f;
            SlottedItem.Quality.PaintSmudged = drippedALot;
            SlottedItem.Quality.PaintCoverage = drippedALot ? 12 : 15;
            PencilRoomAudio.Instance?.PlayPaintShine();

            if (isSpiral)
            {
                gm.Profile.Credits += 30;
                gm.TriggerImpactStamp("HỌA TIẾT XOẮN ỐC TUYỆT ĐẸP! +30 Cr", new Color(0.98f, 0.82f, 0.28f), true);
                gm.NotifyToast($"Bút họa tiết xoắn ốc cực nghệ (+30 Cr)! Đã lưu nguyên nét vẽ — bấm [E] sang Bàn 6.", new Color(0.98f, 0.82f, 0.28f));
            }
            else if (isCustomMix)
            {
                gm.Profile.Credits += 25;
                gm.TriggerImpactStamp("MÀU PHA ĐỘC BẢN! +25 Cr", _mixedPaintColor, true);
                gm.NotifyToast($"Bút sơn màu pha độc bản (+25 Cr)! Đã lưu nguyên màu tự pha — bấm [E] sang Bàn 6.", new Color(0.38f, 0.94f, 0.72f));
            }
            else if (distinctColors >= 2)
            {
                gm.Profile.Credits += 20;
                gm.TriggerImpactStamp("PHỐI MÀU NGHỆ THUẬT! +20 Cr", new Color(0.42f, 0.92f, 0.96f), true);
                gm.NotifyToast($"Bút phối {distinctColors} màu cực đẹp (+20 Cr)! Bấm [E] mang sang Bàn 6.", new Color(0.42f, 0.92f, 0.96f));
            }
            else if (drippedALot)
            {
                gm.TriggerImpactStamp("SƠN HƠI LEM GIỌT!", new Color(0.95f, 0.58f, 0.24f), false, true);
                gm.NotifyToast("Sơn xong (hơi lem giọt vì quên gạt sơn thừa ở Ô Giẻ)! Bấm [E] sang Bàn 6.", new Color(0.95f, 0.65f, 0.26f));
            }
            else
            {
                gm.TriggerImpactStamp("SƠN BÓNG MỊN!", new Color(0.32f, 0.95f, 0.62f), true);
                gm.NotifyToast($"Đã lưu màu sơn thân bút (chủ đạo: {PencilItem.GetColorName(dominantCol)})! Bấm [E] mang sang Bàn 6.", new Color(0.32f, 0.95f, 0.62f));
            }

            SlottedItem.RefreshVisuals();
            if (gm.Profile.Day == 4)
                gm.TriggerDay4ArtistReflex();
            else if (gm.Profile.Day >= 3 || _selectedPaint == PencilColor.Red)
                gm.TriggerMemoryReaction(_selectedPaint, false);
        }

        private static float GetPotOffsetX(PencilColor c) => c switch
        {
            PencilColor.Yellow => -0.21f,
            PencilColor.Red => -0.07f,
            PencilColor.Black => 0.07f,
            PencilColor.Teal => 0.21f,
            _ => -0.21f
        };

        private static int CountBits(int mask)
        {
            int c = 0;
            for (int i = 0; i < 16; i++)
                if ((mask & (1 << i)) != 0) c++;
            return c;
        }

        private void CyclePaintColor(PencilRoomGameManager gm, int dir)
        {
            int idx = System.Array.IndexOf(PaintPotOrder, _selectedPaint);
            if (idx < 0) idx = 0;
            _selectedPaint = PaintPotOrder[(idx + dir + PaintPotOrder.Length) % PaintPotOrder.Length];
            PencilRoomAudio.Instance?.PlayScrollTick(1.1f);
            gm.NotifyToast($"Màu gợi ý: {PencilItem.GetColorName(_selectedPaint)}", new Color(0.98f, 0.82f, 0.28f));
        }
    }
}

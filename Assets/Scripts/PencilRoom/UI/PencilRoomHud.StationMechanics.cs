using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThePencilRoom
{
    public partial class PencilRoomHud : MonoBehaviour
    {
        private void UpdatePressHandleRingHud(PencilRoomGameManager gm)
        {
            if (_pressHandleRingRoot == null) return;
            var st = gm.Player != null && gm.Player.IsFocusMode ? gm.Player.FocusedStation : null;
            bool showGluePickup = st != null && st.IsGluingPhase && !st.IsHoldingGlueBottle && Camera.main != null;
            bool showBrushPickup = st != null && st.IsPaintingPhase && !st.IsHoldingPaintBrush && Camera.main != null;
            bool showPaintZoneHover = st != null && st.IsPaintingPhase && st.IsHoldingPaintBrush && !st.IsBrushDipping && !string.IsNullOrEmpty(st.HoveredPaintTrayZoneLabel) && Camera.main != null;
            bool showPaintWipeHint = st != null && st.IsPaintingPhase && st.IsHoldingPaintBrush && !st.IsBrushDipping && !showPaintZoneHover && st.IsBrushOverloaded && Camera.main != null;
            bool showPaintDipHint = st != null && st.IsPaintingPhase && st.IsHoldingPaintBrush && !st.IsBrushDipping && !showPaintZoneHover && st.BrushInk01 <= 0.04f && Camera.main != null;
            bool showViseHandle = st != null && st.IsViseCrankingPhase && Camera.main != null;
            bool showPressHandle = st != null && st.IsPressingPhase && st.UsesFreeCursorDrag && Camera.main != null;
            bool showStation2Knead = st != null && st.IsStation2Kneading && Camera.main != null;
            bool showStation2Extrude = st != null && st.IsStation2Extruding && Camera.main != null;
            bool showSharpener = st != null && st.IsSharpenerPhase && Camera.main != null;
            bool showKiln = st != null && (st.IsKilnReadyToSet || st.IsKilnAutoBaking) && Camera.main != null;

            if (_kilnTempRingRoot != null) _kilnTempRingRoot.gameObject.SetActive(showKiln);
            if (_kilnTimeRingRoot != null) _kilnTimeRingRoot.gameObject.SetActive(showKiln);

            bool show = showViseHandle || showGluePickup || showBrushPickup || showPaintZoneHover || showPaintWipeHint || showPaintDipHint || showPressHandle || showStation2Knead || showStation2Extrude || showSharpener || showKiln;
            _pressHandleRingRoot.gameObject.SetActive(show);
            if (!show) return;
            _pressHandleRingImg.enabled = true;

            if (showSharpener)
            {
                bool inserted = st.IsSharpenerPencilInserted;
                Vector3 targetW = inserted ? st.GetSharpenerCrankWorldPos() : st.GetSharpenerHoleWorldPos();
                Vector3 ssp = Camera.main.WorldToScreenPoint(targetW);
                if (ssp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(ssp.x, ssp.y, 0f);

                if (!inserted)
                {
                    float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.10f;
                    _pressHandleRingRoot.localScale = Vector3.one * (0.76f * pulse);
                    bool stub = st.SlottedItem != null && st.SlottedItem.IsSharpenedToStub;
                    Color col = stub ? new Color(0.95f, 0.45f, 0.28f, 0.92f) : new Color(0.38f, 0.92f, 0.98f, 0.92f);
                    _pressHandleRingImg.color = col;
                    _pressHandleKnobRt.gameObject.SetActive(false);
                    _pressHandleLabelText.text = stub ? "ĐÃ CỤT" : "ĐÚT BÚT";
                    _pressHandleLabelText.color = col;
                }
                else
                {
                    float stress = st.SharpenerStress01;
                    float press = st.SharpenerPressure01;
                    float pulse = stress > 0.45f ? (1.0f + Mathf.Sin(Time.unscaledTime * 18f) * 0.08f * stress) : 1.0f;
                    _pressHandleRingRoot.localScale = Vector3.one * (0.86f * pulse);
                    Color safeCol = (press >= 0.38f && press <= 0.68f)
                        ? new Color(0.34f, 0.94f, 0.66f, 0.92f)
                        : new Color(0.96f, 0.78f, 0.34f, 0.90f);
                    Color col = Color.Lerp(safeCol, new Color(0.98f, 0.28f, 0.22f, 0.98f), Mathf.Clamp01(stress * 1.25f));
                    _pressHandleRingImg.color = col;
                    _pressHandleKnobRt.gameObject.SetActive(true);
                    _pressHandleKnobImg.color = Color.white;
                    float radS = (-Time.unscaledTime * 165f - st.SharpenerCrankAngleDeg) * Mathf.Deg2Rad;
                    _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(radS) * 64f, Mathf.Sin(radS) * 64f);
                    _pressHandleLabelText.text = stress >= 0.55f ? "NHẸ TAY!" : "QUAY";
                    _pressHandleLabelText.color = col;
                }
                return;
            }

            if (showViseHandle)
            {
                Vector3 vsp = Camera.main.WorldToScreenPoint(st.GetViseHandleWorldPos());
                if (vsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(vsp.x, vsp.y, 0f);
                _pressHandleRingRoot.localScale = Vector3.one * 1.02f;
                bool loosening = st.IsViseLooseningPhase;
                float prog = loosening ? (1f - st.ViseClampProgress01) : st.ViseClampProgress01;
                Color col = Color.Lerp(
                    loosening ? new Color(0.46f, 0.88f, 0.98f, 0.92f) : new Color(0.96f, 0.78f, 0.34f, 0.92f),
                    new Color(0.32f, 0.94f, 0.64f, 0.96f),
                    prog);
                _pressHandleRingImg.color = col;
                _pressHandleKnobRt.gameObject.SetActive(true);
                _pressHandleKnobImg.color = Color.white;
                float dirSign = loosening ? 1f : -1f;
                float radV = (dirSign * Time.unscaledTime * 175f - st.ViseHandleAngleDeg) * Mathf.Deg2Rad;
                _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(radV) * 64f, Mathf.Sin(radV) * 64f);
                int pct = Mathf.RoundToInt(prog * 100f);
                _pressHandleLabelText.text = loosening
                    ? $"↺ GIỮ [CHUỘT TRÁI] + XOAY NGƯỢC MỞ Ê-TÔ ({pct}%)"
                    : $"↻ GIỮ [CHUỘT TRÁI] + XOAY VÒNG TRÒN SIẾT Ê-TÔ ({pct}%)";
                _pressHandleLabelText.color = col;
                return;
            }

            if (showStation2Knead)
            {
                Vector3 msp = Camera.main.WorldToScreenPoint(st.GetStation2MortarWorldPos());
                if (msp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(msp.x, msp.y, 0f);
                bool missingWater = st.IsStation2MissingWater;
                float pulse = missingWater ? (0.90f + Mathf.Sin(Time.unscaledTime * 7f) * 0.10f) : 1.0f;
                _pressHandleRingRoot.localScale = Vector3.one * (1.05f * pulse);
                Color col = missingWater
                    ? new Color(0.98f, 0.34f, 0.24f, 0.94f)
                    : Color.Lerp(new Color(0.95f, 0.85f, 0.45f, 0.88f), new Color(0.32f, 0.94f, 0.62f, 0.94f), st.Station2KneadProgress01);
                _pressHandleRingImg.color = col;
                _pressHandleKnobRt.gameObject.SetActive(!missingWater);
                _pressHandleKnobImg.color = Color.white;
                float orbRad = (-Time.unscaledTime * 190f) * Mathf.Deg2Rad;
                _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(orbRad) * 64f, Mathf.Sin(orbRad) * 64f);
                int pct = Mathf.RoundToInt(st.Station2KneadProgress01 * 100f);
                _pressHandleLabelText.text = missingWater
                    ? "⚠ THIẾU NƯỚC — [Esc] MÚC 1 GÁO NƯỚC ĐỔ VÀO CỐI!"
                    : $"↻ GIỮ [CHUỘT TRÁI] + XOAY VÒNG TRÒN NHÀO BỘT ({pct}%)";
                _pressHandleLabelText.color = col;
                return;
            }

            if (showStation2Extrude)
            {
                Vector3 csp = Camera.main.WorldToScreenPoint(st.GetStation2CrankWorldPos());
                if (csp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(csp.x, csp.y, 0f);
                _pressHandleRingRoot.localScale = Vector3.one * 0.96f;
                Color col = Color.Lerp(new Color(0.96f, 0.78f, 0.34f, 0.90f), new Color(0.32f, 0.94f, 0.64f, 0.95f), st.Station2ExtrudeProgress01);
                _pressHandleRingImg.color = col;
                _pressHandleKnobRt.gameObject.SetActive(true);
                _pressHandleKnobImg.color = Color.white;
                float rad2 = (-Time.unscaledTime * 175f - st.Station2CrankAngleDeg) * Mathf.Deg2Rad;
                _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(rad2) * 64f, Mathf.Sin(rad2) * 64f);
                int pct = Mathf.RoundToInt(st.Station2ExtrudeProgress01 * 100f);
                _pressHandleLabelText.text = $"↻ GIỮ [CHUỘT TRÁI] + XOAY VÒNG TRÒN QUAY MÁY ĐÙN ({pct}%)";
                _pressHandleLabelText.color = col;
                return;
            }

            if (showKiln)
            {
                // 1. Circle on Knob_Temp (left knob)
                if (_kilnTempRingRoot != null)
                {
                    Vector3 tsp = Camera.main.WorldToScreenPoint(st.GetKilnTempKnobWorldPos());
                    if (tsp.z > 0.05f)
                    {
                        _kilnTempRingRoot.position = new Vector3(tsp.x, tsp.y, 0f);
                        int hLvl = st.KilnHeatLevel;
                        Color hCol = hLvl == 1 ? new Color(0.42f, 0.86f, 0.98f, 0.95f) : (hLvl == 2 ? new Color(0.98f, 0.80f, 0.34f, 0.95f) : new Color(0.98f, 0.38f, 0.22f, 0.95f));
                        _kilnTempRingImg.color = hCol;
                        // Match exact sculpted knob pointer: 7:30 (225°) = Lv1 -> 12:00 (90°) = Lv2 -> 4:30 (-45°) = Lv3 (clockwise!)
                        float deg = hLvl == 1 ? 225f : (hLvl == 2 ? 90f : -45f);
                        _kilnTempDotRt.anchoredPosition = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * 44f, Mathf.Sin(deg * Mathf.Deg2Rad) * 44f);
                        string hName = hLvl == 1 ? "MỨC 1 (THẤP)" : (hLvl == 2 ? "MỨC 2 (VỪA)" : "MỨC 3 (CAO)");
                        _kilnTempLabelText.text = st.IsKilnAutoBaking ? $"NHIỆT: {hName}" : $"CLICK VẶN NHIỆT:\n{hName}";
                        _kilnTempLabelText.color = hCol;
                    }
                    else _kilnTempRingRoot.gameObject.SetActive(false);
                }

                // 2. Circle on Knob_Time (right knob)
                if (_kilnTimeRingRoot != null)
                {
                    Vector3 msp = Camera.main.WorldToScreenPoint(st.GetKilnTimeKnobWorldPos());
                    if (msp.z > 0.05f)
                    {
                        _kilnTimeRingRoot.position = new Vector3(msp.x, msp.y, 0f);
                        int tLvl = st.KilnTimeLevel;
                        Color tCol = new Color(0.46f, 0.92f, 0.96f, 0.95f);
                        _kilnTimeRingImg.color = tCol;
                        float baseDeg = tLvl == 1 ? 225f : (tLvl == 2 ? 90f : -45f);
                        float deg = st.IsKilnAutoBaking ? Mathf.Lerp(baseDeg, 225f, st.KilnBakeProgress01) : baseDeg;
                        _kilnTimeDotRt.anchoredPosition = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * 44f, Mathf.Sin(deg * Mathf.Deg2Rad) * 44f);
                        string tName = tLvl == 1 ? "NGẮN (3s)" : (tLvl == 2 ? "VỪA (4s)" : "DÀI (6s)");
                        _kilnTimeLabelText.text = st.IsKilnAutoBaking ? $"CÒN: {Mathf.RoundToInt((1f - st.KilnBakeProgress01) * 100)}%" : $"CLICK VẶN GIỜ:\n{tName}";
                        _kilnTimeLabelText.color = tCol;
                    }
                    else _kilnTimeRingRoot.gameObject.SetActive(false);
                }

                // 3. Start Button ring right over the small round switch above Knob_Time!
                Vector3 dsp = Camera.main.WorldToScreenPoint(st.GetKilnDoorHandleWorldPos());
                if (dsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(dsp.x, dsp.y, 0f);
                float pulse = 0.90f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.10f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.58f * pulse);
                _pressHandleKnobRt.gameObject.SetActive(false);
                if (st.IsKilnAutoBaking)
                {
                    Color cBake = new Color(0.38f, 0.88f, 0.98f, 0.94f);
                    _pressHandleRingImg.color = cBake;
                    _pressHandleLabelText.text = $"⏳ ĐANG NUNG ({Mathf.RoundToInt(st.KilnBakeProgress01 * 100)}%) — [Esc] đi làm việc khác";
                    _pressHandleLabelText.color = cBake;
                }
                else
                {
                    Color cStart = new Color(0.30f, 0.95f, 0.58f, 0.95f);
                    _pressHandleRingImg.color = cStart;
                    _pressHandleLabelText.text = "▶ BẬT LÒ [CLICK / SPACE]";
                    _pressHandleLabelText.color = cStart;
                }
                return;
            }

            if (showBrushPickup)
            {
                Vector3 bsp = Camera.main.WorldToScreenPoint(st.GetPaintBrushWorldPos());
                if (bsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(bsp.x, bsp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.74f * pulse);
                Color brushCol = new Color(0.98f, 0.86f, 0.36f, 0.94f);
                _pressHandleRingImg.color = brushCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "CLICK [CHUỘT TRÁI] CẦM CỌ SƠN";
                _pressHandleLabelText.color = brushCol;
                return;
            }

            if (showPaintZoneHover)
            {
                Vector3 zsp = Camera.main.WorldToScreenPoint(st.HoveredPaintTrayZoneWorldPos);
                if (zsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(zsp.x, zsp.y, 0f);
                _pressHandleRingRoot.localScale = Vector3.one * 0.85f;
                // Show ONLY clean floating label text (no bright circle ring flashing around the brush!)
                _pressHandleRingImg.enabled = false;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = st.HoveredPaintTrayZoneLabel;
                _pressHandleLabelText.color = new Color(0.98f, 0.94f, 0.78f, 0.96f);
                return;
            }

            if (showPaintWipeHint)
            {
                Vector3 wsp = Camera.main.WorldToScreenPoint(st.GetWipePadWorldPos());
                if (wsp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(wsp.x, wsp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 6.0f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.54f * pulse);
                Color wipeCol = new Color(0.98f, 0.72f, 0.30f, 0.94f);
                _pressHandleRingImg.color = wipeCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "GẠT SƠN THỪA (Ô GIẺ) KHỎI CHẢY GIỌT!";
                _pressHandleLabelText.color = wipeCol;
                return;
            }

            if (showPaintDipHint)
            {
                Vector3 psp = Camera.main.WorldToScreenPoint(st.GetPaintPotWorldPos(st.SelectedPaintColor));
                if (psp.z <= 0.05f) { _pressHandleRingRoot.gameObject.SetActive(false); return; }
                _pressHandleRingRoot.position = new Vector3(psp.x, psp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 5.6f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.64f * pulse);
                Color dipCol = Color.Lerp(PencilItem.GetUnityColor(st.SelectedPaintColor), Color.white, 0.28f);
                dipCol.a = 0.95f;
                _pressHandleRingImg.color = dipCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "NHÚNG CỌ VÀO HŨ MÀU [CHUỘT TRÁI]";
                _pressHandleLabelText.color = dipCol;
                return;
            }

            if (showGluePickup)
            {
                Vector3 gsp = Camera.main.WorldToScreenPoint(st.GetGlueBottleWorldPos());
                if (gsp.z <= 0.05f)
                {
                    _pressHandleRingRoot.gameObject.SetActive(false);
                    return;
                }
                _pressHandleRingRoot.position = new Vector3(gsp.x, gsp.y, 0f);
                float pulse = 0.88f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.12f;
                _pressHandleRingRoot.localScale = Vector3.one * (0.76f * pulse);
                Color glueCol = new Color(0.98f, 0.86f, 0.36f, 0.92f);
                _pressHandleRingImg.color = glueCol;
                _pressHandleKnobRt.gameObject.SetActive(false);
                _pressHandleLabelText.text = "CLICK [CHUỘT TRÁI] CẦM LỌ KEO";
                _pressHandleLabelText.color = glueCol;
                return;
            }

            _pressHandleRingRoot.localScale = Vector3.one;
            _pressHandleKnobRt.gameObject.SetActive(true);
            Vector3 sp = Camera.main.WorldToScreenPoint(st.GetPressHandleWorldPos());
            if (sp.z <= 0.05f)
            {
                _pressHandleRingRoot.gameObject.SetActive(false);
                return;
            }
            float res = st.PressResistance01;
            bool isCuring = st.IsPressCuring;
            bool isUnclamping = st.IsPressUnclamping;
            bool heavyZone = !isCuring && !isUnclamping && res >= 0.65f && res < 0.95f;
            bool overStrain = !isCuring && !isUnclamping && res >= 0.95f;
            float jitterPx = (!isCuring && !isUnclamping && st.IsGrabbingPressHandle && res > 0.35f) ? Mathf.Sin(Time.unscaledTime * 62f) * (2.5f * res) : 0f;
            _pressHandleRingRoot.position = new Vector3(sp.x + jitterPx, sp.y + jitterPx * 0.6f, 0f);

            // Diegetic color shift without any numeric bar:
            // Tightening: ivory-gold -> warm amber (ready to lock) -> rust-red (over-strain)
            // Curing: cool cyan | Unclamping: vibrant mint-emerald
            Color ringCol;
            if (isUnclamping)
                ringCol = new Color(0.28f, 0.94f, 0.68f, 0.95f);
            else if (isCuring)
                ringCol = new Color(0.38f, 0.86f, 0.98f, 0.92f);
            else if (overStrain)
                ringCol = new Color(0.96f, 0.28f, 0.22f, 0.95f);
            else if (heavyZone)
                ringCol = new Color(0.96f, 0.62f, 0.24f, 0.95f);
            else
                ringCol = new Color(0.94f, 0.85f, 0.56f, st.IsGrabbingPressHandle ? 0.90f : 0.68f);

            _pressHandleRingImg.color = ringCol;
            _pressHandleKnobImg.color = st.IsGrabbingPressHandle ? Color.white : ringCol;

            // Idle demo dot orbits CLOCKWISE (-angle) while tightening, and COUNTER-CLOCKWISE (+angle) when unclamping!
            float idleOrbitDeg = (isUnclamping || isCuring)
                ? ((Time.unscaledTime * (isUnclamping ? 165f : 70f)) % 360f)
                : ((-Time.unscaledTime * 145f) % 360f);
            float targetAngle = st.IsGrabbingPressHandle ? st.PressHandleGrabAngleDeg : idleOrbitDeg;
            if (!_pressRingInit || !st.IsGrabbingPressHandle)
            {
                _pressRingDisplayAngleDeg = targetAngle;
                _pressRingInit = true;
            }
            else
            {
                float followSpeed = (isUnclamping || isCuring) ? 26f : Mathf.Lerp(26f, 4.5f, res);
                _pressRingDisplayAngleDeg = Mathf.LerpAngle(_pressRingDisplayAngleDeg, targetAngle, Time.unscaledDeltaTime * followSpeed);
            }

            float rad = _pressRingDisplayAngleDeg * Mathf.Deg2Rad;
            const float radius = 64f;
            _pressHandleKnobRt.anchoredPosition = new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);

            if (isUnclamping)
                _pressHandleLabelText.text = st.IsGrabbingPressHandle
                    ? "↺ ĐANG XOAY NGƯỢC MỞ KẸP..."
                    : "✓ KEO ĐÃ KHÔ — ↺ NẮM & XOAY NGƯỢC CHIỀU KIM ĐỒNG HỒ ĐỂ MỞ KẸP!";
            else if (isCuring)
                _pressHandleLabelText.text = st.IsGrabbingPressHandle
                    ? "⚠ KEO CHƯA KHÔ — MỞ SỚM SẼ YẾU MÉP DÍNH!"
                    : $"⏳ ĐANG CHỜ KEO KHÔ ({Mathf.RoundToInt(st.PressCureProgress01 * 100)}%) — [Esc] đi làm việc khác | ↺ mở sớm";
            else if (overStrain)
                _pressHandleLabelText.text = "⚠ RĂNG RẮC!! SẮP VỠ PHÔI — XOAY NGƯỢC LẠI NGAY!";
            else if (heavyZone)
                _pressHandleLabelText.text = "NẶNG CHẮC TAY — BẤM [SPACE] KHÓA KẸP CHỜ KHÔ!";
            else if (st.IsGrabbingPressHandle && res >= 0.10f)
                _pressHandleLabelText.text = "↻ BẮT ĐẦU KHÍT NẮP...";
            else if (st.IsGrabbingPressHandle)
                _pressHandleLabelText.text = "↻ NHẸ — ĐANG HẠ TẤM ÉP...";
            else
                _pressHandleLabelText.text = "↻ NẮM & XOAY TAY CẦM THEO CHIỀU KIM ĐỒNG HỒ";
            _pressHandleLabelText.color = ringCol;
        }

        private void UpdateMiniMechanicHud(PencilRoomGameManager gm)
        {
            if (_miniPanel == null) return;
            var st = gm.Player != null ? gm.Player.HoveredStation : null;
            if (st == null)
            {
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            var fb = st.GetHudFeedback(gm);
            if (!fb.Active)
            {
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            if (fb.Mode == MiniMechanicMode.PhysicalChisel
                || fb.Mode == MiniMechanicMode.ScrewPressClamp
                || fb.Mode == MiniMechanicMode.GlueJustRight
                || fb.Mode == MiniMechanicMode.PaintRotateTiming
                || fb.Mode == MiniMechanicMode.SharpenTip)
            {
                // Diegetic 3D feedback & dedicated station docks — no redundant center progress bar!
                _miniPanel.SetActive(false);
                if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
                return;
            }

            if (_chiselTelPanel != null) _chiselTelPanel.SetActive(false);
            _miniPanel.SetActive(true);

            string stepStr = fb.SubStepTotal > 0 ? $"  [{fb.SubStepDone}/{fb.SubStepTotal}]" : "";
            _miniTitleText.text = fb.Title + stepStr;
            _miniVerbText.text = fb.VerbHint;

            const float barW = 460f;
            float sMin = Mathf.Clamp01(fb.SweetMin);
            float sMax = Mathf.Clamp01(fb.SweetMax);
            _miniSweetBand.anchoredPosition = new Vector2(sMin * barW, 0f);
            _miniSweetBand.sizeDelta = new Vector2(Mathf.Max(6f, (sMax - sMin) * barW), 18f);

            float dMin = Mathf.Clamp01(fb.DangerMin);
            _miniDangerBand.gameObject.SetActive(dMin < 0.99f);
            if (dMin < 0.99f)
            {
                _miniDangerBand.anchoredPosition = new Vector2(dMin * barW, 0f);
                _miniDangerBand.sizeDelta = new Vector2((1f - dMin) * barW, 18f);
            }

            float g = Mathf.Clamp01(fb.GaugeValue);
            _miniFillBar.sizeDelta = new Vector2(g * barW, 18f);
            var fillImg = _miniFillBar.GetComponent<Image>();
            if (fillImg != null)
            {
                fillImg.color = g >= dMin
                    ? new Color(0.698f, 0.227f, 0.180f, 0.92f)
                    : (fb.IsInSweetSpot ? new Color(0.28f, 0.62f, 0.36f, 0.92f) : new Color(0.75f, 0.54f, 0.26f, 0.88f));
            }
            _miniNeedle.anchoredPosition = new Vector2(g * barW - 2f, 0f);

            bool showTrack = fb.Mode == MiniMechanicMode.SteadyDragPressure
                          || fb.Mode == MiniMechanicMode.AlignSnapClick
                          || fb.Mode == MiniMechanicMode.KneadAndExtrude
                          || fb.Mode == MiniMechanicMode.FerruleCrimp;
            _miniSteadyTrack.gameObject.SetActive(showTrack);
            if (showTrack)
            {
                float dev = Mathf.Clamp(fb.TrackDeviation, -1f, 1f);
                _miniSteadyDot.anchoredPosition = new Vector2(dev * 180f, 0f);
                var dotImg = _miniSteadyDot.GetComponent<Image>();
                if (dotImg != null)
                    dotImg.color = Mathf.Abs(dev) > 0.55f ? new Color(0.78f, 0.22f, 0.18f) : new Color(0.22f, 0.68f, 0.36f);
            }

            bool showSectors = fb.Mode == MiniMechanicMode.RotateSand360 || fb.Mode == MiniMechanicMode.PaintRotateTiming;
            _miniSectorRow.SetActive(showSectors);
            if (showSectors && _miniSectorDots != null)
            {
                int totalDots = fb.SubStepTotal > 0 ? Mathf.Min(fb.SubStepTotal, _miniSectorDots.Length) : _miniSectorDots.Length;
                for (int i = 0; i < _miniSectorDots.Length; i++)
                {
                    _miniSectorDots[i].gameObject.SetActive(i < totalDots);
                    bool lit = (fb.SectorMask & (1 << i)) != 0;
                    _miniSectorDots[i].color = lit ? new Color(0.28f, 0.64f, 0.38f) : new Color(0.26f, 0.28f, 0.30f, 0.45f);
                }
            }

            _miniStatusText.text = !string.IsNullOrEmpty(fb.StatusWarning)
                ? fb.StatusWarning
                : (fb.IsInSweetSpot ? "VÙNG CHUẨN — Thao tác tốt!" : $"Tiến độ: {Mathf.RoundToInt(fb.PrimaryProgress * 100f)}%");
            _miniStatusText.color = !string.IsNullOrEmpty(fb.StatusWarning) && (fb.StatusWarning.Contains("QUÁ") || fb.StatusWarning.Contains("LỆCH") || fb.StatusWarning.Contains("CHẢY") || fb.StatusWarning.Contains("MỎNG"))
                ? new Color(0.698f, 0.227f, 0.180f)
                : new Color(0.165f, 0.165f, 0.173f);
        }

        private void UpdatePhysicalChiselHud(StationHudFeedback fb)
        {
            if (_chiselTelPanel == null) return;
            _chiselTelPanel.SetActive(true);

            _chiselTitleText.text = fb.Title;
            _chiselWoodText.text = fb.ExtraWoodInfo ?? "";

            float p = Mathf.Clamp01(fb.GaugeValue);
            const float barW = 248f;
            _chiselPressFill.sizeDelta = new Vector2(p * barW, 12f);
            string pZone = p < 0.40f ? "Nhẹ" : (p <= 0.70f ? "An toàn" : (p <= 0.85f ? "Rủi ro!" : "NGUY HIỂM NỨT!"));
            Color pCol = p < 0.40f
                ? new Color(0.55f, 0.70f, 0.85f)
                : (p <= 0.70f ? new Color(0.30f, 0.84f, 0.48f) : (p <= 0.85f ? new Color(0.96f, 0.74f, 0.24f) : new Color(0.92f, 0.26f, 0.22f)));
            _chiselPressFillImg.color = pCol;
            _chiselPressLabel.text = $"Áp lực: {Mathf.RoundToInt(p * 100f)}%  [{pZone}]";

            float ang = fb.ExtraAngleDeg;
            float absA = Mathf.Abs(ang);
            float normA = Mathf.Clamp(ang / 15f, -1f, 1f);
            _chiselAngleNeedle.anchoredPosition = new Vector2(normA * (barW * 0.46f), 0f);
            string aZone = absA <= 5.5f ? "Chuẩn" : (absA <= 10.5f ? "Tạm được" : "TRƯỢT DAO!");
            _chiselAngleNeedleImg.color = absA <= 5.5f
                ? new Color(0.30f, 0.90f, 0.50f)
                : (absA <= 10.5f ? new Color(0.96f, 0.78f, 0.24f) : new Color(0.95f, 0.25f, 0.20f));
            _chiselAngleLabel.text = $"Góc dao: {ang:+0.0;-0.0;0.0}°  [{aZone}]";

            float d = Mathf.Clamp01(fb.PrimaryProgress);
            _chiselDepthFill.sizeDelta = new Vector2(d * barW, 12f);
            _chiselDepthLabel.text = $"Độ sâu rãnh: {Mathf.RoundToInt(d * 100f)}%  (Mục tiêu >= 75%)";

            if (fb.KnotAlert)
            {
                _chiselAlertText.text = !string.IsNullOrEmpty(fb.StatusWarning) ? fb.StatusWarning : "CẢNH BÁO MẮT GỖ — HẠ ÁP LỰC [Ctrl]!";
                _chiselAlertText.color = p > 0.72f ? new Color(0.98f, 0.30f, 0.22f) : new Color(0.98f, 0.82f, 0.26f);
            }
            else if (!string.IsNullOrEmpty(fb.StatusWarning))
            {
                _chiselAlertText.text = fb.StatusWarning;
                _chiselAlertText.color = new Color(0.96f, 0.65f, 0.26f);
            }
            else
            {
                _chiselAlertText.text = "[LMB]+Y Đẩy | X Góc | A/D Căn vân\n[Scroll/Ctrl] Lực | [Space] Rút | [Esc] Thoát";
                _chiselAlertText.color = new Color(0.84f, 0.82f, 0.76f);
            }
        }

        private void UpdateDay1TutorialHud(PencilRoomGameManager gm)
        {
            if (_tutorialBanner == null) return;
            bool inFocus = gm.Player != null && gm.Player.IsFocusMode;
            bool show = gm.Profile.Day == 1 && !gm.Profile.OrderCompletedToday && !inFocus;
            _tutorialBanner.SetActive(show);
            if (!show) return;

            if (_cachedStations == null || _cachedStations.Length == 0)
                _cachedStations = FindObjectsByType<WorkStation>();

            WorkStation FindSt(StationKind k)
            {
                foreach (var s in _cachedStations)
                    if (s != null && s.Kind == k) return s;
                return null;
            }

            var vise = FindSt(StationKind.ViseAndGroove);
            var mixer = FindSt(StationKind.GraphiteCutter);
            var kiln = FindSt(StationKind.LeadKiln);
            var glue = FindSt(StationKind.GlueAndPress);
            var sand = FindSt(StationKind.TrimAndSand);
            var insp = FindSt(StationKind.InspectionTray);
            var deliv = FindSt(StationKind.DeliveryHatch);
            var held = gm.Player != null ? gm.Player.HeldItem : null;

            string stepMsg;
            if (deliv != null && deliv.TrayItems.Count > 0)
                stepMsg = $"HƯỚNG DẪN NGÀY 1: Đã có {deliv.TrayItems.Count} bút trên khay — bấm [F] vào Cửa Giao Hàng để nộp đơn!";
            else if (insp != null && insp.SlottedItem != null)
                stepMsg = !insp.SlottedItem.IsTipSharpened
                    ? "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Xoay chuột/[A-D] quay tay gọt chuốt nhọn đầu chì!"
                    : "HƯỚNG DẪN NGÀY 1: Bút đã chuốt nhọn! Bấm [E] lấy đặt lên Cửa Giao Hàng (bên phải).";
            else if (sand != null && sand.SlottedItem != null)
                stepMsg = sand.SlottedItem.Stage >= PencilStage.Sanded
                    ? "HƯỚNG DẪN NGÀY 1: Bút đã tiện tròn xong! Bấm [E] lấy đặt lên Bàn 6 (Chuốt nhọn & Soi)."
                    : "HƯỚNG DẪN NGÀY 1: Giữ [Chuột trái] + Di chuột Trái/Phải bào tròn mượt hết thân bút!";
            else if (glue != null && glue.SlottedItem != null)
            {
                stepMsg = glue.SlottedItem.Stage switch
                {
                    PencilStage.Grooved => held != null && held.PartKind == RawPartKind.GraphiteRod
                        ? "HƯỚNG DẪN NGÀY 1: Bấm [E] gắn Lõi Chì đã nung vào rãnh gỗ trên Trạm 3!"
                        : "HƯỚNG DẪN NGÀY 1: Làm & nung [Lõi Chì] (Trạm 2 -> Lò Nung) rồi mang lại Trạm 3 [E] gắn vào gỗ!",
                    PencilStage.LeadFitted => "HƯỚNG DẪN NGÀY 1: Vào Trạm 3 -> Click [Chuột trái] cầm LỌ KEO trên bàn, di chuột dọc rãnh + giữ [Chuột phải / F] để bóp keo!",
                    PencilStage.Glued => held != null && held.IsTopWoodHalf
                        ? "HƯỚNG DẪN NGÀY 1: Cầm gỗ đã đục rãnh bấm [E] vào Trạm 3 để úp làm nắp trên!"
                        : "HƯỚNG DẪN NGÀY 1: Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi đem về Trạm 3 [E] úp nắp!",
                    PencilStage.Assembled when glue.IsPressCuring => $"HƯỚNG DẪN NGÀY 1: Đang kẹp chờ keo khô ({Mathf.RoundToInt(glue.PressCureProgress01 * 100)}%) — chờ khô xong rồi vào Trạm 3 xoay NGƯỢC tay cầm mở kẹp!",
                    PencilStage.Assembled when glue.IsPressUnclamping => "HƯỚNG DẪN NGÀY 1: Keo đã khô! Bấm [F / LMB] vào Trạm 3 rồi nắm tay cầm xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp!",
                    PencilStage.Assembled when glue.GetHudFeedback(gm).Mode == MiniMechanicMode.ScrewPressClamp => "HƯỚNG DẪN NGÀY 1: Bấm [F / LMB] vào Trạm 3 -> nắm tay cầm xoay thuận chiều (↻) -> thấy NẶNG CHẮC TAY bấm [Space] khóa kẹp chờ keo khô!",
                    _ => "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy phôi sang Trạm 4 (Máy Tiện Tròn)."
                };
            }
            else if (kiln != null && kiln.SlottedItem != null)
            {
                stepMsg = kiln.SlottedItem.PartKind == RawPartKind.UnfiredLeadRod
                    ? "HƯỚNG DẪN NGÀY 1: Lò đang tự động nung chín ruột chì (~4.5s) — xong sẽ đẩy ra ngoài!"
                    : "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Lõi Chì đã nung mang sang gắn vào rãnh gỗ ở Trạm 3!";
            }
            else if (mixer != null && mixer.SlottedItem != null)
            {
                stepMsg = mixer.SlottedItem.PartKind == RawPartKind.PowderPouch
                    ? "HƯỚNG DẪN NGÀY 1: Giữ [LMB] + Xoay tròn chuột nhào bột -> Đẩy LÊN / Kéo XUỐNG để cán thành thanh!"
                    : "HƯỚNG DẪN NGÀY 1: Bấm [E] lấy Thanh Chì Sống bỏ vào [Lò Nung] (tự động nung)!";
            }
            else if (vise != null && vise.SlottedItem != null)
            {
                if (vise.SlottedItem.Stage == PencilStage.RawBlock)
                    stepMsg = "HƯỚNG DẪN NGÀY 1: Giữ [Chuột trái] để tự động đục hết thanh gỗ!";
                else
                    stepMsg = "HƯỚNG DẪN NGÀY 1: Đã đục rãnh xong! Bấm [E] lấy gỗ đặt sang Trạm 3 (Keo & Ép) trước rồi mới gắn chì!";
            }
            else if (held != null)
            {
                stepMsg = held.PartKind switch
                {
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.RawBlock => "HƯỚNG DẪN NGÀY 1: Đặt thanh gỗ vào Trạm 1 (Kẹp) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.Grooved => "HƯỚNG DẪN NGÀY 1: Đặt gỗ đã đục rãnh sang Trạm 3 (Keo & Ép) bằng [E]!",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.LeadFitted => "HƯỚNG DẪN NGÀY 1: Đặt phôi vào Trạm 3 (Keo & Ép) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage == PencilStage.Assembled => "HƯỚNG DẪN NGÀY 1: Đặt phôi vào Trạm 4 (Mài 360°) bằng phím [E].",
                    RawPartKind.PencilWorkpiece when held.Stage >= PencilStage.Sanded && !held.IsTipSharpened => "HƯỚNG DẪN NGÀY 1: Đặt bút lên Bàn 6 [E] để chuốt nhọn đầu chì!",
                    RawPartKind.PencilWorkpiece when held.Stage >= PencilStage.Sanded => "HƯỚNG DẪN NGÀY 1: Đặt bút đã chuốt nhọn lên Cửa Giao Hàng [E] (bên phải).",
                    RawPartKind.PowderPouch => "HƯỚNG DẪN NGÀY 1: Đổ Gói Bột vào cối Trạm 2 (Nhào Bột Chì) bằng phím [E].",
                    RawPartKind.UnfiredLeadRod => "HƯỚNG DẪN NGÀY 1: Đặt Thanh Chì Sống vào [Lò Nung Chì] (bên trái Trạm 1) bằng [E].",
                    RawPartKind.GraphiteRod => "HƯỚNG DẪN NGÀY 1: Mang Lõi Chì đã nung sang gắn vào rãnh gỗ ở Trạm 3 bằng [E]!",
                    _ => "HƯỚNG DẪN NGÀY 1: Mang vật phẩm tới đúng trạm sáng nhãn."
                };
            }
            else
            {
                stepMsg = "HƯỚNG DẪN NGÀY 1: Đến thùng [GỖ CEDAR] bấm [E] lấy thanh gỗ đầu tiên.";
            }

            _tutorialText.text = stepMsg;
        }

        private void UpdateClipboardUi(PencilRoomGameManager gm)
        {
            var p = gm.Profile;
            var ord = gm.GetCurrentOrder();
            _clipCreditsText.text = $"NGÂN QUỸ: {p.Credits} Credits  |  Ngày {p.Day}/7  |  Ký ức: {p.MemoryLevel}%  |  Assist: {(p.AssistMode ? "BẬT" : "TẮT")}";
            _clipOrderText.text =
                $"{ord.CodeName}\n" +
                $"Số lượng: {p.DeliveredToday}/{ord.RequiredCount} | Màu: {PencilItem.GetColorName(ord.RequiredColor)} | Độ cứng: {ord.RequiredGrade} | Hạng >= {ord.MinQualityGrade}\n" +
                $"Ghi chú đơn: {ord.CreepyMemo}";

            var sb = new System.Text.StringBuilder("MANH MỐI ĐÃ THU THẬP:\n");
            for (int i = 0; i < PencilRoomGameManager.LoreClueTitles.Length; i++)
            {
                bool found = (p.CollectedCluesMask & (1 << i)) != 0;
                sb.AppendLine(found ? $"• {PencilRoomGameManager.LoreClueTitles[i]}: {PencilRoomGameManager.LoreClueTexts[i]}" : $"• {PencilRoomGameManager.LoreClueTitles[i]}: [Chưa tìm thấy]");
            }
            _clipLoreText.text = sb.ToString();
            _assistBtnText.text = $"CHẾ ĐỘ HỖ TRỢ (ASSIST): {(p.AssistMode ? "ĐANG BẬT" : "ĐANG TẮT")}";
        }

    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void CaptureSharpenerBaseline(PencilItem item)
        {
            if (item == null || _sharpenerBaseCaptured) return;
            _sharpenerBaseIntactness = Mathf.Clamp(item.Quality.Intactness, 5, 10);
            _sharpenerBaseLength = Mathf.Clamp(item.Quality.LengthAccuracy, 5, 10);
            _sharpenerBaseSmoothness = Mathf.Clamp(item.Quality.SurfaceSmoothness, 6, 15);
            _sharpenerBaseCaptured = true;
        }

        public void EvaluateSharpeningQuality(PencilItem item)
        {
            if (item == null) return;
            CaptureSharpenerBaseline(item);

            // 1. Physical length accuracy (full 18cm = 10/10; grinding down to stub or wasting wood after repeated snaps penalizes!)
            float loss = item.SharpenedLengthLoss;
            int lenScore;
            if (loss <= 0.145f) lenScore = 10;
            else if (loss <= 0.21f) lenScore = 9;
            else if (loss <= 0.28f) lenScore = 8;
            else if (loss <= 0.36f) lenScore = 6;
            else if (loss <= 0.45f) lenScore = 4;
            else lenScore = 2;
            item.Quality.LengthAccuracy = Mathf.Min(_sharpenerBaseLength, lenScore);

            // 2. Tip sharpness & intactness (strict sweet spot >= 0.92 unbroken & concentric for full marks!)
            bool snapped = item.LeadTipSnapped;
            float sharp = item.TipSharpness;
            int intactCap;
            if (snapped)
            {
                item.Quality.TipBluntOrSnapped = true;
                intactCap = 4;
            }
            else if (sharp < 0.65f)
            {
                item.Quality.TipBluntOrSnapped = true;
                intactCap = 5;
            }
            else if (sharp < 0.80f)
            {
                item.Quality.TipBluntOrSnapped = false;
                intactCap = 7;
            }
            else if (sharp < 0.92f)
            {
                item.Quality.TipBluntOrSnapped = false;
                intactCap = 8;
            }
            else
            {
                item.Quality.TipBluntOrSnapped = false;
                intactCap = Mathf.Max(6, 10 - item.TipSnapCount);
            }
            item.Quality.Intactness = Mathf.Min(_sharpenerBaseIntactness, intactCap);

            // 3. Concentricity of shaved collar (jerky/overspeed cranking leaves an uneven chipped cone!)
            if (item.TipSymmetry < 0.78f && sharp >= 0.20f)
            {
                item.Quality.TipUneven = true;
                item.Quality.SurfaceSmoothness = Mathf.Max(5, _sharpenerBaseSmoothness - 2);
            }
            else
            {
                item.Quality.TipUneven = false;
                item.Quality.SurfaceSmoothness = _sharpenerBaseSmoothness;
            }
        }

        public void RequestSharpenerToggleInsert(PencilRoomGameManager gm)
        {
            if (!IsSharpenerPhase || SlottedItem == null) return;
            CaptureSharpenerBaseline(SlottedItem);
            if (!_sharpenerInserted)
            {
                if (SlottedItem.IsSharpenedToStub)
                {
                    PencilRoomAudio.Instance?.PlayPressClank();
                    SetWarning("Bút đã gọt cụt sát vòng đồng (7.6cm) — bấm Xong để nghiệm thu!", 1.8f);
                    return;
                }
                _sharpenerInserted = true;
                _sharpenerDragActive = false;
                _sharpenerTipStress = 0f;
                _sharpenerFeelCue = SlottedItem.TipSharpness < 0.70f ? "Đưa vào lưỡi cắt — giữ chuột xoay tay quay..." : "Đầu đã mảnh — quay thật nhẹ & đều tay!";
                PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                gm?.Player?.AddCameraImpulse(0.005f);
            }
            else
            {
                _sharpenerInserted = false;
                _sharpenerDragActive = false;
                _sharpenerVibeTimer = 0f;
                _sharpenerTipStress = 0f;
                _sharpenerRpmDeg = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
            }
        }

        public void RequestSharpenerAdjustPressure(float delta)
        {
            if (!IsSharpenerPhase) return;
            _pressure = Mathf.Clamp(_pressure + delta, 0.20f, 1.00f);
            PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.45f);
        }

        public void RequestSharpenerSpinInspect(float deltaDeg)
        {
            if (!IsSharpenerPhase || _sharpenerInserted) return;
            _sharpenerInspectRoll = (_sharpenerInspectRoll + deltaDeg) % 360f;
        }

        public void RequestFinishSharpening(PencilRoomGameManager gm, PlayerController player)
        {
            if (!IsSharpenerPhase) return;
            OnSharpenerFocusExited(gm);
            player?.ExitFocusMode();
            PencilRoomAudio.Instance?.PlayConfirmSpace();
        }

        public void OnSharpenerFocusExited(PencilRoomGameManager gm)
        {
            if (Kind != StationKind.InspectionTray) return;
            _sharpenerInserted = false;
            _sharpenerDragActive = false;
            _sharpenerVibeTimer = 0f;
            _sharpenerTipStress = 0f;
            _sharpenerRpmDeg = 0f;
            _sharpenerFeelCue = "";
            if (SlottedItem != null && CanUseSharpener)
            {
                SlottedItem.VisualRollAngleDeg = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                SlottedItem.RefreshVisuals();
                gm?.InspectPencilItem(SlottedItem);
            }
        }

        private void StepInspectionSharpener(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem == null || SlottedItem.PartKind != RawPartKind.PencilWorkpiece) return;
            if (SlottedItem.Stage == PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Gắn [Bộ Tẩy & Vòng Đồng] bằng [E] trước khi chuốt nhọn!", new Color(0.96f, 0.78f, 0.28f));
                return;
            }
            if (!CanUseSharpener) return;
            if (player == null || !player.IsFocusMode || player.FocusedStation != this)
            {
                if (lmbDown)
                    player?.EnterFocusMode(this);
                return;
            }

            CaptureSharpenerBaseline(SlottedItem);

            // [Space] finishes sharpening & triggers quality inspection immediately!
            if (spaceDown)
            {
                RequestFinishSharpening(gm, player);
                return;
            }

            // Prevent clicks on the docked Station 6 HUD buttons from also triggering world-space insert or cranking!
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (pointerOverUi)
            {
                lmbDown = false;
                rmbDown = false;
                if (!_sharpenerDragActive) lmbHeld = false;
            }

            // Step 1: Pencil pulled out in front of the sharpener — inspect 3D tip, spin with [RMB], or click [LMB] to insert!
            if (!_sharpenerInserted)
            {
                _sharpenerTipStress = Mathf.MoveTowards(_sharpenerTipStress, 0f, dt * 1.4f);
                _sharpenerRpmDeg = Mathf.MoveTowards(_sharpenerRpmDeg, 0f, dt * 360f);
                if (rmbHeld)
                    _sharpenerInspectRoll = (_sharpenerInspectRoll + md.x * 1.15f) % 360f;

                if (lmbDown)
                {
                    if (SlottedItem.IsSharpenedToStub)
                    {
                        PencilRoomAudio.Instance?.PlayPressClank();
                        SetWarning("Bút đã gọt cụt sát vòng đồng (7.6cm) — bấm [Space] hoặc nút XONG để nghiệm thu.", 1.8f);
                        return;
                    }
                    _sharpenerInserted = true;
                    _sharpenerDragActive = false;
                    _sharpenerTipStress = 0f;
                    _sharpenerFeelCue = SlottedItem.TipSharpness < 0.70f ? "Đưa vào lưỡi cắt..." : "Đầu đã khá mảnh — quay thật nhẹ & đều tay!";
                    PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                    gm.Player?.AddCameraImpulse(0.005f);
                }
                return;
            }

            // Pure-mouse pull-out: click directly on the pencil barrel sticking out on the left OR right-click anywhere!
            bool clickedLeftPencil = false;
            if (lmbDown && Camera.main != null && UnityEngine.InputSystem.Mouse.current != null)
            {
                Vector2 mPos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                Vector3 holeSp = Camera.main.WorldToScreenPoint(GetSharpenerHoleWorldPos());
                if (holeSp.z > 0.05f && mPos.x < holeSp.x - 24f && Mathf.Abs(mPos.y - holeSp.y) < 95f)
                    clickedLeftPencil = true;
            }
            if (clickedLeftPencil || rmbDown)
            {
                _sharpenerInserted = false;
                _sharpenerDragActive = false;
                _sharpenerVibeTimer = 0f;
                _sharpenerTipStress = 0f;
                _sharpenerRpmDeg = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
                return;
            }

            // Wait briefly for the pencil insert glide animation to seat into the blades
            if (_sharpenerInsertT < 0.75f) return;

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.06f, 0.20f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.45f);
            }

            // Step 2: Pure-mouse circular cranking around the 3D CrankHandle (no A/D keyboard crank!)
            float rawCrankDelta = 0f;
            if (lmbHeld)
            {
                Camera cam = Camera.main;
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (cam != null && mouse != null)
                {
                    Vector2 mPos = mouse.position.ReadValue();
                    Vector3 csp = cam.WorldToScreenPoint(GetSharpenerCrankWorldPos());
                    Vector2 dir = mPos - new Vector2(csp.x, csp.y);
                    float curAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    if (!_sharpenerDragActive || lmbDown)
                    {
                        _sharpenerDragActive = true;
                        _sharpenerPrevMouseAngle = curAngle;
                    }
                    else
                    {
                        float dAng = Mathf.DeltaAngle(_sharpenerPrevMouseAngle, curAngle);
                        _sharpenerPrevMouseAngle = curAngle;
                        if (dir.magnitude > 16f && Mathf.Abs(dAng) > 0.20f)
                            rawCrankDelta = Mathf.Clamp(Mathf.Abs(dAng) * 1.35f, 0f, 620f * dt);
                        else if (md.magnitude > 0.4f)
                            rawCrankDelta = Mathf.Clamp(md.magnitude * 2.1f, 0f, 520f * dt);
                    }
                }
                else if (md.magnitude > 0.35f)
                {
                    rawCrankDelta = Mathf.Clamp(md.magnitude * 2.5f, 4f, 45f);
                }
            }
            else
            {
                _sharpenerDragActive = false;
            }

            if (rawCrankDelta < 0.25f)
            {
                _sharpenerRpmDeg = Mathf.MoveTowards(_sharpenerRpmDeg, 0f, dt * 420f);
                _sharpenerTipStress = Mathf.MoveTowards(_sharpenerTipStress, 0f, dt * 0.45f);
                return;
            }

            // Hit metal ferrule stub limit!
            if (SlottedItem.IsSharpenedToStub)
            {
                _sharpenerVibeTimer = 0.08f;
                PencilRoomAudio.Instance?.PlayPressClank();
                SetWarning("CẠCH! Đã gọt sát vòng đồng (7.6cm) — bấm [Space/RMB] rút bút ra!", 1.5f);
                return;
            }

            // Realistic mechanical blade bite: blunt wood resists heavier; razor-sharp point glides smoother & lighter!
            float biteFactor = Mathf.Lerp(1.0f, 0.26f, Mathf.SmoothStep(0f, 1f, SlottedItem.TipSharpness));
            float resistScale = Mathf.Lerp(0.76f, 1.08f, 1f - biteFactor);
            float crankDelta = rawCrankDelta * resistScale;
            float instantRpm = crankDelta / Mathf.Max(0.004f, dt);
            _sharpenerRpmDeg = Mathf.Lerp(_sharpenerRpmDeg, instantRpm, Mathf.Clamp01(dt * 10f));

            // Crank rotation, cutter vibration, real cedar wood shavings & graphite dust around ShavingsTray!
            _crankAngleDeg = (_crankAngleDeg + crankDelta) % 360f;
            _sharpenerVibeTimer = 0.14f;
            if (DustParticles != null)
            {
                Transform sharpRoot = GetSharpenerRoot();
                if (sharpRoot != null)
                    DustParticles.transform.position = sharpRoot.TransformPoint(new Vector3(0.12f, -0.22f, 0.05f));
            }
            // Wood curls while biting wood; transitions to fine graphite dust as the point finishes!
            if (Random.value < Mathf.Lerp(0.82f, 0.28f, SlottedItem.TipSharpness))
                EmitColoredParticles(new Color(0.88f, 0.67f, 0.40f), SlottedItem.TipSharpness < 0.72f ? 2 : 1);
            if (SlottedItem.TipSharpness > 0.62f && Random.value < Mathf.Lerp(0.18f, 0.62f, SlottedItem.TipSharpness))
                EmitColoredParticles(new Color(0.16f, 0.17f, 0.19f), 1);

            // Realistic shaving acoustics: heavier woody crunch when blunt -> crisp whisper as tip nears razor-sharp!
            float audioIntensity = Mathf.Clamp01(_pressure * Mathf.Lerp(1.05f, 0.58f, SlottedItem.TipSharpness));
            float audioGritty = Mathf.Lerp(0.36f, 0.06f, SlottedItem.TipSharpness);
            PencilRoomAudio.Instance?.PlayKnifeCarve(audioIntensity, audioGritty, _sharpenerTipStress * 0.45f);

            // Real physical wood consumption: EVERY turn shortens the pencil! Over-sharpening eats wood faster!
            float overEatMult = SlottedItem.TipSharpness >= 0.94f ? 1.35f : 1.0f;
            float woodEat = (crankDelta / 360f) * Mathf.Lerp(0.020f, 0.048f, _pressure) * overEatMult;
            SlottedItem.SharpenedLengthLoss = Mathf.Clamp(SlottedItem.SharpenedLengthLoss + woodEat, 0f, 0.58f);

            // Real skill physics: thin graphite point is fragile! Overspeed, excess feed force, or over-grinding snaps the tip!
            float fragility = Mathf.Lerp(0.22f, 1.75f, Mathf.SmoothStep(0.30f, 1.0f, SlottedItem.TipSharpness));
            float forceExcess = Mathf.Max(0f, _pressure - 0.70f) * 3.8f;
            float speedExcess = Mathf.Max(0f, (_sharpenerRpmDeg - 295f) / 145f);
            float overGrindStress = SlottedItem.TipSharpness >= 0.97f ? (0.42f + Mathf.Max(0f, _pressure - 0.52f) * 1.6f) : 0f;

            if (forceExcess > 0.01f || speedExcess > 0.01f || overGrindStress > 0.01f)
            {
                _sharpenerTipStress = Mathf.Clamp01(_sharpenerTipStress + (forceExcess + speedExcess * 1.15f + overGrindStress) * fragility * dt);
                // Erratic overspeed / jammed feed force chips & tilts the shaved wood collar!
                if (speedExcess > 0.15f || forceExcess > 0.25f)
                    SlottedItem.TipSymmetry = Mathf.Clamp01(SlottedItem.TipSymmetry - (speedExcess * 0.14f + forceExcess * 0.08f) * dt);
            }
            else
            {
                // Steady smooth rhythm at gentle pressure relieves blade stress and polishes cone symmetry!
                _sharpenerTipStress = Mathf.MoveTowards(_sharpenerTipStress, 0f, dt * 0.65f);
                if (_pressure >= 0.36f && _pressure <= 0.68f && _sharpenerRpmDeg >= 85f && _sharpenerRpmDeg <= 275f)
                    SlottedItem.TipSymmetry = Mathf.MoveTowards(SlottedItem.TipSymmetry, 1.0f, dt * 0.16f);
            }

            // Instant hard snap if force > 88% on a forming point OR cumulative stress hits 100%!
            if (_sharpenerTipStress >= 1.0f || (_pressure > 0.88f && SlottedItem.TipSharpness > 0.35f))
            {
                SlottedItem.LeadTipSnapped = true;
                SlottedItem.TipSnapCount++;
                SlottedItem.TipSharpness = Mathf.Min(SlottedItem.TipSharpness, 0.24f);
                SlottedItem.TipSymmetry = Mathf.Max(0.45f, SlottedItem.TipSymmetry - 0.18f);
                _sharpenerTipStress = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                SlottedItem.RefreshVisuals();
                EmitColoredParticles(new Color(0.14f, 0.14f, 0.16f), 6);
                PencilRoomAudio.Instance?.PlayGraphiteSnap();
                gm.Player?.AddCameraImpulse(0.018f);
                gm.TriggerImpactStamp("RẮC! GÃY NGÒI CHÌ!", new Color(0.95f, 0.30f, 0.22f), false, true);
                SetWarning("GÃY MŨI CHÌ! Giảm lực [Scroll↓] & quay đều tay hơn — tiếp tục quay để gọt lại mũi mới!", 2.2f);
                _sharpenerFeelCue = "RẮC! Gãy ngòi bên trong — cần gọt lại!";
                return;
            }

            // Advance tip sharpness (~3.8 smooth turns from flat -> needle-sharp, NEVER auto-ejects!)
            float eff = _pressure < 0.32f ? 0.45f : (_pressure > 0.72f ? 1.12f : 1.0f);
            SlottedItem.TipSharpness = Mathf.Clamp01(SlottedItem.TipSharpness + (crankDelta / 1380f) * eff);

            // Once you shave past the snapped stump cleanly, a fresh unbroken graphite point emerges!
            if (SlottedItem.LeadTipSnapped && SlottedItem.TipSharpness >= 0.48f)
            {
                SlottedItem.LeadTipSnapped = false;
                _sharpenerFeelCue = "Ngòi mới đang lộ ra";
            }
            else if (_sharpenerTipStress >= 0.55f)
            {
                _sharpenerFeelCue = "Rung mạnh — giảm lực / quay chậm!";
            }
            else if (SlottedItem.TipSharpness < 0.40f)
            {
                _sharpenerFeelCue = "Lưỡi đang ăn gỗ dày...";
            }
            else if (SlottedItem.TipSharpness < 0.78f)
            {
                _sharpenerFeelCue = "Đang bào chóp gỗ...";
            }
            else if (SlottedItem.TipSharpness < 0.93f)
            {
                _sharpenerFeelCue = "Tay quay nhẹ dần — sắp nhọn";
            }
            else
            {
                _sharpenerFeelCue = "Lưỡi quay trơn êm — chuột phải rút ra soi";
            }

            EvaluateSharpeningQuality(SlottedItem);
            SlottedItem.RefreshVisuals();
        }
    }
}

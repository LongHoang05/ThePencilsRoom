using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        /// <summary>
        /// Stage 1 continuous water pouring while holding the Blue Water Can and holding [LMB] over the Station 2 mixing bowl.
        /// Moisture sweet spot: 35% - 75%. Under 35% = too dry/cracks; Over 75% = too wet/mushy (add dry powder to rescue!).
        /// </summary>
        public void PourWaterContinuous(float dt, PencilRoomGameManager gm)
        {
            if (Kind != StationKind.GraphiteCutter || _bakeryStage != 0 || gm == null) return;

            if (SlottedItem == null)
            {
                var pouch = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position);
                pouch.Grade = GraphiteGrade.HB;
                pouch.GraphiteScoops = 0;
                pouch.ClayScoops = 0;
                pouch.WaterScoops = 1;
                pouch.GraphiteRatio = 0.50f;
                pouch.MixMoisture = 0.16f;
                pouch.MixHomogeneity = 0f;
                pouch.IsClamped = true;
                pouch.Rb.isKinematic = true;
                pouch.Rb.useGravity = false;
                pouch.transform.SetParent(SlotAnchor, false);
                pouch.transform.localPosition = Vector3.zero;
                pouch.transform.localRotation = Quaternion.identity;
                pouch.IsKneadingInBowl = true;
                SlottedItem = pouch;
                _mixMoisture = 0.16f;
            }

            if (SlottedItem.PartKind != RawPartKind.PowderPouch) return;

            float prevM = _mixMoisture;
            _mixMoisture = Mathf.Clamp01(_mixMoisture + dt * 0.24f);
            SlottedItem.MixMoisture = _mixMoisture;
            if (_mixMoisture >= 0.35f && SlottedItem.WaterScoops <= 0)
                SlottedItem.WaterScoops = 1;
            SlottedItem.RefreshVisuals();

            _waterPourSoundTimer -= dt;
            if (_waterPourSoundTimer <= 0f)
            {
                _waterPourSoundTimer = 0.16f;
                PencilRoomAudio.Instance?.PlayMixSquish(Mathf.Lerp(0.75f, 1.15f, _mixMoisture));
                EmitColoredParticles(new Color(0.32f, 0.72f, 0.90f), 4);
            }

            if (prevM < 0.35f && _mixMoisture >= 0.35f)
                UIManager.GetOrCreate().ShowNotification("Độ ẩm đã vào vùng CHUẨN (35%–75%)! Có thể nhả chuột và nhào hỗn hợp.", ToastType.Success, 2.8f);
            else if (prevM <= 0.75f && _mixMoisture > 0.75f)
                UIManager.GetOrCreate().ShowNotification("Đổ quá tay — bột bị NHÃO (>75%)! Múc thêm Than chì hoặc Đất sét khô vào bát để chữa cháy!", ToastType.Warning, 3.2f);

            UpdateBowlWaterVisual();
        }

        private void UpdateBowlWaterVisual()
        {
            if (Kind != StationKind.GraphiteCutter || SlotAnchor == null) return;
            bool showWater = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0 && _mixMoisture > 0.18f;
            if (!showWater)
            {
                if (_bowlWaterDiscTr != null && _bowlWaterDiscTr.gameObject.activeSelf)
                    _bowlWaterDiscTr.gameObject.SetActive(false);
                return;
            }

            if (_bowlWaterDiscTr == null)
            {
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "BowlWaterSurfaceVisual";
                Destroy(disc.GetComponent<Collider>());
                disc.transform.SetParent(SlotAnchor, false);
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _bowlWaterDiscMat = new Material(s);
                if (_bowlWaterDiscMat.HasProperty("_Surface")) _bowlWaterDiscMat.SetFloat("_Surface", 1f);
                if (_bowlWaterDiscMat.HasProperty("_SrcBlend")) _bowlWaterDiscMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_bowlWaterDiscMat.HasProperty("_DstBlend")) _bowlWaterDiscMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_bowlWaterDiscMat.HasProperty("_ZWrite")) _bowlWaterDiscMat.SetFloat("_ZWrite", 0f);
                _bowlWaterDiscMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _bowlWaterDiscMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (_bowlWaterDiscMat.HasProperty("_Smoothness")) _bowlWaterDiscMat.SetFloat("_Smoothness", 0.92f);
                disc.GetComponent<Renderer>().sharedMaterial = _bowlWaterDiscMat;
                _bowlWaterDiscTr = disc.transform;
            }

            if (!_bowlWaterDiscTr.gameObject.activeSelf)
                _bowlWaterDiscTr.gameObject.SetActive(true);

            float fill01 = Mathf.InverseLerp(0.18f, 1.0f, _mixMoisture);
            float diameter = Mathf.Lerp(0.14f, 0.25f, fill01);
            float yHeight = Mathf.Lerp(0.025f, 0.095f, fill01);
            _bowlWaterDiscTr.localPosition = new Vector3(0f, yHeight, 0f);
            _bowlWaterDiscTr.localScale = new Vector3(diameter, 0.004f, diameter);

            bool hasDarkPowder = SlottedItem.GraphiteScoops > 0;
            Color waterCol = hasDarkPowder
                ? Color.Lerp(new Color(0.14f, 0.24f, 0.30f, 0.65f), new Color(0.22f, 0.42f, 0.56f, 0.80f), fill01)
                : new Color(0.36f, 0.72f, 0.88f, Mathf.Lerp(0.55f, 0.82f, fill01));
            if (_bowlWaterDiscMat != null)
            {
                if (_bowlWaterDiscMat.HasProperty("_BaseColor")) _bowlWaterDiscMat.SetColor("_BaseColor", waterCol);
                if (_bowlWaterDiscMat.HasProperty("_Color")) _bowlWaterDiscMat.SetColor("_Color", waterCol);
            }
        }

        public string GetWaterPourPrompt()
        {
            if (Kind != StationKind.GraphiteCutter) return "[Q] Đặt lại Can nước lên pallet";
            if (_bakeryStage != 0) return "Đang ở công đoạn ép khuôn — [Q] Đặt lại Can nước";
            int mPct = Mathf.RoundToInt(_mixMoisture * 100f);
            string state = _mixMoisture < 0.35f ? "KHÔ" : (_mixMoisture <= 0.75f ? "CHUẨN" : "QUÁ NHÃO — Thêm bột khô!");
            return $"[Giữ Chuột trái] Đổ nước vào bát (Độ ẩm: {mPct}% — {state})  |  [Q] Đặt can";
        }

        private static float GetTargetRatioForGrade(GraphiteGrade g) => g switch
        {
            GraphiteGrade.B2 => 0.71f,
            GraphiteGrade.B4 => 0.81f,
            _ => 0.60f
        };

        private static GraphiteGrade ClassifyGradeFromRatio(float ratio)
        {
            if (ratio <= 0.655f) return GraphiteGrade.HB;
            if (ratio <= 0.760f) return GraphiteGrade.B2;
            return GraphiteGrade.B4;
        }

        private void StepKneadAndMix(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem.PartKind != RawPartKind.PowderPouch) return;

            SlottedItem.IsKneadingInBowl = true;
            SlottedItem.IsRollingOnBoard = _bakeryStage == 1;

            if (lmbDown && player != null && !player.IsFocusMode)
                player.EnterFocusMode(this);

            // Phase 1: Knead scooped graphite + clay + water smoothly into dough (moisture sweet spot 35% - 75%)
            if (_bakeryStage == 0)
            {
                SlottedItem.MixMoisture = _mixMoisture;
                int mPct = Mathf.RoundToInt(_mixMoisture * 100f);

                if (SlottedItem.GraphiteScoops + SlottedItem.ClayScoops <= 0)
                {
                    SetWarning("Bát mới chỉ có nước — Bấm [Esc] múc Bột Than Chì & Đất Sét đổ vào bát!", 0.5f);
                    return;
                }
                if (_mixMoisture < 0.35f)
                {
                    SetWarning($"BỘT QUÁ KHÔ ({mPct}% < 35%) — Bấm [Esc], cầm Can nước [E] rồi giữ [Chuột trái] đổ nước vào bát!", 0.5f);
                    if (lmbDown)
                        gm.NotifyToast($"Bột khô nứt không ép được ({mPct}%)! Cầm Can nước xanh [E] rồi giữ [LMB] đổ nước vào bát.", new Color(0.45f, 0.86f, 0.98f));
                    return;
                }
                if (_mixMoisture > 0.75f)
                {
                    SetWarning($"BỘT QUÁ NHÃO ({mPct}% > 75%) — Bấm [Esc], múc thêm bột Than chì hoặc Đất sét khô đổ vào chữa cháy!", 0.5f);
                    if (lmbDown)
                        gm.NotifyToast($"Hỗn hợp bị nhão ({mPct}%)! Múc thêm bột Than chì hoặc Đất sét khô đổ vào bát để giảm ẩm.", new Color(0.96f, 0.65f, 0.28f));
                    return;
                }

                if (spaceDown && _kneadHomogeneity >= 0.85f)
                {
                    _bakeryStage = 1;
                    _doughTransferT = 0f;
                    _doughLandedFxPlayed = false;
                    _rollProgress = 0f;
                    _rollDropT = 0f;
                    SlottedItem.IsRollingOnBoard = true;
                    PencilRoomAudio.Instance?.PlayConfirmSpace();
                    gm.NotifyToast("Đã cho khối bột vào máy ép! Giữ [E] hoặc giữ [LMB] + Xoay chuột để ép khuôn ruột chì!", new Color(0.32f, 0.90f, 0.58f));
                    return;
                }

                bool eKneadHeld = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.isPressed;
                if (lmbHeld || eKneadHeld)
                {
                    float swirl = eKneadHeld ? 16f : Mathf.Clamp(md.magnitude, 0f, 34f);
                    if (!eKneadHeld && swirl < 0.45f)
                    {
                        _pestlePlunge = Mathf.MoveTowards(_pestlePlunge, 0.25f, dt * 6f);
                        SetWarning("Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột vòng tròn để nhào bột!", 0.4f);
                    }
                    else
                    {
                        // Decrement angle so pestle orbits CLOCKWISE (+X -> -Z -> -X -> +Z) when viewed from above!
                        _pestleAngle -= Mathf.Min(swirl * 0.14f, 7.5f * dt);
                        _pestlePlunge = 0.55f + Mathf.Abs(Mathf.Sin(_pestleAngle * 1.3f)) * 0.45f;
                        float kneadStep = eKneadHeld ? (0.29f * dt) : Mathf.Min(swirl * 0.00024f, 0.30f * dt);
                        _kneadHomogeneity = Mathf.Clamp01(_kneadHomogeneity + kneadStep);
                        SlottedItem.MixHomogeneity = _kneadHomogeneity;
                        SlottedItem.LiveKneadSquish = _pestlePlunge;
                        SlottedItem.LiveRollStretch = 0f;
                        SlottedItem.RefreshVisuals();

                        if (Random.value < 0.35f)
                        {
                            PencilRoomAudio.Instance?.PlayMixSquish(0.56f);
                            EmitColoredParticles(new Color(0.24f, 0.24f, 0.26f), 2);
                        }
                        if (gm.Player != null && Random.value < 0.18f) gm.Player.AddCameraImpulse(0.0016f);

                        if (_kneadHomogeneity >= 1.0f)
                        {
                            _bakeryStage = 1;
                            UpdateBowlWaterVisual();
                            _doughTransferT = 0f;
                            _doughLandedFxPlayed = false;
                            _rollProgress = 0f;
                            _rollPinOffsetZ = 0f;
                            _rollDropT = 0f;
                            SlottedItem.IsRollingOnBoard = true;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.Player?.AddCameraImpulse(0.006f);
                            gm.TriggerImpactStamp("BỘT NHUYỄN! NẠP VÀO MÁY ÉP", new Color(0.35f, 0.90f, 0.58f), true);
                            gm.NotifyToast("Đang nạp khối bột chì dẻo vào phễu Máy Ép... Giữ [E] hoặc giữ [LMB] + Xoay chuột để ép khuôn ruột chì!", new Color(0.95f, 0.84f, 0.34f));
                        }
                    }
                }
                else
                {
                    _pestlePlunge = Mathf.MoveTowards(_pestlePlunge, 0f, dt * 8f);
                    SlottedItem.LiveKneadSquish = Mathf.MoveTowards(SlottedItem.LiveKneadSquish, 0.08f, dt * 4f);
                    SlottedItem.RefreshVisuals();
                }
                return;
            }

            // Phase 2: Crank-Synchronized Extrusion — Hold [E] OR Hold [LMB] + Swirl Mouse!
            int trayCount = _catchTrayItem != null ? _catchTrayItem.RemainingLeads : 0;
            bool hasDough = SlottedItem != null && _extrudedRodsInBatch < 3;
            if (!hasDough || trayCount >= 3)
            {
                if (trayCount >= 3)
                    CompleteExtruderBatch(gm, player);
                return;
            }

            if (_doughTransferT < 1f) return;

            bool eCrankHeld = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.isPressed;
            if (lmbHeld || rmbHeld || eCrankHeld)
            {
                float swirl = eCrankHeld ? 24f : Mathf.Clamp(md.magnitude, 0f, 36f);
                if (!eCrankHeld && swirl < 0.40f)
                {
                    SetWarning("Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột để quay tay trục máy ép!", 0.4f);
                }
                else
                {
                    float deltaAngle = eCrankHeld ? (340f * dt) : Mathf.Min(swirl * 12f, 420f * dt);
                    _crankAngleDeg += deltaAngle;
                    _rollPinPhase += deltaAngle * Mathf.Deg2Rad;

                    // Spawn currentCore (PhoiRuotBut) with pivot at root, growing along local +Z out of nozzlePoint
                    if (_currentExtrudingCore == null)
                        _currentExtrudingCore = SpawnExtrudingCoreVisual();

                    _extrudeProgress = Mathf.Clamp01(_extrudeProgress + (deltaAngle / 360f) * 0.58f);
                    if (_currentExtrudingCore != null)
                        _currentExtrudingCore.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, _extrudeProgress));

                    _rollProgress = Mathf.Clamp01((_extrudedRodsInBatch + _extrudeProgress) / 3f);

                    // Subtle machine body vibration (DOShakePosition 0.003) & mechanical grinding sound synced to crank speed
                    _extruderShakeCooldown -= dt;
                    if (_extruderShakeCooldown <= 0f)
                    {
                        _extruderShakeCooldown = 0.11f;
                        if (ExtruderBodyTransform != null)
                            ExtruderBodyTransform.DOShakePosition(0.09f, 0.003f);
                        float pitch = Mathf.Lerp(0.45f, 0.95f, Mathf.InverseLerp(2f, 28f, swirl));
                        PencilRoomAudio.Instance?.PlayMixSquish(pitch);
                        if (ExtruderNozzlePoint != null && DustParticles != null)
                        {
                            DustParticles.transform.position = ExtruderNozzlePoint.position;
                            EmitColoredParticles(new Color(0.18f, 0.18f, 0.21f), 2);
                        }
                    }

                    // Rod reached 100% length -> cut, DOPunchScale, DOJump + DORotateQuaternion into next tray slot!
                    if (_extrudeProgress >= 1f)
                    {
                        CutAndDropCoreToTray(gm, player);
                    }
                }
            }
        }

        private Transform SpawnExtrudingCoreVisual()
        {
            Transform parent = ExtruderNozzlePoint != null ? ExtruderNozzlePoint : transform;
            var root = new GameObject("PhoiRuotBut").transform;
            root.SetParent(parent, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = new Vector3(1f, 1f, 0.02f);

            // Cylinder mesh offset +0.132 along local +Z so root pivot is at nozzle mouth and scales cleanly outward along +Z!
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "CoreMesh";
            Destroy(rod.GetComponent<Collider>());
            rod.transform.SetParent(root, false);
            rod.transform.localPosition = new Vector3(0f, 0f, 0.132f);
            rod.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rod.transform.localScale = new Vector3(0.016f, 0.132f, 0.016f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.18f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
            rod.GetComponent<Renderer>().sharedMaterial = mat;
            return root;
        }

        private void CutAndDropCoreToTray(PencilRoomGameManager gm, PlayerController player)
        {
            int gScoops = SlottedItem != null ? SlottedItem.GraphiteScoops : 1;
            int cScoops = SlottedItem != null ? SlottedItem.ClayScoops : 1;
            bool isBox7 = SlottedItem != null && SlottedItem.IsFromBox7;
            GraphiteGrade grade = (gScoops == 1 && cScoops == 2) ? GraphiteGrade.HB
                : ((gScoops == 2 && cScoops == 1) ? GraphiteGrade.B2
                : ((gScoops == 3 && cScoops == 1) ? GraphiteGrade.B4
                : (gScoops <= 1 ? GraphiteGrade.HB : (gScoops == 2 ? GraphiteGrade.B2 : GraphiteGrade.B4))));

            int currentTrayCount = _catchTrayItem != null ? _catchTrayItem.RemainingLeads : 0;
            int slotIdx = Mathf.Clamp(currentTrayCount, 0, 2);
            Transform targetSlot = (ExtruderTraySlots != null && slotIdx < ExtruderTraySlots.Length) ? ExtruderTraySlots[slotIdx] : null;
            Vector3 jumpTarget = targetSlot != null ? targetSlot.position : (SlotAnchor.TransformPoint(new Vector3(0.96f, -0.12f, -0.36f)));
            Quaternion rotTarget = targetSlot != null ? targetSlot.rotation : Quaternion.identity;

            // Cut sound + DOPunchScale + DOJump + DORotateQuaternion into ceramic tray slot!
            PencilRoomAudio.Instance?.PlayPressClank();
            gm.Player?.AddCameraImpulse(0.006f);
            var flyingCore = _currentExtrudingCore;
            _currentExtrudingCore = null;
            _extrudeProgress = 0f;
            _extrudedRodsInBatch++;

            bool batchDone = _extrudedRodsInBatch >= 3 || (currentTrayCount + 1) >= 3;

            if (flyingCore != null)
            {
                flyingCore.SetParent(null, true);
                flyingCore.DOPunchScale(new Vector3(0.22f, 0.22f, -0.08f), 0.14f);
                flyingCore.DORotateQuaternion(rotTarget, 0.35f).SetEase(TweenEase.OutCubic);
                flyingCore.DOJump(jumpTarget, 0.04f, 1, 0.35f).OnComplete(() =>
                {
                    if (flyingCore != null) Destroy(flyingCore.gameObject);
                    AddOneRodToCatchTray(gm, gScoops, cScoops, grade, isBox7);
                });
            }
            else
            {
                AddOneRodToCatchTray(gm, gScoops, cScoops, grade, isBox7);
            }

            if (batchDone)
                CompleteExtruderBatch(gm, player);
            else
                gm.NotifyToast($"Đã cắt phôi {_extrudedRodsInBatch}/3 thả vào khay gốm! Tiếp tục quay tay cầm để đùn thanh tiếp theo.", new Color(0.32f, 0.90f, 0.95f));
        }

        private void AddOneRodToCatchTray(PencilRoomGameManager gm, int gScoops, int cScoops, GraphiteGrade grade, bool isBox7)
        {
            if (_catchTrayItem == null)
            {
                var tray = gm.SpawnItem(RawPartKind.UnfiredLeadRod, SlotAnchor.TransformPoint(new Vector3(0.842f, -0.170f, -0.420f)));
                tray.IsClamped = true;
                tray.Rb.isKinematic = true;
                tray.Rb.useGravity = false;
                tray.transform.SetParent(SlotAnchor, false);
                tray.transform.localPosition = new Vector3(0.842f, -0.170f, -0.420f);
                tray.transform.localRotation = Quaternion.identity;
                tray.GraphiteScoops = gScoops;
                tray.ClayScoops = cScoops;
                tray.RemainingLeads = 1;
                tray.BakeOutcome = LeadBakeOutcome.Raw;
                tray.Grade = grade;
                tray.IsFromBox7 = isBox7;
                tray.MixMoisture = 0.56f;
                tray.MixHomogeneity = 1f;
                tray.LeadBurnedOrCracked = false;
                tray.IsLeadBrittle = false;
                tray.CutLengthRatio = 0.80f;
                tray.RefreshVisuals();
                _catchTrayItem = tray;
            }
            else
            {
                _catchTrayItem.RemainingLeads = Mathf.Min(3, _catchTrayItem.RemainingLeads + 1);
                _catchTrayItem.GraphiteScoops = gScoops;
                _catchTrayItem.ClayScoops = cScoops;
                _catchTrayItem.Grade = grade;
                _catchTrayItem.IsFromBox7 = _catchTrayItem.IsFromBox7 || isBox7;
                _catchTrayItem.RefreshVisuals();
            }
        }

        private void CompleteExtruderBatch(PencilRoomGameManager gm, PlayerController player)
        {
            if (SlottedItem != null)
            {
                Destroy(SlottedItem.gameObject);
                SlottedItem = null;
            }
            if (_currentExtrudingCore != null)
            {
                Destroy(_currentExtrudingCore.gameObject);
                _currentExtrudingCore = null;
            }
            _extrudeProgress = 0f;
            _extrudedRodsInBatch = 0;
            ResetMiniState();
            PencilRoomAudio.Instance?.PlayConfirmSpace();
            gm.Player?.AddCameraImpulse(0.010f);
            player?.ExitFocusMode();
            gm.TriggerImpactStamp("ĐẦY KHAY 3/3 THANH CHÌ! BÊ SANG LÒ NUNG!", new Color(0.32f, 0.94f, 0.62f), true);
            gm.NotifyToast("Đã đùn xong 3 thanh phôi ruột chì nằm gọn trên khay gốm! Bấm [E] bê khay 2 tay sang [Lò Nung]!", new Color(0.32f, 0.94f, 0.62f));
        }
    }
}

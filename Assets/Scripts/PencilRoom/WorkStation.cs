using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum StationKind
    {
        SupplyWood,
        SupplyGraphite,
        SupplyTopHalf,
        SupplyFerrule,
        ViseAndGroove,
        GraphiteCutter,
        GlueAndPress,
        TrimAndSand,
        PaintAndFerrule,
        InspectionTray,
        DeliveryHatch,
        ScrapBin,
        GrooveMachine,
        GraphiteMachine,
        SleepBunk,
        WallBreaker,
        LockedCorridorDoor,
        BasementHatch,
        LoreClueProp,
        SealedBox7,
        RedTapeDrawer
    }

    /// <summary>
    /// Interactive physical station inside The Pencil Room.
    /// Every step requires tactile alignment, mouse slicing/sanding/painting, or physical part placement;
    /// Automation machines run with real electricity, wood dust, and jam maintenance!
    /// </summary>
    public class WorkStation : MonoBehaviour
    {
        public StationKind Kind;
        public int LoreIndex = -1;
        public Transform SlotAnchor;
        public Transform AnimatedLeverOrHead;
        public Renderer StatusLampRenderer;
        public ParticleSystem DustParticles;

        public PencilItem SlottedItem { get; private set; }
        public readonly List<PencilItem> TrayItems = new List<PencilItem>();

        public bool LocksCameraWhileWorking =>
            (Kind == StationKind.ViseAndGroove && SlottedItem != null)
            || (Kind == StationKind.GraphiteCutter && SlottedItem != null)
            || (Kind == StationKind.GlueAndPress && SlottedItem != null)
            || (Kind == StationKind.TrimAndSand && SlottedItem != null);

        private float _workProgress;
        private float _alignError = 0.08f; // 0 = centered!
        private PencilColor _selectedPaint = PencilColor.Yellow;
        private GraphiteGrade _selectedGrade = GraphiteGrade.HB;
        private float _machineTimer;
        private float _knifeShakeScore;

        private void Awake()
        {
            if (SlotAnchor == null)
            {
                var slot = transform.Find("SlotAnchor");
                if (slot != null) SlotAnchor = slot;
                else
                {
                    var go = new GameObject("SlotAnchor");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.96f, 0f);
                    SlotAnchor = go.transform;
                }
            }
            if (Kind == StationKind.PaintAndFerrule)
                _selectedPaint = PencilColor.Yellow;
        }

        private void Update()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null || !gm.IsGameplayActive) return;

            StepAutomationMachine(gm);
            UpdateStatusLamp(gm);
        }

        private void StepAutomationMachine(PencilRoomGameManager gm)
        {
            if (Kind != StationKind.GrooveMachine && Kind != StationKind.GraphiteMachine) return;
            bool unlocked = Kind == StationKind.GrooveMachine ? gm.Profile.HasGrooveMachine : gm.Profile.HasGraphiteMachine;
            if (!unlocked) return;

            bool jammed = Kind == StationKind.GrooveMachine ? gm.Profile.GrooveMachineJammed : gm.Profile.GraphiteMachineJammed;
            if (!gm.Profile.PowerBreakerOn || jammed || SlottedItem == null || gm.MachinesPausedTimer > 0f) return;

            if (Kind == StationKind.GrooveMachine && gm.Profile.Day == 5 && !gm.Profile.InterruptedMachine_Day5)
            {
                if (!gm.Profile.Day5Processing3Paused)
                {
                    gm.Profile.Day5Processing3Paused = true;
                    PencilRoomAudio.Instance?.PlayJamBuzzer();
                    gm.NotifyToast("MÁY DỪNG: ĐANG XỬ LÝ #03 — TIẾN ĐỘ: 62% — KHÔNG CAN THIỆP.", new Color(0.96f, 0.25f, 0.22f));
                }
                return;
            }

            if (AnimatedLeverOrHead != null)
                AnimatedLeverOrHead.Rotate(0f, 380f * Time.deltaTime, 0f, Space.Self);

            _machineTimer += Time.deltaTime;
            if (_machineTimer >= 3.2f)
            {
                _machineTimer = 0f;
                if (Kind == StationKind.GrooveMachine && gm.Profile.Day >= 4)
                    gm.NotifyToast("[Máy cắt rãnh thở khẽ]: \"Tôi đã làm việc này trước ông.\"", new Color(0.86f, 0.72f, 0.94f));
                var item = SlottedItem;
                SlottedItem = null;
                item.IsClamped = false;
                item.Quality.BuiltByMachine = true;

                if (Kind == StationKind.GrooveMachine && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock)
                {
                    item.Stage = PencilStage.Grooved;
                    item.Quality.Straightness = Random.Range(15, 19);
                    item.Quality.CoreAlignment = 17;
                }
                else if (Kind == StationKind.GraphiteMachine && item.PartKind == RawPartKind.GraphiteRod)
                {
                    item.CutLengthRatio = 0.80f;
                }

                item.RefreshVisuals();
                item.transform.SetParent(null, true);
                item.transform.position = SlotAnchor.position + transform.right * 0.45f + Vector3.up * 0.12f;
                item.Rb.isKinematic = false;
                item.Rb.useGravity = true;
                item.Rb.AddForce(transform.right * 1.1f + Vector3.up * 0.8f, ForceMode.Impulse);

                gm.Profile.MachineDustLevel = Mathf.Min(100, gm.Profile.MachineDustLevel + 18);
                if (gm.Profile.MachineDustLevel >= 72 && Random.value < 0.45f)
                {
                    if (Kind == StationKind.GrooveMachine) gm.Profile.GrooveMachineJammed = true;
                    else gm.Profile.GraphiteMachineJammed = true;
                    PencilRoomAudio.Instance?.PlayJamBuzzer();
                    gm.NotifyToast("MÁY KẸT MẠT GỖ! Bấm [F] vào máy để dọn bụi & sửa kẹt!", new Color(0.95f, 0.30f, 0.25f));
                }
                else
                {
                    PencilRoomAudio.Instance?.PlayPressClank();
                }
            }
        }

        private void UpdateStatusLamp(PencilRoomGameManager gm)
        {
            if (StatusLampRenderer == null) return;
            var mat = StatusLampRenderer.sharedMaterial;
            if (mat == null) return;

            Color c = new Color(0.20f, 0.85f, 0.45f);
            if (Kind == StationKind.GrooveMachine || Kind == StationKind.GraphiteMachine)
            {
                bool unlocked = Kind == StationKind.GrooveMachine ? gm.Profile.HasGrooveMachine : gm.Profile.HasGraphiteMachine;
                bool jammed = Kind == StationKind.GrooveMachine ? gm.Profile.GrooveMachineJammed : gm.Profile.GraphiteMachineJammed;
                if (!unlocked || !gm.Profile.PowerBreakerOn) c = new Color(0.3f, 0.3f, 0.32f);
                else if (jammed) c = Mathf.Sin(Time.time * 10f) > 0 ? new Color(0.95f, 0.22f, 0.20f) : new Color(0.25f, 0.05f, 0.05f);
                else if (gm.Profile.MachineDustLevel >= 65) c = new Color(0.95f, 0.72f, 0.18f);
            }
            else if (Kind == StationKind.WallBreaker)
            {
                c = gm.Profile.PowerBreakerOn ? new Color(0.22f, 0.90f, 0.48f) : new Color(0.95f, 0.24f, 0.20f);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 1.4f);
        }

        public PencilItem TryTakeItem(PencilRoomGameManager gm)
        {
            if (SlottedItem != null)
            {
                var outItem = SlottedItem;
                SlottedItem = null;
                _workProgress = 0f;
                return outItem;
            }

            if (Kind == StationKind.DeliveryHatch && TrayItems.Count > 0)
            {
                int last = TrayItems.Count - 1;
                var item = TrayItems[last];
                TrayItems.RemoveAt(last);
                return item;
            }

            if (Kind == StationKind.SupplyWood) return gm.SpawnItem(RawPartKind.PencilWorkpiece, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SupplyGraphite)
            {
                var rod = gm.SpawnItem(RawPartKind.GraphiteRod, SlotAnchor.position + Vector3.up * 0.2f);
                rod.Grade = _selectedGrade;
                rod.RefreshVisuals();
                return rod;
            }
            if (Kind == StationKind.SupplyTopHalf) return gm.SpawnItem(RawPartKind.CedarTopHalf, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SupplyFerrule) return gm.SpawnItem(RawPartKind.FerruleKit, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SealedBox7)
            {
                if (gm.Profile.Day < 7)
                {
                    gm.NotifyToast("Hộp Graphite #07 đang niêm phong băng đen: 'Đã xử lý. Đừng mở.'", new Color(0.95f, 0.45f, 0.30f));
                    return null;
                }
                var rod7 = gm.SpawnItem(RawPartKind.GraphiteRod, SlotAnchor.position + Vector3.up * 0.2f);
                rod7.Grade = GraphiteGrade.B4;
                rod7.IsFromBox7 = true;
                rod7.HasResidualMemory = true;
                rod7.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
                gm.NotifyToast("[Giọng nữ từ lõi chì #07]: \"Nếu ông còn nghe được… đừng để nó lấy đi tên con.\"", new Color(0.88f, 0.72f, 0.98f));
                return rod7;
            }
            if (Kind == StationKind.RedTapeDrawer)
            {
                gm.PlayOwnRecordingTapeDay6();
                return null;
            }

            return null;
        }

        public bool TryAcceptHeldItem(PencilItem item, PencilRoomGameManager gm)
        {
            if (item == null) return false;

            if (Kind == StationKind.ScrapBin)
            {
                if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = false;
                    gm.BroadcastForeman("Tốt lắm, #04. Sản phẩm lỗi đã được tiêu hủy. Tiếp tục ca làm việc.", 5.5f);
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
                if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = true;
                    gm.NotifyToast("Quản đốc không phản ứng... nhưng tiếng gõ lại dồn dập hơn.", new Color(0.95f, 0.45f, 0.32f));
                }
                PlaceOnDeliveryTray(item);
                gm.NotifyToast($"Đã xếp lên khay giao hàng ({TrayItems.Count} cây). Bấm [F] kéo cần gạt để gửi!", new Color(0.32f, 0.90f, 0.58f));
                return true;
            }

            // Allow snapping GraphiteRod / TopHalf / Ferrule directly onto an already-slotted workpiece!
            if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.PencilWorkpiece)
            {
                if (item.PartKind == RawPartKind.GraphiteRod && SlottedItem.Stage == PencilStage.Grooved)
                {
                    float diff = Mathf.Abs(item.CutLengthRatio - 0.80f);
                    SlottedItem.Quality.LengthAccuracy = Mathf.Clamp(Mathf.RoundToInt(10f - diff * 24f), 2, 10);
                    SlottedItem.Quality.LeadMisaligned = diff > 0.14f;
                    SlottedItem.Quality.CoreAlignment = SlottedItem.Quality.LeadMisaligned ? 11 : 19;
                    SlottedItem.Grade = item.Grade;
                    SlottedItem.IsFromBox7 = SlottedItem.IsFromBox7 || item.IsFromBox7;
                    SlottedItem.Stage = PencilStage.LeadFitted;
                    SlottedItem.RefreshVisuals();
                    Destroy(item.gameObject);
                    PencilRoomAudio.Instance?.PlayWoodBump(0.6f);
                    gm.NotifyToast($"Lắp lõi {SlottedItem.Grade} khít rãnh! Đem sang trạm Keo & Ghép.", new Color(0.30f, 0.88f, 0.95f));
                    return true;
                }
                if (item.IsTopWoodHalf)
                {
                    if (SlottedItem.Stage == PencilStage.Glued)
                    {
                        SlottedItem.Stage = PencilStage.Assembled;
                        SlottedItem.RefreshVisuals();
                        Destroy(item.gameObject);
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã ghép nắp gỗ xong! Bấm [E] lấy phôi qua Trạm 4 (Cắt & Mài).", new Color(0.30f, 0.92f, 0.55f));
                        return true;
                    }
                    if (SlottedItem.Stage == PencilStage.LeadFitted)
                    {
                        gm.NotifyToast("Chưa bôi keo! Hãy giữ [Chuột trái] bôi keo trước rồi mới úp nắp.", new Color(0.96f, 0.72f, 0.25f));
                        return false;
                    }
                }
                if (item.PartKind == RawPartKind.FerruleKit && SlottedItem.Stage == PencilStage.Painted)
                {
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = gm.Profile.HasAutoClamp ? 10 : Random.Range(8, 11);
                    SlottedItem.RefreshVisuals();
                    Destroy(item.gameObject);
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.NotifyToast("Gắn tẩy & ferrule xong! Mang qua Khay Kiểm Tra.", new Color(0.98f, 0.80f, 0.25f));
                    return true;
                }
            }

            if (SlottedItem != null)
            {
                gm.NotifyToast(BuildSlottedBusyMessage(SlottedItem), new Color(0.95f, 0.65f, 0.25f));
                return false;
            }

            if (!IsValidPartForStation(item, gm))
            {
                NotifyWrongStation(item, gm);
                return false;
            }

            SlottedItem = item;
            item.IsClamped = true;
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            item.transform.SetParent(SlotAnchor, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            _workProgress = 0f;
            _knifeShakeScore = 0f;
            _alignError = gm.Profile.HasAutoClamp ? 0.01f : Random.Range(-0.07f, 0.07f);
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);

            if (Kind == StationKind.InspectionTray)
                gm.InspectPencilItem(item);

            return true;
        }

        private bool IsValidPartForStation(PencilItem item, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.ViseAndGroove => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GraphiteCutter => item.PartKind == RawPartKind.GraphiteRod,
                StationKind.GlueAndPress => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.LeadFitted,
                StationKind.TrimAndSand => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.Assembled,
                StationKind.PaintAndFerrule => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.Sanded,
                StationKind.InspectionTray => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GrooveMachine => gm.Profile.HasGrooveMachine && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock,
                StationKind.GraphiteMachine => gm.Profile.HasGraphiteMachine && item.PartKind == RawPartKind.GraphiteRod,
                _ => false
            };
        }

        private static string BuildSlottedBusyMessage(PencilItem slotted)
        {
            if (slotted == null || slotted.PartKind != RawPartKind.PencilWorkpiece)
                return "Trạm đang có phôi! Thả đồ trên tay ra [E] rồi nhấc phôi ra trước.";

            return slotted.Stage switch
            {
                PencilStage.RawBlock => "Trên trạm đang có gỗ thô — giữ [Chuột trái] cắt rãnh, hoặc tay không [E] lấy ra.",
                PencilStage.Grooved => "Trên trạm đang có gỗ đã cắt rãnh — cần lắp Thanh Graphite [E] trước!",
                PencilStage.LeadFitted => "Trên trạm đang có phôi chưa bôi keo — giữ [Chuột trái] bôi keo trước!",
                PencilStage.Glued => "Phôi đã bôi keo — hãy lấy [NẮP GỖ] hoặc [GỖ CEDAR] bấm [E] úp lên!",
                PencilStage.Assembled or PencilStage.Trimmed => "Nắp gỗ ĐÃ ÉP XONG rồi! Thả vật trên tay [E] rồi lấy phôi qua Trạm 4.",
                PencilStage.Sanded => "Đã mài nhẵn xong! Thả vật trên tay [E] rồi lấy phôi qua Trạm 5 (Sơn).",
                PencilStage.Painted => "Đã sơn xong — hãy lấy [TẨY & VÒNG] bấm [E] gắn vào đuôi bút!",
                _ => "Bút đã xong! Tay không bấm [E] lấy sang Khay Kiểm Tra."
            };
        }

        private void NotifyWrongStation(PencilItem item, PencilRoomGameManager gm)
        {
            string msg;
            if (item.PartKind == RawPartKind.GraphiteRod)
                msg = "Thanh Graphite: Hãy đặt vào Trạm 2 (Cắt Graphite) hoặc lắp lên gỗ đã cắt rãnh ở Trạm 1!";
            else if (item.PartKind == RawPartKind.CedarTopHalf)
                msg = "Nửa Gỗ Nắp Trên: Hãy bôi keo xong ở Trạm 3 rồi mới úp lên thân bút!";
            else if (item.PartKind == RawPartKind.FerruleKit)
                msg = "Bộ Tẩy & Ferrule: Hãy sơn xong ở Trạm 5 rồi mới gắn vào đuôi bút!";
            else
            {
                msg = item.Stage switch
                {
                    PencilStage.RawBlock => "Thanh gỗ thô: Cần cắt rãnh ở Trạm 1 (Kẹp & Dao Rãnh) trước!",
                    PencilStage.Grooved => "Gỗ đã cắt rãnh: Hãy lấy Thanh Graphite lắp vào ở Trạm 1!",
                    PencilStage.LeadFitted => "Đã lắp lõi chì: Hãy mang qua Trạm 3 (Keo & Ép Nắp)!",
                    PencilStage.Glued => "Đã bôi keo: Hãy lấy Nửa Gỗ Cedar úp lên ở Trạm 3!",
                    PencilStage.Assembled or PencilStage.Trimmed => "Thân bút mới ghép: Hãy mang qua Trạm 4 (Cắt & Mài)!",
                    PencilStage.Sanded => "Thân bút đã mài nhẵn: Hãy mang qua Trạm 5 (Sơn & Gắn Tẩy)!",
                    PencilStage.Painted => "Đã sơn xong: Hãy lấy Bộ Tẩy & Vòng Kim Loại gắn vào Trạm 5!",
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
            item.transform.localPosition = new Vector3((idx % 4) * 0.08f - 0.12f, (idx / 4) * 0.045f, 0f);
            item.transform.localRotation = Quaternion.identity;
            TrayItems.Add(item);
        }

        public void NotifyItemPickedUp(PencilItem item)
        {
            if (SlottedItem == item) SlottedItem = null;
            TrayItems.Remove(item);
        }

        public void OnWorkToolHeld(PlayerController player, Vector2 mouseDelta, float dt, PencilRoomGameManager gm, bool justPressed)
        {
            if (Kind == StationKind.LoreClueProp)
            {
                gm.InteractLoreClue(LoreIndex);
                return;
            }
            if (Kind == StationKind.RedTapeDrawer)
            {
                gm.PlayOwnRecordingTapeDay6();
                return;
            }
            if (SlottedItem == null) return;

            float strokeMag = mouseDelta.magnitude;

            switch (Kind)
            {
                case StationKind.ViseAndGroove:
                    if (SlottedItem.Stage == PencilStage.RawBlock)
                    {
                        float speedFactor = gm.Profile.HasSharpKnife ? 0.72f : 0.56f;
                        float inputDrive = Mathf.Max(0.75f, Mathf.Clamp(strokeMag / 8f, 0.75f, 2.2f));
                        if (!gm.Profile.AssistMode && strokeMag > 32f) _knifeShakeScore += dt;
                        _workProgress += speedFactor * inputDrive * dt;
                        PencilRoomAudio.Instance?.PlayKnifeCarve();
                        if (DustParticles != null) DustParticles.Emit(2);

                        if (_workProgress >= 1f)
                        {
                            _workProgress = 0f;
                            bool cracked = _knifeShakeScore > 0.30f && !gm.Profile.HasSharpKnife;
                            SlottedItem.Quality.WoodCracked = cracked;
                            if (cracked) SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                            int straightPts = Mathf.Clamp(Mathf.RoundToInt(20f - Mathf.Abs(_alignError) * 70f), 10, 20);
                            SlottedItem.Quality.Straightness = straightPts;
                            SlottedItem.Quality.CoreAlignment = cracked ? 13 : 19;
                            SlottedItem.Stage = PencilStage.Grooved;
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
                            if (gm.Profile.Day == 3)
                            {
                                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
                                gm.NotifyToast("[Mạt chì xếp thành chữ: 'TÔI KHÔNG MUỐN QUÊN.'] \"Con không cần nhớ đâu.\"", new Color(0.88f, 0.72f, 0.98f));
                            }
                            else if (cracked) gm.TriggerMemoryReaction(SlottedItem.Color, true);
                            else gm.NotifyToast("Cắt rãnh xong! Giờ lấy Thanh Graphite lắp thẳng vào đây [E].", new Color(0.32f, 0.90f, 0.55f));
                        }
                    }
                    else if (justPressed)
                    {
                        gm.NotifyToast(SlottedItem.Stage == PencilStage.Grooved
                            ? "Đã cắt rãnh! Hãy lấy Thanh Graphite [E] lắp vào, hoặc bấm [E] nhấc gỗ ra."
                            : "Phôi này xong bước Trạm 1 rồi! Bấm [E] lấy sang Trạm 3.", new Color(0.95f, 0.78f, 0.30f));
                    }
                    break;

                case StationKind.GraphiteCutter:
                    if (SlottedItem.PartKind == RawPartKind.GraphiteRod)
                    {
                        float speed = (gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode) ? 0.36f : 0.48f;
                        _workProgress += speed * dt;
                        float cutRatio = Mathf.PingPong(_workProgress, 0.50f) + 0.55f; // 0.55..1.05
                        if ((gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode) && Mathf.Abs(cutRatio - 0.80f) < 0.05f)
                        {
                            cutRatio = 0.80f;
                            if (justPressed || _workProgress > 0.22f)
                            {
                                SlottedItem.CutLengthRatio = 0.80f;
                                SlottedItem.RefreshVisuals();
                                PencilRoomAudio.Instance?.PlayGraphiteSnap();
                                gm.NotifyToast("Đã cắt Graphite chuẩn 80%! Bấm [E] lấy lắp vào gỗ ở Trạm 1.", new Color(0.32f, 0.92f, 0.62f));
                                _workProgress = 0f;
                                return;
                            }
                        }
                        SlottedItem.CutLengthRatio = cutRatio;
                        SlottedItem.RefreshVisuals();
                    }
                    break;

                case StationKind.GlueAndPress:
                    if (SlottedItem.Stage == PencilStage.LeadFitted)
                    {
                        if (gm.Profile.GlueStock <= 0)
                        {
                            gm.NotifyToast("Hết keo! Mua thêm Keo trong [Tab]!", new Color(0.95f, 0.35f, 0.25f));
                            return;
                        }
                        _workProgress += (0.72f + Mathf.Clamp(strokeMag / 16f, 0f, 0.6f)) * dt;
                        if (_workProgress >= 1f)
                        {
                            _workProgress = 0f;
                            gm.Profile.GlueStock--;
                            SlottedItem.Stage = PencilStage.Glued;
                            SlottedItem.RefreshVisuals();
                            PencilRoomAudio.Instance?.PlayWoodBump(0.4f);
                            gm.NotifyToast("Đã bôi keo! Lấy Nửa Gỗ Cedar úp lên [E]!", new Color(0.35f, 0.92f, 0.60f));
                        }
                    }
                    else if (justPressed)
                    {
                        gm.NotifyToast(SlottedItem.Stage == PencilStage.Glued
                            ? "Đã bôi keo rồi! Lấy Nửa Gỗ Nắp Trên [E] đặt đè lên."
                            : "Phôi đã ghép xong! Bấm [E] nhấc sang Trạm 4 (Cắt & Mài).", new Color(0.95f, 0.78f, 0.30f));
                    }
                    break;

                case StationKind.TrimAndSand:
                    if (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed)
                    {
                        float sandSpeed = 0.65f + Mathf.Clamp(strokeMag / 12f, 0.1f, 1.3f);
                        _workProgress += sandSpeed * dt;
                        PencilRoomAudio.Instance?.PlaySandRasp();
                        if (DustParticles != null) DustParticles.Emit(3);

                        if (_workProgress >= 0.45f && SlottedItem.Stage == PencilStage.Assembled)
                        {
                            SlottedItem.Stage = PencilStage.Trimmed;
                            SlottedItem.RefreshVisuals();
                        }
                        if (_workProgress >= 1f)
                        {
                            _workProgress = 0f;
                            SlottedItem.Stage = PencilStage.Sanded;
                            SlottedItem.Quality.SurfaceSmoothness = 14;
                            SlottedItem.RefreshVisuals();
                            PencilRoomAudio.Instance?.PlayPressClank();
                            gm.NotifyToast("Đã cắt chuẩn & mài nhẵn thân bút! Bấm [E] mang qua Trạm 5 (Sơn).", new Color(0.32f, 0.92f, 0.58f));
                        }
                    }
                    else if (justPressed)
                    {
                        gm.NotifyToast("Đã mài nhẵn xong! Bấm [E] lấy mang sang Trạm 5 (Sơn & Gắn Tẩy).", new Color(0.95f, 0.78f, 0.30f));
                    }
                    break;

                case StationKind.PaintAndFerrule:
                    if (SlottedItem.Stage == PencilStage.Sanded || SlottedItem.Stage == PencilStage.Painted)
                    {
                        if (gm.Profile.PaintStock <= 0)
                        {
                            gm.NotifyToast("Cạn sơn! Mua thêm Sơn trong [Tab]!", new Color(0.95f, 0.35f, 0.25f));
                            return;
                        }
                        _workProgress += 0.75f * dt;
                        if (_workProgress >= 0.85f && SlottedItem.Stage == PencilStage.Sanded)
                        {
                            gm.Profile.PaintStock--;
                            bool triggerDay2Red = gm.Profile.Day == 2 && !gm.Profile.Day2AnomalyTriggered && _selectedPaint == PencilColor.Yellow && gm.Profile.DeliveredToday >= 1;
                            if (triggerDay2Red)
                            {
                                gm.Profile.Day2AnomalyTriggered = true;
                                gm.Profile.KeptRedPencil_Day2 = true;
                                SlottedItem.Color = PencilColor.Red;
                                SlottedItem.IsAnomalyRed = true;
                                SlottedItem.MemoryWhisper = "Thoáng tiếng cửa đóng & giọng nữ: \"Đừng đi.\"";
                                SlottedItem.Stage = PencilStage.Painted;
                                SlottedItem.Quality.PaintCoverage = 15;
                                SlottedItem.RefreshVisuals();
                                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
                                gm.BroadcastForeman("Công nhân #04. Sản phẩm đó đột ngột biến Đỏ — KHÔNG ĐẠT. Bỏ ngay vào Thùng Phế Liệu. Đừng hỏi tại sao.", 8.5f);
                                gm.NotifyToast("[Giọng nữ thoảng qua]: \"Đừng đi.\"", new Color(0.96f, 0.35f, 0.35f));
                            }
                            else
                            {
                                SlottedItem.Color = _selectedPaint;
                                SlottedItem.Stage = PencilStage.Painted;
                                SlottedItem.Quality.PaintCoverage = 15;
                                SlottedItem.Quality.PaintSmudged = false;
                                SlottedItem.RefreshVisuals();
                                PencilRoomAudio.Instance?.PlayWoodBump(0.4f);
                                gm.NotifyToast($"Đã sơn {PencilItem.GetColorName(_selectedPaint)} đều! Lấy Tẩy & Ferrule gắn lên [E].", new Color(0.98f, 0.82f, 0.28f));
                                if (gm.Profile.Day >= 3 || _selectedPaint == PencilColor.Red)
                                    gm.TriggerMemoryReaction(_selectedPaint, false);
                            }
                        }
                        else if (_workProgress > 1.45f && !SlottedItem.Quality.PaintSmudged)
                        {
                            SlottedItem.Quality.PaintSmudged = true;
                            SlottedItem.Quality.PaintCoverage = 7;
                            SlottedItem.RefreshVisuals();
                            gm.NotifyToast("SƠN LEM! Giữ quá tay làm nhòe lớp sơn (-8 điểm)!", new Color(0.95f, 0.35f, 0.25f));
                        }
                    }
                    else if (justPressed)
                    {
                        gm.NotifyToast("Cây bút đã hoàn thiện! Bấm [E] lấy đặt lên Khay Kiểm Tra (Trạm 6).", new Color(0.32f, 0.92f, 0.58f));
                    }
                    break;
            }
        }

        public void OnInteractKeyF(PlayerController player, PencilRoomGameManager gm)
        {
            switch (Kind)
            {
                case StationKind.SupplyGraphite:
                    _selectedGrade = (GraphiteGrade)(((int)_selectedGrade + 1) % 3);
                    gm.NotifyToast($"Đổi hộp Graphite sang độ cứng: {_selectedGrade}", new Color(0.45f, 0.88f, 0.98f));
                    break;
                case StationKind.PaintAndFerrule:
                    _selectedPaint = _selectedPaint switch
                    {
                        PencilColor.Yellow => PencilColor.Red,
                        PencilColor.Red => PencilColor.Black,
                        PencilColor.Black => PencilColor.Teal,
                        _ => PencilColor.Yellow
                    };
                    gm.NotifyToast($"Đổi lọ sơn sang: {PencilItem.GetColorName(_selectedPaint)}", new Color(0.98f, 0.82f, 0.28f));
                    break;
                case StationKind.DeliveryHatch:
                    gm.SubmitDeliveryCrate(TrayItems);
                    break;
                case StationKind.GrooveMachine:
                    if (!gm.Profile.HasGrooveMachine) gm.NotifyToast("Chưa mua Máy Cắt Rãnh ($800 trong [Tab]).", new Color(0.95f, 0.72f, 0.25f));
                    else if (gm.Profile.Day == 5 && gm.Profile.Day5Processing3Paused && !gm.Profile.InterruptedMachine_Day5)
                    {
                        gm.Profile.InterruptedMachine_Day5 = true;
                        gm.Profile.Day5Processing3Paused = false;
                        gm.Profile.BasementHatchOpen = true;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.BroadcastForeman("Công nhân #04. Ông vừa làm gián đoạn quy trình #03. Ông có biết mình vừa làm chậm điều gì không? Đó là lý do ông vẫn an toàn.", 9.5f);
                        gm.NotifyToast("Đã ngắt quy trình #03! Nghe thấy chốt Hầm Tầng Dưới bật mở...", new Color(0.95f, 0.55f, 0.30f));
                    }
                    else
                    {
                        gm.Profile.GrooveMachineJammed = false;
                        gm.Profile.MachineDustLevel = 0;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã dọn mạt gỗ & thông kẹt Máy Cắt Rãnh!", new Color(0.32f, 0.92f, 0.55f));
                    }
                    break;
                case StationKind.ViseAndGroove:
                case StationKind.InspectionTray:
                    if (gm.Profile.Day >= 7 && gm.Profile.ListenedToOwnRecording_Day6 && SlottedItem != null && SlottedItem.IsFromBox7)
                        gm.TriggerEndingB_CarveOwnName();
                    break;
                case StationKind.RedTapeDrawer:
                    gm.PlayOwnRecordingTapeDay6();
                    break;
                case StationKind.GraphiteMachine:
                    if (!gm.Profile.HasGraphiteMachine) gm.NotifyToast("Chưa mua Máy Cắt Graphite ($650 trong [Tab]).", new Color(0.95f, 0.72f, 0.25f));
                    else
                    {
                        gm.Profile.GraphiteMachineJammed = false;
                        gm.Profile.MachineDustLevel = 0;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã vệ sinh Máy Cắt Graphite!", new Color(0.32f, 0.92f, 0.55f));
                    }
                    break;
                case StationKind.WallBreaker:
                    gm.ToggleMasterPowerBreaker();
                    break;
                case StationKind.SleepBunk:
                    gm.SleepAndAdvanceDay();
                    break;
                case StationKind.LockedCorridorDoor:
                    gm.TryOpenLockedCorridor();
                    break;
                case StationKind.BasementHatch:
                    gm.TryEnterBasementEnding();
                    break;
                case StationKind.LoreClueProp:
                    gm.InteractLoreClue(LoreIndex);
                    break;
            }
        }

        public string GetPromptText(PlayerController player, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.SupplyWood => "[E] Lấy Thanh Gỗ Cedar thô",
                StationKind.SupplyGraphite => $"[E] Lấy Thanh Graphite ({_selectedGrade})  |  [F] Đổi HB/2B/4B",
                StationKind.SupplyTopHalf => "[E] Lấy Nửa Gỗ Nắp Trên",
                StationKind.SupplyFerrule => "[E] Lấy Bộ Vòng Kim Loại & Tẩy",
                StationKind.SealedBox7 => gm.Profile.Day >= 7
                    ? "[E] Mở HỘP #07 lấy lõi Graphite Đen 4B đặc biệt"
                    : "Hộp Graphite #07 (Niêm phong băng đen: 'Đã xử lý. Đừng mở.')",
                StationKind.RedTapeDrawer => gm.Profile.Day >= 6
                    ? "[E / F] Mở Ngăn Kéo Tem Đỏ — Nghe Băng Ghi Âm #04"
                    : "Ngăn Kéo Tem Đỏ (Đang khóa)",
                StationKind.ViseAndGroove => SlottedItem == null
                    ? (player.HeldItem != null ? "[E] Kẹp gỗ vào Ê-tô" : "Bàn Kẹp & Dao Cắt Rãnh (Cầm thanh gỗ tới [E])")
                    : (SlottedItem.Stage == PencilStage.RawBlock
                        ? $"[Giữ Chuột Trái + Kéo Chuột] Cắt rãnh dọc ({Mathf.RoundToInt(_workProgress * 100)}%)  |  [E] Nhấc ra"
                        : "[E] Nhấc phôi gỗ ra khỏi Kẹp"),
                StationKind.GraphiteCutter => SlottedItem == null
                    ? "Bàn Cắt Graphite ([E] đặt thanh chì vào)"
                    : $"[Giữ Chuột Trái] Đo & cắt lõi Graphite (Hiện: {Mathf.RoundToInt(SlottedItem.CutLengthRatio * 100)}%)  |  [E] Lấy ra",
                StationKind.GlueAndPress => SlottedItem == null
                    ? $"Trạm Bôi Keo & Ép (Keo còn: {gm.Profile.GlueStock})"
                    : SlottedItem.Stage switch
                    {
                        PencilStage.LeadFitted => $"[Giữ Chuột Trái] Bôi keo dọc rãnh ({Mathf.RoundToInt(_workProgress * 100)}%)",
                        PencilStage.Glued => "Đã bôi keo  |  Cầm [NẮP GỖ] hoặc [GỖ CEDAR] bấm [E] úp lên",
                        PencilStage.Assembled => "ĐÃ ÉP NẮP XONG!  |  Tay không bấm [E] nhấc qua Trạm 4 (Cắt & Mài)",
                        _ => "[E] Nhấc phôi ra"
                    },
                StationKind.TrimAndSand => SlottedItem == null
                    ? "Trạm Cắt Chuẩn & Mài Thân"
                    : (SlottedItem.Stage < PencilStage.Sanded
                        ? $"[Giữ Chuột Trái + Chà Chuột] Cắt & Mài nhẵn ({Mathf.RoundToInt(_workProgress * 100)}%)"
                        : "[E] Thân bút đã nhẵn — Lấy ra mang đi Sơn"),
                StationKind.PaintAndFerrule => SlottedItem == null
                    ? $"Trạm Sơn [{PencilItem.GetColorName(_selectedPaint)}] (Còn {gm.Profile.PaintStock} lần)  |  [F] Đổi màu"
                    : (SlottedItem.Stage == PencilStage.Sanded
                        ? $"[Giữ Chuột Trái] Lăn sơn [{PencilItem.GetColorName(_selectedPaint)}] ({Mathf.RoundToInt(_workProgress * 100)}%)  |  [F] Đổi màu"
                        : "[E] Gắn thêm Bộ Tẩy [Ferrule] hoặc lấy bút ra"),
                StationKind.InspectionTray => SlottedItem == null
                    ? "Khay Kiểm Tra Chất Lượng ([E] đặt bút lên soi)"
                    : (gm.Profile.Day >= 7 && gm.Profile.ListenedToOwnRecording_Day6 && SlottedItem.IsFromBox7
                        ? $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100  |  [F] KHẮC TÊN MÌNH LÊN BÚT (NHỚ LẠI)"
                        : $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100 (Hạng {SlottedItem.Quality.Grade}) — {SlottedItem.Quality.BuildDefectSummary()}"),
                StationKind.DeliveryHatch => $"Cửa Giao Hàng (Trên khay: {TrayItems.Count} bút)  |  [E] Đặt/Lấy  |  [F] KÉO CẦN GỬI ĐƠN",
                StationKind.ScrapBin => "[E] Vứt phôi hỏng vào Thùng Phế Liệu",
                StationKind.GrooveMachine => !gm.Profile.HasGrooveMachine
                    ? "Vị trí Máy Cắt Rãnh (Mở trong [Tab] giá 800 Cr)"
                    : (gm.Profile.Day5Processing3Paused ? "[F] MÁY DỪNG: ĐANG XỬ LÝ #03 (62%) — Bấm [F] ngắt quy trình!"
                        : (gm.Profile.GrooveMachineJammed ? "[F] MÁY KẸT! Dọn mạt gỗ ngay!" : $"Máy Cắt Rãnh [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp gỗ thô  |  [F] Dọn bụi")),
                StationKind.GraphiteMachine => !gm.Profile.HasGraphiteMachine
                    ? "Vị trí Máy Cắt Graphite (Mở trong [Tab] giá 650 Cr)"
                    : (gm.Profile.GraphiteMachineJammed ? "[F] MÁY KẸT! Sửa ngay!" : $"Máy Cắt Graphite [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp thanh chì  |  [F] Dọn bụi"),
                StationKind.SleepBunk => $"Giường Công Nhân  |  [F] Ngủ & Sang Ngày Mới (Ngày {gm.Profile.Day} -> {Mathf.Min(7, gm.Profile.Day + 1)})",
                StationKind.WallBreaker => $"Cầu Dao Tổng Phòng Máy ({(gm.Profile.PowerBreakerOn ? "ĐANG BẬT" : "ĐÃ NGẮT")})  |  [F] Gạt cầu dao",
                StationKind.LockedCorridorDoor => gm.Profile.LockedCorridorOpen
                    ? "Hành lang Kho Lưu Trữ (Đã mở)"
                    : (gm.Profile.Day >= 6 ? "[F] Đẩy cửa Hành Lang Lưu Trữ (Vừa mở khóa!)" : "Cửa Hành Lang Bị Khóa Từ Bên Trong..."),
                StationKind.BasementHatch => gm.Profile.BasementHatchOpen
                    ? "[F] Cửa Hầm Tầng Dưới — Bấm để xuống Tầng Điều Khiển (Ending B / C)"
                    : "Nắp Hầm Tầng Dưới (Bị hàn kín — Chưa tìm thấy chìa/mã)",
                StationKind.LoreClueProp => "[E / F] Kiểm tra hiện vật & Manh mối",
                _ => ""
            };
        }
    }
}

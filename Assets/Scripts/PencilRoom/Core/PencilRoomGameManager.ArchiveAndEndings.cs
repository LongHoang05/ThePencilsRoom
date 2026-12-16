using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom
{
    public partial class PencilRoomGameManager : MonoBehaviour
    {
        private void StepBasementClimax()
        {
            if (!IsInBasementClimax) return;

            // Overhead Professor banging on locked hatch stops dead silent once #07 pencil snaps!
            if (!HasSnappedPencil07)
            {
                _basementBangTimer -= Time.deltaTime;
                if (_basementBangTimer <= 0f)
                {
                    _basementBangTimer = Random.Range(2.8f, 4.4f);
                    PencilRoomAudio.Instance?.PlayCreepyKnock();
                    Player?.AddCameraImpulse(0.008f);
                }

                // Hold LMB for 2.0s anywhere in the Basement to snap #07 pencil in half!
                var mouse = Mouse.current;
                bool holdSnap = mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked;
                if (holdSnap)
                {
                    Pencil07SnapProgress = Mathf.Clamp01(Pencil07SnapProgress + Time.deltaTime * 0.52f);
                    Player?.AddCameraImpulse(0.004f + Pencil07SnapProgress * 0.009f);
                    if (Pencil07SnapProgress >= 1f)
                        CompleteSnapPencil07();
                }
                else if (Pencil07SnapProgress > 0f)
                {
                    Pencil07SnapProgress = Mathf.MoveTowards(Pencil07SnapProgress, 0f, Time.deltaTime * 0.75f);
                }
            }
        }

        private void CompleteSnapPencil07()
        {
            HasSnappedPencil07 = true;
            Pencil07SnapProgress = 1f;
            Profile.MemoryLevel = 100;

            // Destroy held #07 pencil if player is holding it
            if (Player != null && Player.HeldItem != null)
            {
                var held = Player.HeldItem;
                Player.ReleaseHeldReference();
                Destroy(held.gameObject);
            }

            if (BasementBulbLight != null)
            {
                BasementBulbLight.color = new Color(1.0f, 0.88f, 0.64f); // Warm afternoon sunlight recall
                BasementBulbLight.intensity = 6.2f;
            }

            PencilRoomAudio.Instance?.PlayPressClank();
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Teal, false);
            Player?.AddCameraImpulse(0.015f);
            TriggerImpactStamp("RẮC!! CÂY BÚT #07 ĐÃ GÃY ĐÔI!", new Color(0.98f, 0.84f, 0.36f), true);

            void ShowSnapPopup()
            {
                ActivePopupTitle = "100% KÝ ỨC TRỞ VỀ";
                ActivePopupBody =
                    "Cây bút #07 gãy đôi trong lòng bàn tay bạn. Tiếng đập cửa điên cuồng của Giáo sư phía trên nắp hầm lập tức IM BẶT.\n\n" +
                    "Khuôn mặt, nụ cười dưới nắng chiều, giọng nói của cô ấy — cùng toàn bộ nỗi ân hận đau đớn của vụ tai nạn — ùa về nguyên vẹn trong tâm trí bạn.\n\n" +
                    "Bạn không còn muốn quên nữa.\n" +
                    "► Hãy tiến lại MỞ KHÓA XÍCH [E/F] cho cậu thiếu niên đang run rẩy, rồi mở Cửa Thoát Hiểm bên phải!";

                ScreenState = RoomScreenState.LorePopup;
                Player?.SetCursorLocked(false);
                PencilRoomSave.Save(Profile);
                Hud?.RefreshAll();
            }

            var cm = CutsceneTransitionManager.Instance;
            if (cm != null && cm.HasCutsceneFile("Flashback_Snap07"))
                cm.PlayCutscene("Flashback_Snap07", null, ShowSnapPopup, 0.55f);
            else
                ShowSnapPopup();
        }

        public void InspectBasementBadge06()
        {
            ActivePopupTitle = "THẺ CÔNG NHÂN #06 (NỨT VỠ)";
            ActivePopupBody =
                "Chiếc thẻ nhựa bị giẫm nứt đôi nằm lẫn trong lớp bụi than chì dưới sàn tầng hầm:\n\n" +
                "• MÃ SỐ: CÔNG NHÂN #06 — NGẠC NHIÊN\n" +
                "• Mặt sau có vài chữ cào vội bằng móng tay: \"Nó chỉ là một đứa trẻ bị nhốt. Đừng giao cây cuối.\"\n\n" +
                "Người công nhân trước bạn đã từng xuống tới đây — hoặc bị kéo xuống đây — ngay trước khi bị thủ tiêu.";
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
            Hud?.RefreshAll();
        }

        public void InteractBasementSon()
        {
            if (!HasSnappedPencil07)
            {
                BroadcastForeman("(Cậu thiếu niên co rúm lại, ôm chặt lấy đầu): \"Đừng đưa thêm bút chì nữa... ồn quá... tôi không muốn nghe cảm xúc của người lạ nữa!\"", 7.0f);
                NotifyToast("Giữ [CHUỘT TRÁI 2 GIÂY] để tự tay BẺ GÃY ĐÔI cây bút #07 trước khi mở xích cho cậu bé!", new Color(0.98f, 0.80f, 0.30f));
                return;
            }
            if (HasUnlockedSonChains)
            {
                NotifyToast("Bạn đã mở khóa xích cho cậu thiếu niên! Hãy mở Cửa Thoát Hiểm bên phải [E/F].", new Color(0.42f, 0.94f, 0.65f));
                return;
            }

            HasUnlockedSonChains = true;
            if (BasementSonChains != null) BasementSonChains.SetActive(false);
            if (BasementExitLight != null)
            {
                BasementExitLight.color = new Color(0.28f, 0.96f, 0.52f);
                BasementExitLight.intensity = 4.2f;
            }
            PencilRoomAudio.Instance?.PlayPressClank();
            PencilRoomAudio.Instance?.PlayInspectBell(true);
            TriggerImpactStamp("ĐÃ MỞ KHÓA XÍCH!", new Color(0.32f, 0.94f, 0.58f), true);
            NotifyToast("Dây xích sắt rơi xuống sàn. Cậu thiếu niên run rẩy đứng dậy — Cửa Thoát Hiểm bên phải đã bật đèn XANH!", new Color(0.38f, 0.95f, 0.62f));
        }

        public void TryUseBasementExitDoor()
        {
            if (!HasSnappedPencil07)
            {
                NotifyToast("Giữ [CHUỘT TRÁI 2 GIÂY] bẻ gãy đôi cây bút #07 trước khi rời khỏi tầng hầm!", new Color(0.98f, 0.68f, 0.28f));
                return;
            }
            if (!HasUnlockedSonChains)
            {
                NotifyToast("Hãy tiến lại mở khóa xích sắt cho cậu thiếu niên trước khi mở Cửa Thoát Hiểm!", new Color(0.98f, 0.68f, 0.28f));
                return;
            }

            IsInBasementClimax = false;
            ChooseEndingB_Remember();
        }

        public void ToggleMasterPowerBreaker()
        {
            if (Profile.Day >= 7)
            {
                if (!Profile.HasBreakerKey)
                {
                    PencilRoomAudio.Instance?.PlayJamBuzzer();
                    NotifyToast("Hộp Cầu Dao Tổng đang khóa chặt! Bạn cần lấy Chìa Khóa Cầu Dao trong Kho Lưu Trữ (tường Bắc).", new Color(0.98f, 0.36f, 0.28f));
                    return;
                }
                if (!Profile.PowerBreakerOn && IsDay7ChaseActive)
                {
                    NotifyToast("Cầu Dao Tổng đã ngắt! Chạy tới Hầm Tầng Dưới [Hatch] ngay!", new Color(0.98f, 0.42f, 0.28f));
                    return;
                }

                Profile.PowerBreakerOn = false;
                Profile.BasementHatchOpen = true;
                IsDay7ChaseActive = true;
                ResetChaseObstacles();
                _flickerTimer = 0f;
                SyncRoomEnvironment();
                StepLightingAtmosphere();
                PencilRoomAudio.Instance?.PlayPressClank();
                PencilRoomAudio.Instance?.PlayJamBuzzer();
                Player?.AddCameraImpulse(0.015f);
                ProfessorStealth?.StartDay7Chase();
                BroadcastForeman("CÔNG NHÂN #07! DỪNG LẠI NGAY! Đừng hòng chạm vào nắp hầm!", 8.0f);
                NotifyToast("MẤT ĐIỆN TOÀN XƯỞNG! Đèn khẩn cấp bật đỏ — Nắp Hầm Tầng Dưới đã mở khóa! CHẠY NGAY!", new Color(0.98f, 0.28f, 0.24f));
                PencilRoomSave.Save(Profile);
                return;
            }

            Profile.PowerBreakerOn = !Profile.PowerBreakerOn;
            _flickerTimer = 0f;
            StepLightingAtmosphere();
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast(Profile.PowerBreakerOn ? "Đã BẬT cầu dao điện phòng máy." : "Đã NGẮT cầu dao tổng! Đèn khẩn cấp bật sáng đỏ.", new Color(0.95f, 0.78f, 0.25f));
            PencilRoomSave.Save(Profile);
        }

        private void ResetChaseObstacles()
        {
            IsChaseGlueSpilled = false;
            IsChaseGraphiteThrown = false;
            _graphiteCloudTimer = 0f;
            if (ChaseGlueBarrelProp != null) ChaseGlueBarrelProp.transform.localRotation = Quaternion.identity;
            if (ChaseGluePuddleVisual != null) ChaseGluePuddleVisual.SetActive(false);
            if (ChaseGraphiteSackProp != null) ChaseGraphiteSackProp.SetActive(true);
            if (ChaseGraphiteCloudVisual != null) ChaseGraphiteCloudVisual.SetActive(false);
        }

        public void TriggerChaseGlueSpill(GameObject stationGo)
        {
            if (!IsDay7ChaseActive)
            {
                NotifyToast("Thùng keo công nghiệp đặt dọc lối đi — có thể đá đổ để cản bước truy đuổi!", new Color(0.88f, 0.84f, 0.72f));
                return;
            }
            if (IsChaseGlueSpilled) return;
            IsChaseGlueSpilled = true;
            if (ChaseGlueBarrelProp != null) ChaseGlueBarrelProp.transform.localRotation = Quaternion.Euler(0f, 0f, 82f);
            if (ChaseGluePuddleVisual != null) ChaseGluePuddleVisual.SetActive(true);
            PencilRoomAudio.Instance?.PlayWoodBump(0.85f);
            Player?.AddCameraImpulse(0.010f);
            NotifyToast("ĐÃ ĐÁ ĐỔ THÙNG KEO! Dẫn Giáo sư bước qua vũng keo để làm chậm lão!", new Color(0.98f, 0.82f, 0.28f));
        }

        public void TriggerChaseGraphiteThrow(GameObject stationGo)
        {
            if (!IsDay7ChaseActive)
            {
                NotifyToast("Bao bột than chì mịn — có thể hất tung làm mù tầm nhìn khi bị rượt đuổi!", new Color(0.82f, 0.86f, 0.90f));
                return;
            }
            if (IsChaseGraphiteThrown) return;
            IsChaseGraphiteThrown = true;
            if (ChaseGraphiteSackProp != null) ChaseGraphiteSackProp.SetActive(false);
            if (ChaseGraphiteCloudVisual != null) ChaseGraphiteCloudVisual.SetActive(true);
            _graphiteCloudTimer = 4.8f;
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            Player?.AddCameraImpulse(0.012f);

            Vector3 cloudPos = stationGo != null ? stationGo.transform.position : new Vector3(1.45f, 0f, 1.35f);
            bool hit = ProfessorStealth != null && ProfessorStealth.TryApplyGraphiteBlind(cloudPos, 5.5f, 4.5f);
            if (!hit)
                NotifyToast("Đã hất tung đám mây bụi than chì! (Giáo sư đang đứng hơi xa đám bụi)", new Color(0.78f, 0.82f, 0.88f));
        }

        public void OnCaughtByProfessorInDay7Chase()
        {
            ResetChaseObstacles();
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(new Vector3(-6.2f, 0.9f, 0.05f), 90f, 4f);
            Player?.AddCameraImpulse(0.015f);
            PencilRoomAudio.Instance?.PlayJamBuzzer();
            BroadcastForeman("Đừng hòng chạy thoát, #07! Đưa cây bút đó cho tôi!", 6.0f);
            NotifyToast("BỊ GIÁO SƯ CHẶN LẠI! Thử chạy lại từ Cầu Dao Tổng — dùng Thùng Keo & Bao Bột Chì cản lão!", new Color(0.98f, 0.34f, 0.26f));
        }

        public void TryOpenLockedCorridor()
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Cửa Kho Lưu Trữ bị khóa chặt từ phía bên trong... Có tiếng bước chân rất khẽ.", new Color(0.95f, 0.45f, 0.35f));
                return;
            }
            Profile.LockedCorridorOpen = !Profile.LockedCorridorOpen;
            SyncRoomEnvironment();
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast(Profile.LockedCorridorOpen
                ? "Cánh cửa Kho Lưu Trữ bật mở — trên ổ khóa có vết cạy mới từ #06! Giữ [Ctrl] đi khẽ."
                : "Bạn khép nhẹ cửa Kho Lưu Trữ.", new Color(0.45f, 0.90f, 0.98f));
            if (Profile.LockedCorridorOpen && Profile.Day == 6)
                ProfessorStealth?.RegisterNoise(new Vector3(3.8f, 0f, 5.2f), 0.35f, "Bản lề cửa rít nhẹ");
            PencilRoomSave.Save(Profile);
        }

        public void ForceArchiveDoorAjarForProfessor()
        {
            Profile.LockedCorridorOpen = true;
            if (CorridorDoorLeaf != null)
                CorridorDoorLeaf.transform.localRotation = Quaternion.Euler(0f, -92f, 0f);
            PencilRoomAudio.Instance?.PlayPressClank();
        }

        public void MarkEnteredArchiveDay6()
        {
            if (Profile.EnteredArchiveDay6) return;
            Profile.EnteredArchiveDay6 = true;
            Profile.MemoryLevel = Mathf.Min(100, Profile.MemoryLevel + 10);
            NotifyToast("Bạn đã lẻn vào Kho Lưu Trữ! Tìm Chìa Cầu Dao, Nhật ký & Hồ sơ #06 — nhớ nấp [F/Ctrl] nếu gây tiếng động!", new Color(0.45f, 0.90f, 0.98f));
            PencilRoomSave.Save(Profile);
        }

        public void CollectArchiveBreakerKey(GameObject propGo)
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Kho Lưu Trữ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            if (Profile.HasBreakerKey)
            {
                NotifyToast("Bạn đã giữ Chìa Khóa Hộp Cầu Dao trong túi (dùng cho Ngày 7).", new Color(0.45f, 0.90f, 0.65f));
                return;
            }
            Profile.HasBreakerKey = true;
            Profile.EnteredArchiveDay6 = true;
            if (propGo != null) propGo.SetActive(false);
            PencilRoomAudio.Instance?.PlayInspectBell(true);
            NotifyToast("ĐÃ NHẶT: Chìa Khóa Hộp Cầu Dao (Mở Cầu Dao Tổng vào Ngày 7)! Cẩn thận tiếng động!", new Color(0.98f, 0.84f, 0.32f));
            ProfessorStealth?.RegisterNoise(Player != null ? Player.transform.position : new Vector3(5.68f, 0f, 8.80f), 0.80f, "Chìa khóa va chạm bàn sắt");
            PencilRoomSave.Save(Profile);
        }

        public void InteractArchiveDiary(Vector3 drawerPos)
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Ngăn kéo tem đỏ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            bool firstTime = !Profile.HasDiary;
            Profile.HasDiary = true;
            Profile.EnteredArchiveDay6 = true;
            Profile.ListenedToOwnRecording_Day6 = true;
            Profile.CollectedCluesMask |= (1 << 5);

            ActivePopupTitle = "NHẬT KÝ CỦA GIÁO SƯ (BẰNG CHỨNG)";
            ActivePopupBody =
                "\"Con trai tôi sinh ra là một cái vỏ rỗng nguy hiểm — nó tự tay sát hại mẹ mình mà không hề biến sắc. Tôi không thể giao nó cho cảnh sát. Tôi buộc phải xích nó dưới tầng hầm để bảo vệ cả hai.\n\n" +
                "Nó chỉ suốt ngày vẽ nguệch ngoạc lên tường. Khi tôi đưa những cây bút chiết xuất cảm xúc xuống (#01 Vui đến #06 Ngạc nhiên), nét vẽ của nó bắt đầu run rẩy — nhưng nó vẫn chưa hiểu việc giết mẹ là sai.\n\n" +
                "Công nhân #07 là một họa sĩ ngập tràn ân hận sau vụ tai nạn. Sự Ân Hận nguyên chất từ cây bút #07 sẽ là mảnh ghép cuối cùng.\"";

            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            if (firstTime && Profile.Day == 6)
            {
                _pendingArchiveNoiseLoudness = 0.86f;
                _pendingArchiveNoiseReason = "Ngăn kéo sắt rít mạnh";
            }
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void CollectArchiveFile06(GameObject propGo)
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Kho Lưu Trữ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            bool firstTime = !Profile.HasFile06;
            Profile.HasFile06 = true;
            Profile.EnteredArchiveDay6 = true;
            Profile.CollectedCluesMask |= (1 << 5);
            if (propGo != null) propGo.SetActive(false);

            ActivePopupTitle = "HỒ SƠ #06 — NGẠC NHIÊN (BẰNG CHỨNG)";
            ActivePopupBody =
                "MÃ CÔNG NHÂN: #06  |  CẢM XÚC CHIẾT XUẤT: NGẠC NHIÊN\n" +
                "TRẠNG THÁI (ĐÓNG DẤU MỰC ĐỎ GẠCH CHÉO):\n" +
                "\"PHÁT HIỆN SỰ THẬT — ĐÃ XỬ LÝ.\"\n\n" +
                "Ghi chú tay của Giáo sư:\n" +
                "\"#06 chưa giao cây bút cuối nên giữ nguyên tỉnh táo, nghe thấy tiếng xích dưới sàn và cạy dở khóa Kho Lưu Trữ. Đã xử lý tại xưởng và tự niêm phong hộp #06. Cần dọn gấp thùng phế liệu trước khi đón #07.\"";

            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
            if (firstTime && Profile.Day == 6)
            {
                _pendingArchiveNoiseLoudness = 0.82f;
                _pendingArchiveNoiseReason = "Tập hồ sơ va mạnh xuống bàn";
            }
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void InspectArchiveEmotionShelf()
        {
            Profile.EnteredArchiveDay6 = true;
            ActivePopupTitle = "KỆ LƯU TRỮ CẢM XÚC (#01 — #07)";
            ActivePopupBody =
                "Sáu chiếc hộp kim loại đã niêm phong kín, xếp thẳng hàng trên kệ:\n" +
                "• #01 — VUI (Đã niêm phong)\n" +
                "• #02 — BUỒN (Đã niêm phong)\n" +
                "• #03 — GIẬN DỮ (Đã niêm phong)\n" +
                "• #04 — SỢ HÃI (Đã niêm phong)\n" +
                "• #05 — GHÊ TỞM (Đã niêm phong)\n" +
                "• #06 — NGẠC NHIÊN (Băng niêm phong dán lệch, vội vàng)\n\n" +
                "Ở ô cuối cùng bên phải là một khoảng trống có đèn đỏ nhấp nháy:\n" +
                "► #07 — ÂN HẬN (ĐANG XỬ LÝ)";

            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayIntercomStatic();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void ToggleArchiveHideSpot(Vector3 spotPos)
        {
            if (Player == null) return;
            if (!IsPlayerHidingInArchive)
            {
                _preHidePlayerPos = Player.transform.position;
                IsPlayerHidingInArchive = true;
                Vector3 hidePos = new Vector3(spotPos.x, 0.9f, spotPos.z);
                float lookYaw = spotPos.x < 3.8f ? 65f : -135f;
                Player.InitializeSpawn(hidePos, lookYaw, 6f);
                NotifyToast("Đã nấp sau tủ! Giữ im lặng chờ Giáo sư rời khỏi Kho Lưu Trữ ([F / Ctrl] để đứng dậy).", new Color(0.55f, 0.86f, 0.72f));
            }
            else
            {
                ExitArchiveHideSpot();
            }
        }

        public void ExitArchiveHideSpot()
        {
            if (!IsPlayerHidingInArchive) return;
            IsPlayerHidingInArchive = false;
            if (Player != null && _preHidePlayerPos.sqrMagnitude > 0.1f)
                Player.InitializeSpawn(_preHidePlayerPos, Player.transform.eulerAngles.y, 4f);
            NotifyToast("Đã bước ra khỏi chỗ nấp.", new Color(0.84f, 0.86f, 0.82f));
        }

        public void OnCaughtByProfessorInArchive()
        {
            IsPlayerHidingInArchive = false;
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(new Vector3(0.8f, 0.9f, -0.2f), 180f, 4f);
            Player?.AddCameraImpulse(0.015f);
            PencilRoomAudio.Instance?.PlayJamBuzzer();
            BroadcastForeman("Công nhân #07! Tôi đã cảnh báo tuyệt đối KHÔNG ĐƯỢC bén mảng vào Kho Lưu Trữ! Quay lại bàn làm việc hoàn thành đơn hàng ngay!", 9.5f);
            NotifyToast("BỊ GIÁO SƯ PHÁT HIỆN! Bạn bị đẩy về xưởng chính (vật phẩm đã nhặt vẫn được giữ nguyên).", new Color(0.98f, 0.34f, 0.28f));
        }

        public void TryEnterBasementEnding()
        {
            if (!Profile.BasementHatchOpen)
            {
                NotifyToast("Nắp hầm Tầng Dưới đang khóa chốt điện. Cần dùng Chìa Khóa gạt Cầu Dao Tổng (tường Tây) vào Ngày 7!", new Color(0.85f, 0.68f, 0.30f));
                return;
            }
            if (Profile.PowerBreakerOn)
            {
                NotifyToast("Cần NGẮT Cầu Dao Tổng ở tường Tây trước khi mở nắp Hầm Tầng Dưới!", new Color(0.95f, 0.42f, 0.30f));
                return;
            }

            // Require the player to have actually crafted the #07 pencil (holding it or present in workshop)
            bool hasCraftedPencil07 = Player != null && Player.HeldItem != null && Player.HeldItem.IsFromBox7 && Player.HeldItem.Stage >= PencilStage.Assembled;
            if (!hasCraftedPencil07)
            {
                foreach (var it in FindObjectsByType<PencilItem>())
                {
                    if (it != null && it.IsFromBox7 && it.Stage >= PencilStage.Assembled)
                    {
                        hasCraftedPencil07 = true;
                        break;
                    }
                }
            }
            if (!hasCraftedPencil07)
            {
                NotifyToast("Bạn chưa chế tác xong cây bút #07 từ Hộp Niêm Phong! Hãy hoàn thiện cây bút #07 trước khi xuống hầm.", new Color(0.98f, 0.55f, 0.28f));
                return;
            }

            // Jump into Basement & lock hatch from inside (Point of No Return!) -> enter playable 3D Basement Climax!
            IsDay7ChaseActive = false;
            BasementLockedFromInside = true;
            IsInBasementClimax = true;
            HasSnappedPencil07 = false;
            HasUnlockedSonChains = false;
            Pencil07SnapProgress = 0f;
            _basementBangTimer = 1.6f;
            ProfessorStealth?.StopDay7Chase();
            if (BasementHatchLid != null) BasementHatchLid.transform.localRotation = Quaternion.identity;
            if (BasementSonChains != null) BasementSonChains.SetActive(true);
            if (BasementExitLight != null) BasementExitLight.color = new Color(0.95f, 0.24f, 0.20f);

            Profile.EnteredControlRoom_Day7 = true;
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(new Vector3(3.8f, -4.60f, 1.35f), 0f, 4f);
            Player?.SetCursorLocked(true);
            PencilRoomAudio.Instance?.PlayPressClank();
            PencilRoomAudio.Instance?.PlayCreepyKnock();
            BroadcastForeman("(Tiếng Giáo sư đập rầm rầm trên nắp hầm): \"#07! MỞ RA! ĐỪNG BẺ CÂY BÚT ĐÓ!\"", 8.0f);
            NotifyToast("ĐÃ KHÓA CỨNG NẮP HẦM! Kiểm tra Tầng Hầm & GIỮ [CHUỘT TRÁI 2 GIÂY] để BẺ GÃY cây bút #07!", new Color(0.98f, 0.84f, 0.34f));
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void TriggerEndingB_CarveOwnName()
        {
            ChooseEndingB_Remember();
        }

        public void ChooseEndingB_Remember()
        {
            bool fullEvidence = Profile.HasDiary && Profile.HasFile06;
            string variantTag = fullEvidence
                ? "TRUE ENDING: ĐỐI DIỆN (BIẾN THỂ A — ĐỦ BẰNG CHỨNG)"
                : "TRUE ENDING: ĐỐI DIỆN (BIẾN THỂ B — THIẾU BẰNG CHỨNG)";
            string epilogue = fullEvidence
                ? "Khi bạn dẫn cảnh sát quay lại, tầng hầm đã trống không — cả Giáo sư lẫn cậu con trai đều đã biến mất, chỉ còn vài nét vẽ nguệch ngoạc và mùi bụi than chì.\n\n" +
                  "[BẰNG CHỨNG: NHẬT KÝ GIÁO SƯ ✓  |  HỒ SƠ #06 ✓]\n" +
                  "Cảnh sát chính thức phát lệnh truy nã hai cha con và xác nhận danh tính của Công nhân #06, trả tên anh ta về với gia đình."
                : "Khi bạn dẫn cảnh sát quay lại, tầng hầm đã trống không — cả Giáo sư lẫn cậu con trai đều đã biến mất, chỉ còn vài nét vẽ nguệch ngoạc và mùi bụi than chì.\n\n" +
                  $"[BẰNG CHỨNG: NHẬT KÝ GIÁO SƯ {(Profile.HasDiary ? "✓" : "✗")}  |  HỒ SƠ #06 {(Profile.HasFile06 ? "✓" : "✗")}]\n" +
                  "Vì thiếu bằng chứng xác thực, cảnh sát nghi ngờ lời khai của bạn và khép hồ sơ. #06 vẫn mãi là một cái tên mất tích.";

            TriggerEnding(
                variantTag,
                "Bạn tự tay bẻ gãy đôi cây bút #07 dưới tầng hầm. Giọng Giáo sư phía trên lập tức im bặt.\n" +
                "100% ký ức về khuôn mặt, giọng nói của cô ấy và nỗi ân hận trào ngược lại trọn vẹn. Bạn mở khóa xích cho cậu thiếu niên hoảng loạn, rồi mở cửa thoát hiểm chạy đi báo cảnh sát.\n\n" +
                epilogue + "\n\n" +
                "Vài tuần sau, đi ngang qua góc phố, bạn thấy tờ rơi dán trên cột điện: \"Xóa bỏ một đoạn ký ức — Miễn phí.\" Bạn lặng lẽ bước qua.\n" +
                "Dưới ánh nắng ấm áp, bàn tay bạn cầm một cây bút chì bình thường, đặt nét vẽ đầu tiên phác thảo chân dung người yêu."
            );
        }

        public void ChooseEndingC_TakeOver()
        {
            TriggerEnding(
                "KẾT THÚC C: TIẾP QUẢN HỆ THỐNG (QUẢN ĐỐC MỚI)",
                "Trên màn hình tầng hầm hiện: 'QUẢN ĐỐC: HỆ THỐNG ĐIỀU PHỐI KÝ ỨC — TRẠNG THÁI: CẦN NGƯỜI VẬN HÀNH.'\n\n" +
                "\"Tôi không phải kẻ giữ ông lại. Tôi là phần còn lại của người đầu tiên chọn quên.\"\n\n" +
                "Bạn ngồi xuống chiếc ghế thép và bật micro liên lạc lên xưởng trên:\n" +
                "\"Công nhân #05. Chào buổi sáng. Hôm nay là ngày làm việc đầu tiên của ông.\""
            );
        }

        public void ChooseEndingC_Unplug()
        {
            TriggerEnding(
                "KẾT THÚC C2: RÚT PHÍCH CẮM — GIẢI PHÓNG KÝ ỨC",
                "Bạn rút phích cắm lõi điều khiển. Hệ thống Quản đốc tắt ngấm.\n\n" +
                "Tiếng gõ, tiếng khóc và hàng trăm giọng nói dội khắp xưởng khi dữ liệu graphite tràn ra. Cánh cửa thép bật mở — bạn thoát ra ngoài, không biết mình vừa giải phóng điều gì."
            );
        }

        public void ChooseEndingC_DestroySystem()
        {
            Profile.DestroyedSystem_Day7 = true;
            TriggerEnding(
                "KẾT THÚC C3: PHÁ HỦY TOÀN BỘ HỆ THỐNG",
                "Bạn đốt sạch hồ sơ, đập vỡ hộp graphite #07 và ngắt sập toàn bộ bảng điều phối.\n\n" +
                "Trong màn khói bụi chì mịt mù, không còn ai có thể xóa hay kiểm soát ký ức của người khác nữa — bạn từ chối cả việc quên lẫn việc điều khiển."
            );
        }

        public void ContinueNextCyclePreservingCarving()
        {
            int loops = Profile.LoopResetCount;
            int clues = Profile.CollectedCluesMask;
            int echoes = Profile.MemoryEchoesMask;
            PencilRoomSave.Delete();
            Profile = new PencilRoomProfile
            {
                LoopResetCount = loops,
                CollectedCluesMask = clues,
                MemoryEchoesMask = echoes
            };
            foreach (var item in FindObjectsByType<PencilItem>())
                if (item != null) Destroy(item.gameObject);
            ScreenState = RoomScreenState.Playing;
            Player?.InitializeSpawn(_spawnPos, 48f, 4f);
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            PencilRoomSave.Save(Profile);
            BroadcastForeman(GetCurrentOrder().ForemanInstruction, 9.0f);
            Hud?.RefreshAll();
        }

        private void TriggerEnding(string title, string body)
        {
            string clipName = title.Contains("TỜ GIẤY TRẮNG")
                ? "Ending_False"
                : (title.Contains("BIẾN THỂ A") ? "Ending_True_A" : "Ending_True_B");

            void ShowEndingCard()
            {
                EndingTitle = title;
                EndingBody = body;
                Profile.EndingReached = title;
                ScreenState = RoomScreenState.EndingReached;
                Player?.ExitFocusMode();
                Player?.SetCursorLocked(false);
                PencilRoomSave.Save(Profile);
                Hud?.RefreshAll();
            }

            var cm = CutsceneTransitionManager.Instance;
            if (cm != null)
                cm.PlayCutscene(clipName, null, ShowEndingCard, 0.70f);
            else
                ShowEndingCard();
        }
    }
}

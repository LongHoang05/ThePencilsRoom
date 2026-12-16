using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom
{
    public partial class PencilRoomGameManager : MonoBehaviour
    {
        public static string BuildMemoryWhisper(PencilColor col, bool cracked)
        {
            if (cracked) return "Vết nứt graphite rò rỉ tiếng khóc nghẹn bị cắt ngang...";
            return col switch
            {
                PencilColor.Red => "Tiếng cửa sập vang lên trong đầu — ai đó gọi tên bạn rồi im bặt.",
                PencilColor.Teal => "Mùi nắng chiều và gỗ tuyết tùng... một bàn tay nắm lấy tay bạn.",
                PencilColor.Black => "Khoảng lặng tuyệt đối. Như thể căn phòng đang nuốt chửng âm thanh.",
                _ => "Một mảnh giọng nói cũ mờ nhạt trôi qua lõi chì..."
            };
        }

        public void TriggerMemoryReaction(PencilColor col, bool cracked)
        {
            int bit = cracked ? 1 : col switch { PencilColor.Red => 2, PencilColor.Teal => 4, PencilColor.Black => 8, _ => 16 };
            Profile.MemoryEchoesMask |= bit;
            PencilRoomAudio.Instance?.PlayMemoryEcho(col, cracked);
            if (cracked || Profile.Day >= 3 || col == PencilColor.Red)
            {
                string whisper = BuildMemoryWhisper(col, cracked);
                UIManager.GetOrCreate().ShowSubtitle(whisper, 4.5f, "KÝ ỨC GRAPHITE");
            }
        }

        public void TriggerPostOrderReturnDrop(int day)
        {
            int bit = 1 << day;
            if ((Profile.ReturnDropsMask & bit) != 0) return;
            if (day != 2 && day != 5) return;

            Profile.ReturnDropsMask |= bit;
            PencilRoomAudio.Instance?.PlayReturnDropChute();

            Vector3 dropPos = DeliveryReturnSpawn != null ? DeliveryReturnSpawn.position : new Vector3(7.15f, 1.12f, -2.4f);
            var ev = SpawnItem(RawPartKind.PencilWorkpiece, dropPos);
            ev.Stage = PencilStage.Completed;
            ev.IsReturnedEvidence = true;
            ev.HasSecretText = true;

            if (day == 2)
            {
                Profile.SawDrawingDay2 = true;
                Profile.CollectedCluesMask |= (1 << 1);
                ev.Color = PencilColor.Yellow;
                ev.Grade = GraphiteGrade.HB;
                ev.SecretCarvedText = "BỨC VẼ VÔ HỒN";
                ev.MemoryWhisper = "Tờ giấy nháp dính bụi chì đen: bức vẽ nguệch ngoạc một người phụ nữ nằm gục, nét cứng đơ, vô hồn.";
                BroadcastForeman("Công nhân #07. Giấy nháp hỏng bị đẩy nhầm lên khay — mang vứt ngay vào Thùng Phế Liệu.", 8.0f);
            }
            else
            {
                ev.Color = PencilColor.Red;
                ev.Grade = GraphiteGrade.B4;
                ev.SecretCarvedText = "BỨC VẼ RUN RẨY";
                ev.MemoryWhisper = "Vẫn là người phụ nữ nằm gục, nhưng nét chì lần này run rẩy, giận dữ và sợ hãi — 6 cảm xúc trước đã ngấm vào người vẽ.";
                BroadcastForeman("Lại giấy nháp hỏng. Đem vứt vào Thùng Phế Liệu rồi về ngủ đi, #07.", 8.0f);
            }
            ev.RefreshVisuals();
            NotifyToast($"CẠCH! Cửa Giao Hàng đẩy ngược ra một bức vẽ dính bụi chì! Mang vứt Thùng Phế Liệu [E].", new Color(0.95f, 0.62f, 0.35f));
        }

        public void TriggerDay1KnotChains()
        {
            if (Profile.Day != 1 || Profile.HeardChainsDay1) return;
            Profile.HeardChainsDay1 = true;
            Profile.CollectedCluesMask |= (1 << 0);
            PencilRoomAudio.Instance?.PlayCreepyKnock();
            Player?.AddCameraImpulse(0.012f);
            UIManager.GetOrCreate().ShowSubtitle("Tiếng xích sắt va đập dội ngược rõ mồn một từ bên dưới sàn bê tông ngay khi mũi dao khựng vào mắt gỗ!", 4.8f, "#07");
            PencilRoomSave.Save(Profile);
        }

        public void TriggerDay3KilnWarning()
        {
            if (Profile.Day != 3 || Profile.SawKilnWarningDay3) return;
            Profile.SawKilnWarningDay3 = true;
            Profile.CollectedCluesMask |= (1 << 2);
            ProfessorStealth?.TriggerDay3ObservationCameo();
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            UIManager.GetOrCreate().ShowSubtitle("\"Đừng giao cây cuối. Coi chừng lão. #06\" — Thoáng thấy bóng Giáo sư ngoài ô kính quan sát!", 5.0f, "KHẮC TRONG LÒ NUNG");
            PencilRoomSave.Save(Profile);
        }

        public void TriggerDay4ArtistReflex()
        {
            if (Profile.Day != 4 || Profile.TriggeredArtistReflexDay4) return;
            Profile.TriggeredArtistReflexDay4 = true;
            Profile.CollectedCluesMask |= (1 << 3);
            Profile.MemoryLevel = Mathf.Min(100, Profile.MemoryLevel + 18);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Teal, false);
            PencilRoomAudio.Instance?.PlayCreepyKnock();
            Player?.AddCameraImpulse(0.010f);
            UIManager.GetOrCreate().ShowNotification("Phản xạ họa sĩ: Tay bạn vừa vô thức phác nét khuôn mặt cô ấy...", UIManager.ColorInfo, 3.0f);
            BroadcastForeman("Chỉ là đường ống áp suất cũ dưới hầm thôi, #07. Đừng để ý — tiếp tục làm việc đi.", 5.0f);
            PencilRoomSave.Save(Profile);
        }

        public void TriggerDay5ScrapDiscovery()
        {
            if (Profile.Day < 5 || Profile.FoundCloth06Day5) return;
            Profile.FoundCloth06Day5 = true;
            Profile.CollectedCluesMask |= (1 << 4);
            Profile.MemoryLevel = Mathf.Min(100, Profile.MemoryLevel + 20);
            ActivePopupTitle = "VẾT TÍCH DƯỚI ĐÁY THÙNG PHẾ LIỆU";
            ActivePopupBody =
                "Khi thả bức vẽ run rẩy xuống đáy Thùng Phế Liệu, tay bạn chạm phải một vật cứng lạnh:\n\n" +
                "• Một mảnh áo đồng phục rách dính vết máu đã khô sẫm.\n" +
                "• Một chiếc nút áo bằng đồng khắc số nhỏ: #06.\n\n" +
                "Người công nhân trước bạn chưa bao giờ được rời khỏi căn xưởng này.";
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void ResolveDay4Letter(int choice)
        {
            // 0 = Vứt thư, 1 = Giữ thư, 2 = Đọc to thư
            if (choice == 0)
            {
                Profile.DestroyedLetter_Day4 = true;
                Profile.Credits += 150;
                BroadcastForeman("Tuân thủ tốt lắm, Công nhân #04. Xưởng thưởng thêm 150 Credits để nâng cấp dụng cụ.", 8.0f);
            }
            else if (choice == 1)
            {
                Profile.ReadForbiddenLetter_Day4 = true;
                Profile.CollectedCluesMask |= (1 << 5);
                Profile.BasementHatchOpen = true;
                BroadcastForeman("...", 3.0f);
                NotifyToast("Bạn giấu lá thư vào túi. Đèn hành lang nhấp nháy dữ dội...", new Color(0.88f, 0.72f, 0.96f));
            }
            else
            {
                Profile.ReadForbiddenLetter_Day4 = true;
                Profile.CollectedCluesMask |= (1 << 5);
                Profile.BasementHatchOpen = true;
                MachinesPausedTimer = 10f;
                PencilRoomAudio.Instance?.PlayJamBuzzer();
                BroadcastForeman("Ông không nên làm điều đó.", 8.5f);
                NotifyToast("Tất cả máy trong xưởng đứng khựng 10 giây!", new Color(0.95f, 0.32f, 0.28f));
            }
            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void PlayOwnRecordingTapeDay6()
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Ngăn kéo tem đỏ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            Profile.ListenedToOwnRecording_Day6 = true;
            ActivePopupTitle = "BĂNG GHI ÂM #04 (NGĂN KÉO TEM ĐỎ)";
            ActivePopupBody =
                "Giọng nói trong băng chính là BẠN:\n" +
                "\"Tôi không muốn nhớ nữa. Nếu tôi quên, tôi sẽ không phải chịu nữa. Hãy lấy đi tất cả. Cả tên tôi cũng được — nhưng đừng lấy đi khả năng làm việc.\"\n\n" +
                "Giọng Quản đốc đáp lại bằng chính tông giọng của bạn:\n" +
                "\"Đã ghi nhận. Ký ức được bảo tồn. Nỗi đau được chuyển sang graphite.\"";
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void SleepAndAdvanceDay()
        {
            if (!Profile.OrderCompletedToday)
            {
                NotifyToast($"Chưa giao đủ đơn hôm nay ({Profile.DeliveredToday}/{GetCurrentOrder().RequiredCount} cây)!", new Color(0.95f, 0.65f, 0.25f));
                return;
            }

            if (Profile.Day < 7)
            {
                _pendingDreamNight = Profile.Day;
                BuildNightDream(_pendingDreamNight);
                Player?.ExitFocusMode();
                string clipName = _pendingDreamNight == 6
                    ? (Profile.EnteredArchiveDay6 ? "NightDream_6_Archive" : "NightDream_6_Missed")
                    : $"NightDream_{_pendingDreamNight}";

                var cm = CutsceneTransitionManager.Instance;
                if (cm != null)
                {
                    bool hasVid = cm.HasCutsceneFile(clipName);
                    cm.PlayCutscene(
                        clipName,
                        onMidBlackSwitch: () =>
                        {
                            PencilRoomAudio.Instance?.PlayMemoryEcho(Profile.Day >= 5 ? PencilColor.Red : PencilColor.Black, false);
                        },
                        onComplete: () =>
                        {
                            if (hasVid)
                            {
                                // Seamless RE-style wake-up straight into the next morning after video ends!
                                ScreenState = RoomScreenState.NightDream;
                                FinishNightDreamAndWakeUp();
                            }
                            else
                            {
                                ScreenState = RoomScreenState.NightDream;
                                Player?.SetCursorLocked(false);
                                Hud?.RefreshAll();
                            }
                        },
                        fadeDuration: 0.60f);
                }
                else
                {
                    ScreenState = RoomScreenState.NightDream;
                    Player?.SetCursorLocked(false);
                    PencilRoomAudio.Instance?.PlayMemoryEcho(Profile.Day >= 5 ? PencilColor.Red : PencilColor.Black, false);
                    Hud?.RefreshAll();
                }
            }
        }

        private void BuildNightDream(int night)
        {
            DreamTitle = $"ĐÊM {night} — MẢNH KÝ ỨC";
            DreamBody = night switch
            {
                1 => "Tiếng mưa đập rào rào lên kính xe, tiếng radio rè rè giữa đêm.\n\n" +
                     "Trong bóng tối, bàn tay bạn vô thức phác thảo góc nghiêng một cô gái đang cười rất tươi — nhưng khuôn mặt cô ấy nhòe đi như bị nước mưa xóa mất.",
                2 => "Tiếng còi xe chói tai xé toạc màn mưa.\n\n" +
                     "Ánh đèn pha trắng xóa ập thẳng vào mắt. Chiếc vô lăng trượt khỏi đôi tay ướt đẫm mồ hôi.\n\n" +
                     "Bạn giật mình bật dậy trên giường sắt, hai bàn tay vẫn còn run bần bật.",
                3 => "Đôi bàn tay bạn phủ đầy bụi chì đỏ sẫm như máu.\n\n" +
                     "Giữa tiếng mưa tầm tã, một giọng nữ yếu ớt gọi tên bạn — nhưng ngay trước khi nghe rõ tên mình, tiếng cửa sắt đóng sầm cắt ngang giấc mơ.",
                4 => "Một căn phòng trắng toát lạnh lẽo. Tay bạn run rẩy đặt bút ký vào tờ đơn xin xóa bỏ ký ức.\n\n" +
                     "Đối diện bàn, vị Giáo sư nhìn bạn đầy toan tính rồi khẽ mỉm cười:\n" +
                     "\"Nỗi ân hận của một họa sĩ… đây chính là mảnh ghép cuối cùng.\"",
                5 => "Những mảnh vỡ của vụ tai nạn ghép lại ngày càng sắc nét: tiếng kính vỡ, mùi khói, bàn tay nắm chặt không buông.\n\n" +
                     "Chỉ duy nhất khuôn mặt và cái tên của cô ấy vẫn bị xóa trắng như vừa có ai dùng cục tẩy chà mạnh lên trang giấy.",
                6 => Profile.EnteredArchiveDay6
                    ? "Mọi mảnh ghép trong Kho Lưu Trữ đã khớp lại trọn vẹn: 6 chiếc hộp cảm xúc, số phận bi thảm của #06, cậu con trai vô cảm bị xích dưới hầm và giao kèo của chính bạn.\n\n" +
                      "Chỉ còn khuôn mặt và tên người yêu đang bị khóa chặt trong Hộp #07. Sáng mai là ngày cuối cùng."
                    : "Tiếng mưa, ánh đèn pha trắng xóa và tiếng xích sắt dưới sàn hòa thành một nhịp dồn dập không dứt.\n\n" +
                      "Bạn tỉnh dậy trong cơn bất an mơ hồ — cảm giác như mình vừa bỏ lỡ điều gì đó rất quan trọng phía sau cánh cửa Kho Lưu Trữ.",
                _ => "Bóng tối yên ắng chờ đợi lựa chọn cuối cùng."
            };
        }

        public void FinishNightDreamAndWakeUp()
        {
            if (ScreenState != RoomScreenState.NightDream) return;
            Profile.Day = Mathf.Clamp(_pendingDreamNight + 1, 1, 7);
            Profile.ActiveOrderIndex = Profile.Day - 1;
            Profile.DeliveredToday = 0;
            Profile.RejectedToday = 0;
            Profile.OrderCompletedToday = false;
            Profile.HourOfDay = 8.0f;
            _wallKnockPlayedToday = false;

            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            PencilRoomSave.Save(Profile);
            UIManager.GetOrCreate().ClearNotifications();
            UIManager.GetOrCreate().ShowNotification($"NGÀY {Profile.Day}/7 BẮT ĐẦU", UIManager.ColorInfo, 2.8f);
            BroadcastForeman(GetCurrentOrder().ForemanInstruction, 6.0f);
            Hud?.RefreshAll();
        }

        public void InteractLoreClue(int idx)
        {
            if (idx < 0 || idx >= LoreClueTitles.Length) return;
            Profile.CollectedCluesMask |= (1 << idx);
            ActivePopupTitle = LoreClueTitles[idx];
            ActivePopupBody = LoreClueTexts[idx];
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayIntercomStatic();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void CloseLorePopup()
        {
            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            if (_pendingArchiveNoiseLoudness > 0f)
            {
                float loud = _pendingArchiveNoiseLoudness;
                string reason = _pendingArchiveNoiseReason;
                _pendingArchiveNoiseLoudness = 0f;
                _pendingArchiveNoiseReason = null;
                ProfessorStealth?.RegisterNoise(Player != null ? Player.transform.position : new Vector3(3.8f, 0f, 8.6f), loud, reason);
            }
            Hud?.RefreshAll();
        }
    }
}

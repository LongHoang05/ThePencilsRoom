using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void StepTrimAndSand(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool rmbHeld, float dt)
        {
            if (SlottedItem.Stage >= PencilStage.Sanded)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã tiện tròn bút chì xong! Bấm [E] lấy qua Trạm 5 (Sơn & Dập tẩy).", new Color(0.95f, 0.78f, 0.30f));
                return;
            }

            if (!SlottedItem.IsLatheRounding)
            {
                SlottedItem.IsLatheRounding = true;
                SlottedItem.RefreshVisuals();
            }

            // Simple tactile wood-lathe rounding: move Mouse X (or A/D) to slide pencil along the spinning drum; hold [LMB] to press & shave square wood into a sleek round pencil!
            _sandSlideX = Mathf.Clamp(_sandSlideX + md.x * 0.0011f + rotateAxis * 0.26f * dt, -0.132f, 0.132f);

            if (!lmbHeld)
            {
                _latheEngaged = false;
                return;
            }

            // Require Sander_Drum spindle to be powered on and spinning before sanding!
            if (_sanderRpm01 < 0.55f)
            {
                _latheEngaged = false;
                if (lmbDown)
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.NotifyToast(_sanderMotorOn
                        ? "Trục mài đang tăng tốc — chờ 1 giây cho trục xoay đủ vòng rồi mài!"
                        : "Trục máy mài CHƯA QUAY! Bấm [F] bật công tắc cho trục xoay tròn trước khi mài!", new Color(0.96f, 0.72f, 0.25f));
                }
                return;
            }

            _latheEngaged = true;
            // Spin pencil workpiece against the rotating Sander_Drum (drum itself spins in Update around local Z)!
            _rollAngleDeg = (_rollAngleDeg + 780f * dt) % 360f;
            SlottedItem.VisualRollAngleDeg = _rollAngleDeg;

            // Map drum contact position (-_sandSlideX on the sliding pencil) across 16 live deformable segments!
            float contactLocalX = Mathf.Clamp(-_sandSlideX, -0.140f, 0.140f);
            int seg = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(-0.140f, 0.140f, contactLocalX) * 16f), 0, 15);

            float shaveRate = 2.6f * dt;
            SlottedItem.LatheSegRound[seg] = Mathf.Clamp(SlottedItem.LatheSegRound[seg] + shaveRate, 0f, 1.45f);
            if (seg > 0) SlottedItem.LatheSegRound[seg - 1] = Mathf.Clamp(SlottedItem.LatheSegRound[seg - 1] + shaveRate * 0.65f, 0f, 1.35f);
            if (seg < 15) SlottedItem.LatheSegRound[seg + 1] = Mathf.Clamp(SlottedItem.LatheSegRound[seg + 1] + shaveRate * 0.65f, 0f, 1.35f);

            int roundedCount = 0;
            bool overShaved = false;
            float sum = 0f;
            for (int i = 0; i < 16; i++)
            {
                float v = SlottedItem.LatheSegRound[i];
                sum += Mathf.Min(1f, v);
                if (v >= 0.88f) roundedCount++;
                if (v >= 1.38f) overShaved = true;
            }
            _workProgress = sum / 16f;
            SlottedItem.RefreshVisuals();

            gm.Player?.AddCameraImpulse(0.0022f);
            PencilRoomAudio.Instance?.PlaySandRasp(0.60f);
            EmitColoredParticles(new Color(0.86f, 0.68f, 0.44f), 4);

            if (overShaved)
            {
                if (!SlottedItem.Quality.OverSanded)
                {
                    SlottedItem.Quality.OverSanded = true;
                    SlottedItem.Quality.Intactness = Mathf.Max(5, SlottedItem.Quality.Intactness - 2);
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.TriggerImpactStamp("MÀI HƠI MỎNG 1 ĐOẠN!", new Color(0.95f, 0.48f, 0.25f), false);
                }
                SetWarning("Đừng giữ lì 1 đoạn quá lâu — di chuột lướt sang đoạn gỗ còn vuông!", 0.45f);
            }

            if (roundedCount >= 15)
            {
                _workProgress = 1f;
                _latheEngaged = false;
                _sanderMotorOn = false;
                for (int i = 0; i < 16; i++)
                    if (SlottedItem.LatheSegRound[i] < 1f) SlottedItem.LatheSegRound[i] = 1f;
                SlottedItem.IsLatheRounding = false;
                SlottedItem.Stage = PencilStage.Sanded;
                SlottedItem.Quality.SurfaceSmoothness = SlottedItem.Quality.OverSanded ? 10 : 15;
                SlottedItem.transform.localPosition = Vector3.zero;
                SlottedItem.RefreshVisuals();
                player?.ExitFocusMode();
                PencilRoomAudio.Instance?.PlayPaintShine();
                if (!SlottedItem.Quality.OverSanded)
                {
                    gm.Profile.Credits += 15;
                    gm.TriggerImpactStamp("TIỆN TRÒN MƯỢT HOÀN HẢO! +15 Cr", new Color(0.32f, 0.94f, 0.60f), true);
                }
                gm.NotifyToast(SlottedItem.Quality.OverSanded
                    ? "Tiện tròn xong (hơi mỏng 1 đoạn)! Bấm [E] lấy qua Trạm 5 (Sơn)."
                    : "TIỆN TRÒN BÚT CHÌ HOÀN HẢO! Bấm [E] mang qua Trạm 5 (Sơn & Dập tẩy).", new Color(0.32f, 0.92f, 0.58f));
            }
        }
    }
}

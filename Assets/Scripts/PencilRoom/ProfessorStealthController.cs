using UnityEngine;

namespace ThePencilRoom
{
    public enum ProfessorStealthState
    {
        Inactive,
        PatrollingOutside,
        ApproachingArchive,
        InspectingArchive,
        ReturningOutside,
        CaughtCooldown,
        Day7Chase
    }

    /// <summary>
    /// Day 6 Archive Stealth Controller (and Day 3 brief observation window cameo):
    /// - Backlit silhouette of the Professor patrolling outside the Archive &amp; observation window
    /// - Reacts to player noise inside Archive (sprinting, opening RedTapeDrawer, grabbing Key/File #06)
    /// - Walks into Archive, sweeps flashlight left-right; player survives by hiding behind cabinets/desks
    /// - Non-lethal catch: escorts player back to main workshop while preserving all collected evidence
    /// </summary>
    public class ProfessorStealthController : MonoBehaviour
    {
        public Transform HeadAndLightPivot;
        public Light Flashlight;
        public Light BacklitRimLight;

        public ProfessorStealthState State { get; private set; } = ProfessorStealthState.Inactive;
        public float NoiseMeter01 { get; private set; }
        public float AlertTimer { get; private set; }
        public float SlowTimer { get; private set; }
        public float BlindTimer { get; private set; }
        public bool IsInArchive => transform.position.z > 5.05f;
        public bool IsChasingDay7 => State == ProfessorStealthState.Day7Chase;
        public string HudAlertText { get; private set; } = "";

        private Vector3 _patrolTarget;
        private int _patrolIdx;
        private float _stateTimer;
        private float _footstepTimer;
        private float _sweepPhase;
        private float _day3CameoTimer;
        private bool _day3CameoDone;

        // Waypoints: outside East Archive Door (X = 4.6, Z = 0.95) matching top-down blueprint!
        private static readonly Vector3[] OutsidePatrolPoints =
        {
            new Vector3(3.4f, 0f, 2.2f),
            new Vector3(3.4f, 0f, 0.95f),
            new Vector3(3.4f, 0f, -1.2f),
            new Vector3(3.4f, 0f, 0.95f)
        };

        private static readonly Vector3 ArchiveDoorPoint = new Vector3(4.25f, 0f, 0.95f);
        private static readonly Vector3 ArchiveInspectPoint = new Vector3(6.20f, 0f, 1.35f);
        private static readonly Vector3 Day3ObsWindowPos = new Vector3(6.80f, 0f, 2.20f);

        private void Start()
        {
            _patrolTarget = OutsidePatrolPoints[0];
            SyncActiveForDay();
        }

        public void SyncActiveForDay()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null || gm.Profile == null)
            {
                SetVisualActive(false);
                State = ProfessorStealthState.Inactive;
                return;
            }

            if (gm.Profile.Day == 6)
            {
                if (State == ProfessorStealthState.Inactive)
                {
                    State = ProfessorStealthState.PatrollingOutside;
                    transform.position = OutsidePatrolPoints[0];
                    _patrolIdx = 1;
                    _patrolTarget = OutsidePatrolPoints[1];
                    NoiseMeter01 = 0f;
                    HudAlertText = "";
                }
                SetVisualActive(true);
            }
            else if (gm.Profile.Day == 7 && gm.IsDay7ChaseActive)
            {
                if (State != ProfessorStealthState.Day7Chase)
                    StartDay7Chase();
                SetVisualActive(true);
            }
            else if (gm.Profile.Day == 3 && !_day3CameoDone && _day3CameoTimer > 0f)
            {
                SetVisualActive(true);
            }
            else
            {
                State = ProfessorStealthState.Inactive;
                NoiseMeter01 = 0f;
                HudAlertText = "";
                SetVisualActive(false);
            }
        }

        public void StartDay7Chase()
        {
            State = ProfessorStealthState.Day7Chase;
            transform.position = new Vector3(3.8f, 0f, 5.05f);
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            SlowTimer = 0f;
            BlindTimer = 0f;
            _stateTimer = 0f;
            SetVisualActive(true);
            if (Flashlight != null)
            {
                Flashlight.enabled = true;
                Flashlight.color = new Color(1.0f, 0.42f, 0.32f);
                Flashlight.intensity = 12.0f;
            }
            HudAlertText = "BỊ TRUY ĐUỔI! CHẠY TỚI HẦM TẦNG DƯỚI [HATCH] — DÙNG KEO / BỘT CHÌ CẢN LÃO!";
        }

        public void StopDay7Chase()
        {
            State = ProfessorStealthState.Inactive;
            SlowTimer = 0f;
            BlindTimer = 0f;
            HudAlertText = "";
            SetVisualActive(false);
        }

        public void ApplyGlueSlow(float duration = 5.5f)
        {
            if (State != ProfessorStealthState.Day7Chase) return;
            SlowTimer = Mathf.Max(SlowTimer, duration);
            UIManager.GetOrCreate().ShowNotification("GIÁO SƯ DÍNH KEO CÔNG NGHIỆP! Tốc độ giảm mạnh trong 5.5 giây!", ToastType.Warning, 3.0f);
            UIManager.GetOrCreate().ShowSubtitle("Chết tiệt — keo dính đầy đế giày! #07, đứng lại đó!", 4.5f, "GIÁO SƯ");
        }

        public bool TryApplyGraphiteBlind(Vector3 cloudPos, float radius = 5.2f, float duration = 4.5f)
        {
            if (State != ProfessorStealthState.Day7Chase) return false;
            float dist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(cloudPos.x, 0f, cloudPos.z));
            if (dist > radius) return false;
            BlindTimer = Mathf.Max(BlindTimer, duration);
            UIManager.GetOrCreate().ShowNotification("BỘT THAN CHÌ BẮN VÀO MẮT GIÁO SƯ! Lão bị mù 4.5 giây — chạy xuống Hầm ngay!", ToastType.Info, 3.0f);
            UIManager.GetOrCreate().ShowSubtitle("Khụ... khụ! Bột than chì vào mắt tôi! Đừng hòng mở nắp hầm!", 4.5f, "GIÁO SƯ");
            return true;
        }

        public void TriggerDay3ObservationCameo()
        {
            if (_day3CameoDone) return;
            _day3CameoDone = true;
            _day3CameoTimer = 5.5f;
            transform.position = Day3ObsWindowPos;
            transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            SetVisualActive(true);
            if (Flashlight != null) Flashlight.enabled = false;
        }

        public void RegisterNoise(Vector3 sourcePos, float loudness, string reason = null)
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null || gm.Profile.Day != 6) return;
            if (State == ProfessorStealthState.Inactive || State == ProfessorStealthState.CaughtCooldown) return;

            NoiseMeter01 = Mathf.Clamp01(NoiseMeter01 + loudness);
            if (NoiseMeter01 >= 0.72f && State != ProfessorStealthState.ApproachingArchive && State != ProfessorStealthState.InspectingArchive)
            {
                State = ProfessorStealthState.ApproachingArchive;
                _stateTimer = 0f;
                AlertTimer = 8.5f;
                HudAlertText = "GIÁO SƯ NGHE THẤY TIẾNG ĐỘNG — NẤP NGAY [F / Ctrl]!";
                PencilRoomAudio.Instance?.PlayCreepyKnock();
                if (!string.IsNullOrEmpty(reason))
                    UIManager.GetOrCreate().ShowNotification($"Tiếng động ({reason})! Giáo sư đang bước xuống Kho Lưu Trữ — tìm chỗ nấp ngay!", ToastType.Error, 3.0f, replaceImmediate: true);
                else
                    UIManager.GetOrCreate().ShowNotification("Giáo sư nghe thấy tiếng động! Nấp sau tủ hoặc bàn ngay!", ToastType.Error, 3.0f, replaceImmediate: true);
            }
        }

        private void SetVisualActive(bool active)
        {
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(active);
        }

        private void Update()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null || !gm.IsGameplayActive) return;

            // Day 3 brief backlit cameo behind observation window
            if (_day3CameoTimer > 0f)
            {
                _day3CameoTimer -= Time.deltaTime;
                if (_day3CameoTimer < 1.8f)
                    transform.position += Vector3.forward * (1.2f * Time.deltaTime);
                if (_day3CameoTimer <= 0f)
                    SetVisualActive(false);
                return;
            }

            if (gm.Profile.Day == 7 && gm.IsDay7ChaseActive)
            {
                if (State != ProfessorStealthState.Day7Chase) StartDay7Chase();
                UpdateDay7Chase(gm, Time.deltaTime);
                return;
            }

            if (gm.Profile.Day != 6)
            {
                if (State != ProfessorStealthState.Inactive) SyncActiveForDay();
                return;
            }

            if (State == ProfessorStealthState.Inactive)
                SyncActiveForDay();

            float dt = Time.deltaTime;
            NoiseMeter01 = Mathf.MoveTowards(NoiseMeter01, 0f, dt * 0.16f);
            if (AlertTimer > 0f) AlertTimer -= dt;

            // Continuous movement noise if player is inside Archive and moving fast without crouching
            var player = gm.Player;
            if (player != null)
            {
                Vector3 pPos = player.transform.position;
                bool playerInArchive = pPos.z > 5.30f;

                if (playerInArchive && !gm.Profile.EnteredArchiveDay6)
                    gm.MarkEnteredArchiveDay6();

                if (playerInArchive && !gm.IsPlayerHidingInArchive)
                {
                    if (player.ShiftHeld && !player.CtrlHeld)
                        RegisterNoise(pPos, dt * 0.65f, "Bước chạy vội");
                }
            }

            switch (State)
            {
                case ProfessorStealthState.PatrollingOutside:
                    HudAlertText = (player != null && player.transform.position.z > 5.30f)
                        ? (gm.IsPlayerHidingInArchive ? "ĐANG NẤP — GIỮ IM LẶNG" : "KHO LƯU TRỮ — DI CHUYỂN NHẸ [Ctrl] TRÁNH GÂY TIẾNG ĐỘNG")
                        : "";
                    MoveToward(_patrolTarget, 1.45f, dt);
                    if (Vector3.Distance(transform.position, _patrolTarget) < 0.25f)
                    {
                        _stateTimer += dt;
                        if (_stateTimer > 1.8f)
                        {
                            _stateTimer = 0f;
                            _patrolIdx = (_patrolIdx + 1) % OutsidePatrolPoints.Length;
                            _patrolTarget = OutsidePatrolPoints[_patrolIdx];
                        }
                    }
                    break;

                case ProfessorStealthState.ApproachingArchive:
                    HudAlertText = gm.IsPlayerHidingInArchive
                        ? "GIÁO SƯ ĐANG VÀO KHO — ĐANG NẤP AN TOÀN, ĐỪNG ĐỘNG ĐẬY!"
                        : "GIÁO SƯ ĐANG BƯỚC VÀO KHO — NẤP NGAY [F / Ctrl]!";
                    if (!gm.Profile.LockedCorridorOpen)
                        gm.ForceArchiveDoorAjarForProfessor();

                    Vector3 target = transform.position.z < 4.7f ? ArchiveDoorPoint : ArchiveInspectPoint;
                    MoveToward(target, 2.05f, dt);
                    if (Vector3.Distance(transform.position, ArchiveInspectPoint) < 0.30f)
                    {
                        State = ProfessorStealthState.InspectingArchive;
                        _stateTimer = 0f;
                        _sweepPhase = 0f;
                    }
                    CheckVisionDetection(gm, player);
                    break;

                case ProfessorStealthState.InspectingArchive:
                    _stateTimer += dt;
                    _sweepPhase += dt * 1.45f;
                    float sweepYaw = Mathf.Sin(_sweepPhase) * 68f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, sweepYaw, 0f), dt * 4.5f);
                    HudAlertText = gm.IsPlayerHidingInArchive
                        ? $"GIÁO SƯ ĐANG SOI ĐÈN PIN... GIỮ IM LẶNG ({Mathf.CeilToInt(Mathf.Max(0f, 6.0f - _stateTimer))}s)"
                        : "NGUY HIỂM! GIÁO SƯ ĐANG QUÉT ĐÈN PIN — NẤP NGAY!";

                    CheckVisionDetection(gm, player);

                    if (_stateTimer >= 6.0f)
                    {
                        State = ProfessorStealthState.ReturningOutside;
                        _stateTimer = 0f;
                        NoiseMeter01 = 0f;
                        UIManager.GetOrCreate().ShowSubtitle("\"Lại đường ống cũ...\" — Giáo sư quay gót rời khỏi Kho Lưu Trữ.", 4.2f, "GIÁO SƯ");
                    }
                    break;

                case ProfessorStealthState.ReturningOutside:
                    HudAlertText = "Giáo sư đang rời khỏi Kho Lưu Trữ...";
                    MoveToward(OutsidePatrolPoints[1], 1.65f, dt);
                    if (Vector3.Distance(transform.position, OutsidePatrolPoints[1]) < 0.30f)
                    {
                        State = ProfessorStealthState.PatrollingOutside;
                        _patrolIdx = 2;
                        _patrolTarget = OutsidePatrolPoints[2];
                        _stateTimer = 0f;
                        HudAlertText = "";
                    }
                    break;

                case ProfessorStealthState.CaughtCooldown:
                    _stateTimer += dt;
                    HudAlertText = "";
                    MoveToward(OutsidePatrolPoints[0], 1.8f, dt);
                    if (_stateTimer >= 4.0f)
                    {
                        State = ProfessorStealthState.PatrollingOutside;
                        _stateTimer = 0f;
                        NoiseMeter01 = 0f;
                    }
                    break;
            }
        }

        private void MoveToward(Vector3 target, float speed, float dt)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 0.02f) return;

            Vector3 dir = to / dist;
            transform.position += dir * Mathf.Min(dist, speed * dt);
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 6f);

            _footstepTimer -= dt;
            if (_footstepTimer <= 0f)
            {
                _footstepTimer = speed > 1.8f ? 0.42f : 0.62f;
                if (IsInArchive || dist < 4.5f)
                    PencilRoomAudio.Instance?.PlayWoodBump(0.35f);
            }
        }

        private void CheckVisionDetection(PencilRoomGameManager gm, PlayerController player)
        {
            if (player == null) return;
            if (gm.IsPlayerHidingInArchive) return;

            Vector3 pPos = player.transform.position;
            if (pPos.z < 5.25f) return; // Safe once outside Archive

            // Crouching behind cover (near West cabinet or East desk corner) also counts as concealed
            bool nearWestCover = pPos.x < 2.45f && pPos.z < 6.75f && player.CtrlHeld;
            bool nearEastCover = pPos.x > 5.05f && pPos.z > 8.95f && player.CtrlHeld;
            if (nearWestCover || nearEastCover) return;

            Vector3 toPlayer = pPos - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist > 5.8f) return;

            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            bool spotted = dist < 1.65f || angle < 38f;
            if (!spotted) return;

            // Non-lethal catch: Professor escorts player back out to the main workbench, keeping collected items
            State = ProfessorStealthState.CaughtCooldown;
            _stateTimer = 0f;
            NoiseMeter01 = 0f;
            gm.OnCaughtByProfessorInArchive();
        }

        private void UpdateDay7Chase(PencilRoomGameManager gm, float dt)
        {
            var player = gm.Player;
            if (player == null) return;

            if (SlowTimer > 0f) SlowTimer = Mathf.Max(0f, SlowTimer - dt);
            if (BlindTimer > 0f) BlindTimer = Mathf.Max(0f, BlindTimer - dt);

            if (BlindTimer > 0f)
            {
                // Coughing & swinging flashlight wildly while blinded by graphite dust
                transform.Rotate(0f, Mathf.Sin(Time.time * 9f) * 95f * dt, 0f);
                HudAlertText = $"GIÁO SƯ BỊ MÙ BỞI BỘT CHÌ ({Mathf.CeilToInt(BlindTimer)}s) — CHẠY TỚI HẦM TẦNG DƯỚI [F]!";
                return;
            }

            Vector3 pPos = player.transform.position;
            pPos.y = 0f;
            Vector3 myPos = transform.position;
            myPos.y = 0f;

            // Check if stepping into spilled glue puddle at (-2.55, 0, 0.65)
            if (gm.IsChaseGlueSpilled && SlowTimer <= 0.1f)
            {
                float dGlue = Vector3.Distance(myPos, new Vector3(-2.55f, 0f, 0.65f));
                if (dGlue < 1.55f)
                    ApplyGlueSlow(5.5f);
            }

            // Simple center-workbench steering so Professor routes cleanly around MainWorkbench (Z ~ -1.8, X: -2.9..2.7)
            Vector3 steerTarget = pPos;
            bool crossingBench = (myPos.z > -1.0f && pPos.z < -2.4f) || (myPos.z < -2.4f && pPos.z > -1.0f);
            if (crossingBench && myPos.x > -2.95f && myPos.x < 2.85f)
            {
                float detourX = myPos.x < 0f ? -3.35f : 3.25f;
                steerTarget = new Vector3(detourX, 0f, -1.75f);
            }

            float baseSpeed = 2.65f; // Slower than player sprint (6.6) & walk (4.4) for tense, fair 1-2 min chase
            float speed = SlowTimer > 0f ? baseSpeed * 0.35f : baseSpeed;
            MoveToward(steerTarget, speed, dt);

            HudAlertText = SlowTimer > 0f
                ? $"GIÁO SƯ DÍNH KEO ({Mathf.CeilToInt(SlowTimer)}s) — CHẠY TỚI HẦM TẦNG DƯỚI [F]!"
                : "BỊ GIÁO SƯ TRUY ĐUỔI! CHẠY TỚI HẦM TẦNG DƯỚI [F] — DÙNG KEO / BỘT CHÌ CẢN LÃO!";

            float distToPlayer = Vector3.Distance(myPos, pPos);
            if (distToPlayer < 1.15f)
            {
                // Non-lethal reset to West breaker wall while preserving all items & #07 pencil
                StartDay7Chase();
                gm.OnCaughtByProfessorInDay7Chase();
            }
        }
    }
}

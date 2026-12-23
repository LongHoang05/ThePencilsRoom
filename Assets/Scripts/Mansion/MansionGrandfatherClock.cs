using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Complete Resident Evil-style 1950s Grandfather Clock controller & 09:20 real-time puzzle:
    /// - Stage 1 (Missing Center Weight): Pendulum stands still, hands stuck at wrong time (04:50), Secret_Door locked.
    ///   Player finds the missing Brass Weight ("ClockBrassWeight") and hangs it inside Door_Trunk.
    /// - Stage 2 (Real-Time 12-Step Dial Puzzle): Player focuses on the Roman dial (NO time freeze — Doctor AI keeps moving!).
    ///   [A/D] or [Q/E] step active hand by 30 deg (0..11); [W/S] or [Tab] switch Hour/Minute hand (active hand glows brass);
    ///   [Space/Enter] confirm (or auto-checks after 0.55s idle on 09:20 = IX & IV); [Right Click / Esc] exit instantly.
    /// - Stage 3 (Climax Audio Lure): Solving 09:20 rings 3 deep procedural bronze chimes, pops Secret_Door open to reveal
    ///   the Antique Key (Key_Mother), and emits a loud MansionNoiseBus lure with a fair 2.5-3s window before the Doctor arrives!
    /// </summary>
    public class MansionGrandfatherClock : MonoBehaviour
    {
        private static readonly string[] RomanNumerals =
        {
            "XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI"
        };

        [Header("Clock Moving Pivots (Uniform 1,1,1 Pivots, 0 deg = 12:00)")]
        public Transform PendulumPivot;
        public Transform MinuteHandPivot;
        public Transform HourHandPivot;

        [Header("Puzzle Parts (Auto-wired from GrandfatherClock.fbx)")]
        public GameObject CenterBrassWeight;
        public Transform SecretDoorPivot;
        public float SecretDoorOpenAngleDeg = 105f;
        public MansionCabinetPart HoodDoorPart;
        public MansionCabinetPart TrunkDoorPart;
        public Transform DialFocusAnchor;
        public MansionPickupItem SecretKeyPickup;
        public Light SecretNicheGlintLight;

        [Header("09:20 Resident Evil Puzzle Config")]
        public bool EnablePuzzleMode = true;
        public string RequiredWeightItemId = "ClockBrassWeight";
        public string RequiredWeightDisplayName = "Quả Tạ Đồng Cổ";

        [Range(0, 11)] public int InitialHourStep = 4;    // 04:50 stuck eerie time
        [Range(0, 11)] public int InitialMinuteStep = 10;
        [Range(0, 11)] public int TargetHourStep = 9;     // IX (09)
        [Range(0, 11)] public int TargetMinuteStep = 4;   // IV (20 minutes)
        public float AutoCheckDwellSeconds = 0.55f;

        [Header("Audio Lure (When Solved)")]
        public float ChimeNoiseRadius = 30f;
        public float ChimeIntervalSeconds = 1.22f;

        [Header("Pendulum Motion")]
        public float PendulumMaxAngleDeg = 7.2f;
        public float PendulumFrequencyHz = 0.5f;

        [Header("Clock Hands")]
        public float TimeSpeedMultiplier = 1f;
        [Tooltip("Direction of clockwise rotation around the hand pivot's local Z axis (+1 = clockwise when clock faces +Z).")]
        public float ClockwiseSign = 1f;

        [Header("Spatial Audio")]
        public bool EnableTickTockAudio = true;
        [Range(0f, 1f)] public float TickVolume = 0.48f;
        [Range(0f, 1f)] public float ChimeVolume = 0.82f;
        public float MaxHearingDistance = 14.0f;

        [Header("Custom Audio Overrides (Kéo file .wav/.mp3 thật vào đây nếu có)")]
        [Tooltip("File âm thanh tiếng mở cửa gỗ cọt kẹt thật (để trống sẽ tự dùng âm thanh mô phỏng vật lý).")]
        public AudioClip CustomSecretDoorCreakClip;
        [Tooltip("File âm thanh tiếng chuông đồng hồ thật (để trống sẽ tự dùng tiếng chuông tổng hợp).")]
        public AudioClip CustomChimeClip;
        public AudioClip CustomTickClip;
        public AudioClip CustomTockClip;

        public bool WeightInstalled { get; private set; }
        public bool IsSolved { get; private set; }
        public bool IsInFocus { get; private set; }
        public int CurrentHourStep { get; private set; }
        public int CurrentMinuteStep { get; private set; }
        public bool EditingHourHand { get; private set; } = true;

        private MansionTestPlayer _activePlayer;
        private Quaternion _pendulumBaseRot;
        private Quaternion _minuteBaseRot;
        private Quaternion _hourBaseRot;
        private Quaternion _secretDoorClosedRot;
        private Quaternion _secretDoorOpenRot;

        private float _phase;
        private float _pendulumEnergy;
        private float _elapsedMinutes;
        private int _lastHalfBeat = -1;

        private float _hourDisplayAngle;
        private float _minuteDisplayAngle;
        private float _idleSinceLastStep;
        private bool _autoCheckArmed;

        private float _secretDoorFraction;
        private float _secretDoorTarget;
        private float _weightDropTimer;
        private Vector3 _weightInstalledLocalPos;

        private Renderer[] _hourRenderers;
        private Renderer[] _minuteRenderers;
        private MaterialPropertyBlock _highlightMpb;
        private Light _dialInspectFillLight;
        private Texture2D _hudVignetteTex;
        private Texture2D _hudBarBgTex;
        private GUIStyle _hudTitleStyle;
        private GUIStyle _hudTimeStyle;
        private GUIStyle _hudHintStyle;

        private AudioSource _audioSource;
        private AudioSource _tickAudioSource;
        private AudioClip _tickClip;
        private AudioClip _tockClip;
        private AudioClip _gearClickClip;
        private AudioClip _jammedClip;
        private AudioClip _weightClunkClip;
        private AudioClip _latchPopClip;
        private AudioClip _secretCreakClip;
        private AudioClip _chimeClip;

        private void Awake()
        {
            if (PendulumPivot != null) _pendulumBaseRot = PendulumPivot.localRotation;
            if (MinuteHandPivot != null) _minuteBaseRot = MinuteHandPivot.localRotation;
            if (HourHandPivot != null) _hourBaseRot = HourHandPivot.localRotation;

            if (SecretDoorPivot != null)
            {
                _secretDoorClosedRot = SecretDoorPivot.localRotation;
                _secretDoorOpenRot = _secretDoorClosedRot * Quaternion.Euler(0f, SecretDoorOpenAngleDeg, 0f);
            }

            if (CenterBrassWeight != null)
                _weightInstalledLocalPos = CenterBrassWeight.transform.localPosition;

            if (HourHandPivot != null) _hourRenderers = HourHandPivot.GetComponentsInChildren<Renderer>(true);
            if (MinuteHandPivot != null) _minuteRenderers = MinuteHandPivot.GetComponentsInChildren<Renderer>(true);
            _highlightMpb = new MaterialPropertyBlock();

            _phase = (transform.position.x * 0.37f + transform.position.z * 0.19f) % (Mathf.PI * 2f);

            SetupProceduralAudio();

            if (EnablePuzzleMode)
            {
                WeightInstalled = false;
                IsSolved = false;
                _pendulumEnergy = 0f;
                CurrentHourStep = ((InitialHourStep % 12) + 12) % 12;
                CurrentMinuteStep = ((InitialMinuteStep % 12) + 12) % 12;
                _hourDisplayAngle = GetStepAngleDeg(CurrentHourStep);
                _minuteDisplayAngle = GetStepAngleDeg(CurrentMinuteStep);
                ApplyDiscreteHandRotationsImmediate();

                if (CenterBrassWeight != null)
                    CenterBrassWeight.SetActive(false);

                LockSecretCompartment(true);
            }
            else
            {
                WeightInstalled = true;
                _pendulumEnergy = 1f;
            }
        }

        private void LockSecretCompartment(bool locked)
        {
            _secretDoorTarget = locked ? 0f : 1f;
            if (locked)
            {
                _secretDoorFraction = 0f;
                if (SecretDoorPivot != null) SecretDoorPivot.localRotation = _secretDoorClosedRot;
            }

            if (SecretKeyPickup != null)
            {
                foreach (var col in SecretKeyPickup.GetComponentsInChildren<Collider>(true))
                    col.enabled = !locked;
            }

            if (SecretNicheGlintLight != null)
                SecretNicheGlintLight.enabled = false; // Keep niche authentically dark — player sweeps their own flashlight after hearing the wood creak!
        }

        private float GetStepAngleDeg(int step)
        {
            return (((step % 12) + 12) % 12) * 30f * ClockwiseSign;
        }

        private void ApplyDiscreteHandRotationsImmediate()
        {
            if (HourHandPivot != null)
                HourHandPivot.localRotation = _hourBaseRot * Quaternion.Euler(0f, 0f, _hourDisplayAngle);
            if (MinuteHandPivot != null)
                MinuteHandPivot.localRotation = _minuteBaseRot * Quaternion.Euler(0f, 0f, _minuteDisplayAngle);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 1. Secret bottom compartment door eerie creaking swing animation
            if (SecretDoorPivot != null && Mathf.Abs(_secretDoorFraction - _secretDoorTarget) > 0.0005f)
            {
                _secretDoorFraction = Mathf.Lerp(_secretDoorFraction, _secretDoorTarget, dt * 3.4f);
                SecretDoorPivot.localRotation = Quaternion.Slerp(_secretDoorClosedRot, _secretDoorOpenRot, _secretDoorFraction);
            }

            // 2. Subtle settle bounce when Center Brass Weight is hung on the chain
            if (_weightDropTimer > 0f && CenterBrassWeight != null)
            {
                _weightDropTimer = Mathf.Max(0f, _weightDropTimer - dt);
                float p = 1f - (_weightDropTimer / 0.45f);
                float bounce = Mathf.Sin(p * Mathf.PI * 2.5f) * (1f - p) * 0.014f;
                CenterBrassWeight.transform.localPosition = _weightInstalledLocalPos + Vector3.up * bounce;
                if (_weightDropTimer <= 0f)
                    CenterBrassWeight.transform.localPosition = _weightInstalledLocalPos;
            }

            // 3. Pendulum swing (stationary when missing center weight; ramps smoothly once hung!)
            float targetEnergy = (!EnablePuzzleMode || WeightInstalled) ? 1f : 0f;
            _pendulumEnergy = Mathf.MoveTowards(_pendulumEnergy, targetEnergy, dt * 0.55f);

            if (_pendulumEnergy > 0.001f)
            {
                _phase += dt * PendulumFrequencyHz * Mathf.PI * 2f;
                float swing = Mathf.Sin(_phase) * PendulumMaxAngleDeg * _pendulumEnergy;
                if (PendulumPivot != null)
                    PendulumPivot.localRotation = _pendulumBaseRot * Quaternion.Euler(0f, 0f, swing);

                // Crisp spatial tick-tock once pendulum is swinging (on dedicated AudioSource so chime pitch never interferes!)
                if (EnableTickTockAudio && _tickAudioSource != null && _pendulumEnergy > 0.25f)
                {
                    int halfBeat = Mathf.FloorToInt(_phase / Mathf.PI);
                    if (halfBeat != _lastHalfBeat)
                    {
                        _lastHalfBeat = halfBeat;
                        bool isTick = Mathf.Abs(halfBeat) % 2 == 0;
                        AudioClip clip = isTick
                            ? (CustomTickClip != null ? CustomTickClip : _tickClip)
                            : (CustomTockClip != null ? CustomTockClip : _tockClip);
                        if (clip != null)
                        {
                            _tickAudioSource.pitch = Random.Range(0.985f, 1.015f);
                            _tickAudioSource.PlayOneShot(clip, Mathf.Max(0.32f, TickVolume) * _pendulumEnergy);
                        }
                    }
                }
            }

            // 4. Hands motion:
            //    - Puzzle mode (until solved, and even after solved locked at 09:20): smooth spring toward discrete 30-deg steps
            //    - Ambient mode (!EnablePuzzleMode): slow real-time creeping hands
            if (EnablePuzzleMode)
            {
                float targetH = GetStepAngleDeg(CurrentHourStep);
                float targetM = GetStepAngleDeg(CurrentMinuteStep);
                _hourDisplayAngle = Mathf.LerpAngle(_hourDisplayAngle, targetH, dt * 16f);
                _minuteDisplayAngle = Mathf.LerpAngle(_minuteDisplayAngle, targetM, dt * 16f);
                ApplyDiscreteHandRotationsImmediate();

                // Update glowing brass highlight pulse on active hand while focused
                if (IsInFocus)
                {
                    UpdateActiveHandHighlight();

                    // Auto-check 0.55s after landing on exact 09:20 (IX & IV)
                    if (_autoCheckArmed && !IsSolved)
                    {
                        _idleSinceLastStep += dt;
                        if (_idleSinceLastStep >= AutoCheckDwellSeconds && IsTargetTimeMatched())
                        {
                            _autoCheckArmed = false;
                            TriggerSolveSequence();
                        }
                    }
                }
            }
            else
            {
                _elapsedMinutes += (dt / 60f) * TimeSpeedMultiplier;
                float minuteDeg = _elapsedMinutes * 6f * ClockwiseSign;
                float hourDeg = (_elapsedMinutes / 60f) * 30f * ClockwiseSign;
                if (MinuteHandPivot != null)
                    MinuteHandPivot.localRotation = _minuteBaseRot * Quaternion.Euler(0f, 0f, minuteDeg);
                if (HourHandPivot != null)
                    HourHandPivot.localRotation = _hourBaseRot * Quaternion.Euler(0f, 0f, hourDeg);
            }
        }

        // ------------------------------------------------------------------
        // Stage 1: Hanging the Missing Center Brass Weight (supports holding in hand OR key inventory!)
        // ------------------------------------------------------------------
        private bool PlayerHasRequiredWeight(MansionTestPlayer player, out MansionBreakableProp heldWeight)
        {
            heldWeight = null;
            var held = MansionBreakableProp.ActiveHeldProp;
            if (held != null && !string.IsNullOrEmpty(RequiredWeightItemId) &&
                string.Equals(held.PuzzleItemId, RequiredWeightItemId, System.StringComparison.Ordinal))
            {
                heldWeight = held;
                return true;
            }
            return player != null && player.HasKey(RequiredWeightItemId);
        }

        public string GetWeightHookPrompt(MansionTestPlayer player)
        {
            if (WeightInstalled) return "";
            if (PlayerHasRequiredWeight(player, out _))
                return $"[E] Treo {RequiredWeightDisplayName} vào đồng hồ";
            return "[E] Kiểm tra móc treo (Thiếu Quả Tạ Đồng ở giữa)";
        }

        public void InteractWeightHook(MansionTestPlayer player)
        {
            if (WeightInstalled || player == null) return;

            if (!PlayerHasRequiredWeight(player, out MansionBreakableProp heldWeight))
            {
                PlayOneShotSafe(_jammedClip, 0.55f);
                player.ShowToast("Móc xích ở giữa đang trống — cần tìm và cầm Quả Tạ Đồng Cổ để treo vào đây.", 3.6f);
                return;
            }

            // Consume held Brass Weight straight from the player's hand (or inventory fallback) & hang it inside the clock!
            if (heldWeight != null)
                heldWeight.ConsumeFromHand();
            else
                player.RemoveKey(RequiredWeightItemId);

            WeightInstalled = true;
            _weightDropTimer = 0.45f;

            if (CenterBrassWeight != null)
                CenterBrassWeight.SetActive(true);

            // Disable hook trigger collider once installed so it never interferes with anything else
            foreach (var hook in GetComponentsInChildren<MansionClockWeightHook>(true))
            {
                foreach (var c in hook.GetComponents<Collider>()) c.enabled = false;
            }

            PlayOneShotSafe(_weightClunkClip, 0.82f);
            MansionNoiseBus.Emit(transform.position, MansionSoundType.ObjectDrop, gameObject, radiusOverride: 6.5f);
            player.ShowToast("Đã treo Quả Tạ Đồng! Quả lắc bắt đầu chạy — hãy mở cửa mặt đồng hồ để chỉnh kim.", 3.8f);
        }

        // ------------------------------------------------------------------
        // Stage 2: Real-Time 12-Step Dial Puzzle Interaction
        // ------------------------------------------------------------------
        public string GetDialPrompt(MansionTestPlayer player)
        {
            if (!EnablePuzzleMode) return "";
            if (IsSolved) return "Đồng hồ đã mở khóa ngăn bí mật phía dưới";
            if (!WeightInstalled) return "[E] Kiểm tra mặt đồng hồ (Kim bị kẹt)";
            return "[E] Chỉnh kim đồng hồ";
        }

        public void InteractDial(MansionTestPlayer player)
        {
            if (!EnablePuzzleMode || player == null) return;

            if (IsSolved)
            {
                player.ShowToast("Kim đồng hồ đã khóa ở 09:20 — kiểm tra ngăn bí mật phía dưới chân đồng hồ!", 3.0f);
                return;
            }

            if (!WeightInstalled)
            {
                PlayOneShotSafe(_jammedClip, 0.65f);
                player.ShowToast("Kim đồng hồ bị kẹt cứng! Bên dưới thân đồng hồ đang thiếu quả tạ đồng ở giữa.", 3.5f);
                return;
            }

            // Smoothly swing Hood glass door open automatically if it's still shut so the dial is crystal clear
            if (HoodDoorPart != null && !HoodDoorPart.IsOpen)
                HoodDoorPart.Interact(player);

            _activePlayer = player;
            IsInFocus = true;
            EditingHourHand = true;
            _idleSinceLastStep = 0f;
            _autoCheckArmed = false;

            EnsureDialInspectFillLight(true);
            player.EnterClockPuzzle(this);
            UpdateActiveHandHighlight();
        }

        public void OnExitPuzzleFocus()
        {
            IsInFocus = false;
            _activePlayer = null;
            _autoCheckArmed = false;
            EnsureDialInspectFillLight(false);
            ClearHandHighlight(_hourRenderers);
            ClearHandHighlight(_minuteRenderers);
        }

        private void EnsureDialInspectFillLight(bool active)
        {
            if (active && _dialInspectFillLight == null)
            {
                Vector3 dialWorld = DialFocusAnchor != null
                    ? DialFocusAnchor.position
                    : (HourHandPivot != null ? HourHandPivot.position : transform.position + Vector3.up * 2.25f + transform.forward * 0.45f);

                GameObject fillGo = new GameObject("DialInspectFillLight");
                fillGo.transform.SetParent(transform, true);
                // Placed straight in front of the dial (clear of left-hinged Door_Hood!) with NO shadows -> even warm lighting over all 12 Roman numerals!
                fillGo.transform.position = dialWorld + transform.forward * 0.36f - transform.right * 0.03f;

                _dialInspectFillLight = fillGo.AddComponent<Light>();
                _dialInspectFillLight.type = LightType.Point;
                _dialInspectFillLight.color = new Color(1.0f, 0.90f, 0.72f);
                _dialInspectFillLight.intensity = 0.72f;
                _dialInspectFillLight.range = 1.50f;
                _dialInspectFillLight.shadows = LightShadows.None;
            }

            if (_dialInspectFillLight != null)
                _dialInspectFillLight.enabled = active;
        }

        /// <summary>
        /// Computes a clean, unobstructed real-time camera pose focused squarely on the Roman dial
        /// (shifted slightly AWAY from the left-hinged Door_Hood so the open wooden door frame never blocks or shadows the dial!).
        /// </summary>
        public void GetPuzzleCameraPose(out Vector3 camPos, out Quaternion camRot)
        {
            Vector3 dialWorld = DialFocusAnchor != null
                ? DialFocusAnchor.position
                : (HourHandPivot != null ? HourHandPivot.position : transform.position + Vector3.up * 2.25f + transform.forward * 0.45f);

            // Clean straight-on close-up (0.74m forward, slight 5cm shift away from left-hinged Door_Hood!)
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            camPos = dialWorld + forward * 0.74f - right * 0.05f;
            camRot = Quaternion.LookRotation((dialWorld - camPos).normalized, Vector3.up);
        }

        /// <summary>
        /// Called every frame by MansionTestPlayer while in real-time clock puzzle focus (Time.timeScale stays 1.0!).
        /// </summary>
        public void UpdatePuzzleInput(Keyboard kb, Mouse mouse)
        {
            if (!IsInFocus || IsSolved) return;

            // Instant exit on Esc or Right Click so player can turn and flee if Doctor footsteps approach!
            bool exitPressed = (kb != null && kb.escapeKey.wasPressedThisFrame)
                               || (mouse != null && mouse.rightButton.wasPressedThisFrame);
            if (exitPressed)
            {
                _activePlayer?.ExitClockPuzzle();
                return;
            }

            if (kb == null) return;

            // Switch between Hour Hand & Minute Hand: W / S / Tab / Up / Down
            if (kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ||
                kb.tabKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
            {
                EditingHourHand = !EditingHourHand;
                PlayOneShotSafe(_tickClip, 0.42f);
                UpdateActiveHandHighlight();
            }

            // Step active hand in 12 discrete 30-deg increments: A/Q/Left = CCW (-1), D/E/Right = CW (+1)
            int delta = 0;
            if (kb.dKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                delta = 1;
            else if (kb.aKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                delta = -1;

            if (delta != 0)
            {
                if (EditingHourHand)
                    CurrentHourStep = (CurrentHourStep + delta + 12) % 12;
                else
                    CurrentMinuteStep = (CurrentMinuteStep + delta + 12) % 12;

                _idleSinceLastStep = 0f;
                _autoCheckArmed = true;
                PlayOneShotSafe(_gearClickClip, 0.68f, Random.Range(0.95f, 1.06f));
            }

            // Manual confirm: Space or Enter
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                if (IsTargetTimeMatched())
                {
                    _autoCheckArmed = false;
                    TriggerSolveSequence();
                }
                else
                {
                    PlayOneShotSafe(_jammedClip, 0.62f);
                    _activePlayer?.ShowToast($"Chưa khớp mốc giờ... (Đang chỉnh {FormatDisplayTime()})", 1.8f);
                }
            }
        }

        private bool IsTargetTimeMatched()
        {
            return CurrentHourStep == TargetHourStep && CurrentMinuteStep == TargetMinuteStep;
        }

        private string FormatDisplayTime()
        {
            int h = CurrentHourStep == 0 ? 12 : CurrentHourStep;
            int m = CurrentMinuteStep * 5;
            return $"{h:00}:{m:00} ({RomanNumerals[CurrentHourStep]} / {RomanNumerals[CurrentMinuteStep]})";
        }

        // ------------------------------------------------------------------
        // Stage 3: Solve Climax — Secret_Door Pops Open + 3 Chimes Audio Lure!
        // ------------------------------------------------------------------
        private void TriggerSolveSequence()
        {
            if (IsSolved) return;
            IsSolved = true;

            MansionTestPlayer solver = _activePlayer;
            solver?.ExitClockPuzzle();

            // Snap hands crisply onto exact 09:20
            _hourDisplayAngle = GetStepAngleDeg(TargetHourStep);
            _minuteDisplayAngle = GetStepAngleDeg(TargetMinuteStep);
            ApplyDiscreteHandRotationsImmediate();

            StartCoroutine(SolveClimaxRoutine(solver));
        }

        private IEnumerator SolveClimaxRoutine(MansionTestPlayer solver)
        {
            // Beat 1 (t = 0.0s): Heavy mechanical lock release + Chime #1 + organic wooden door creak as Secret_Door swings open!
            PlayOneShotSafe(_latchPopClip, 0.85f);
            AudioClip creakToPlay = CustomSecretDoorCreakClip != null ? CustomSecretDoorCreakClip : _secretCreakClip;
            AudioClip chimeToPlay = CustomChimeClip != null ? CustomChimeClip : _chimeClip;
            PlayOneShotSafe(creakToPlay, 0.82f);
            PlayOneShotSafe(chimeToPlay, ChimeVolume, 1.0f);
            LockSecretCompartment(false);

            yield return new WaitForSeconds(0.45f);
            if (solver != null)
                solver.ShowToast("Ngăn bí mật dưới đáy đồng hồ đã bật mở! Tiếng chuông vừa vang khắp hành lang...", 4.2f);

            // Beat 2 (t = ~1.22s): Chime #2 + Loud Audio Lure -> gives player fair 2.5-3s to snatch Key_Mother & hide/run!
            yield return new WaitForSeconds(Mathf.Max(0.2f, ChimeIntervalSeconds - 0.45f));
            PlayOneShotSafe(chimeToPlay, ChimeVolume, 0.992f);

            MansionNoiseBus.Emit(transform.position, MansionSoundType.PocketWatch, gameObject, radiusOverride: ChimeNoiseRadius);
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.EmitNoise(transform.position, ChimeNoiseRadius);

            // Beat 3 (t = ~2.44s): Final deep chime resonance + reinforcement lure pulse
            yield return new WaitForSeconds(ChimeIntervalSeconds);
            PlayOneShotSafe(chimeToPlay, ChimeVolume * 0.92f, 0.985f);
            MansionNoiseBus.Emit(transform.position, MansionSoundType.PocketWatch, gameObject, radiusOverride: ChimeNoiseRadius * 0.8f);
        }

        // ------------------------------------------------------------------
        // Subtle Real-Time Puzzle HUD & Active Hand Brass Glow
        // ------------------------------------------------------------------
        public void DrawPuzzleHud()
        {
            if (!IsInFocus) return;
            EnsureHudAssets();

            // Very light outer edge vignette (keeps the entire Roman dial & surrounding frame bright and legible!)
            if (_hudVignetteTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.28f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _hudVignetteTex, ScaleMode.StretchToFill);
            }

            // Sleek bottom control strip lifted cleanly above bottom edge so neither line is ever clipped
            float bw = Mathf.Min(720f, Screen.width - 40f);
            float bh = 78f;
            float bx = (Screen.width - bw) * 0.5f;
            float by = Screen.height - bh - 48f;

            if (_hudBarBgTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(bx, by, bw, bh), _hudBarBgTex, ScaleMode.StretchToFill);
            }

            string hourTag = EditingHourHand
                ? $"<color=#FFD76A>▶ KIM GIỜ: {RomanNumerals[CurrentHourStep]}</color>"
                : $"<color=#9EA4AE>KIM GIỜ: {RomanNumerals[CurrentHourStep]}</color>";
            string minTag = !EditingHourHand
                ? $"<color=#FFD76A>▶ KIM PHÚT: {RomanNumerals[CurrentMinuteStep]}</color>"
                : $"<color=#9EA4AE>KIM PHÚT: {RomanNumerals[CurrentMinuteStep]}</color>";

            int dispH = CurrentHourStep == 0 ? 12 : CurrentHourStep;
            int dispM = CurrentMinuteStep * 5;
            string topLine = $"{hourTag}     |     {minTag}     <color=#E6D6B4>({dispH:00}:{dispM:00})</color>";

            GUI.color = Color.white;
            GUI.Label(new Rect(bx, by + 10f, bw, 30f), topLine, _hudTimeStyle);

            GUI.color = new Color(0.88f, 0.89f, 0.92f, 0.96f);
            GUI.Label(new Rect(bx, by + 44f, bw, 24f),
                "[A / D] Xoay kim (30°)   •   [W / S / Tab] Đổi kim   •   [Space] Xác nhận   •   [Chuột phải / Esc] Thoát",
                _hudHintStyle);
            GUI.color = Color.white;
        }

        private void EnsureHudAssets()
        {
            if (_hudTimeStyle == null)
            {
                _hudTimeStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
            }
            if (_hudHintStyle == null)
            {
                _hudHintStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Normal
                };
            }
            if (_hudTitleStyle == null)
            {
                _hudTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
            }
            if (_hudBarBgTex == null)
            {
                _hudBarBgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _hudBarBgTex.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.06f, 0.78f));
                _hudBarBgTex.Apply();
            }
            if (_hudVignetteTex == null)
            {
                const int sz = 128;
                _hudVignetteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                _hudVignetteTex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    float dy = ((y + 0.5f) / sz - 0.5f) * 2f;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = ((x + 0.5f) / sz - 0.5f) * 2f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float edge = Mathf.SmoothStep(0.68f, 1.38f, r);
                        px[y * sz + x] = new Color32(6, 5, 8, (byte)Mathf.Clamp(Mathf.RoundToInt(edge * 215f), 0, 255));
                    }
                }
                _hudVignetteTex.SetPixels32(px);
                _hudVignetteTex.Apply();
            }
        }

        private void UpdateActiveHandHighlight()
        {
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 5.2f);
            // Multiply _BaseColor ONLY via MaterialPropertyBlock (NEVER call r.material.EnableKeyword("_EMISSION") at runtime
            // because URP's _ALPHATEST_ON + _EMISSION variant can trigger the cyan shader-compilation placeholder box!).
            // Multiplying dark bronze hand RGB by warm HDR gold brightens ONLY the cutout hand silhouette while keeping alpha=0 invisible!
            Color activeTint = new Color(4.6f * pulse, 3.3f * pulse, 1.05f * pulse, 1f);
            Color inactiveTint = new Color(0.70f, 0.70f, 0.70f, 1f);
            ApplyHandHighlight(_hourRenderers, EditingHourHand ? activeTint : inactiveTint);
            ApplyHandHighlight(_minuteRenderers, !EditingHourHand ? activeTint : inactiveTint);
        }

        private void ApplyHandHighlight(Renderer[] renderers, Color baseTint)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_highlightMpb);
                _highlightMpb.SetColor("_BaseColor", baseTint);
                r.SetPropertyBlock(_highlightMpb);
            }
        }

        private void ClearHandHighlight(Renderer[] renderers)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].SetPropertyBlock(null);
            }
        }

        // ------------------------------------------------------------------
        // Procedural Mechanical & Cathedral Chime Audio Synthesis
        // ------------------------------------------------------------------
        private void SetupProceduralAudio()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = 1f;
            _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _audioSource.minDistance = 1.8f;
            _audioSource.maxDistance = Mathf.Max(14f, MaxHearingDistance);
            _audioSource.volume = 1f;
            _audioSource.dopplerLevel = 0f;

            // Dedicated AudioSource positioned at Pendulum height (Y~1.3m) so tick-tock is crisp anywhere in the Dining Room
            // and never gets pitch-shifted by chimes/creaks!
            GameObject tickGo = new GameObject("ClockTickAudio");
            tickGo.transform.SetParent(transform, false);
            tickGo.transform.localPosition = PendulumPivot != null ? PendulumPivot.localPosition : new Vector3(0f, 1.45f, 0.30f);
            _tickAudioSource = tickGo.AddComponent<AudioSource>();
            _tickAudioSource.playOnAwake = false;
            _tickAudioSource.loop = false;
            _tickAudioSource.spatialBlend = 1f;
            _tickAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _tickAudioSource.minDistance = 1.6f;
            _tickAudioSource.maxDistance = Mathf.Max(14f, MaxHearingDistance);
            _tickAudioSource.volume = 1f;
            _tickAudioSource.dopplerLevel = 0f;

            _tickClip        = CreateClickClip("Clock_Tick",      1180f, 310f, 42f, 0.095f);
            _tockClip        = CreateClickClip("Clock_Tock",       920f, 245f, 38f, 0.095f);
            _gearClickClip  = CreateClickClip("Clock_GearStep",  1650f, 520f, 58f, 0.070f);
            _jammedClip     = CreateClickClip("Clock_Jammed",     280f, 130f, 28f, 0.110f);
            _weightClunkClip = CreateClickClip("Clock_WeightClunk", 420f, 165f, 16f, 0.220f);
            _latchPopClip    = CreateClickClip("Clock_LatchPop",    760f, 210f, 22f, 0.160f);
            _secretCreakClip = CreateWoodCreakClip("Clock_SecretDoorCreak");
            _chimeClip       = CreateCathedralChimeClip("Clock_Chime_Deep");
        }

        private void PlayOneShotSafe(AudioClip clip, float volume, float pitch = 1f)
        {
            if (_audioSource == null || clip == null) return;
            _audioSource.pitch = pitch;
            _audioSource.PlayOneShot(clip, volume);
        }

        private static AudioClip CreateClickClip(string clipName, float primaryHz, float woodBodyHz, float decay, float durSec)
        {
            const int sampleRate = 22050;
            int length = Mathf.RoundToInt(sampleRate * durSec);
            float[] data = new float[length];

            uint seed = (uint)(primaryHz * 13f);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float fastEnv = Mathf.Exp(-t * decay * 1.9f);
                float bodyEnv = Mathf.Exp(-t * decay * 0.65f);

                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed & 0xFFFF) / 32768f) - 1f;

                float click = Mathf.Sin(2f * Mathf.PI * primaryHz * t) * 0.50f * fastEnv;
                float wood  = Mathf.Sin(2f * Mathf.PI * woodBodyHz * t) * 0.42f * bodyEnv;
                float snap  = noise * 0.25f * Mathf.Exp(-t * 190f);

                data[i] = Mathf.Clamp((click + wood + snap) * 0.78f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCathedralChimeClip(string clipName)
        {
            const int sampleRate = 22050;
            const float durSec = 2.6f;
            int length = Mathf.RoundToInt(sampleRate * durSec);
            float[] data = new float[length];

            // Deep antique Westminster-style bronze clock gong (fundamental 146.8 Hz D3 + classic bell partials)
            const float f0 = 146.83f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float attack = Mathf.Clamp01(t / 0.012f);

                float hum      = Mathf.Sin(2f * Mathf.PI * (f0 * 0.5f) * t)  * 0.34f * Mathf.Exp(-t * 1.05f);
                float prime    = Mathf.Sin(2f * Mathf.PI * f0 * t)           * 0.52f * Mathf.Exp(-t * 1.55f);
                float minor3rd = Mathf.Sin(2f * Mathf.PI * (f0 * 1.189f) * t) * 0.26f * Mathf.Exp(-t * 2.35f);
                float fifth    = Mathf.Sin(2f * Mathf.PI * (f0 * 1.498f) * t) * 0.18f * Mathf.Exp(-t * 3.10f);
                float nominal  = Mathf.Sin(2f * Mathf.PI * (f0 * 2.0f) * t)   * 0.22f * Mathf.Exp(-t * 4.20f);
                float strike   = Mathf.Sin(2f * Mathf.PI * (f0 * 4.15f) * t)  * 0.18f * Mathf.Exp(-t * 18.0f);

                data[i] = Mathf.Clamp((hum + prime + minor3rd + fifth + nominal + strike) * attack * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Physical stick-slip dry wood creak synthesizer:
        /// Irregular micro-snaps (24..58 clicks/sec with organic timing jitter, ZERO musical sine oscillators!)
        /// exciting three damped wooden-cabinet bandpass resonators (240 Hz, 680 Hz, 1650 Hz) + subtle wood stop thud.
        /// </summary>
        private static AudioClip CreateWoodCreakClip(string clipName)
        {
            const int sampleRate = 22050;
            const float durSec = 0.88f;
            int length = Mathf.RoundToInt(sampleRate * durSec);
            float[] data = new float[length];

            uint seed = 0x7A3C1954u;
            System.Func<float> nextRand = () =>
            {
                seed = seed * 1664525u + 1013904223u;
                return ((seed >> 8) & 0xFFFF) / 65535f;
            };

            // 1. Generate irregular dry wood stick-slip excitation pulse train (NO periodic synth buzz!)
            float[] exc = new float[length];
            int cursor = (int)(sampleRate * 0.05f);
            while (cursor < length - (int)(sampleRate * 0.14f))
            {
                float u = (float)cursor / length;
                // Natural two-burst hinge tension: initial slow stiff sticks -> tiny pause -> quicker trailing sticks
                bool inPause = (u > 0.42f && u < 0.50f);
                if (!inPause)
                {
                    float amp = (0.45f + 0.55f * nextRand()) * Mathf.Sin(Mathf.Clamp01(u / 0.86f) * Mathf.PI);
                    float sign = nextRand() > 0.5f ? 1f : -1f;
                    // Short 4-sample wooden micro-snap impulse
                    for (int k = 0; k < 4 && cursor + k < length; k++)
                        exc[cursor + k] += sign * amp * (1f - k * 0.25f);
                }

                // Organic jittered inter-click spacing (slow -> faster -> slower as door eases to open stop)
                float baseRateHz = u < 0.45f
                    ? Mathf.Lerp(26f, 44f, u / 0.45f)
                    : Mathf.Lerp(56f, 22f, (u - 0.45f) / 0.55f);
                float jitter = 0.72f + nextRand() * 0.62f;
                int step = Mathf.Max(140, Mathf.RoundToInt((sampleRate / baseRateHz) * jitter));
                cursor += step;
            }

            // Add subtle continuous dry wood rub noise + final muffled wooden door stop thud at u=0.88
            int thudIdx = (int)(sampleRate * 0.78f);
            for (int i = 0; i < length; i++)
            {
                float u = (float)i / length;
                float rubEnv = Mathf.Sin(Mathf.Clamp01(u / 0.85f) * Mathf.PI);
                exc[i] += (nextRand() * 2f - 1f) * 0.045f * rubEnv;
                if (i >= thudIdx && i < thudIdx + 12)
                    exc[i] += (1f - (i - thudIdx) / 12f) * 0.65f;
            }

            // 2. Push excitation through 3 physical resonant wood-body biquad bandpass filters (hollow cabinet modes!)
            ApplyBandpassAccum(exc, data, sampleRate, freqHz: 245f,  q: 6.5f, gain: 0.72f); // hollow cabinet cavity
            ApplyBandpassAccum(exc, data, sampleRate, freqHz: 690f,  q: 8.5f, gain: 0.58f); // dry hardwood grain resonance
            ApplyBandpassAccum(exc, data, sampleRate, freqHz: 1620f, q: 5.5f, gain: 0.26f); // rusty pin scrape detail

            // Normalize cleanly with soft headroom
            float peak = 0.001f;
            for (int i = 0; i < length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float norm = 0.85f / peak;
            for (int i = 0; i < length; i++) data[i] = Mathf.Clamp(data[i] * norm, -1f, 1f);

            AudioClip clip = AudioClip.Create(clipName, length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void ApplyBandpassAccum(float[] input, float[] output, int sampleRate, float freqHz, float q, float gain)
        {
            float w0 = 2f * Mathf.PI * freqHz / sampleRate;
            float cosW0 = Mathf.Cos(w0);
            float alpha = Mathf.Sin(w0) / (2f * q);

            float b0 = alpha;
            float b2 = -alpha;
            float a0 = 1f + alpha;
            float a1 = -2f * cosW0;
            float a2 = 1f - alpha;

            float invA0 = 1f / a0;
            b0 *= invA0; b2 *= invA0; a1 *= invA0; a2 *= invA0;

            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            for (int i = 0; i < input.Length; i++)
            {
                float x0 = input[i];
                float y0 = b0 * x0 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x0;
                y2 = y1; y1 = y0;
                output[i] += y0 * gain;
            }
        }

        private void OnDestroy()
        {
            if (_tickClip != null) Destroy(_tickClip);
            if (_tockClip != null) Destroy(_tockClip);
            if (_gearClickClip != null) Destroy(_gearClickClip);
            if (_jammedClip != null) Destroy(_jammedClip);
            if (_weightClunkClip != null) Destroy(_weightClunkClip);
            if (_latchPopClip != null) Destroy(_latchPopClip);
            if (_secretCreakClip != null) Destroy(_secretCreakClip);
            if (_chimeClip != null) Destroy(_chimeClip);
            if (_hudVignetteTex != null) Destroy(_hudVignetteTex);
            if (_hudBarBgTex != null) Destroy(_hudBarBgTex);
        }
    }
}

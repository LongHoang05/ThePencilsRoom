using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TangleUntangler
{
    public enum CleanTool
    {
        Pliers = 0,
        Scanner = 1
    }

    /// <summary>
    /// First-person CleanWire technician controller using Unity Input System.
    /// Supports hold-to-pull tension cutting, layered tangle validation, breaker switches,
    /// recycler drop-off, portable ladder climbing, and scanner pulses.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement & Climbing")]
        public float MoveSpeed = 5.6f;
        public float ClimbSpeed = 3.4f;
        public float JumpHeight = 1.15f;
        public float Gravity = -18f;
        public float LookSensitivity = 0.14f;

        [Header("Interaction")]
        public float BaseCutRange = 4.0f;
        public float BaseScanRange = 9.5f;
        public float BaseScanRadius = 2.6f;
        public float BasePullTime = 0.40f;

        [Header("Runtime Refs")]
        public Transform CameraRig;
        public Transform PliersPivot;
        public Transform ScannerPivot;
        public Transform SpoolTarget;

        public CableStrand HoveredCable { get; private set; }
        public LadderClimbable HoveredLadder { get; private set; }
        public BreakerSwitch HoveredBreaker { get; private set; }
        public RecyclerStation HoveredRecycler { get; private set; }
        public LadderClimbable ActiveLadder { get; private set; }
        public LadderClimbable CarriedLadder { get; private set; }
        public bool IsClimbing => ActiveLadder != null;
        public CleanTool ActiveTool { get; private set; } = CleanTool.Pliers;
        public float PullProgress { get; private set; }

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private float _bobPhase;
        private float _climbStepAccum;
        private float _shakeTime;
        private float _shakeAmp;
        private Vector3 _camBaseLocalPos;
        private Vector3 _pliersBasePos;
        private Vector3 _scannerBasePos;
        private bool _isCuttingAnim;
        private bool _isScanningAnim;
        private CableStrand _pullTarget;
        private float _pullElapsed;
        private float _tensionTickTimer;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraRig == null && Camera.main != null)
                CameraRig = Camera.main.transform;

            if (CameraRig != null)
                _camBaseLocalPos = CameraRig.localPosition;
            if (PliersPivot != null)
                _pliersBasePos = PliersPivot.localPosition;
            if (ScannerPivot != null)
                _scannerBasePos = ScannerPivot.localPosition;

            _yaw = transform.eulerAngles.y;
            SelectTool(CleanTool.Pliers);
        }

        public void ResetToSpawn(Vector3 pos, float yaw)
        {
            CancelPull();
            ActiveLadder = null;
            if (CarriedLadder != null)
            {
                CarriedLadder.SetCarriedState(false);
                CarriedLadder = null;
            }
            if (_cc != null) _cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _yaw = yaw;
            _pitch = 4f;
            _verticalVel = 0f;
            if (CameraRig != null)
                CameraRig.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            if (_cc != null) _cc.enabled = true;
        }

        private void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing)
            {
                CancelPull();
                ClearHover();
                return;
            }

            HandleLook();
            HandleLadderAndMovement();
            HandleToolSelection();
            UpdateHoverRaycast();
            HandleActionInputs();
            UpdateHeldToolMotion();
        }

        private void HandleLook()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * LookSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * LookSensitivity, -80f, 80f);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (CameraRig != null)
                    CameraRig.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleLadderAndMovement()
        {
            var kb = Keyboard.current;
            float forwardInput = 0f;
            float strafeInput = 0f;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) forwardInput += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) forwardInput -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) strafeInput += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) strafeInput -= 1f;
            }

            if (!IsClimbing && CarriedLadder == null && forwardInput > 0.1f)
            {
                var ladders = FindObjectsByType<LadderClimbable>();
                foreach (var lad in ladders)
                {
                    if (lad != null && lad.IsPlayerNearClimbZone(transform.position))
                    {
                        Vector3 toLad = (lad.transform.position - transform.position);
                        toLad.y = 0f;
                        if (Vector3.Dot(transform.forward, toLad.normalized) > 0.25f)
                        {
                            StartClimbing(lad);
                            break;
                        }
                    }
                }
            }

            if (IsClimbing)
            {
                HandleClimbingMovement(forwardInput, strafeInput, kb);
                return;
            }

            Vector2 moveInput = new Vector2(strafeInput, forwardInput);
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            Vector3 move = (transform.right * moveInput.x + transform.forward * moveInput.y) * MoveSpeed;
            if (_cc.isGrounded && _verticalVel < 0f)
                _verticalVel = -2f;

            if (_cc.isGrounded && kb != null && kb.spaceKey.wasPressedThisFrame)
                _verticalVel = Mathf.Sqrt(JumpHeight * -2f * Gravity);

            _verticalVel += Gravity * Time.deltaTime;
            move.y = _verticalVel;
            _cc.Move(move * Time.deltaTime);

            float horizSpeed = new Vector2(_cc.velocity.x, _cc.velocity.z).magnitude;
            float speedN = Mathf.Clamp01(horizSpeed / MoveSpeed);
            Vector3 bobOffset = Vector3.zero;
            if (_cc.isGrounded && speedN > 0.05f)
            {
                _bobPhase += Time.deltaTime * Mathf.Lerp(4f, 10.5f, speedN);
                bobOffset = new Vector3(Mathf.Cos(_bobPhase * 0.5f) * 0.025f, Mathf.Sin(_bobPhase) * 0.042f, 0f) * speedN;
            }
            else
            {
                bobOffset = new Vector3(0f, Mathf.Sin(Time.time * 1.8f) * 0.008f, 0f);
            }

            ApplyCameraShakeAndOffset(bobOffset);
        }

        private void HandleClimbingMovement(float forwardInput, float strafeInput, Keyboard kb)
        {
            if (ActiveLadder == null)
                return;

            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                _verticalVel = Mathf.Sqrt(JumpHeight * 0.85f * -2f * Gravity);
                StopClimbing();
                return;
            }

            Vector3 bot = ActiveLadder.GetBottomWorldPos();
            Vector3 top = ActiveLadder.GetTopWorldPos();
            Vector3 axis = top - bot;
            float ladderLen = Mathf.Max(0.5f, axis.magnitude);
            Vector3 axisDir = axis / ladderLen;

            ActiveLadder.GetClosestClimbPoint(transform.position, out float normH);
            if (normH <= 0.04f && forwardInput < -0.1f)
            {
                StopClimbing();
                return;
            }

            Vector3 climbMove = axisDir * (forwardInput * ClimbSpeed);
            Vector3 targetPos = Vector3.Lerp(bot, top, normH);
            Vector3 alignDelta = new Vector3(targetPos.x - transform.position.x, 0f, targetPos.z - transform.position.z);
            Vector3 totalStep = (climbMove + alignDelta * 4f + transform.right * (strafeInput * 0.6f)) * Time.deltaTime;

            Vector3 nextPos = transform.position + totalStep;
            float maxY = top.y + 0.35f;
            float minY = bot.y + 0.02f;
            if (nextPos.y > maxY) totalStep.y = maxY - transform.position.y;
            if (nextPos.y < minY) totalStep.y = minY - transform.position.y;

            _verticalVel = 0f;
            _cc.Move(totalStep);

            if (Mathf.Abs(forwardInput) > 0.1f)
            {
                _climbStepAccum += Mathf.Abs(forwardInput) * ClimbSpeed * Time.deltaTime;
                if (_climbStepAccum >= 0.42f)
                {
                    _climbStepAccum = 0f;
                    SynthAudio.Instance?.PlayLadderStep();
                }
            }

            Vector3 climbBob = new Vector3(0f, Mathf.Sin(_climbStepAccum * 14f) * 0.018f, 0f);
            ApplyCameraShakeAndOffset(climbBob);

            if (!ActiveLadder.IsPlayerNearClimbZone(transform.position))
                StopClimbing();
        }

        public void StartClimbing(LadderClimbable ladder)
        {
            if (ladder == null) return;
            ActiveLadder = ladder;
            _verticalVel = 0f;
            _climbStepAccum = 0f;
            SynthAudio.Instance?.PlayLadderStep();
        }

        public void StopClimbing()
        {
            ActiveLadder = null;
        }

        private void ApplyCameraShakeAndOffset(Vector3 baseOffset)
        {
            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.deltaTime;
                baseOffset += Random.insideUnitSphere * _shakeAmp;
            }
            if (CameraRig != null)
                CameraRig.localPosition = Vector3.Lerp(CameraRig.localPosition, _camBaseLocalPos + baseOffset, Time.deltaTime * 14f);
        }

        private void HandleToolSelection()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectTool(CleanTool.Pliers);
                if (kb.digit2Key.wasPressedThisFrame) SelectTool(CleanTool.Scanner);
                if (kb.fKey.wasPressedThisFrame)
                {
                    SelectTool(ActiveTool == CleanTool.Pliers ? CleanTool.Scanner : CleanTool.Pliers);
                    TriggerScanPulse();
                }
            }
            if (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f)
            {
                SelectTool(ActiveTool == CleanTool.Pliers ? CleanTool.Scanner : CleanTool.Pliers);
            }
        }

        public void SelectTool(CleanTool tool)
        {
            CancelPull();
            ActiveTool = tool;
            RefreshToolVisibility();
            SynthAudio.Instance?.PlayUiClick();
            GameLoop.Instance?.NotifyHudChanged();
        }

        public void RefreshToolVisibility()
        {
            bool show = GameLoop.Instance != null && (GameLoop.Instance.State == GameState.Playing || GameLoop.Instance.State == GameState.Paused);
            if (PliersPivot != null) PliersPivot.gameObject.SetActive(show && ActiveTool == CleanTool.Pliers);
            if (ScannerPivot != null) ScannerPivot.gameObject.SetActive(show && ActiveTool == CleanTool.Scanner);
        }

        private void UpdateHoverRaycast()
        {
            if (CameraRig == null) return;
            float range = ActiveTool == CleanTool.Scanner ? GetEffectiveScanRange() : GetEffectiveCutRange();

            CableStrand hitCable = null;
            LadderClimbable hitLadder = null;
            BreakerSwitch hitBreaker = null;
            RecyclerStation hitRecycler = null;

            if (Physics.Raycast(CameraRig.position, CameraRig.forward, out RaycastHit hit, Mathf.Max(range, 4.8f)))
            {
                hitBreaker = hit.collider.GetComponentInParent<BreakerSwitch>();
                hitRecycler = hit.collider.GetComponentInParent<RecyclerStation>();
                hitLadder = hit.collider.GetComponentInParent<LadderClimbable>();
                if (hit.distance <= range)
                    hitCable = hit.collider.GetComponent<CableStrand>();
            }

            if (hitCable == null)
            {
                if (Physics.SphereCast(CameraRig.position, 0.22f, CameraRig.forward, out RaycastHit sHit, range))
                    hitCable = sHit.collider.GetComponent<CableStrand>();
            }

            HoveredBreaker = hitBreaker;
            HoveredRecycler = hitRecycler;
            HoveredLadder = hitLadder;

            if (HoveredCable != hitCable)
            {
                if (HoveredCable != null) HoveredCable.SetHighlighted(false);
                HoveredCable = hitCable;
                if (HoveredCable != null) HoveredCable.SetHighlighted(true);
            }
        }

        private void ClearHover()
        {
            if (HoveredCable != null)
            {
                HoveredCable.SetHighlighted(false);
                HoveredCable = null;
            }
            HoveredLadder = null;
            HoveredBreaker = null;
            HoveredRecycler = null;
        }

        private void HandleActionInputs()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    return;
                }

                if (ActiveTool == CleanTool.Scanner)
                {
                    TriggerScanPulse();
                    return;
                }

                // Instant reactions when trying to cut invalid cables
                if (HoveredCable != null)
                {
                    if (!CanBeginPull(HoveredCable))
                    {
                        HandleInvalidCutAttempt(HoveredCable);
                        return;
                    }
                }
                else
                {
                    StartCoroutine(PlayPliersSnapAnim());
                }
            }

            if (mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked && ActiveTool == CleanTool.Pliers)
            {
                UpdatePullHold();
            }
            else if (_pullTarget != null)
            {
                CancelPull();
            }

            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                TriggerScanPulse();
            }

            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                HandleInteractE();
            }
        }

        private bool CanBeginPull(CableStrand cable)
        {
            if (cable == null || cable.CurrentStatus != CableStatus.Inactive) return false;
            if (cable.IsBlocked()) return false;
            if (GameLoop.Instance != null && GameLoop.Instance.IsBagFull()) return false;
            return true;
        }

        private void HandleInvalidCutAttempt(CableStrand cable)
        {
            StartCoroutine(PlayPliersSnapAnim());
            if (cable.CurrentStatus == CableStatus.Unknown)
            {
                GameLoop.Instance?.ShowToast("Dây chưa quét! Bấm [Chuột phải] hoặc [F] để quét kiểm tra trước.", Palette.AccentAmber);
                SynthAudio.Instance?.PlayUiClick();
            }
            else if (cable.CurrentStatus == CableStatus.Active)
            {
                TriggerCameraShake(0.28f, 0.08f);
                SynthAudio.Instance?.PlayZap();
                GameLoop.Instance?.RegisterHazardMistake(cable.GetWorldMidpoint());
            }
            else if (cable.IsBlocked())
            {
                var blocker = cable.GetFirstBlocker();
                GameLoop.Instance?.ShowToast($"Dây bị chèn bởi {blocker.CableId}! Gỡ sợi ngoài trước.", Palette.AccentAmber);
                SynthAudio.Instance?.PlayUiClick();
            }
            else if (GameLoop.Instance != null && GameLoop.Instance.IsBagFull())
            {
                GameLoop.Instance.ShowToast("TÚI ĐÃ ĐẦY! Đem ra Máy Tái Chế CleanWire gần nhất ([E])!", Palette.AccentAmber);
                SynthAudio.Instance?.PlayUiClick();
            }
        }

        private void UpdatePullHold()
        {
            if (HoveredCable == null || !CanBeginPull(HoveredCable))
            {
                CancelPull();
                return;
            }

            if (_pullTarget != HoveredCable)
            {
                CancelPull();
                _pullTarget = HoveredCable;
                _pullElapsed = 0f;
                _tensionTickTimer = 0f;
            }

            float pullDuration = GetEffectivePullTime();
            _pullElapsed += Time.deltaTime;
            PullProgress = Mathf.Clamp01(_pullElapsed / pullDuration);
            _pullTarget.SetPullTension(PullProgress);

            _tensionTickTimer -= Time.deltaTime;
            if (_tensionTickTimer <= 0f)
            {
                _tensionTickTimer = 0.09f;
                SynthAudio.Instance?.PlayTensionTick(PullProgress);
            }

            if (PullProgress >= 1f)
            {
                var target = _pullTarget;
                CancelPull();
                TryCutCable(target);
            }
        }

        private void CancelPull()
        {
            if (_pullTarget != null)
            {
                _pullTarget.SetPullTension(0f);
                _pullTarget = null;
            }
            _pullElapsed = 0f;
            PullProgress = 0f;
        }

        public void HandleInteractE()
        {
            if (HoveredBreaker != null && !HoveredBreaker.IsPowerOff)
            {
                HoveredBreaker.FlipBreaker();
                return;
            }

            if (HoveredRecycler != null)
            {
                HoveredRecycler.TryDumpBag();
                return;
            }

            TryPickupOrPlaceLadder();
        }

        public void TryPickupOrPlaceLadder()
        {
            if (IsClimbing)
            {
                GameLoop.Instance?.ShowToast("Hãy nhảy xuống khỏi thang ([Space]) trước khi nhấc thang!", Palette.AccentAmber);
                return;
            }

            if (CarriedLadder == null)
            {
                if (HoveredLadder != null)
                {
                    CarriedLadder = HoveredLadder;
                    CarriedLadder.SetCarriedState(true);
                    CarriedLadder.transform.SetParent(CameraRig, false);
                    CarriedLadder.transform.localPosition = new Vector3(-0.48f, -0.42f, 0.85f);
                    CarriedLadder.transform.localRotation = Quaternion.Euler(14f, 8f, -12f);
                    CarriedLadder.transform.localScale = Vector3.one * 0.35f;
                    SynthAudio.Instance?.PlayLadderStep();
                    GameLoop.Instance?.ShowToast("Đang mang thang! Nhìn xuống đất/cột điện rồi bấm [E] để đặt.", Palette.AccentCyan);
                }
                return;
            }

            Vector3 placePos = transform.position + transform.forward * 1.9f;
            placePos.y = 0f;
            if (CameraRig != null && Physics.Raycast(CameraRig.position, CameraRig.forward, out RaycastHit hit, 5.5f))
                placePos = new Vector3(hit.point.x, 0f, hit.point.z);

            CarriedLadder.transform.SetParent(null, true);
            CarriedLadder.transform.localScale = Vector3.one;
            CarriedLadder.transform.position = placePos;
            Vector3 flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.forward;
            CarriedLadder.transform.rotation = Quaternion.LookRotation(flatFwd, Vector3.up) * Quaternion.Euler(CarriedLadder.LeanAngleDeg, 0f, 0f);
            CarriedLadder.SetCarriedState(false);
            CarriedLadder = null;
            SynthAudio.Instance?.PlayLadderPlace();
            GameLoop.Instance?.ShowToast("Đã đặt thang! Đi tới gần và bấm [W] để leo lên.", Palette.AccentGreen);
        }

        public void TryInteractPrimary()
        {
            if (ActiveTool == CleanTool.Scanner)
            {
                TriggerScanPulse();
                return;
            }
            if (HoveredCable != null)
                TryCutCable(HoveredCable);
            else
                StartCoroutine(PlayPliersSnapAnim());
        }

        public void TryCutCable(CableStrand cable)
        {
            if (cable == null || cable.CurrentStatus == CableStatus.Cut)
                return;

            if (!CanBeginPull(cable))
            {
                HandleInvalidCutAttempt(cable);
                return;
            }

            StartCoroutine(PlayPliersSnapAnim());
            CutSingleSafeCable(cable);

            int pliersLv = GameLoop.Instance != null ? GameLoop.Instance.Profile.PliersLevel : 1;
            if (pliersLv >= 3 && GameLoop.Instance != null && !GameLoop.Instance.IsBagFull())
            {
                var all = FindObjectsByType<CableStrand>();
                foreach (var other in all)
                {
                    if (other != cable && other.ClusterId == cable.ClusterId && other.CurrentStatus == CableStatus.Inactive && !other.IsBlocked())
                    {
                        CutSingleSafeCable(other);
                        break;
                    }
                }
            }
        }

        private void CutSingleSafeCable(CableStrand cable)
        {
            SynthAudio.Instance?.PlayCutSnap();
            SynthAudio.Instance?.PlaySpoolReel();
            TriggerCameraShake(0.11f, 0.028f);
            Vector3 burstPos = cable.GetWorldMidpoint();
            cable.TriggerCutAndSpool(SpoolTarget != null ? SpoolTarget : transform, () =>
            {
                GameLoop.Instance?.RegisterCableCollected(cable, burstPos);
            });
            if (HoveredCable == cable) HoveredCable = null;
        }

        public int TriggerScanPulse()
        {
            if (CameraRig == null) return 0;
            StartCoroutine(PlayScannerPulseAnim());
            SynthAudio.Instance?.PlayScan();

            float range = GetEffectiveScanRange();
            float radius = GetEffectiveScanRadius();
            Vector3 center = CameraRig.position + CameraRig.forward * (range * 0.55f);

            int revealed = 0;
            var all = FindObjectsByType<CableStrand>();
            foreach (var c in all)
            {
                if (c.CurrentStatus != CableStatus.Unknown) continue;
                float d = Vector3.Distance(c.GetWorldMidpoint(), center);
                float dCam = Vector3.Distance(c.GetWorldMidpoint(), CameraRig.position);
                if (d <= radius * 2.2f || dCam <= range * 0.90f)
                {
                    if (c.ScanReveal()) revealed++;
                }
            }

            if (revealed > 0)
                GameLoop.Instance?.ShowToast($"Kính quét phát hiện {revealed} dây cáp!", Palette.AccentCyan);
            else
                GameLoop.Instance?.ShowToast("Đã quét khu vực phía trước.", Palette.UiTextMuted);

            return revealed;
        }

        public float GetEffectivePullTime()
        {
            int lv = GameLoop.Instance != null ? GameLoop.Instance.Profile.PliersLevel : 1;
            return lv switch
            {
                1 => BasePullTime,
                2 => BasePullTime * 0.68f,
                _ => BasePullTime * 0.40f
            };
        }

        public float GetEffectiveCutRange()
        {
            int lv = GameLoop.Instance != null ? GameLoop.Instance.Profile.PliersLevel : 1;
            return BaseCutRange + (lv - 1) * 1.0f;
        }

        public float GetEffectiveScanRange()
        {
            int lv = GameLoop.Instance != null ? GameLoop.Instance.Profile.ScannerLevel : 1;
            return BaseScanRange + (lv - 1) * 2.5f;
        }

        public float GetEffectiveScanRadius()
        {
            int lv = GameLoop.Instance != null ? GameLoop.Instance.Profile.ScannerLevel : 1;
            return BaseScanRadius + (lv - 1) * 1.1f;
        }

        public void TriggerCameraShake(float duration, float amplitude)
        {
            _shakeTime = Mathf.Max(_shakeTime, duration);
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
        }

        private void UpdateHeldToolMotion()
        {
            float idle = Mathf.Sin(Time.time * 2.2f) * 0.008f;
            if (PliersPivot != null && !_isCuttingAnim && PliersPivot.gameObject.activeSelf)
            {
                Vector3 pullShake = PullProgress > 0.01f
                    ? new Vector3(Random.Range(-0.006f, 0.006f), Random.Range(-0.006f, 0.006f), -0.04f * PullProgress)
                    : Vector3.zero;
                PliersPivot.localPosition = _pliersBasePos + new Vector3(0f, idle, 0f) + pullShake;
            }
            if (ScannerPivot != null && !_isScanningAnim && ScannerPivot.gameObject.activeSelf)
                ScannerPivot.localPosition = _scannerBasePos + new Vector3(0f, idle, 0f);
        }

        private IEnumerator PlayPliersSnapAnim()
        {
            if (PliersPivot == null || _isCuttingAnim) yield break;
            _isCuttingAnim = true;
            yield return Ease.Tween(0.14f, t =>
            {
                float punch = Mathf.Sin(t * Mathf.PI);
                PliersPivot.localPosition = _pliersBasePos + new Vector3(0f, -0.02f * punch, 0.14f * punch);
                PliersPivot.localRotation = Quaternion.Euler(-16f * punch, 0f, 8f * punch);
            }, Ease.OutCubic, false);
            PliersPivot.localPosition = _pliersBasePos;
            PliersPivot.localRotation = Quaternion.identity;
            _isCuttingAnim = false;
        }

        private IEnumerator PlayScannerPulseAnim()
        {
            if (ScannerPivot == null || _isScanningAnim) yield break;
            _isScanningAnim = true;
            yield return Ease.Tween(0.20f, t =>
            {
                float punch = Mathf.Sin(t * Mathf.PI);
                ScannerPivot.localPosition = _scannerBasePos + new Vector3(0f, 0.05f * punch, 0.08f * punch);
            }, Ease.OutBack, false);
            ScannerPivot.localPosition = _scannerBasePos;
            _isScanningAnim = false;
        }
    }
}

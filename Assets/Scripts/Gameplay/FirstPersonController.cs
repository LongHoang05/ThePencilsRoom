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
    /// Includes procedural head-bob, idle breathing sway, held tool switching, scanning pulse, and safe/hazard cable interaction.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        public float MoveSpeed = 5.4f;
        public float JumpHeight = 1.15f;
        public float Gravity = -18f;
        public float LookSensitivity = 0.14f;

        [Header("Interaction")]
        public float BaseCutRange = 6.2f;
        public float BaseScanRange = 9.0f;
        public float BaseScanRadius = 2.2f;

        [Header("Runtime Refs")]
        public Transform CameraRig;
        public Transform PliersPivot;
        public Transform ScannerPivot;
        public Transform SpoolTarget;
        public CableStrand HoveredCable { get; private set; }
        public CleanTool ActiveTool { get; private set; } = CleanTool.Pliers;

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private float _bobPhase;
        private float _shakeTime;
        private float _shakeAmp;
        private Vector3 _camBaseLocalPos;
        private Vector3 _pliersBasePos;
        private Vector3 _scannerBasePos;
        private bool _isCuttingAnim;
        private bool _isScanningAnim;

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
                ClearHover();
                return;
            }

            HandleLook();
            HandleMovement();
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
                _pitch = Mathf.Clamp(_pitch - delta.y * LookSensitivity, -78f, 78f);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (CameraRig != null)
                    CameraRig.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleMovement()
        {
            var kb = Keyboard.current;
            Vector2 moveInput = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
            }
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            Vector3 move = (transform.right * moveInput.x + transform.forward * moveInput.y) * MoveSpeed;
            if (_cc.isGrounded && _verticalVel < 0f)
                _verticalVel = -2f;

            if (_cc.isGrounded && kb != null && kb.spaceKey.wasPressedThisFrame)
                _verticalVel = Mathf.Sqrt(JumpHeight * -2f * Gravity);

            _verticalVel += Gravity * Time.deltaTime;
            move.y = _verticalVel;
            _cc.Move(move * Time.deltaTime);

            // Procedural head-bob + camera shake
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

            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.deltaTime;
                bobOffset += Random.insideUnitSphere * _shakeAmp;
            }

            if (CameraRig != null)
                CameraRig.localPosition = Vector3.Lerp(CameraRig.localPosition, _camBaseLocalPos + bobOffset, Time.deltaTime * 14f);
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
            if (Physics.Raycast(CameraRig.position, CameraRig.forward, out RaycastHit hit, range))
            {
                hitCable = hit.collider.GetComponent<CableStrand>();
            }
            else
            {
                // Generous spherecast assist so thin cables feel responsive on PC & mobile
                if (Physics.SphereCast(CameraRig.position, 0.22f, CameraRig.forward, out RaycastHit sHit, range))
                    hitCable = sHit.collider.GetComponent<CableStrand>();
            }

            if (HoveredCable != hitCable)
            {
                ClearHover();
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
                }
                else
                {
                    TryInteractPrimary();
                }
            }

            if ((mouse != null && mouse.rightButton.wasPressedThisFrame) || (kb != null && kb.eKey.wasPressedThisFrame))
            {
                TriggerScanPulse();
            }
        }

        public void TryInteractPrimary()
        {
            if (ActiveTool == CleanTool.Scanner)
            {
                TriggerScanPulse();
                return;
            }

            if (HoveredCable == null)
            {
                StartCoroutine(PlayPliersSnapAnim());
                return;
            }

            TryCutCable(HoveredCable);
        }

        public void TryCutCable(CableStrand cable)
        {
            if (cable == null || cable.CurrentStatus == CableStatus.Cut)
                return;

            StartCoroutine(PlayPliersSnapAnim());

            if (cable.CurrentStatus == CableStatus.Unknown)
            {
                GameLoop.Instance?.ShowToast("Dây chưa quét! Bấm [Chuột phải] hoặc [F] để quét kiểm tra trước.", Palette.AccentAmber);
                SynthAudio.Instance?.PlayUiClick();
                return;
            }

            if (cable.CurrentStatus == CableStatus.Active)
            {
                // Safe cartoon zap per GDD 3.3
                TriggerCameraShake(0.28f, 0.08f);
                SynthAudio.Instance?.PlayZap();
                GameLoop.Instance?.RegisterHazardMistake(cable.GetWorldMidpoint());
                return;
            }

            // Safe Inactive wire: cut & spool!
            CutSingleSafeCable(cable);

            // Pliers Lv 3 (Multi-Cut) auto-snaps 1 adjacent scanned safe cable in the same cluster
            int pliersLv = GameLoop.Instance != null ? GameLoop.Instance.Profile.PliersLevel : 1;
            if (pliersLv >= 3)
            {
                var all = FindObjectsByType<CableStrand>();
                foreach (var other in all)
                {
                    if (other != cable && other.ClusterId == cable.ClusterId && other.CurrentStatus == CableStatus.Inactive)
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
            TriggerCameraShake(0.10f, 0.025f);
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
                if (d <= radius * 2.1f || dCam <= range * 0.85f)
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

        public float GetEffectiveCutRange()
        {
            int lv = GameLoop.Instance != null ? GameLoop.Instance.Profile.PliersLevel : 1;
            return BaseCutRange + (lv - 1) * 1.4f;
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
                PliersPivot.localPosition = _pliersBasePos + new Vector3(0f, idle, 0f);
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

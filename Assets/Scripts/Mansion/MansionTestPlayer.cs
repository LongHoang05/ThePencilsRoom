using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone first-person walk/stealth/interact tester strictly for MansionMap.unity.
    /// Emits PlayerFootstep, DoorSound (open/slam), ObjectDrop ([G]), and PocketWatch ([T]) sounds
    /// and plays a cinematic first-person Stab Impact sequence (camera lock, shake, collapse, blood splatter)
    /// when caught by the Doctor.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MansionTestPlayer : MonoBehaviour
    {
        public Transform CameraTransform;
        public float WalkSpeed = 4.4f;
        public float SprintSpeed = 6.8f;
        public float CrouchSpeed = 2.2f;
        public float MouseSensitivity = 0.14f;
        public float InteractRange = 2.8f;

        [Header("Footstep Noise Intervals")]
        public float WalkStepInterval = 0.54f;
        public float SprintStepInterval = 0.32f;

        private CharacterController _cc;
        private Camera _playerCam;
        private float _baseFov = 72f;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private bool _cursorLocked = true;
        private bool _isCrouching;
        private float _stepTimer;
        private float _standHeight = 1.75f;
        private float _standCamY = 0.72f;

        private MansionZoneTrigger _currentZone;
        private MansionDoor _hoveredDoor;
        private string _toastText = "";
        private float _toastTimer;
        private readonly HashSet<string> _keys = new HashSet<string>();

        // Capture & Stab FX state
        private bool _isCaught;
        private bool _stabImpacted;
        private bool _stabPulledOut;
        private float _caughtTimer;
        private float _impactTimer;
        private float _pulloutTimer;
        private float _shakeIntensity;
        private float _currentRollDeg;
        private float _collapseOffsetY;
        private Texture2D _bloodVignetteTex;
        private Texture2D _bloodFlashTex;

        private bool _showAiDebugHud = true;
        private DoctorAIController _trackedDoctor;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _standHeight = _cc.height;
            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;
            if (CameraTransform != null)
            {
                _standCamY = CameraTransform.localPosition.y;
                _playerCam = CameraTransform.GetComponent<Camera>();
                if (_playerCam != null) _baseFov = _playerCam.fieldOfView;
            }

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            _yaw = transform.eulerAngles.y;
            if (CameraTransform != null)
                _pitch = CameraTransform.localEulerAngles.x;

            BuildBloodOverlayTextures();
        }

        private void OnDestroy()
        {
            if (_bloodVignetteTex != null) Destroy(_bloodVignetteTex);
            if (_bloodFlashTex != null) Destroy(_bloodFlashTex);
        }

        private void Start()
        {
            _trackedDoctor = FindAnyObjectByType<DoctorAIController>();
            SetCursorLocked(true);
            ShowToast("[WASD] Đi | [Shift] Chạy | [C] Ngồi ẩn | [E] Cửa | [G] Rơi đồ | [T] Đồng hồ | [K] Chìa | [H] HUD AI", 8f);
        }

        public bool HasKey(string keyId) => _keys.Contains(keyId);
        public bool IsCrouching => _isCrouching;

        public void SetCurrentZone(MansionZoneTrigger z) => _currentZone = z;

        public void ClearCurrentZone(MansionZoneTrigger z)
        {
            if (_currentZone == z) _currentZone = null;
        }

        public void ShowToast(string msg, float sec = 2.5f)
        {
            _toastText = msg;
            _toastTimer = sec;
        }

        public void OnCaughtByDoctor(DoctorAIController doctor)
        {
            _trackedDoctor = doctor;
            _isCaught = true;
            _stabImpacted = false;
            _stabPulledOut = false;
            _caughtTimer = 0f;
            _impactTimer = 0f;
            _pulloutTimer = 0f;
            _shakeIntensity = 0.015f;
            _currentRollDeg = 0f;
            _collapseOffsetY = 0f;
            SetCursorLocked(false);
        }

        /// <summary>
        /// Fired at the exact moment the WPS1 sword pierces INTO & THROUGH the player's chest.
        /// Camera snaps down to see the blade impaled through your chest, bursts 3D blood, and shakes violently!
        /// </summary>
        public void OnDoctorStabImpact(DoctorAIController doctor)
        {
            if (!_isCaught) return;
            _stabImpacted = true;
            _impactTimer = 0f;
            _shakeIntensity = 0.14f;
            SpawnBloodBurst3D(isPullout: false);
        }

        /// <summary>
        /// Fired when the Doctor yanks the WPS1 blade back out of your chest -> second blood spray + collapse to floor!
        /// </summary>
        public void OnDoctorStabPullout(DoctorAIController doctor)
        {
            if (!_isCaught) return;
            _stabPulledOut = true;
            _pulloutTimer = 0f;
            _shakeIntensity = 0.16f;
            SpawnBloodBurst3D(isPullout: true);
        }

        private void RespawnPlayerAndDoctor()
        {
            _isCaught = false;
            _stabImpacted = false;
            _stabPulledOut = false;
            _caughtTimer = 0f;
            _impactTimer = 0f;
            _pulloutTimer = 0f;
            _shakeIntensity = 0f;
            _currentRollDeg = 0f;
            _collapseOffsetY = 0f;
            _isCrouching = false;

            _cc.enabled = false;
            _cc.height = _standHeight;
            transform.position = _spawnPosition;
            transform.rotation = _spawnRotation;
            _yaw = _spawnRotation.eulerAngles.y;
            _pitch = 0f;
            _verticalVel = 0f;
            _cc.enabled = true;

            if (CameraTransform != null)
            {
                CameraTransform.localPosition = new Vector3(0f, _standCamY, 0f);
                CameraTransform.localRotation = Quaternion.identity;
            }
            if (_playerCam != null)
                _playerCam.fieldOfView = _baseFov;

            if (_trackedDoctor == null) _trackedDoctor = FindAnyObjectByType<DoctorAIController>();
            if (_trackedDoctor != null) _trackedDoctor.ResetAI();

            SetCursorLocked(true);
            ShowToast("Đã đặt lại vị trí Người chơi và Giáo sư!", 2.5f);
        }

        private void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (_trackedDoctor == null)
                _trackedDoctor = FindAnyObjectByType<DoctorAIController>();

            if (kb != null && kb.hKey.wasPressedThisFrame)
                _showAiDebugHud = !_showAiDebugHud;

            if (_isCaught)
            {
                UpdateCaughtStabSequence(Time.deltaTime);
                if (kb != null && kb.rKey.wasPressedThisFrame)
                    RespawnPlayerAndDoctor();
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                RespawnPlayerAndDoctor();
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                SetCursorLocked(!_cursorLocked);
            if (!_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);

            // [K] grant test keys for locked red doors
            if (kb != null && kb.kKey.wasPressedThisFrame)
            {
                _keys.Add("LibraryKey");
                _keys.Add("MotherKey");
                _keys.Add("DoctorKey");
                _keys.Add("LabKey");
                _keys.Add("SonRoomKey");
                _keys.Add("MainGateKey");
                ShowToast("Đã cấp toàn bộ 6 Chìa Khóa Test (mở được mọi Cửa Khóa Đỏ)!", 3f);
            }

            // [G] emit ObjectDrop sound for testing Hearing Detection
            if (kb != null && kb.gKey.wasPressedThisFrame)
            {
                Vector3 dropPos = transform.position + transform.forward * 1.1f;
                MansionNoiseBus.ObjectDrop(dropPos, gameObject);
                ShowToast("Phát tiếng ĐỒ VẬT RƠI (ObjectDrop)!", 2.2f);
            }

            // [T] emit PocketWatch sound for testing Hearing Detection
            if (kb != null && kb.tKey.wasPressedThisFrame)
            {
                MansionNoiseBus.PocketWatch(transform.position, gameObject);
                ShowToast("Phát tiếng ĐỒNG HỒ QUẢ QUÝT (PocketWatch)!", 2.2f);
            }

            // [C] or [Ctrl] toggle crouch (quieter & lower profile behind cover)
            if (kb != null && (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame))
                _isCrouching = !_isCrouching;

            float targetHeight = _isCrouching ? 1.15f : _standHeight;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * 10f);
            if (CameraTransform != null)
            {
                float targetCamY = _isCrouching ? 0.36f : _standCamY;
                Vector3 lp = CameraTransform.localPosition;
                lp.x = Mathf.Lerp(lp.x, 0f, Time.deltaTime * 12f);
                lp.y = Mathf.Lerp(lp.y, targetCamY, Time.deltaTime * 10f);
                lp.z = Mathf.Lerp(lp.z, 0f, Time.deltaTime * 12f);
                CameraTransform.localPosition = lp;
            }

            if (_toastTimer > 0f) _toastTimer -= Time.deltaTime;

            if (_cursorLocked && mouse != null)
            {
                Vector2 md = mouse.delta.ReadValue();
                _yaw += md.x * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - md.y * MouseSensitivity, -82f, 82f);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (CameraTransform != null)
                    CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;
            }
            bool sprint = !_isCrouching && kb != null && kb.leftShiftKey.isPressed;
            Vector3 moveDir = (transform.forward * move.y + transform.right * move.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
            float spd = _isCrouching ? CrouchSpeed : (sprint ? SprintSpeed : WalkSpeed);

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel -= 18f * Time.deltaTime;
            Vector3 vel = moveDir * spd + Vector3.up * _verticalVel;
            _cc.Move(vel * Time.deltaTime);

            // Emit PlayerFootstep noise while moving (silent when crouching!)
            if (moveDir.sqrMagnitude > 0.05f && _cc.isGrounded && !_isCrouching)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = sprint ? SprintStepInterval : WalkStepInterval;
                    MansionNoiseBus.PlayerFootstep(transform.position, isRunning: sprint, source: gameObject);
                }
            }
            else
            {
                _stepTimer = 0.12f;
            }

            // Raycast hovered door
            _hoveredDoor = null;
            if (CameraTransform != null)
            {
                Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, InteractRange, ~0, QueryTriggerInteraction.Collide))
                    _hoveredDoor = hit.collider.GetComponentInParent<MansionDoor>();
            }

            if (_hoveredDoor != null && kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame))
            {
                bool slam = kb.leftShiftKey.isPressed;
                string res = _hoveredDoor.TryInteract(this, slam);
                ShowToast(res, 2.2f);
            }
        }

        private void UpdateCaughtStabSequence(float dt)
        {
            _caughtTimer += dt;
            if (_stabImpacted) _impactTimer += dt;
            if (_stabPulledOut) _pulloutTimer += dt;

            if (CameraTransform == null) return;

            // Cinematic FOV: widen slightly when looking down at impaled blade so you see the full golden sword in your chest!
            if (_playerCam != null)
            {
                float targetFov = _stabPulledOut
                    ? (_baseFov - 6f)
                    : (_stabImpacted ? (_baseFov + 4f) : (_baseFov - 14f));
                _playerCam.fieldOfView = Mathf.Lerp(_playerCam.fieldOfView, targetFov, dt * 8f);
            }

            // Stay upright while impaled on the sword, then collapse heavily to the floor as he yanks it out!
            float targetDrop = _stabPulledOut ? -0.78f : (_stabImpacted ? -0.14f : -0.02f);
            _collapseOffsetY = Mathf.Lerp(_collapseOffsetY, targetDrop, dt * (_stabPulledOut ? 5.2f : 6f));

            // Violent jolt + Dutch roll tilt (tilts sharply on pull-out collapse)
            _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, dt * 4.0f);
            float targetRoll = _stabPulledOut ? 34f : (_stabImpacted ? 9f : -3f);
            _currentRollDeg = Mathf.Lerp(_currentRollDeg, targetRoll, dt * (_stabPulledOut ? 5.5f : 8f));

            Vector3 shakeOffset = new Vector3(
                (Mathf.PerlinNoise(Time.time * 44f, 0.3f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(0.7f, Time.time * 48f) - 0.5f) * 2f,
                (_stabImpacted && _impactTimer < 0.16f) ? -0.11f : 0f
            ) * _shakeIntensity;

            CameraTransform.localPosition = new Vector3(0f, _standCamY + _collapseOffsetY, 0f) + shakeOffset;

            if (_trackedDoctor != null)
            {
                // Phase 1 (Wind-up): stare at Doctor's face & raised sword
                // Phase 2-3 (Impaled): glance DOWN at your own chest so you visibly see the golden WPS1 sword piercing straight into your body!
                // Phase 4 (Pull-out & collapse): tilt back up looking at Doctor looming over you!
                Vector3 focusTarget;
                if (_stabImpacted && !_stabPulledOut && _impactTimer < 0.62f)
                {
                    Vector3 chestEntry = transform.position + Vector3.up * 0.22f + (_trackedDoctor.transform.position - transform.position).normalized * 0.32f;
                    focusTarget = chestEntry;
                }
                else if (_stabPulledOut)
                {
                    focusTarget = _trackedDoctor.transform.position + Vector3.up * 1.48f;
                }
                else
                {
                    focusTarget = _trackedDoctor.transform.position + Vector3.up * 1.38f;
                }

                Vector3 dir = focusTarget - CameraTransform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, _currentRollDeg);
                    CameraTransform.rotation = Quaternion.Slerp(CameraTransform.rotation, lookRot, dt * 10f);
                }
            }
        }

        private void SpawnBloodBurst3D(bool isPullout)
        {
            if (CameraTransform == null) return;
            Vector3 toDoc = _trackedDoctor != null
                ? (_trackedDoctor.transform.position - transform.position).normalized
                : transform.forward;
            toDoc.y = 0f;
            if (toDoc.sqrMagnitude < 0.001f) toDoc = transform.forward;

            // Spawn blood right at the chest wound entry point where the WPS1 blade pierces through!
            Vector3 woundPos = transform.position + Vector3.up * 0.34f + toDoc * 0.22f;

            var psGo = new GameObject(isPullout ? "FX_StabPulloutBlood" : "FX_StabPierceBlood");
            psGo.transform.position = woundPos;
            psGo.transform.rotation = Quaternion.LookRotation(isPullout ? toDoc : -toDoc);

            var ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.75f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(isPullout ? 1.8f : 1.2f, isPullout ? 4.2f : 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.028f, 0.085f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.62f, 0.015f, 0.025f, 0.96f),
                new Color(0.24f, 0.005f, 0.01f, 0.96f));
            main.gravityModifier = 1.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, isPullout ? 55 : 46) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 42f;
            shape.radius = 0.06f;

            var rend = psGo.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.65f, 0.02f, 0.03f, 1f));
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.65f, 0.02f, 0.03f, 1f));
                rend.material = mat;
            }
            ps.Play();
        }

        private void BuildBloodOverlayTextures()
        {
            // 1) Procedural radial crimson vignette + splatter drops texture
            const int sz = 256;
            _bloodVignetteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var rng = new System.Random(9001);
            var splats = new Vector3[18];
            for (int i = 0; i < splats.Length; i++)
            {
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rad = Mathf.Lerp(0.32f, 0.92f, (float)rng.NextDouble());
                float x = 0.5f + Mathf.Cos(ang) * rad * 0.5f;
                float y = 0.5f + Mathf.Sin(ang) * rad * 0.5f;
                float r = Mathf.Lerp(0.028f, 0.095f, (float)rng.NextDouble());
                splats[i] = new Vector3(x, y, r);
            }

            var pixels = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y + 0.5f) / sz;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x + 0.5f) / sz;
                    float dx = (nx - 0.5f) * 2f;
                    float dy = (ny - 0.5f) * 2f;
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);
                    float edgeAlpha = Mathf.SmoothStep(0.38f, 1.25f, radial) * 0.88f;

                    // Diagonal sword slash streak across screen
                    float slashDist = Mathf.Abs((nx - 0.5f) * 0.85f + (ny - 0.5f) * 0.52f);
                    float slashAlpha = Mathf.SmoothStep(0.055f, 0.008f, slashDist) * 0.52f;

                    float splatAlpha = 0f;
                    for (int s = 0; s < splats.Length; s++)
                    {
                        float sd = Vector2.Distance(new Vector2(nx, ny), new Vector2(splats[s].x, splats[s].y));
                        if (sd < splats[s].z)
                        {
                            float a = Mathf.SmoothStep(splats[s].z, splats[s].z * 0.35f, sd) * 0.72f;
                            if (a > splatAlpha) splatAlpha = a;
                        }
                    }

                    float alpha = Mathf.Clamp01(Mathf.Max(edgeAlpha, Mathf.Max(splatAlpha, slashAlpha)));
                    byte rCol = (byte)Mathf.RoundToInt(Mathf.Lerp(95f, 165f, splatAlpha + slashAlpha));
                    byte gCol = 6;
                    byte bCol = 8;
                    pixels[y * sz + x] = new Color32(rCol, gCol, bCol, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            _bloodVignetteTex.SetPixels32(pixels);
            _bloodVignetteTex.Apply();

            // 2) Solid crimson flash texture for the stab impact burst
            _bloodFlashTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var fcol = new Color32(175, 10, 12, 255);
            _bloodFlashTex.SetPixels32(new[] { fcol, fcol, fcol, fcol });
            _bloodFlashTex.Apply();
        }

        private void OnGUI()
        {
            int floorGuess = transform.position.y >= 2.6f ? 2 : 1;
            string roomName = _currentZone != null ? _currentZone.RoomTitle : (floorGuess == 2 ? "Floor 2" : "Floor 1");
            string zoneTag = "";
            Color badgeCol = new Color(0.15f, 0.17f, 0.22f, 0.85f);
            if (_currentZone != null)
            {
                if (_currentZone.ZoneKind == MansionZoneKind.SafeRoom)
                {
                    zoneTag = " [SAFE ROOM]";
                    badgeCol = new Color(0.12f, 0.42f, 0.22f, 0.88f);
                }
                else if (_currentZone.ZoneKind == MansionZoneKind.DangerZone)
                {
                    zoneTag = " [DANGER ZONE]";
                    badgeCol = new Color(0.48f, 0.10f, 0.12f, 0.88f);
                }
            }

            if (!_isCaught)
            {
                string crouchTag = _isCrouching ? " [ĐANG NGỒI ẨN]" : "";
                GUI.color = badgeCol;
                GUI.Box(new Rect(18f, 16f, 520f, 54f), "");
                GUI.color = Color.white;
                GUI.Label(new Rect(28f, 22f, 500f, 22f), $"TẦNG {floorGuess}  —  {roomName}{zoneTag}{crouchTag}");
                GUI.Label(new Rect(28f, 43f, 500f, 20f), "[WASD] Đi | [Shift] Chạy | [C] Ngồi | [E] Cửa | [G] Rơi đồ | [T] Đồng hồ | [R] Reset");
            }

            // Doctor AI Live Debug Panel (Top-Right, toggle with [H])
            if (_showAiDebugHud && _trackedDoctor != null && !_isCaught)
            {
                float panelW = 330f;
                float panelH = 114f;
                float x = Screen.width - panelW - 18f;
                GUI.color = new Color(0.10f, 0.11f, 0.15f, 0.88f);
                GUI.Box(new Rect(x, 16f, panelW, panelH), "");
                GUI.color = Color.white;

                string stName = _trackedDoctor.CurrentState.ToString().ToUpper();
                float detPct = _trackedDoctor.Vision != null ? _trackedDoctor.Vision.DetectionProgress * 100f : 0f;
                bool see = _trackedDoctor.Vision != null && _trackedDoctor.Vision.CanSeePlayer;
                string soundStr = (_trackedDoctor.Hearing != null && _trackedDoctor.Hearing.HasHeardRecentSound)
                    ? _trackedDoctor.Hearing.LastHeardEvent.GetDisplayName()
                    : "Không";

                GUI.color = _trackedDoctor.CurrentState == DoctorAIState.Chase ? new Color(1f, 0.35f, 0.35f) :
                    (_trackedDoctor.CurrentState == DoctorAIState.Suspicious || _trackedDoctor.CurrentState == DoctorAIState.Investigate ? new Color(1f, 0.85f, 0.35f) : new Color(0.55f, 0.92f, 1f));
                GUI.Label(new Rect(x + 12f, 22f, panelW - 24f, 22f), $"GIÁO SƯ AI: [{stName}]");
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 12f, 44f, panelW - 24f, 20f), $"Chi tiết: {_trackedDoctor.StateDetailText}");
                GUI.Label(new Rect(x + 12f, 64f, panelW - 24f, 20f), $"Thị giác: {(see ? "NHÌN THẤY" : "Mất dấu")} | Phát hiện: {detPct:F0}%");
                GUI.Label(new Rect(x + 12f, 84f, panelW - 24f, 20f), $"Âm thanh nghe gần nhất: {soundStr}");
                GUI.Label(new Rect(x + 12f, 104f, panelW - 24f, 18f), "[H] Ẩn/hiện bảng AI");
            }

            // Blood splatter, impact flash & Game Over overlay when stabbed
            if (_isCaught)
            {
                if (_stabImpacted)
                {
                    // Pulsing blood vignette + splatters
                    float pulse = 0.84f + Mathf.Sin(_impactTimer * 5.2f) * 0.12f;
                    float fadeIn = Mathf.Clamp01(_impactTimer * 6f);
                    if (_bloodVignetteTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, fadeIn * pulse);
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _bloodVignetteTex, ScaleMode.StretchToFill);
                    }

                    // Sharp crimson flash at exact moment of blade impact
                    float flashAlpha = Mathf.Clamp01(1f - _impactTimer / 0.32f) * 0.65f;
                    if (flashAlpha > 0.01f && _bloodFlashTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, flashAlpha);
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _bloodFlashTex, ScaleMode.StretchToFill);
                    }

                    // Fade in dramatic Game Over banner right as Doctor yanks the blade out so the player sees the impale first!
                    float bannerAlpha = _stabPulledOut ? Mathf.Clamp01(_pulloutTimer / 0.50f) : 0f;
                    if (bannerAlpha > 0.01f)
                    {
                        GUI.color = new Color(0.08f, 0.01f, 0.02f, 0.72f * bannerAlpha);
                        GUI.Box(new Rect(0f, Screen.height * 0.68f, Screen.width, 104f), "");
                        GUI.color = new Color(1f, 0.24f, 0.24f, bannerAlpha);
                        var bigStyle = new GUIStyle(GUI.skin.label)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontSize = 28,
                            fontStyle = FontStyle.Bold
                        };
                        GUI.Label(new Rect(0f, Screen.height * 0.68f + 14f, Screen.width, 42f), "BẠN ĐÃ BỊ GIÁO SƯ ĐÂM XUYÊN NGƯỜI!", bigStyle);
                        GUI.color = new Color(1f, 0.92f, 0.92f, bannerAlpha);
                        var subStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
                        GUI.Label(new Rect(0f, Screen.height * 0.68f + 60f, Screen.width, 30f), "Bấm [R] để đặt lại vị trí và thử lại", subStyle);
                    }
                    GUI.color = Color.white;
                }
                return;
            }

            if (_hoveredDoor != null)
            {
                string prompt = _hoveredDoor.GetPrompt(this);
                float w = 480f;
                GUI.color = new Color(0.08f, 0.09f, 0.11f, 0.88f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 74f, w, 34f), "");
                GUI.color = Color.white;
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 74f, w, 34f), prompt, style);
            }

            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
            {
                float w = 680f;
                GUI.color = new Color(0.10f, 0.12f, 0.15f, 0.88f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, 78f, w, 30f), "");
                GUI.color = new Color(0.98f, 0.88f, 0.46f);
                var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect((Screen.width - w) * 0.5f, 78f, w, 30f), _toastText, st);
                GUI.color = Color.white;
            }

            GUI.Box(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), "");
        }
    }
}

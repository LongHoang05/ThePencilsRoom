using UnityEngine;
using UnityEngine.AI;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone door controller for MansionMap.unity (Yellow = Unlocked, Red = Locked).
    /// Combines Chapter 7 key locks, power-gated Emergency Exit, double-door HingePivotRight,
    /// MansionNoiseBus (DoorOpen / DoorSlam), AI auto-open (OpenByAI), and NavMeshObstacle carving when locked.
    /// Completely isolated from SampleScene.unity and PencilRoomGameManager.
    /// </summary>
    public class MansionDoor : MonoBehaviour, IMansionInteractable
    {
        [Header("Door Config")]
        public string DoorLabel = "Cửa Phòng";
        public bool IsLocked;
        public string RequiredKeyId = "";
        public string RequiredKeyDisplayName = "";
        public bool RequiresPower;
        public bool IsEmergencyExit;
        public float SwingAngleDeg = 92f;
        public float OpenSpeed = 7f;
        public Transform HingePivot;
        public Transform HingePivotRight;
        [Tooltip("Optional NavMeshObstacle(s) enabled only while this door is locked or unpowered so AI cannot path through it.")]
        public NavMeshObstacle LockedNavObstacle;

        [Header("Lever Handle Animation")]
        public float HandlePressAngleDeg = 34f;
        public float HandleLockedJiggleDeg = 19f;

        public bool IsOpen { get; private set; }
        private Quaternion _closedRot;
        private Quaternion _openRot;
        private Quaternion _closedRotRight;
        private Quaternion _openRotRight;
        private float _activeSpeed;
        private float _swingDelayTimer;
        private NavMeshObstacle[] _allNavObstacles;

        private struct HandleEntry
        {
            public Transform Tr;
            public Quaternion RestRot;
            public float DownSign; // +1 or -1 around local Z so lever ALWAYS presses downward (-Y in world space!)
        }

        private readonly System.Collections.Generic.List<HandleEntry> _handles = new System.Collections.Generic.List<HandleEntry>();
        private enum HandleAnimMode { Idle, PressAndRelease, LockedRattle }
        private HandleAnimMode _handleAnimMode = HandleAnimMode.Idle;
        private float _handleAnimTime;

        private AudioSource _sfxSource;
        private static AudioClip _sLatchClickClip;
        private static AudioClip _sLockedRattleClip;
        private static AudioClip _sUnlockBoltClip;

        private void Awake()
        {
            if (HingePivot == null) HingePivot = transform;
            _closedRot = HingePivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, SwingAngleDeg, 0f);
            if (HingePivotRight != null)
            {
                _closedRotRight = HingePivotRight.localRotation;
                _openRotRight = _closedRotRight * Quaternion.Euler(0f, -SwingAngleDeg, 0f);
            }
            _activeSpeed = OpenSpeed;

            _allNavObstacles = GetComponentsInChildren<NavMeshObstacle>(true);
            if (LockedNavObstacle == null && _allNavObstacles.Length > 0)
                LockedNavObstacle = _allNavObstacles[0];
            SyncNavObstacles();

            DiscoverLeverHandles();
            SetupDoorSfx();
        }

        private void DiscoverLeverHandles()
        {
            _handles.Clear();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.name.IndexOf("LeverHandle", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                Quaternion rest = t.localRotation;
                float downSign = -1f;

                // Auto-calibrate exact Z rotation sign so the lever tip ALWAYS rotates DOWNWARD (-Y world)
                // regardless of left/right leaf, front/back lockplate, or glTFast X mirroring!
                var mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Vector3 tipLocal = mf.sharedMesh.bounds.center;
                    if (tipLocal.sqrMagnitude > 1e-6f)
                    {
                        t.localRotation = rest * Quaternion.Euler(0f, 0f, 18f);
                        float yPlus = t.TransformPoint(tipLocal).y;
                        t.localRotation = rest * Quaternion.Euler(0f, 0f, -18f);
                        float yMinus = t.TransformPoint(tipLocal).y;
                        t.localRotation = rest;
                        downSign = (yPlus < yMinus) ? 1f : -1f;
                    }
                }

                _handles.Add(new HandleEntry { Tr = t, RestRot = rest, DownSign = downSign });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateLeverHandleAnimation(dt);

            if (_swingDelayTimer > 0f)
            {
                _swingDelayTimer -= dt;
                return;
            }

            if (HingePivot != null)
            {
                Quaternion target = IsOpen ? _openRot : _closedRot;
                HingePivot.localRotation = Quaternion.Slerp(HingePivot.localRotation, target, dt * _activeSpeed);
            }
            if (HingePivotRight != null)
            {
                Quaternion targetR = IsOpen ? _openRotRight : _closedRotRight;
                HingePivotRight.localRotation = Quaternion.Slerp(HingePivotRight.localRotation, targetR, dt * _activeSpeed);
            }
        }

        private void TriggerHandlePress(bool withUnlockBolt = false)
        {
            _handleAnimMode = HandleAnimMode.PressAndRelease;
            _handleAnimTime = 0f;
            if (_sfxSource != null)
            {
                AudioClip clip = withUnlockBolt ? _sUnlockBoltClip : _sLatchClickClip;
                if (clip != null)
                {
                    _sfxSource.pitch = Random.Range(0.95f, 1.06f);
                    _sfxSource.PlayOneShot(clip, withUnlockBolt ? 0.72f : 0.56f);
                }
            }
        }

        private void TriggerHandleLockedRattle()
        {
            _handleAnimMode = HandleAnimMode.LockedRattle;
            _handleAnimTime = 0f;
            if (_sfxSource != null && _sLockedRattleClip != null)
            {
                _sfxSource.pitch = Random.Range(0.94f, 1.05f);
                _sfxSource.PlayOneShot(_sLockedRattleClip, 0.64f);
            }
        }

        private void UpdateLeverHandleAnimation(float dt)
        {
            if (_handleAnimMode == HandleAnimMode.Idle || _handles.Count == 0) return;
            _handleAnimTime += dt;

            float angleDeg = 0f;
            if (_handleAnimMode == HandleAnimMode.PressAndRelease)
            {
                // Crisp mechanical press down (0..0.11s), brief latch hold (0.11..0.17s), smooth spring return (0.17..0.40s)
                if (_handleAnimTime < 0.11f)
                {
                    float u = _handleAnimTime / 0.11f;
                    angleDeg = HandlePressAngleDeg * (1f - (1f - u) * (1f - u));
                }
                else if (_handleAnimTime < 0.17f)
                {
                    angleDeg = HandlePressAngleDeg;
                }
                else if (_handleAnimTime < 0.40f)
                {
                    float u = (_handleAnimTime - 0.17f) / 0.23f;
                    // Smooth spring back with tiny subtle mechanical settle
                    float spring = (1f - u) * (1f - u) * Mathf.Cos(u * Mathf.PI * 0.5f);
                    angleDeg = HandlePressAngleDeg * Mathf.Max(0f, spring);
                }
                else
                {
                    angleDeg = 0f;
                    _handleAnimMode = HandleAnimMode.Idle;
                }
            }
            else if (_handleAnimMode == HandleAnimMode.LockedRattle)
            {
                // Tense horror double-jiggle on a locked door (0..0.38s)
                const float dur = 0.38f;
                if (_handleAnimTime < dur)
                {
                    float u = _handleAnimTime / dur;
                    float env = Mathf.Sin(u * Mathf.PI);
                    float pulse = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2.5f));
                    angleDeg = HandleLockedJiggleDeg * env * (0.28f + 0.72f * pulse);
                }
                else
                {
                    angleDeg = 0f;
                    _handleAnimMode = HandleAnimMode.Idle;
                }
            }

            for (int i = 0; i < _handles.Count; i++)
            {
                var h = _handles[i];
                if (h.Tr != null)
                    h.Tr.localRotation = h.RestRot * Quaternion.Euler(0f, 0f, h.DownSign * angleDeg);
            }
        }

        private string GetKeyLabel()
        {
            if (!string.IsNullOrEmpty(RequiredKeyDisplayName)) return RequiredKeyDisplayName;
            return string.IsNullOrEmpty(RequiredKeyId) ? "Chìa khóa" : RequiredKeyId;
        }

        private bool IsPowerSatisfied()
        {
            if (!RequiresPower) return true;
            return MansionGameState.Instance != null && MansionGameState.Instance.PowerRestored;
        }

        public string GetInteractPrompt(MansionTestPlayer player) => GetPrompt(player);

        public void Interact(MansionTestPlayer player)
        {
            bool slam = player != null && player.IsSlamModifierHeld;
            string res = TryInteract(player, slam);
            if (player != null && !string.IsNullOrEmpty(res))
                player.ShowToast(res, 2.6f);
        }

        public string GetPrompt(MansionTestPlayer player)
        {
            bool powerOk = IsPowerSatisfied();
            if (!IsLocked && powerOk)
                return IsOpen
                    ? $"[E] Đóng: {DoorLabel}  |  [Shift+E] Đóng mạnh"
                    : $"[E] Mở: {DoorLabel}";

            if (RequiresPower && !powerOk)
            {
                if (IsLocked && (player == null || !player.HasKey(RequiredKeyId)))
                    return $"[KHÓA ĐIỆN] {DoorLabel} (Cần: Khôi phục nguồn điện & {GetKeyLabel()})";
                return $"[MẤT ĐIỆN] {DoorLabel} (Cần gạt cầu dao điện ở Phòng Thí Nghiệm Tầng 2)";
            }

            if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                return $"[E] Dùng [{GetKeyLabel()}] mở khóa: {DoorLabel}";

            return $"[KHÓA ĐỎ] {DoorLabel} (Cần: {GetKeyLabel()})";
        }

        public string TryInteract(MansionTestPlayer player, bool slam = false)
        {
            GameObject src = player != null ? player.gameObject : gameObject;

            if (RequiresPower && !IsPowerSatisfied())
            {
                TriggerHandleLockedRattle();
                return $"{DoorLabel} đang MẤT ĐIỆN! Hãy lên Phòng Thí Nghiệm (Tầng 2) khôi phục nguồn điện trước.";
            }

            if (IsLocked)
            {
                if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                {
                    IsLocked = false;
                    IsOpen = true;
                    _activeSpeed = OpenSpeed;
                    _swingDelayTimer = 0.09f;
                    TriggerHandlePress(withUnlockBolt: true);
                    SyncNavObstacles();
                    EmitDoorNoise(src, isSlam: false, legacyRadius: 6f);
                    if (IsEmergencyExit && MansionGameState.Instance != null)
                    {
                        MansionGameState.Instance.TriggerEscape();
                        return "CỬA THOÁT HIỂM ĐÃ MỞ! Bạn đã thoát khỏi khu nhà Giáo sư!";
                    }
                    return $"Đã mở khóa {DoorLabel} bằng [{GetKeyLabel()}]!";
                }
                TriggerHandleLockedRattle();
                return $"{DoorLabel} đang KHÓA! Cần tìm [{GetKeyLabel()}].";
            }

            bool wasOpen = IsOpen;
            IsOpen = !IsOpen;
            bool isSlam = (slam || (player != null && player.IsSprinting)) && wasOpen && !IsOpen;
            _activeSpeed = isSlam ? OpenSpeed * 2.4f : OpenSpeed;
            _swingDelayTimer = (!wasOpen && IsOpen) ? 0.075f : 0f;
            if (!isSlam) TriggerHandlePress(withUnlockBolt: false);
            EmitDoorNoise(src, isSlam, isSlam ? 14f : 5f);

            if (IsEmergencyExit && IsOpen && MansionGameState.Instance != null)
            {
                MansionGameState.Instance.TriggerEscape();
                return "CỬA THOÁT HIỂM ĐÃ MỞ! Bạn đã thoát khỏi khu nhà Giáo sư!";
            }

            if (isSlam) return $"Đóng sầm {DoorLabel}! (Gây tiếng động lớn)";
            return IsOpen ? $"Đã mở {DoorLabel}." : $"Đã đóng {DoorLabel}.";
        }

        /// <summary>
        /// Called by DoctorAIController when navigating through an unlocked closed door.
        /// Passes aiActor as source so the Doctor does not alert its own hearing sensor.
        /// </summary>
        public void OpenByAI(GameObject aiActor)
        {
            if (IsLocked || RequiresPower || IsOpen) return;
            IsOpen = true;
            _activeSpeed = OpenSpeed * 1.15f;
            _swingDelayTimer = 0.08f;
            TriggerHandlePress(withUnlockBolt: false);
            MansionNoiseBus.DoorSound(transform.position, isSlam: false, source: aiActor);
        }

        private void EmitDoorNoise(GameObject source, bool isSlam, float legacyRadius)
        {
            MansionNoiseBus.DoorSound(transform.position, isSlam, source);
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.EmitNoise(transform.position, legacyRadius);
        }

        private void SyncNavObstacles()
        {
            bool shouldBlock = IsLocked || (RequiresPower && !IsPowerSatisfied());
            if (_allNavObstacles != null && _allNavObstacles.Length > 0)
            {
                for (int i = 0; i < _allNavObstacles.Length; i++)
                {
                    if (_allNavObstacles[i] != null)
                        _allNavObstacles[i].enabled = shouldBlock;
                }
            }
            else if (LockedNavObstacle != null)
            {
                LockedNavObstacle.enabled = shouldBlock;
            }
        }

        private void SetupDoorSfx()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 1f;
            _sfxSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _sfxSource.minDistance = 1.2f;
            _sfxSource.maxDistance = 10.5f;
            _sfxSource.dopplerLevel = 0f;

            if (_sLatchClickClip == null) _sLatchClickClip = CreateBrassLatchClip(isLockedRattle: false, isUnlockBolt: false);
            if (_sLockedRattleClip == null) _sLockedRattleClip = CreateBrassLatchClip(isLockedRattle: true, isUnlockBolt: false);
            if (_sUnlockBoltClip == null) _sUnlockBoltClip = CreateBrassLatchClip(isLockedRattle: false, isUnlockBolt: true);
        }

        private static AudioClip CreateBrassLatchClip(bool isLockedRattle, bool isUnlockBolt)
        {
            const int sr = 22050;
            float dur = isLockedRattle ? 0.36f : (isUnlockBolt ? 0.30f : 0.16f);
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            uint seed = isLockedRattle ? 0x99341Bu : (isUnlockBolt ? 0x55C7A1u : 0x2278E3u);

            // Hit timestamps (seconds) for crisp antique brass mechanism transients
            float[] hits = isLockedRattle
                ? new[] { 0.015f, 0.115f, 0.205f, 0.285f }
                : (isUnlockBolt ? new[] { 0.012f, 0.095f, 0.195f } : new[] { 0.010f, 0.085f });

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float n = ((seed & 0xFFFF) / 32768f) - 1f;
                float s = 0f;

                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = t - hits[h];
                    if (dt < 0f || dt > 0.09f) continue;
                    float baseFreq = isUnlockBolt && h == 1 ? 620f : (h % 2 == 0 ? 1180f : 1640f);
                    float metallic = Mathf.Sin(2f * Mathf.PI * baseFreq * dt) * 0.42f * Mathf.Exp(-dt * 95f)
                                   + Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.63f) * dt) * 0.25f * Mathf.Exp(-dt * 140f);
                    float thud = Mathf.Sin(2f * Mathf.PI * 240f * dt) * 0.38f * Mathf.Exp(-dt * 55f);
                    float clickNoise = n * 0.32f * Mathf.Exp(-dt * 190f);
                    s += (metallic + thud + clickNoise) * (h == 0 ? 1.0f : 0.78f);
                }

                data[i] = Mathf.Clamp(s * 0.78f, -1f, 1f);
            }

            string clipName = isLockedRattle ? "Door_LockedHandleRattle" : (isUnlockBolt ? "Door_KeyBoltUnlock" : "Door_BrassLatchClick");
            AudioClip c = AudioClip.Create(clipName, len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}

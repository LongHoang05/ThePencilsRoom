using UnityEngine;

namespace ThePencilRoom.Mansion
{
    public enum MansionCabinetPartKind
    {
        HingedDoor = 0,
        SlidingDrawer = 1,
        HingedLidX = 2
    }

    /// <summary>
    /// Interactive hinged door or sliding drawer for furniture in MansionMap.unity (e.g., Dining Room China Cabinet).
    /// Implements IMansionInteractable so MansionTestPlayer's [E] crosshair prompt works natively,
    /// and emits subtle noise to MansionNoiseBus so the Doctor AI can hear cabinet doors/drawers nearby.
    /// </summary>
    public class MansionCabinetPart : MonoBehaviour, IMansionInteractable
    {
        [Header("Cabinet Part Config")]
        public string PartLabel = "Cánh Tủ";
        public MansionCabinetPartKind Kind = MansionCabinetPartKind.HingedDoor;

        [Tooltip("Transform that actually rotates (hinged door) or slides (drawer). Defaults to this transform.")]
        public Transform MovingPivot;

        [Header("Motion Settings")]
        [Tooltip("HingedDoor: local Y rotation angle in degrees when open (negative = left-hinged outward, positive = right-hinged outward).")]
        public float SwingAngleDeg = -95f;

        [Tooltip("SlidingDrawer: distance in meters to slide outward along local +Z.")]
        public float SlideDistance = 0.42f;

        [Tooltip("Smooth opening/closing interpolation speed.")]
        public float MoveSpeed = 8f;

        [Tooltip("Optional slightly-ajar starting fraction (0 = fully closed, 0.14 = eerily cracked slightly open).")]
        [Range(0f, 1f)]
        public float InitialOpenFraction = 0f;

        [Header("Optional Puzzle Lock")]
        public bool IsLocked = false;
        [Tooltip("Key ItemId required to unlock (leave empty if unlocked only by an external puzzle mechanism via UnlockAndCrackOpen).")]
        public string RequiredKeyId = "";
        public string RequiredKeyDisplayName = "";
        [Tooltip("Custom hint shown when locked without a key or locked by a mechanism.")]
        public string LockedHintMessage = "";

        [Header("Optional Interior Light (e.g., Vintage Fridge)")]
        public Light InteriorLight;
        public float InteriorLightIntensity = 1.65f;
        public bool FlickerInteriorLight = true;

        public bool IsOpen { get; private set; }

        private Vector3 _closedLocalPos;
        private Vector3 _openLocalPos;
        private Quaternion _closedLocalRot;
        private Quaternion _openLocalRot;
        private float _activeSpeed;
        private float _currentFraction;
        private float _targetFraction;
        private float _rattleTimer;
        private static AudioClip _sLockedClickClip;
        private static AudioClip _sUnlockLatchClip;

        private void Awake()
        {
            if (MovingPivot == null) MovingPivot = transform;
            _closedLocalPos = MovingPivot.localPosition;
            _closedLocalRot = MovingPivot.localRotation;

            _openLocalPos = _closedLocalPos + Vector3.forward * SlideDistance;
            _openLocalRot = Kind == MansionCabinetPartKind.HingedLidX
                ? _closedLocalRot * Quaternion.Euler(SwingAngleDeg, 0f, 0f)
                : _closedLocalRot * Quaternion.Euler(0f, SwingAngleDeg, 0f);
            _activeSpeed = MoveSpeed;

            _currentFraction = IsLocked ? 0f : Mathf.Clamp01(InitialOpenFraction);
            _targetFraction = _currentFraction;
            IsOpen = _currentFraction > 0.5f;
            ApplyFraction(_currentFraction);
            UpdateInteriorLight();
        }

        private void Update()
        {
            if (MovingPivot == null) return;
            if (_rattleTimer > 0f)
            {
                _rattleTimer = Mathf.Max(0f, _rattleTimer - Time.deltaTime);
                float shake = Mathf.Sin(_rattleTimer * 52f) * (_rattleTimer / 0.28f) * 0.035f;
                ApplyFraction(Mathf.Abs(shake));
                UpdateInteriorLight();
                return;
            }
            if (Mathf.Abs(_currentFraction - _targetFraction) > 0.0005f)
            {
                _currentFraction = Mathf.Lerp(_currentFraction, _targetFraction, Time.deltaTime * _activeSpeed);
                ApplyFraction(_currentFraction);
            }
            UpdateInteriorLight();
        }

        private void UpdateInteriorLight()
        {
            if (InteriorLight == null) return;
            bool lit = _currentFraction > 0.08f;
            if (InteriorLight.enabled != lit) InteriorLight.enabled = lit;
            if (!lit) return;

            float fade = Mathf.Clamp01((_currentFraction - 0.08f) / 0.35f);
            float flicker = 1f;
            if (FlickerInteriorLight)
            {
                float t = Time.time;
                float n = Mathf.PerlinNoise(t * 9.5f, 3.17f);
                float dip = Mathf.Sin(t * 27.3f) > 0.94f ? 0.42f : 1f;
                flicker = Mathf.Lerp(0.84f, 1.08f, n) * dip;
            }
            InteriorLight.intensity = InteriorLightIntensity * fade * flicker;
        }

        /// <summary>
        /// Called by a room puzzle (e.g., Dining Table Last Supper ritual) to mechanically release this locked cabinet door/drawer
        /// and creak it visibly ajar so the player immediately notices it opened!
        /// </summary>
        public void UnlockAndCrackOpen(float openFraction = 0.42f)
        {
            IsLocked = false;
            IsOpen = openFraction > 0.5f;
            _targetFraction = Mathf.Clamp01(openFraction);
            _activeSpeed = Mathf.Max(3.5f, MoveSpeed * 0.65f);
            PlayOneShotClip(GetOrCreateUnlockLatchClip(), 0.72f);
        }

        private void ApplyFraction(float t)
        {
            if (Kind == MansionCabinetPartKind.HingedDoor || Kind == MansionCabinetPartKind.HingedLidX)
                MovingPivot.localRotation = Quaternion.Slerp(_closedLocalRot, _openLocalRot, t);
            else
                MovingPivot.localPosition = Vector3.Lerp(_closedLocalPos, _openLocalPos, t);
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (IsLocked && !string.IsNullOrEmpty(RequiredKeyId) && player != null && player.HasKey(RequiredKeyId))
                return "Mở khóa";

            if (Kind == MansionCabinetPartKind.SlidingDrawer)
                return IsOpen ? "Đẩy vào" : "Kéo ra";

            return IsOpen ? "Đóng" : "Mở";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (IsLocked)
            {
                if (!string.IsNullOrEmpty(RequiredKeyId) && player != null && player.HasKey(RequiredKeyId))
                {
                    IsLocked = false;
                    IsOpen = true;
                    _targetFraction = 1f;
                    _activeSpeed = MoveSpeed;
                    PlayOneShotClip(GetOrCreateUnlockLatchClip(), 0.72f);
                    player.ShowToast($"Đã mở khóa {PartLabel}.", 2.0f);
                    MansionNoiseBus.Emit(transform.position, MansionSoundType.DoorOpen, gameObject, radiusOverride: 5.5f);
                    return;
                }

                _rattleTimer = 0.28f;
                PlayOneShotClip(GetOrCreateLockedClickClip(), 0.62f);
                string msg = !string.IsNullOrEmpty(RequiredKeyId)
                    ? "Đang bị khóa."
                    : "Bị khóa chặt từ bên trong.";
                player?.ShowToast(msg, 2.0f);
                return;
            }

            bool loud = player != null && player.IsSlamModifierHeld;
            IsOpen = !IsOpen;
            _targetFraction = IsOpen ? 1f : 0f;
            _activeSpeed = loud ? MoveSpeed * 1.9f : MoveSpeed;

            // Emit subtle wood creak/slide noise detectable by Doctor AI nearby
            float noiseRadius = loud ? 9.5f : 4.5f;
            MansionSoundType soundType = loud ? MansionSoundType.DoorSlam : MansionSoundType.DoorOpen;
            MansionNoiseBus.Emit(transform.position, soundType, gameObject, radiusOverride: noiseRadius);
        }

        private void PlayOneShotClip(AudioClip clip, float volume)
        {
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }

        private static AudioClip GetOrCreateLockedClickClip()
        {
            if (_sLockedClickClip != null) return _sLockedClickClip;
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.22f);
            float[] data = new float[len];
            uint seed = 0x7731A9u;
            float[] hits = { 0.01f, 0.095f };
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float n = ((seed & 0xFFFF) / 32768f) - 1f;
                float s = 0f;
                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = t - hits[h];
                    if (dt < 0f || dt > 0.07f) continue;
                    s += (Mathf.Sin(2f * Mathf.PI * 1320f * dt) * 0.4f * Mathf.Exp(-dt * 110f)
                        + Mathf.Sin(2f * Mathf.PI * 310f * dt) * 0.35f * Mathf.Exp(-dt * 65f)
                        + n * 0.28f * Mathf.Exp(-dt * 160f));
                }
                data[i] = Mathf.Clamp(s * 0.78f, -1f, 1f);
            }
            _sLockedClickClip = AudioClip.Create("Cabinet_LockedRattle", len, 1, sr, false);
            _sLockedClickClip.SetData(data, 0);
            return _sLockedClickClip;
        }

        private static AudioClip GetOrCreateUnlockLatchClip()
        {
            if (_sUnlockLatchClip != null) return _sUnlockLatchClip;
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.34f);
            float[] data = new float[len];
            uint seed = 0x5188C3u;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float n = ((seed & 0xFFFF) / 32768f) - 1f;
                float s = 0f;
                if (t < 0.10f)
                    s += Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.50f * Mathf.Exp(-t * 75f) + n * 0.30f * Mathf.Exp(-t * 140f);
                if (t > 0.11f)
                {
                    float dt = t - 0.11f;
                    s += Mathf.Sin(2f * Mathf.PI * 260f * dt) * 0.55f * Mathf.Exp(-dt * 28f)
                       + Mathf.Sin(2f * Mathf.PI * 1480f * dt) * 0.30f * Mathf.Exp(-dt * 55f);
                }
                data[i] = Mathf.Clamp(s * 0.85f, -1f, 1f);
            }
            _sUnlockLatchClip = AudioClip.Create("Cabinet_MechanismUnlock", len, 1, sr, false);
            _sUnlockLatchClip.SetData(data, 0);
            return _sUnlockLatchClip;
        }
    }
}

using UnityEngine;

namespace ThePencilRoom.Mansion
{
    public enum MansionCabinetPartKind
    {
        HingedDoor = 0,
        SlidingDrawer = 1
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

        public bool IsOpen { get; private set; }

        private Vector3 _closedLocalPos;
        private Vector3 _openLocalPos;
        private Quaternion _closedLocalRot;
        private Quaternion _openLocalRot;
        private float _activeSpeed;
        private float _currentFraction;
        private float _targetFraction;

        private void Awake()
        {
            if (MovingPivot == null) MovingPivot = transform;
            _closedLocalPos = MovingPivot.localPosition;
            _closedLocalRot = MovingPivot.localRotation;

            _openLocalPos = _closedLocalPos + Vector3.forward * SlideDistance;
            _openLocalRot = _closedLocalRot * Quaternion.Euler(0f, SwingAngleDeg, 0f);
            _activeSpeed = MoveSpeed;

            _currentFraction = Mathf.Clamp01(InitialOpenFraction);
            _targetFraction = _currentFraction;
            IsOpen = _currentFraction > 0.5f;
            ApplyFraction(_currentFraction);
        }

        private void Update()
        {
            if (MovingPivot == null) return;
            if (Mathf.Abs(_currentFraction - _targetFraction) > 0.0005f)
            {
                _currentFraction = Mathf.Lerp(_currentFraction, _targetFraction, Time.deltaTime * _activeSpeed);
                ApplyFraction(_currentFraction);
            }
        }

        private void ApplyFraction(float t)
        {
            if (Kind == MansionCabinetPartKind.HingedDoor)
                MovingPivot.localRotation = Quaternion.Slerp(_closedLocalRot, _openLocalRot, t);
            else
                MovingPivot.localPosition = Vector3.Lerp(_closedLocalPos, _openLocalPos, t);
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (Kind == MansionCabinetPartKind.SlidingDrawer)
                return IsOpen ? $"[E] Đẩy vào: {PartLabel}" : $"[E] Kéo ra: {PartLabel}";

            return IsOpen ? $"[E] Đóng: {PartLabel}" : $"[E] Mở: {PartLabel}";
        }

        public void Interact(MansionTestPlayer player)
        {
            bool loud = player != null && player.IsSlamModifierHeld;
            IsOpen = !IsOpen;
            _targetFraction = IsOpen ? 1f : 0f;
            _activeSpeed = loud ? MoveSpeed * 1.9f : MoveSpeed;

            // Emit subtle wood creak/slide noise detectable by Doctor AI nearby
            float noiseRadius = loud ? 9.5f : 4.5f;
            MansionSoundType soundType = loud ? MansionSoundType.DoorSlam : MansionSoundType.DoorOpen;
            MansionNoiseBus.Emit(transform.position, soundType, gameObject, radiusOverride: noiseRadius);
        }
    }
}

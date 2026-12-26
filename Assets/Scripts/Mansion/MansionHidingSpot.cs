using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Hiding closet / wardrobe / under-desk spot for Stealth against the Professor.
    /// Player presses [E] to hide inside and [E] again to step out, while DoctorAIController
    /// can inspect this spot during Search / CheckHiding states without cheating about player location.
    /// </summary>
    public class MansionHidingSpot : MonoBehaviour, IMansionInteractable
    {
        [Header("Player Hiding Config")]
        public string SpotLabel = "Tủ ẩn nấp";
        public Transform HidePoint;
        public Transform ExitPoint;

        [Header("Doctor AI Search / CheckHiding Config")]
        [Tooltip("Optional explicit point on the NavMesh where the Doctor stands to check this spot (defaults to ExitPoint).")]
        public Transform InspectStandPoint;
        [Tooltip("Optional target transform the Doctor looks at while checking.")]
        public Transform LookTarget;
        [Range(1f, 6f)] public float CheckDuration = 2.4f;
        [Tooltip("Proximity fallback radius if the player crouches directly inside this hiding spot without pressing [E].")]
        [Range(0.8f, 3.5f)] public float RevealRadius = 1.65f;

        [Header("Optional Animated Closet Doors")]
        public Transform LeftDoorPivot;
        public Transform RightDoorPivot;
        [Tooltip("Left door open swing angle in degrees (Y axis).")]
        public float LeftDoorSwingDeg = 85f;
        [Tooltip("Right door open swing angle in degrees (Y axis).")]
        public float RightDoorSwingDeg = -85f;
        [Tooltip("Fraction open while occupied (e.g., 0.14 = eerie crack to peek out while hiding).")]
        [Range(0f, 0.5f)] public float OccupiedPeekFraction = 0.14f;

        public bool IsOccupied { get; private set; }

        private Quaternion _leftClosedRot;
        private Quaternion _rightClosedRot;
        private float _doorFraction;
        private float _doorTarget;
        private float _doorBurstTimer;
        private bool _doorsInit;

        private void Awake()
        {
            if (LeftDoorPivot != null) _leftClosedRot = LeftDoorPivot.localRotation;
            if (RightDoorPivot != null) _rightClosedRot = RightDoorPivot.localRotation;
            _doorsInit = true;
        }

        private void Update()
        {
            if (!_doorsInit || (LeftDoorPivot == null && RightDoorPivot == null)) return;
            if (_doorBurstTimer > 0f)
            {
                _doorBurstTimer -= Time.deltaTime;
                if (_doorBurstTimer <= 0f)
                    _doorTarget = IsOccupied ? OccupiedPeekFraction : 0.04f;
            }
            if (Mathf.Abs(_doorFraction - _doorTarget) > 0.001f)
            {
                _doorFraction = Mathf.Lerp(_doorFraction, _doorTarget, Time.deltaTime * 8.5f);
                if (LeftDoorPivot != null)
                    LeftDoorPivot.localRotation = _leftClosedRot * Quaternion.Euler(0f, LeftDoorSwingDeg * _doorFraction, 0f);
                if (RightDoorPivot != null)
                    RightDoorPivot.localRotation = _rightClosedRot * Quaternion.Euler(0f, RightDoorSwingDeg * _doorFraction, 0f);
            }
        }

        private void TriggerDoorMotion()
        {
            _doorTarget = 0.78f;
            _doorBurstTimer = 0.28f;
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (player != null && player.CurrentHidingSpot == this)
                return "Bước ra";
            return "Trốn";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (player == null) return;
            if (player.CurrentHidingSpot == this)
            {
                player.ExitHiding();
                IsOccupied = false;
                TriggerDoorMotion();
            }
            else if (!player.IsHidden)
            {
                IsOccupied = true;
                player.EnterHiding(this);
                TriggerDoorMotion();
            }
        }

        public void ForceReleaseOccupant()
        {
            IsOccupied = false;
        }

        public Vector3 GetHidePosition()
        {
            return HidePoint != null ? HidePoint.position : transform.position;
        }

        public Quaternion GetHideRotation()
        {
            return HidePoint != null ? HidePoint.rotation : transform.rotation;
        }

        public Vector3 GetExitPosition()
        {
            return ExitPoint != null ? ExitPoint.position : transform.position + transform.forward * 1.1f;
        }

        public Vector3 GetStandPosition()
        {
            if (InspectStandPoint != null) return InspectStandPoint.position;
            if (ExitPoint != null) return ExitPoint.position;
            return transform.position + transform.forward * 1.15f;
        }

        public Vector3 GetLookPosition()
        {
            if (LookTarget != null) return LookTarget.position;
            if (HidePoint != null) return HidePoint.position + Vector3.up * 0.6f;
            return transform.position + Vector3.up * 0.9f;
        }

        public bool IsTargetInsideSpot(Transform target)
        {
            if (IsOccupied) return true;
            if (target == null) return false;

            var tp = target.GetComponent<MansionTestPlayer>();
            if (tp != null && tp.CurrentHidingSpot == this) return true;

            Vector3 diff = target.position - GetHidePosition();
            float verticalDist = Mathf.Abs(diff.y);
            diff.y = 0f;
            return verticalDist <= 1.8f && diff.magnitude <= RevealRadius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.12f, 0.85f);
            Gizmos.DrawWireCube(GetHidePosition() + Vector3.up * 0.55f, new Vector3(0.75f, 1.4f, 0.75f));
            Vector3 standPos = GetStandPosition();
            Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.9f);
            Gizmos.DrawLine(GetHidePosition() + Vector3.up * 0.4f, standPos + Vector3.up * 0.4f);
            Gizmos.DrawWireSphere(standPos + Vector3.up * 0.15f, 0.22f);
        }
    }
}

using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Procedural SmoothDamp sliding animation for the wooden drawer (Workbench_Drawer)
    /// inside SM_Env_WorkshopTable.glb. Automatically computes the exact outward pull direction
    /// toward the player regardless of Blender axis conversion or table rotation.
    /// </summary>
    public class WorkshopDrawerController : MonoBehaviour
    {
        [Header("Drawer Config")]
        [SerializeField] private Transform drawerTransform;
        [Tooltip("Khoảng cách kéo ngăn kéo ra ngoài theo mét (mặc định 0.34m).")]
        [SerializeField] private float openDistance = 0.34f;
        [Tooltip("Độ trễ nặng của ngăn kéo gỗ (SmoothDamp).")]
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float maxSpeed = 2.6f;

        public bool IsOpen { get; private set; }
        public bool IsMoving { get; private set; }

        private Vector3 _closedLocalPos;
        private Vector3 _openLocalPos;
        private float _currentT;
        private float _targetT;
        private float _velT;
        private bool _initialized;

        private void Awake()
        {
            AutoResolveDrawer();
        }

        private void Start()
        {
            InitializeSlideVectors();
        }

        public void AutoResolveDrawer()
        {
            if (drawerTransform != null) return;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Workbench_Drawer", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    drawerTransform = t;
                    break;
                }
            }
        }

        private void InitializeSlideVectors()
        {
            if (_initialized) return;
            AutoResolveDrawer();
            if (drawerTransform == null || drawerTransform.parent == null) return;

            _closedLocalPos = drawerTransform.localPosition;

            // The table holder faces -forward toward the player (-Z at 0 deg Y, +Z at 180 deg Y).
            // Convert the exact world-space outward vector into the drawer parent's local space
            // so Blender's +90X rotation and non-uniform bench scale never skew the slide!
            Vector3 worldOutward = -transform.forward;
            worldOutward.y = 0f;
            if (worldOutward.sqrMagnitude < 0.0001f) worldOutward = Vector3.back;
            worldOutward.Normalize();

            Vector3 localDelta = drawerTransform.parent.InverseTransformVector(worldOutward * openDistance);
            _openLocalPos = _closedLocalPos + localDelta;
            _initialized = true;
        }

        public string GetPromptText()
        {
            return IsOpen ? "[E] Đóng Ngăn Kéo Bàn" : "[E] Mở Ngăn Kéo Bàn";
        }

        public void ToggleDrawer()
        {
            if (!_initialized) InitializeSlideVectors();
            if (drawerTransform == null) return;

            IsOpen = !IsOpen;
            _targetT = IsOpen ? 1f : 0f;
            IsMoving = true;
            PencilRoomAudio.Instance?.PlayWoodBump(IsOpen ? 0.42f : 0.52f);
        }

        public void OpenDrawer()
        {
            if (!IsOpen) ToggleDrawer();
        }

        public void CloseDrawer()
        {
            if (IsOpen) ToggleDrawer();
        }

        private void Update()
        {
            if (!_initialized || !IsMoving || drawerTransform == null) return;

            _currentT = Mathf.SmoothDamp(_currentT, _targetT, ref _velT, Mathf.Max(0.03f, smoothTime), maxSpeed, Time.deltaTime);
            drawerTransform.localPosition = Vector3.LerpUnclamped(_closedLocalPos, _openLocalPos, _currentT);

            if (Mathf.Abs(_currentT - _targetT) < 0.003f)
            {
                _currentT = _targetT;
                _velT = 0f;
                drawerTransform.localPosition = Vector3.LerpUnclamped(_closedLocalPos, _openLocalPos, _currentT);
                IsMoving = false;
            }
        }
    }
}

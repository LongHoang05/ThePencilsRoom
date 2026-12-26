using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Readable lore note, physical hold-in-hand diary (e.g., Butler's Notebook), or pure visual inspection prop
    /// (e.g., Dining Room Oil Painting where the player examines the artwork up close without spoiler text).
    /// </summary>
    public class MansionDocument : MonoBehaviour, IMansionInteractable
    {
        [Header("Document Info")]
        public string DocumentTitle = "Ghi chú của #06";
        [TextArea(4, 12)]
        public string BodyText = "Đừng giao cây bút chì cuối cùng...";
        public string InteractVerb = "Đọc";

        [Header("Pure Visual Inspection (e.g., Oil Painting — NO text popup!)")]
        [Tooltip("Khi bật: bấm [E] sẽ zoom camera lại gần vật thể để tự quan sát bằng mắt, hoàn toàn không hiện bảng chữ gợi ý.")]
        public bool VisualZoomOnly = false;
        [Tooltip("Khoảng cách camera đứng trước vật thể khi quan sát cận cảnh.")]
        public float VisualInspectDistance = 1.15f;

        [Header("Physical Hold-in-Hand Reading (e.g., Butler's Notebook)")]
        [Tooltip("Khi bật: nhấc hẳn mô hình 3D cuốn sổ/tờ giấy lên tay trước mặt người chơi khi đọc, đóng lại sẽ đặt về chỗ cũ.")]
        public bool HoldInHandWhileReading = false;
        public Vector3 HoldLocalOffset = new Vector3(0.0f, -0.15f, 0.42f);
        public Vector3 HoldLocalEuler = new Vector3(58f, 180f, 0f);

        private Vector3 _restWorldPos;
        private Quaternion _restWorldRot;
        private Transform _restParent;
        private bool _hasSavedRestPose;
        private bool _isBeingHeld;
        private bool _returningToRest;
        private Collider[] _colliders;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>(true);
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (_isBeingHeld) return string.Empty;
            return string.IsNullOrEmpty(InteractVerb) ? "Xem" : InteractVerb;
        }

        public void Interact(MansionTestPlayer player)
        {
            if (player == null || _isBeingHeld) return;

            if (VisualZoomOnly)
            {
                player.EnterVisualInspect(this);
                return;
            }

            if (HoldInHandWhileReading)
            {
                BeginHoldInHand();
                player.OpenDocument(DocumentTitle, BodyText, this);
                return;
            }

            player.OpenDocument(DocumentTitle, BodyText);
        }

        public void GetVisualInspectCameraPose(out Vector3 camPos, out Quaternion camRot)
        {
            // Frame the front face (+Z) of the painting / artwork cleanly in front of the player's eyes
            Bounds b = GetVisualBounds();
            Vector3 center = b.size.sqrMagnitude > 1e-5f ? b.center : transform.position;
            Vector3 frontDir = transform.forward;
            camPos = center + frontDir * VisualInspectDistance;
            camRot = Quaternion.LookRotation((center - camPos).normalized, Vector3.up);
        }

        private Bounds GetVisualBounds()
        {
            bool init = false;
            Bounds b = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        public void BeginHoldInHand()
        {
            if (!_hasSavedRestPose)
            {
                _restParent = transform.parent;
                _restWorldPos = transform.position;
                _restWorldRot = transform.rotation;
                _hasSavedRestPose = true;
            }

            _isBeingHeld = true;
            _returningToRest = false;
            SetCollidersEnabled(false);
        }

        public void EndHoldInHand()
        {
            if (!_isBeingHeld) return;
            _isBeingHeld = false;
            _returningToRest = true;
            SetCollidersEnabled(true);
        }

        public void UpdateHeldTransform(Transform camTransform, float dt)
        {
            if (!_isBeingHeld || camTransform == null) return;

            // Gentle subtle hand breathing sway while holding the open notebook
            float swayX = Mathf.Sin(Time.time * 1.4f) * 0.003f;
            float swayY = Mathf.Cos(Time.time * 2.1f) * 0.004f;
            Vector3 targetPos = camTransform.TransformPoint(HoldLocalOffset + new Vector3(swayX, swayY, 0f));
            Quaternion targetRot = camTransform.rotation * Quaternion.Euler(HoldLocalEuler);

            float t = 1f - Mathf.Exp(-14f * dt);
            transform.position = Vector3.Lerp(transform.position, targetPos, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
        }

        private void Update()
        {
            if (!_returningToRest || !_hasSavedRestPose) return;

            float t = 1f - Mathf.Exp(-16f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, _restWorldPos, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, _restWorldRot, t);

            if ((transform.position - _restWorldPos).sqrMagnitude < 0.00005f &&
                Quaternion.Angle(transform.rotation, _restWorldRot) < 0.4f)
            {
                transform.position = _restWorldPos;
                transform.rotation = _restWorldRot;
                if (transform.parent != _restParent)
                    transform.SetParent(_restParent, worldPositionStays: true);
                _returningToRest = false;
            }
        }

        private void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = enabled;
            }
        }
    }
}

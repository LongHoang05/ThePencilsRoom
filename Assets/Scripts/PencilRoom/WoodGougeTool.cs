using System;
using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Woodcarving Gouge tool (SM_Tool_WoodcarvingGouge.glb) with Blade_Tip along local +Z:
    /// - Pick up from workbench into RightHand_Socket (switches hand to HoldGouge pose) &amp; return to rest anchor
    /// - Executes tactile forward gouging strokes along the clamped cedar billet (using TweenExtensions)
    /// - Fires OnGougeStroke(Vector3 bladeTipWorldPos) to trigger wood-shaving particles &amp; carving SFX
    /// </summary>
    public class WoodGougeTool : MonoBehaviour
    {
        [Header("Tool References")]
        [Tooltip("Điểm đầu lưỡi đục nằm dọc theo trục +Z cục bộ để phát mùn cưa và âm thanh bào gỗ.")]
        public Transform BladeTip;
        [Tooltip("Vị trí đặt nghỉ trên mặt bàn Trạm 1 khi người chơi thả cây đục.")]
        public Transform RestAnchor;

        [Header("Hand Socket Offsets (HoldGouge)")]
        public Vector3 SocketLocalPosition = new Vector3(0.01f, 0.005f, 0.03f);
        public Vector3 SocketLocalEuler = new Vector3(12f, 0f, 0f);

        [Header("Gouge Stroke Animation")]
        [Tooltip("Quãng đường đẩy lưỡi đục trượt dọc phôi gỗ mỗi nhát (m).")]
        public float StrokeDistance = 0.14f;
        [Tooltip("Thời gian đẩy tới của 1 nhát đục (giây).")]
        public float StrokePushDuration = 0.24f;
        [Tooltip("Thời gian rút lưỡi về vị trí chuẩn bị (giây).")]
        public float StrokeReturnDuration = 0.16f;

        public bool IsHeld { get; private set; }
        public bool IsStroking { get; private set; }

        /// <summary>
        /// Bắn ra đúng khoảnh khắc lưỡi đục ăn vào gỗ (truyền tọa độ thế giới của Blade_Tip).
        /// </summary>
        public event Action<Vector3> OnGougeStroke;

        private HandPoseController _holdingHand;
        private Transform _originalParent;
        private Vector3 _originalLocalPos;
        private Quaternion _originalLocalRot;
        private int _originalLayer;
        private float _strokeCooldown;

        private void Awake()
        {
            _originalParent = transform.parent;
            _originalLocalPos = transform.localPosition;
            _originalLocalRot = transform.localRotation;
            _originalLayer = gameObject.layer;
            EnsureBladeTip();
        }

        private void Update()
        {
            if (_strokeCooldown > 0f)
                _strokeCooldown -= Time.deltaTime;
        }

        public void EnsureBladeTip()
        {
            if (BladeTip != null) return;
            var existing = transform.Find("Blade_Tip");
            if (existing != null)
            {
                BladeTip = existing;
                return;
            }
            var tip = new GameObject("Blade_Tip").transform;
            tip.SetParent(transform, false);
            tip.localPosition = new Vector3(0f, 0f, 0.13f); // Local +Z tip
            BladeTip = tip;
        }

        /// <summary>
        /// Nhặt cây đục từ mặt bàn gắn vào RightHand_Socket của tay phải và chuyển pose HoldGouge.
        /// </summary>
        public void PickUp(HandPoseController rightHand)
        {
            if (IsHeld || rightHand == null) return;
            _holdingHand = rightHand;
            IsHeld = true;

            rightHand.AttachToolToSocket(transform, SocketLocalPosition, SocketLocalEuler, HandPoseType.HoldGouge);
            SetLayerRecursive(gameObject, rightHand.gameObject.layer);
            PencilRoomAudio.Instance?.PlayWoodBump(0.32f);
        }

        /// <summary>
        /// Đặt trả cây đục về vị trí nghỉ trên mặt bàn Trạm 1 và trả tay về pose Relaxed.
        /// </summary>
        public void ReturnToBench()
        {
            if (!IsHeld) return;
            IsHeld = false;
            IsStroking = false;

            if (_holdingHand != null)
            {
                _holdingHand.DetachToolFromSocket(transform, RestAnchor != null ? RestAnchor.parent : _originalParent);
                _holdingHand = null;
            }

            SetLayerRecursive(gameObject, _originalLayer);

            if (RestAnchor != null)
            {
                transform.SetParent(RestAnchor.parent, false);
                transform.DOLocalMove(RestAnchor.localPosition, 0.22f).SetEase(TweenEase.OutCubic);
                transform.DOLocalRotate(RestAnchor.localEulerAngles, 0.22f).SetEase(TweenEase.OutCubic);
            }
            else
            {
                transform.SetParent(_originalParent, false);
                transform.DOLocalMove(_originalLocalPos, 0.22f).SetEase(TweenEase.OutCubic);
                transform.DOLocalRotate(_originalLocalRot.eulerAngles, 0.22f).SetEase(TweenEase.OutCubic);
            }
            PencilRoomAudio.Instance?.PlayWoodBump(0.28f);
        }

        /// <summary>
        /// Thực hiện 1 nhát đẩy lưỡi đục trượt dọc theo chiều dài phôi gỗ và kích hoạt OnGougeStroke tại Blade_Tip.
        /// </summary>
        public bool PerformGougeStroke(Transform workpieceSocket, float progress01)
        {
            if (IsStroking || _strokeCooldown > 0f) return false;

            EnsureBladeTip();
            IsStroking = true;
            _strokeCooldown = StrokePushDuration + StrokeReturnDuration + 0.04f;

            Vector3 startPos = IsHeld ? SocketLocalPosition : transform.localPosition;
            Vector3 pushPos = startPos + new Vector3(0f, -0.012f, StrokeDistance);

            // Push forward along local +Z, fire OnGougeStroke mid-cut, then pull back smoothly
            transform.DOLocalMove(pushPos, StrokePushDuration).SetEase(TweenEase.OutCubic).OnComplete(() =>
            {
                Vector3 tipWorld = BladeTip != null
                    ? BladeTip.position
                    : (workpieceSocket != null ? workpieceSocket.position : transform.position);

                OnGougeStroke?.Invoke(tipWorld);
                PencilRoomAudio.Instance?.PlayKnifeCarve(0.65f);

                transform.DOLocalMove(startPos, StrokeReturnDuration).SetEase(TweenEase.InOutQuad).OnComplete(() =>
                {
                    IsStroking = false;
                });
            });

            return true;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            foreach (Transform c in go.transform)
                SetLayerRecursive(c.gameObject, layer);
        }
    }
}

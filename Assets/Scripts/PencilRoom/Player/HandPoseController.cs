using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum HandPoseType
    {
        Relaxed = 0,     // Thả lỏng tự nhiên
        GrabTool = 1,    // Cầm cán dụng cụ (gáo múc, xẻng bột, lọ keo, cọ)
        GripCrank = 2,   // Nắm chặt tay quay / cần gạt
        Point = 3,       // Duỗi ngón trỏ bấm nút / chỉ vào núm vặn
        PinchPencil = 4, // Cầm kẹp bút chì / lõi chì / bộ tẩy nhỏ
        GrabBlock = 5,   // Nắm khối gỗ Cedar thô / nắp gỗ
        CarryTray = 6,   // Bưng khay gốm chì sống / chì nung
        OpenReach = 7,   // Xòe bàn tay vươn ra đón / buông đồ vật
        GripHandle = 8,  // Nắm tay quay ê-tô cơ khí
        HoldGouge = 9    // Cầm cán đục gỗ (Woodcarving_Gouge)
    }

    [Serializable]
    public struct BonePoseData
    {
        public string BoneName;
        public Vector3 LocalEulerAngles;
    }

    [Serializable]
    public class HandPosePreset
    {
        public HandPoseType PoseType;
        public bool IsUserAuthored;
        public List<BonePoseData> Bones = new List<BonePoseData>();
    }

    /// <summary>
    /// Controls the rigged right hand (TayPhai.fbx / Right_Arm.fbx) finger poses, auto-detected curl axes,
    /// living finger breathing, FPS alignment, and RightHand_Socket attachment:
    /// - Automatically scans Thumb/Index/Middle/Ring/Pinky bones & computes exact inward curl axes from bone geometry
    /// - Smoothly transitions between 8 tactile hand poses relative to FBX rest pose (zero twisted fingers!)
    /// - Supports 1-click pose authoring directly in Scene View via ContextMenu or Custom Inspector
    /// </summary>
    public partial class HandPoseController : MonoBehaviour
    {
        [Header("Tool Attachment Socket")]
        [Tooltip("Điểm gắn đồ vật / dụng cụ nằm chính giữa lòng bàn tay.")]
        public Transform RightHandSocket;

        [Header("Hand Side & FPS Auto Alignment")]
        [Tooltip("Bật nếu đây là tay trái (Left_Arm) để tự động đối xứng hướng lòng bàn tay & góc cầm.")]
        public bool IsLeftHand = false;
        [Tooltip("Tự động căn hướng & tỷ lệ cánh tay về tư thế FPS chuẩn khi Awake (tắt sau khi bạn đã tự chỉnh vị trí tay/socket trong Scene View).")]
        public bool AutoAlignFpsPose = false;

        [Header("Rig & Bones (Tự động quét)")]
        public Transform ArmatureRoot;
        public Transform WristBone;
        public List<Transform> FingerBones = new List<Transform>();

        [Header("Pose Transition & Living Motion")]
        public HandPoseType CurrentPose = HandPoseType.Relaxed;
        [Tooltip("Thời gian chuyển đổi mượt giữa các tư thế ngón tay (giây).")]
        public float DefaultTransitionDuration = 0.18f;
        [Tooltip("Nhịp thở khẽ co duỗi đầu ngón tay để bàn tay luôn sống động.")]
        public bool EnableLivingFingerBreath = true;

        [Header("Saved Pose Presets (Lưu trực tiếp từ Scene View)")]
        public List<HandPosePreset> PosePresets = new List<HandPosePreset>();

        [HideInInspector]
        public List<BonePoseData> RestPoseBones = new List<BonePoseData>();

        private readonly Dictionary<string, Transform> _boneLookup = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Transform, Quaternion> _restLocalRots = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Vector3> _boneCurlAxes = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Vector3> _boneSpreadAxes = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, int> _boneFingerId = new Dictionary<Transform, int>(); // 0=Thumb, 1=Index, 2=Middle, 3=Ring, 4=Pinky
        private readonly Dictionary<Transform, int> _boneJointIdx = new Dictionary<Transform, int>(); // 1=Proximal, 2=Middle, 3=Distal

        private readonly Dictionary<Transform, Quaternion> _startRots = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Quaternion> _targetRots = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Quaternion> _currentBaseRots = new Dictionary<Transform, Quaternion>();

        private float _transitionTimer;
        private float _transitionDuration;
        private bool _isTransitioning;
        private bool _restCaptured;

        private void Awake()
        {
            bool hasNullFingers = FingerBones == null || FingerBones.Count == 0 || FingerBones.Exists(b => b == null);
            bool socketDetached = RightHandSocket == null || (WristBone != null && RightHandSocket.parent != WristBone);
            if (hasNullFingers || WristBone == null || socketDetached)
                AutoScanFingerBones();
            CaptureRestPoseAndComputeAxes();
            EnsureUrpArmMaterials();
            if (AutoAlignFpsPose)
                AutoAlignArmForFps();
            EnsureAllPresetsExist();
        }

        private void Start()
        {
            ApplyPoseImmediate(CurrentPose);
        }

        private void Update()
        {
            if (_isTransitioning)
            {
                _transitionTimer += Time.deltaTime;
                float t = _transitionDuration > 0.0001f ? Mathf.Clamp01(_transitionTimer / _transitionDuration) : 1f;
                float eased = t * t * (3f - 2f * t); // SmoothStep

                foreach (var kvp in _targetRots)
                {
                    Transform bone = kvp.Key;
                    if (bone == null) continue;
                    Quaternion from = _startRots.TryGetValue(bone, out var sr) ? sr : bone.localRotation;
                    Quaternion blended = Quaternion.Slerp(from, kvp.Value, eased);
                    _currentBaseRots[bone] = blended;
                    bone.localRotation = blended;
                }

                if (t >= 1f)
                    _isTransitioning = false;
            }

            if (EnableLivingFingerBreath && Application.isPlaying && FingerBones != null && FingerBones.Count > 0)
            {
                float amp = CurrentPose == HandPoseType.Relaxed ? 2.4f : (CurrentPose == HandPoseType.OpenReach ? 1.8f : 0.7f);
                float now = Time.time;
                for (int i = 0; i < FingerBones.Count; i++)
                {
                    Transform bone = FingerBones[i];
                    if (bone == null) continue;
                    if (!_currentBaseRots.TryGetValue(bone, out Quaternion baseRot)) continue;
                    if (!_boneCurlAxes.TryGetValue(bone, out Vector3 curlAxis)) continue;
                    int fId = _boneFingerId.TryGetValue(bone, out int fi) ? fi : 1;
                    int jIdx = _boneJointIdx.TryGetValue(bone, out int ji) ? ji : 1;
                    if (CurrentPose == HandPoseType.Point && fId == 1) continue; // Keep pointing index steady

                    float wave = Mathf.Sin(now * 1.85f + fId * 0.42f + jIdx * 0.25f) * amp * (jIdx == 1 ? 0.65f : 1.0f);
                    bone.localRotation = baseRot * Quaternion.AngleAxis(wave, curlAxis);
                }
            }
        }

        /// <summary>
        /// Chuyển đổi mượt mà sang tư thế tay mong muốn trong Runtime.
        /// </summary>
        public void SetPose(HandPoseType pose, float duration = -1f)
        {
            CurrentPose = pose;
            if (!_restCaptured)
                CaptureRestPoseAndComputeAxes();
            EnsureAllPresetsExist();

            var preset = GetPreset(pose);
            if (preset == null || preset.Bones == null || preset.Bones.Count == 0)
                return;

            if (_boneLookup.Count == 0)
                RebuildBoneLookup();

            _startRots.Clear();
            _targetRots.Clear();

            for (int i = 0; i < preset.Bones.Count; i++)
            {
                var data = preset.Bones[i];
                if (_boneLookup.TryGetValue(data.BoneName, out Transform bone) && bone != null)
                {
                    _startRots[bone] = _currentBaseRots.TryGetValue(bone, out var curB) ? curB : bone.localRotation;
                    _targetRots[bone] = Quaternion.Euler(data.LocalEulerAngles);
                }
            }

            if (!Application.isPlaying || duration == 0f)
            {
                foreach (var kvp in _targetRots)
                {
                    if (kvp.Key != null)
                    {
                        kvp.Key.localRotation = kvp.Value;
                        _currentBaseRots[kvp.Key] = kvp.Value;
                    }
                }
                _isTransitioning = false;
                return;
            }

            _transitionDuration = duration > 0f ? duration : Mathf.Max(0.05f, DefaultTransitionDuration);
            _transitionTimer = 0f;
            _isTransitioning = true;
        }

        /// <summary>
        /// Áp dụng tư thế ngay lập tức (dùng khi Preview trong Scene View hoặc khởi tạo).
        /// </summary>
        public void ApplyPoseImmediate(HandPoseType pose)
        {
            SetPose(pose, 0f);
        }

        /// <summary>
        /// Trả lại toàn bộ xương ngón tay về góc rest ban đầu của file FBX.
        /// </summary>
        public void ResetToRestPose()
        {
            if (_boneLookup.Count == 0) RebuildBoneLookup();
            if (RestPoseBones != null && RestPoseBones.Count > 0)
            {
                for (int i = 0; i < RestPoseBones.Count; i++)
                {
                    var d = RestPoseBones[i];
                    if (_boneLookup.TryGetValue(d.BoneName, out Transform bone) && bone != null)
                    {
                        Quaternion q = Quaternion.Euler(d.LocalEulerAngles);
                        bone.localRotation = q;
                        _restLocalRots[bone] = q;
                        _currentBaseRots[bone] = q;
                    }
                }
                _isTransitioning = false;
                return;
            }

            if (!_restCaptured) CaptureRestPoseAndComputeAxes();
            foreach (var kvp in _restLocalRots)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.localRotation = kvp.Value;
                    _currentBaseRots[kvp.Key] = kvp.Value;
                }
            }
            _isTransitioning = false;
        }

        /// <summary>
        /// Gắn một dụng cụ (gáo nước, xẻng bột, que khuấy...) vào RightHand_Socket trong lòng bàn tay.
        /// </summary>
        public void AttachToolToSocket(Transform tool, Vector3 localPosOffset, Vector3 localEulerOffset, HandPoseType grabPose = HandPoseType.GrabTool)
        {
            if (tool == null) return;
            EnsureRightHandSocket();
            tool.SetParent(RightHandSocket, false);
            tool.localPosition = localPosOffset;
            tool.localRotation = Quaternion.Euler(localEulerOffset);
            SetPose(grabPose);
        }

        /// <summary>
        /// Thả dụng cụ khỏi RightHand_Socket và trả tay về tư thế thả lỏng.
        /// </summary>
        public void DetachToolFromSocket(Transform tool, Transform newParent = null)
        {
            if (tool != null && tool.parent == RightHandSocket)
                tool.SetParent(newParent, true);
            SetPose(HandPoseType.Relaxed);
        }

        private Transform _worldGripAnchor;
        private Transform _worldAimCamera;
        private bool _worldAimLeftShoulder;
        private Transform _savedArmParent;
        private Vector3 _savedArmLocalPos;
        private Quaternion _savedArmLocalRot;
        private bool _isAnchoredToWorld;

        /// <summary>
        /// Gắn tạm cánh tay phải bám theo điểm nắm trên tay quay ê-tô (HandleGripAnchor) với pose GripHandle.
        /// </summary>
        public void AttachToWorldAnchor(Transform worldAnchor, HandPoseType pose = HandPoseType.GripHandle, Transform aimFromCamera = null, bool useLeftShoulder = false)
        {
            if (worldAnchor == null) return;
            if (!_isAnchoredToWorld)
            {
                _savedArmParent = transform.parent;
                _savedArmLocalPos = transform.localPosition;
                _savedArmLocalRot = transform.localRotation;
                _isAnchoredToWorld = true;
            }
            _worldGripAnchor = worldAnchor;
            _worldAimCamera = aimFromCamera;
            _worldAimLeftShoulder = useLeftShoulder;
            SetPose(pose, 0.12f);
        }

        /// <summary>
        /// Nhả tay khỏi tay quay ê-tô và trả cánh tay về ArmsHolder với tư thế Relaxed.
        /// </summary>
        public void ReleaseFromWorldAnchor(HandPoseType returnPose = HandPoseType.Relaxed)
        {
            if (!_isAnchoredToWorld) return;
            _worldGripAnchor = null;
            _isAnchoredToWorld = false;
            if (_savedArmParent != null)
            {
                transform.SetParent(_savedArmParent, false);
                transform.DOLocalMove(_savedArmLocalPos, 0.18f).SetEase(TweenEase.OutCubic);
                transform.DOLocalRotate(_savedArmLocalRot.eulerAngles, 0.18f).SetEase(TweenEase.OutCubic);
            }
            SetPose(returnPose, 0.18f);
        }

        private void LateUpdate()
        {
            if (_isAnchoredToWorld && _worldGripAnchor != null)
            {
                Quaternion targetRot;
                if (_worldAimCamera != null)
                {
                    // Aim forearm naturally from off-screen lower-left / lower-right shoulder toward anchor (zero floating elbow cuff & zero 360° wrist twist!)
                    Vector3 shoulder = _worldAimCamera.position
                        + _worldAimCamera.right * (_worldAimLeftShoulder ? -0.32f : 0.28f)
                        - _worldAimCamera.up * 0.28f
                        - _worldAimCamera.forward * 0.12f;
                    Vector3 dir = _worldGripAnchor.position - shoulder;
                    if (dir.sqrMagnitude < 0.0001f) dir = _worldAimCamera.forward;
                    targetRot = Quaternion.LookRotation(dir.normalized, _worldAimCamera.up);
                }
                else
                {
                    targetRot = _worldGripAnchor.rotation;
                }

                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 18f);
                Vector3 socketOffsetWorld = RightHandSocket != null
                    ? (RightHandSocket.position - transform.position)
                    : Vector3.zero;
                Vector3 desiredPos = _worldGripAnchor.position - socketOffsetWorld;
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 22f);
            }
        }

    }
}

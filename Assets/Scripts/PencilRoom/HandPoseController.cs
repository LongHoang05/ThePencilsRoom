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
    public class HandPoseController : MonoBehaviour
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

        // =========================================================================
        // AUTO-SCAN RIG, EXACT BONE-AXIS CURL DETECTION & FPS ALIGNMENT
        // =========================================================================

        [ContextMenu("1. Quét Tự Động Xương Ngón Tay & Tạo Socket")]
        public void AutoScanFingerBones()
        {
            // 1. Locate Armature root
            if (ArmatureRoot == null)
            {
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    if (t == transform) continue;
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("armature") || n.Contains("skeleton") || n.Contains("rig"))
                    {
                        ArmatureRoot = t;
                        break;
                    }
                }
                if (ArmatureRoot == null) ArmatureRoot = transform;
            }

            // 2. Locate Wrist / Palm bone (Hand.R)
            WristBone = FindWristOrPalmBone(ArmatureRoot);

            // 3. Collect all finger bones underneath WristBone
            FingerBones.Clear();
            Transform scanRoot = WristBone != null ? WristBone : ArmatureRoot;
            CollectFingerBonesRecursive(scanRoot, FingerBones);

            // 4. Rebuild lookups, detect geometric curl axes & calibrate palm socket
            RebuildBoneLookup();
            _restCaptured = false;
            CaptureRestPoseAndComputeAxes();
            EnsureRightHandSocket();
            CalibratePalmSocketTransform();
            EnsureAllPresetsExist(rebuildAutoPresets: true);

            Debug.Log($"[HandPoseController] Đã quét được {FingerBones.Count} xương ngón tay dưới '{scanRoot.name}'. Socket: '{(RightHandSocket != null ? RightHandSocket.name : "null")}'.");
        }

        [ContextMenu("2. Căn Hướng & Tỷ Lệ Cánh Tay Chuẩn FPS")]
        public void AutoAlignArmForFps()
        {
            if (transform.parent == null) return;
            if (WristBone == null) AutoScanFingerBones();
            if (WristBone == null) return;

            Transform middle1 = FindBoneByKeyword("middle_01") ?? FindBoneByKeyword("middle");
            Transform thumbRef = FindBoneByKeyword("thumb_02") ?? FindBoneByKeyword("thumb_01") ?? FindBoneByKeyword("thumb");
            Transform pinky1 = FindBoneByKeyword("pinky_01") ?? FindBoneByKeyword("pinky");
            Transform lowerArm = FindBoneByKeyword("lowerarm") ?? FindBoneByKeyword("forearm");

            // Reset to clean local transform first so measurements are deterministic
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            // 1. Scale arm to realistic 1:1 human proportions (~0.34m from LowerArm to Middle knuckle, or ~0.095m palm length)
            float desiredScale = 1f;
            if (lowerArm != null && middle1 != null)
            {
                float curForearmHand = Vector3.Distance(lowerArm.position, middle1.position);
                if (curForearmHand > 0.001f)
                    desiredScale = Mathf.Clamp(0.34f / curForearmHand, 0.005f, 100f);
            }
            else if (middle1 != null)
            {
                float curPalm = Vector3.Distance(WristBone.position, middle1.position);
                if (curPalm > 0.001f)
                    desiredScale = Mathf.Clamp(0.095f / curPalm, 0.005f, 100f);
            }
            transform.localScale = Vector3.one * desiredScale;

            // 2. Align hand orientation so fingers point forward-slightly-inward-up and back-of-hand faces outward-up!
            Transform holder = transform.parent;
            if (middle1 != null && thumbRef != null && pinky1 != null)
            {
                Vector3 fwdHolder = holder.InverseTransformDirection((middle1.position - WristBone.position).normalized);
                Vector3 thumbSideHolder = holder.InverseTransformDirection((thumbRef.position - pinky1.position).normalized);
                Vector3 palmInwardHolder = (IsLeftHand
                    ? Vector3.Cross(thumbSideHolder, fwdHolder)
                    : Vector3.Cross(fwdHolder, thumbSideHolder)).normalized;
                Vector3 backOfHandHolder = -palmInwardHolder;

                if (fwdHolder.sqrMagnitude > 0.01f && backOfHandHolder.sqrMagnitude > 0.01f)
                {
                    Quaternion curBasis = Quaternion.LookRotation(fwdHolder, backOfHandHolder);
                    float side = IsLeftHand ? -1f : 1f;
                    // Classic AAA FPS semi-supinated handshake pose (mirrored cleanly for Left Arm!)
                    Vector3 targetFwd = new Vector3(-0.14f * side, 0.16f, 0.98f).normalized;
                    Vector3 targetBackUp = new Vector3(0.88f * side, 0.46f, 0.06f).normalized;
                    Quaternion targetBasis = Quaternion.LookRotation(targetFwd, targetBackUp);
                    transform.localRotation = targetBasis * Quaternion.Inverse(curBasis);
                }
            }

            // 3. Anchor WristBone cleanly at ArmsHolder local target (0 for Right_Arm, wide mirrored left offset for Left_Arm to frame 0.38m ceramic tray!)
            Vector3 desiredWristLocal = IsLeftHand ? new Vector3(-0.49f, 0f, 0f) : Vector3.zero;
            Vector3 wristInHolder = holder.InverseTransformPoint(WristBone.position);
            transform.localPosition = desiredWristLocal - wristInHolder;

            // 4. Re-calibrate HandSocket inside the palm center after alignment
            EnsureRightHandSocket();
            CalibratePalmSocketTransform();
        }

        private void EnsureUrpArmMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.sharedMaterials == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    bool isUrpNative = m.shader != null && m.shader.isSupported && !m.shader.name.Contains("Error")
                        && (m.shader.name.Contains("Universal Render Pipeline") || m.shader.name.StartsWith("Shader Graphs/"));
                    if (!isUrpNative)
                    {
                        var upgraded = new Material(urpLit);
                        upgraded.name = m.name + "_URP";
                        Texture mainTex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap")
                            : (m.HasProperty("baseColorTexture") ? m.GetTexture("baseColorTexture")
                            : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null));
                        if (mainTex != null) upgraded.SetTexture("_BaseMap", mainTex);
                        Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                            : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                        upgraded.SetColor("_BaseColor", col);
                        upgraded.SetFloat("_Smoothness", 0.28f); // Natural matte skin/cloth, never plastic!
                        upgraded.SetFloat("_Metallic", 0f);
                        mats[i] = upgraded;
                        changed = true;
                    }
                    else if (m.HasProperty("_Smoothness") && m.GetFloat("_Smoothness") > 0.45f)
                    {
                        var inst = new Material(m);
                        inst.SetFloat("_Smoothness", 0.28f);
                        mats[i] = inst;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private void CaptureRestPoseAndComputeAxes()
        {
            if (_boneLookup.Count == 0) RebuildBoneLookup();
            _restLocalRots.Clear();
            _boneCurlAxes.Clear();
            _boneSpreadAxes.Clear();
            _boneFingerId.Clear();
            _boneJointIdx.Clear();

            Transform middle1 = FindBoneByKeyword("middle_01") ?? FindBoneByKeyword("middle");
            Transform thumbRef = FindBoneByKeyword("thumb_02") ?? FindBoneByKeyword("thumb_01") ?? FindBoneByKeyword("thumb");
            Transform pinky1 = FindBoneByKeyword("pinky_01") ?? FindBoneByKeyword("pinky");

            // Compute exact palm inward direction from real 3D bone layout
            Vector3 handFwdWorld = (WristBone != null && middle1 != null)
                ? (middle1.position - WristBone.position).normalized
                : transform.forward;
            Vector3 thumbSideWorld = (thumbRef != null && pinky1 != null)
                ? (thumbRef.position - pinky1.position).normalized
                : (IsLeftHand ? transform.right : -transform.right);
            Vector3 palmInwardWorld = (IsLeftHand
                ? Vector3.Cross(thumbSideWorld, handFwdWorld)
                : Vector3.Cross(handFwdWorld, thumbSideWorld)).normalized;
            if (palmInwardWorld.sqrMagnitude < 0.01f) palmInwardWorld = -transform.up;

            // Center of palm for opposing thumb bend direction
            Vector3 palmCenterWorld = (WristBone != null && middle1 != null)
                ? Vector3.Lerp(WristBone.position, middle1.position, 0.72f) + palmInwardWorld * (Vector3.Distance(WristBone.position, middle1.position) * 0.45f)
                : transform.position;

            for (int i = 0; i < FingerBones.Count; i++)
            {
                Transform bone = FingerBones[i];
                if (bone == null) continue;

                // Prefer serialized FBX rest rotation if already recorded so posing in Scene View never corrupts rest pose!
                Quaternion restRot = bone.localRotation;
                if (RestPoseBones != null && RestPoseBones.Count == FingerBones.Count)
                {
                    for (int r = 0; r < RestPoseBones.Count; r++)
                    {
                        if (string.Equals(RestPoseBones[r].BoneName, bone.name, StringComparison.OrdinalIgnoreCase))
                        {
                            restRot = Quaternion.Euler(RestPoseBones[r].LocalEulerAngles);
                            break;
                        }
                    }
                }
                _restLocalRots[bone] = restRot;
                _currentBaseRots[bone] = bone.localRotation;

                ClassifyFingerBone(bone, out int fId, out int jIdx);
                _boneFingerId[bone] = fId;
                _boneJointIdx[bone] = jIdx;

                // True longitudinal axis of this bone segment in world space
                Vector3 segFwdWorld = bone.childCount > 0
                    ? (bone.GetChild(0).position - bone.position).normalized
                    : (bone.parent != null ? (bone.position - bone.parent.position).normalized : handFwdWorld);
                if (segFwdWorld.sqrMagnitude < 0.001f) segFwdWorld = handFwdWorld;

                Vector3 inwardTarget = fId == 0
                    ? (palmCenterWorld - bone.position).normalized // Thumb bends opposing into palm center!
                    : palmInwardWorld;

                Vector3 worldCurlAxis = Vector3.Cross(segFwdWorld, inwardTarget).normalized;
                if (worldCurlAxis.sqrMagnitude < 0.01f) worldCurlAxis = Vector3.Cross(segFwdWorld, palmInwardWorld).normalized;
                if (worldCurlAxis.sqrMagnitude < 0.01f) worldCurlAxis = bone.right;

                Vector3 localCurlAxis = bone.InverseTransformDirection(worldCurlAxis).normalized;
                Vector3 localSpreadAxis = bone.InverseTransformDirection(palmInwardWorld).normalized;
                _boneCurlAxes[bone] = localCurlAxis.sqrMagnitude > 0.01f ? localCurlAxis : Vector3.right;
                _boneSpreadAxes[bone] = localSpreadAxis.sqrMagnitude > 0.01f ? localSpreadAxis : Vector3.up;
            }

            // Persist initial FBX rest pose once if not yet stored
            if ((RestPoseBones == null || RestPoseBones.Count != FingerBones.Count) && FingerBones.Count > 0)
            {
                RestPoseBones = new List<BonePoseData>(FingerBones.Count);
                for (int i = 0; i < FingerBones.Count; i++)
                {
                    var b = FingerBones[i];
                    if (b == null) continue;
                    RestPoseBones.Add(new BonePoseData
                    {
                        BoneName = b.name,
                        LocalEulerAngles = NormalizeEuler(_restLocalRots.TryGetValue(b, out var rq) ? rq.eulerAngles : b.localEulerAngles)
                    });
                }
            }

            _restCaptured = true;
        }

        private void ClassifyFingerBone(Transform bone, out int fingerId, out int jointIdx)
        {
            string n = bone.name.ToLowerInvariant();
            if (n.Contains("thumb") || n.Contains("ngon_cai") || n.Contains("f1")) fingerId = 0;
            else if (n.Contains("index") || n.Contains("ngon_tro") || n.Contains("f2")) fingerId = 1;
            else if (n.Contains("middle") || n.Contains("ngon_giua") || n.Contains("f3")) fingerId = 2;
            else if (n.Contains("ring") || n.Contains("ap_ut") || n.Contains("f4")) fingerId = 3;
            else if (n.Contains("pinky") || n.Contains("little") || n.Contains("ngon_ut") || n.Contains("f5")) fingerId = 4;
            else fingerId = 2;

            if (n.Contains("03") || n.Contains("_3") || n.Contains("distal") || n.Contains("tip")) jointIdx = 3;
            else if (n.Contains("02") || n.Contains("_2") || n.Contains("inter")) jointIdx = 2;
            else if (n.Contains("01") || n.Contains("_1") || n.Contains("prox")) jointIdx = 1;
            else
            {
                // Fallback by depth from WristBone
                int depth = 1;
                Transform p = bone.parent;
                while (p != null && p != WristBone && p != transform && depth < 3)
                {
                    depth++;
                    p = p.parent;
                }
                jointIdx = depth;
            }
        }

        private Transform FindBoneByKeyword(string keyword)
        {
            string kw = keyword.ToLowerInvariant();
            Transform root = ArmatureRoot != null ? ArmatureRoot : transform;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == transform || t == RightHandSocket) continue;
                if (t.GetComponent<Renderer>() != null) continue;
                if (t.name.ToLowerInvariant().Contains(kw))
                    return t;
            }
            return null;
        }

        public void EnsureRightHandSocket()
        {
            Transform parentBone = WristBone != null ? WristBone : (ArmatureRoot != null ? ArmatureRoot : transform);
            string socketName = IsLeftHand ? "LeftHand_Socket" : "RightHand_Socket";

            if (RightHandSocket == null)
            {
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == socketName || t.name == "RightHand_Socket" || t.name == "LeftHand_Socket")
                    {
                        RightHandSocket = t;
                        RightHandSocket.name = socketName;
                        break;
                    }
                }
            }

            if (RightHandSocket == null)
            {
                var socketGo = new GameObject(socketName);
                socketGo.transform.SetParent(parentBone, false);
                socketGo.transform.localPosition = new Vector3(0f, 0.06f, 0.02f);
                socketGo.transform.localRotation = Quaternion.identity;
                socketGo.layer = gameObject.layer;
                RightHandSocket = socketGo.transform;
                return;
            }

            if (parentBone != null && RightHandSocket.parent != parentBone)
                RightHandSocket.SetParent(parentBone, true);
            RightHandSocket.gameObject.layer = gameObject.layer;
        }

        private void CalibratePalmSocketTransform()
        {
            if (RightHandSocket == null || WristBone == null) return;
            Transform middle1 = FindBoneByKeyword("middle_01") ?? FindBoneByKeyword("middle");
            Transform thumbRef = FindBoneByKeyword("thumb_02") ?? FindBoneByKeyword("thumb_01") ?? FindBoneByKeyword("thumb");
            Transform pinky1 = FindBoneByKeyword("pinky_01") ?? FindBoneByKeyword("pinky");
            if (middle1 == null || thumbRef == null || pinky1 == null) return;

            Vector3 handFwd = (middle1.position - WristBone.position).normalized;
            Vector3 thumbSide = (thumbRef.position - pinky1.position).normalized;
            Vector3 palmInward = (IsLeftHand
                ? Vector3.Cross(thumbSide, handFwd)
                : Vector3.Cross(handFwd, thumbSide)).normalized;
            float palmLen = Vector3.Distance(WristBone.position, middle1.position);

            // Place socket squarely inside the curled finger pocket (just past the knuckles, embraced by fingers + thumb!)
            Vector3 palmCenterWorld = Vector3.Lerp(WristBone.position, middle1.position, 1.14f) + palmInward * (palmLen * 0.34f);
            RightHandSocket.position = palmCenterWorld;
            // Canonical orientation on HandSocket: +Z = along fingers, +Y = toward thumb side (up)
            if (handFwd.sqrMagnitude > 0.01f && thumbSide.sqrMagnitude > 0.01f)
                RightHandSocket.rotation = Quaternion.LookRotation(handFwd, thumbSide);
        }

        private Transform FindWristOrPalmBone(Transform root)
        {
            Transform bestByName = null;
            Transform bestByBranch = null;
            int maxChildCount = 0;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == transform || t == RightHandSocket) continue;
                if (t.GetComponent<Renderer>() != null) continue;

                string n = t.name.ToLowerInvariant();
                if (n.Contains("wrist") || n.Contains("hand") || n.Contains("palm"))
                    bestByName = t;

                int boneChildren = 0;
                for (int i = 0; i < t.childCount; i++)
                {
                    var c = t.GetChild(i);
                    if (c.GetComponent<Renderer>() == null && c.name != "RightHand_Socket")
                        boneChildren++;
                }
                if (boneChildren >= 4 && boneChildren > maxChildCount)
                {
                    maxChildCount = boneChildren;
                    bestByBranch = t;
                }
            }

            return bestByBranch != null ? bestByBranch : bestByName;
        }

        private void CollectFingerBonesRecursive(Transform parent, List<Transform> result)
        {
            if (parent == null) return;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child == null) continue;
                if (child == RightHandSocket || child.name == "RightHand_Socket") continue;
                if (child.GetComponent<Renderer>() != null) continue;

                string lower = child.name.ToLowerInvariant();
                bool isEndNub = lower.EndsWith("_end") || lower.Contains("nub");
                bool isMetacarpal = lower.StartsWith("palm_") || lower.Contains("metacarpal");
                if (!isEndNub && !isMetacarpal)
                    result.Add(child);

                CollectFingerBonesRecursive(child, result);
            }
        }

        private void RebuildBoneLookup()
        {
            _boneLookup.Clear();
            if (FingerBones == null) return;
            for (int i = 0; i < FingerBones.Count; i++)
            {
                var b = FingerBones[i];
                if (b != null && !_boneLookup.ContainsKey(b.name))
                    _boneLookup[b.name] = b;
            }
        }

        public void EnsureAllPresetsExist(bool rebuildAutoPresets = false)
        {
            if (!_restCaptured && FingerBones != null && FingerBones.Count > 0)
                CaptureRestPoseAndComputeAxes();

            foreach (HandPoseType pt in Enum.GetValues(typeof(HandPoseType)))
            {
                var existing = GetPreset(pt);
                if (existing == null)
                {
                    existing = new HandPosePreset { PoseType = pt };
                    PosePresets.Add(existing);
                }

                // Populate accurate relative-rest-pose curl unless user explicitly hand-authored this preset!
                bool emptyOrStale = existing.Bones == null || existing.Bones.Count != FingerBones.Count;
                if ((emptyOrStale || (rebuildAutoPresets && !existing.IsUserAuthored)) && FingerBones.Count > 0)
                {
                    PopulateStarterPreset(existing);
                }
            }
        }

        private void PopulateStarterPreset(HandPosePreset preset)
        {
            preset.Bones.Clear();
            foreach (var bone in FingerBones)
            {
                if (bone == null) continue;
                Quaternion rest = _restLocalRots.TryGetValue(bone, out var rr) ? rr : bone.localRotation;
                Vector3 curlAxis = _boneCurlAxes.TryGetValue(bone, out var ca) ? ca : Vector3.right;
                Vector3 spreadAxis = _boneSpreadAxes.TryGetValue(bone, out var sa) ? sa : Vector3.up;
                int fId = _boneFingerId.TryGetValue(bone, out int fi) ? fi : 2; // 0=Thumb..4=Pinky
                int jIdx = _boneJointIdx.TryGetValue(bone, out int ji) ? ji : 1; // 1..3

                GetProceduralFingerAngles(preset.PoseType, fId, jIdx, out float curlDeg, out float spreadDeg);
                Quaternion targetQ = rest * Quaternion.AngleAxis(curlDeg, curlAxis) * Quaternion.AngleAxis(spreadDeg, spreadAxis);

                preset.Bones.Add(new BonePoseData
                {
                    BoneName = bone.name,
                    LocalEulerAngles = NormalizeEuler(targetQ.eulerAngles)
                });
            }
        }

        private static void GetProceduralFingerAngles(HandPoseType pose, int fId, int jIdx, out float curlDeg, out float spreadDeg)
        {
            curlDeg = 0f;
            spreadDeg = 0f;
            bool isThumb = fId == 0;
            bool isIndex = fId == 1;
            bool isMiddle = fId == 2;
            float fingerCascade = fId * 3.5f; // Natural cascade: pinky curls slightly deeper than index!

            switch (pose)
            {
                case HandPoseType.Relaxed:
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 10f : (jIdx == 2 ? 12f : 8f);
                    else
                        curlDeg = (jIdx == 1 ? 14f : (jIdx == 2 ? 20f : 14f)) + fingerCascade;
                    break;

                case HandPoseType.OpenReach:
                    if (isThumb) { curlDeg = -6f; spreadDeg = jIdx == 1 ? -14f : 0f; }
                    else
                    {
                        curlDeg = jIdx == 1 ? -4f : 6f;
                        spreadDeg = jIdx == 1 ? (fId - 2.2f) * 6.5f : 0f;
                    }
                    break;

                case HandPoseType.PinchPencil:
                    // Snug wrap around a thin 1.8cm pencil barrel: index/middle/ring hug barrel cleanly with zero clipping!
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 34f : (jIdx == 2 ? 28f : 20f);
                    else if (isIndex)
                        curlDeg = jIdx == 1 ? 44f : (jIdx == 2 ? 56f : 38f);
                    else if (isMiddle)
                        curlDeg = jIdx == 1 ? 52f : (jIdx == 2 ? 64f : 42f);
                    else
                        curlDeg = jIdx == 1 ? 60f : (jIdx == 2 ? 72f : 48f);
                    break;

                case HandPoseType.GrabBlock:
                    // Firm wrap sized specifically for a 4.4cm square cedar wood block (zero fingertip clipping!)
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 26f : (jIdx == 2 ? 22f : 16f);
                    else
                        curlDeg = (jIdx == 1 ? 32f : (jIdx == 2 ? 42f : 28f)) + fingerCascade * 0.4f;
                    break;

                case HandPoseType.CarryTray:
                    // Supportive open-palm grip holding the edge of the ceramic lead tray
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 18f : 14f;
                    else
                        curlDeg = jIdx == 1 ? 24f : (jIdx == 2 ? 32f : 22f);
                    break;

                case HandPoseType.GrabTool:
                    // Snug cylindrical wrap around a scoop / ladle / bottle / brush handle
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 34f : (jIdx == 2 ? 32f : 20f);
                    else
                        curlDeg = (jIdx == 1 ? 52f : (jIdx == 2 ? 64f : 46f)) + fingerCascade * 0.5f;
                    break;

                case HandPoseType.GripCrank:
                    // Tight fist grip on a heavy hand crank or lever
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 42f : (jIdx == 2 ? 40f : 28f);
                    else
                        curlDeg = jIdx == 1 ? 68f : (jIdx == 2 ? 82f : 62f);
                    break;

                case HandPoseType.Point:
                    // Crisp extended index finger; other 3 fingers curled into palm; thumb braced at side
                    if (isIndex)
                        curlDeg = jIdx == 1 ? 2f : 4f;
                    else if (isThumb)
                        curlDeg = jIdx == 1 ? 32f : (jIdx == 2 ? 28f : 18f);
                    else
                        curlDeg = jIdx == 1 ? 72f : (jIdx == 2 ? 84f : 64f);
                    break;

                case HandPoseType.GripHandle:
                    // Firm fist wrap around the mechanical bench vise handle
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 40f : (jIdx == 2 ? 38f : 26f);
                    else
                        curlDeg = (jIdx == 1 ? 66f : (jIdx == 2 ? 78f : 58f)) + fingerCascade * 0.4f;
                    break;

                case HandPoseType.HoldGouge:
                    // Woodcarving gouge grip: palm hugs wooden handle, index guides shaft forward along +Z
                    if (isThumb)
                        curlDeg = jIdx == 1 ? 30f : (jIdx == 2 ? 26f : 18f);
                    else if (isIndex)
                        curlDeg = jIdx == 1 ? 36f : (jIdx == 2 ? 44f : 30f);
                    else
                        curlDeg = (jIdx == 1 ? 56f : (jIdx == 2 ? 68f : 48f)) + fingerCascade * 0.4f;
                    break;
            }
        }

        public HandPosePreset GetPreset(HandPoseType poseType)
        {
            if (PosePresets == null) return null;
            for (int i = 0; i < PosePresets.Count; i++)
            {
                if (PosePresets[i].PoseType == poseType)
                    return PosePresets[i];
            }
            return null;
        }

        // =========================================================================
        // 1-CLICK SCENE VIEW POSE CAPTURE (Record current finger rotations!)
        // =========================================================================

        public void CaptureCurrentPoseToPreset(HandPoseType targetPose)
        {
            if (FingerBones == null || FingerBones.Count == 0)
                AutoScanFingerBones();

            EnsureAllPresetsExist();
            var preset = GetPreset(targetPose);
            if (preset == null) return;

            preset.IsUserAuthored = true;
            preset.Bones.Clear();
            for (int i = 0; i < FingerBones.Count; i++)
            {
                var bone = FingerBones[i];
                if (bone == null) continue;
                preset.Bones.Add(new BonePoseData
                {
                    BoneName = bone.name,
                    LocalEulerAngles = NormalizeEuler(bone.localEulerAngles)
                });
            }

            CurrentPose = targetPose;
            Debug.Log($"[HandPoseController] Đã lưu {preset.Bones.Count} xương ngón tay vào preset '{targetPose}'!");
        }

        private static Vector3 NormalizeEuler(Vector3 euler)
        {
            return new Vector3(
                Mathf.DeltaAngle(0f, euler.x),
                Mathf.DeltaAngle(0f, euler.y),
                Mathf.DeltaAngle(0f, euler.z));
        }

        [ContextMenu("Lưu Tư Thế Hiện Tại -> Relaxed")]
        private void ContextCaptureRelaxed() => CaptureCurrentPoseToPreset(HandPoseType.Relaxed);

        [ContextMenu("Lưu Tư Thế Hiện Tại -> GrabTool")]
        private void ContextCaptureGrabTool() => CaptureCurrentPoseToPreset(HandPoseType.GrabTool);

        [ContextMenu("Lưu Tư Thế Hiện Tại -> GripCrank")]
        private void ContextCaptureGripCrank() => CaptureCurrentPoseToPreset(HandPoseType.GripCrank);

        [ContextMenu("Lưu Tư Thế Hiện Tại -> Point")]
        private void ContextCapturePoint() => CaptureCurrentPoseToPreset(HandPoseType.Point);

        [ContextMenu("Lưu Tư Thế Hiện Tại -> PinchPencil")]
        private void ContextCapturePinchPencil() => CaptureCurrentPoseToPreset(HandPoseType.PinchPencil);

        [ContextMenu("Lưu Tư Thế Hiện Tại -> GrabBlock")]
        private void ContextCaptureGrabBlock() => CaptureCurrentPoseToPreset(HandPoseType.GrabBlock);

        [ContextMenu("Preview -> Relaxed")]
        private void ContextPreviewRelaxed() => ApplyPoseImmediate(HandPoseType.Relaxed);

        [ContextMenu("Preview -> GrabTool")]
        private void ContextPreviewGrabTool() => ApplyPoseImmediate(HandPoseType.GrabTool);

        [ContextMenu("Preview -> GripCrank")]
        private void ContextPreviewGripCrank() => ApplyPoseImmediate(HandPoseType.GripCrank);

        [ContextMenu("Preview -> Point")]
        private void ContextPreviewPoint() => ApplyPoseImmediate(HandPoseType.Point);

        [ContextMenu("Preview -> PinchPencil")]
        private void ContextPreviewPinchPencil() => ApplyPoseImmediate(HandPoseType.PinchPencil);

        [ContextMenu("Preview -> GrabBlock")]
        private void ContextPreviewGrabBlock() => ApplyPoseImmediate(HandPoseType.GrabBlock);
    }
}

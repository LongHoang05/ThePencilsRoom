using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum HandPoseType
    {
        Relaxed = 0,   // Thả lỏng tự nhiên
        GrabTool = 1,  // Cầm cán dụng cụ (gáo múc, xẻng, que khuấy)
        GripCrank = 2, // Nắm chặt tay quay máy đùn
        Point = 3      // Duỗi ngón trỏ bấm nút / chỉ vào núm vặn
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
        public List<BonePoseData> Bones = new List<BonePoseData>();
    }

    /// <summary>
    /// Controls the rigged right hand (Right_Arm.fbx) finger poses &amp; RightHand_Socket tool attachment:
    /// - Automatically scans all finger bones under Armature
    /// - Smoothly transitions between Relaxed, GrabTool, GripCrank, and Point poses
    /// - Supports 1-click pose authoring directly in Scene View via ContextMenu or Custom Inspector
    /// </summary>
    public class HandPoseController : MonoBehaviour
    {
        [Header("Tool Attachment Socket")]
        [Tooltip("Điểm gắn dụng cụ nằm trong lòng bàn tay phải (gáo múc, xẻng bột, tay quay...).")]
        public Transform RightHandSocket;

        [Header("Rig &amp; Bones (Tự động quét)")]
        public Transform ArmatureRoot;
        public Transform WristBone;
        public List<Transform> FingerBones = new List<Transform>();

        [Header("Pose Transition")]
        public HandPoseType CurrentPose = HandPoseType.Relaxed;
        [Tooltip("Thời gian chuyển đổi mượt giữa các tư thế ngón tay (giây).")]
        public float DefaultTransitionDuration = 0.22f;

        [Header("Saved Pose Presets (Lưu trực tiếp từ Scene View)")]
        public List<HandPosePreset> PosePresets = new List<HandPosePreset>();

        private readonly Dictionary<string, Transform> _boneLookup = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Transform, Quaternion> _startRots = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Quaternion> _targetRots = new Dictionary<Transform, Quaternion>();
        private float _transitionTimer;
        private float _transitionDuration;
        private bool _isTransitioning;

        private void Awake()
        {
            if (FingerBones == null || FingerBones.Count == 0)
                AutoScanFingerBones();
            RebuildBoneLookup();
            EnsureAllPresetsExist();
        }

        private void Start()
        {
            ApplyPoseImmediate(CurrentPose);
        }

        private void Update()
        {
            if (!_isTransitioning) return;

            _transitionTimer += Time.deltaTime;
            float t = _transitionDuration > 0.0001f ? Mathf.Clamp01(_transitionTimer / _transitionDuration) : 1f;
            float eased = t * t * (3f - 2f * t); // SmoothStep

            foreach (var kvp in _targetRots)
            {
                Transform bone = kvp.Key;
                if (bone == null) continue;
                Quaternion from = _startRots.TryGetValue(bone, out var sr) ? sr : bone.localRotation;
                bone.localRotation = Quaternion.Slerp(from, kvp.Value, eased);
            }

            if (t >= 1f)
                _isTransitioning = false;
        }

        /// <summary>
        /// Chuyển đổi mượt mà sang tư thế tay mong muốn trong Runtime.
        /// </summary>
        public void SetPose(HandPoseType pose, float duration = -1f)
        {
            CurrentPose = pose;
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
                    _startRots[bone] = bone.localRotation;
                    _targetRots[bone] = Quaternion.Euler(data.LocalEulerAngles);
                }
            }

            if (!Application.isPlaying || duration == 0f)
            {
                foreach (var kvp in _targetRots)
                    if (kvp.Key != null) kvp.Key.localRotation = kvp.Value;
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

        // =========================================================================
        // AUTO-SCAN RIG &amp; RIGHTHAND_SOCKET CREATION
        // =========================================================================

        [ContextMenu("1. Quét Tự Động Xương Ngón Tay &amp; Tạo Socket")]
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

            // 2. Locate Wrist / Palm bone (the branching parent of the 5 metacarpal/finger chains)
            WristBone = FindWristOrPalmBone(ArmatureRoot);

            // 3. Collect all finger bones underneath WristBone (or all non-arm bones under Armature)
            FingerBones.Clear();
            Transform scanRoot = WristBone != null ? WristBone : ArmatureRoot;
            CollectFingerBonesRecursive(scanRoot, FingerBones);

            // 4. Ensure RightHand_Socket exists inside palm
            EnsureRightHandSocket();
            RebuildBoneLookup();
            EnsureAllPresetsExist();

            Debug.Log($"[HandPoseController] Đã quét được {FingerBones.Count} xương ngón tay dưới '{scanRoot.name}'. Socket: '{(RightHandSocket != null ? RightHandSocket.name : "null")}'.");
        }

        public void EnsureRightHandSocket()
        {
            if (RightHandSocket != null) return;

            // Search existing
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "RightHand_Socket")
                {
                    RightHandSocket = t;
                    return;
                }
            }

            Transform parentBone = WristBone != null ? WristBone : (ArmatureRoot != null ? ArmatureRoot : transform);
            var socketGo = new GameObject("RightHand_Socket");
            socketGo.transform.SetParent(parentBone, false);
            // Offset slightly into center of palm
            socketGo.transform.localPosition = new Vector3(0f, 0.085f, 0.025f);
            socketGo.transform.localRotation = Quaternion.identity;
            socketGo.layer = gameObject.layer;
            RightHandSocket = socketGo.transform;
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

                // In a 5-finger rig, the wrist/forearm tip branches into 5 metacarpal/finger roots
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
                if (!isEndNub)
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

        public void EnsureAllPresetsExist()
        {
            foreach (HandPoseType pt in Enum.GetValues(typeof(HandPoseType)))
            {
                var existing = GetPreset(pt);
                if (existing == null)
                {
                    existing = new HandPosePreset { PoseType = pt };
                    PosePresets.Add(existing);
                }

                // Populate sensible procedural starter curl if empty so poses work right away
                if ((existing.Bones == null || existing.Bones.Count == 0) && FingerBones.Count > 0)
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
                string lower = bone.name.ToLowerInvariant();
                bool isMetacarpal = lower.Contains("meta") || lower.Contains("palm") || (WristBone != null && bone.parent == WristBone);
                bool isThumb = lower.Contains("thumb") || lower.Contains("ngon_cai") || lower.Contains("finger_0") || lower.Contains("f1");
                bool isIndex = lower.Contains("index") || lower.Contains("ngon_tro") || lower.Contains("finger_1") || lower.Contains("f2");

                Vector3 euler = bone.localEulerAngles;
                if (!isMetacarpal)
                {
                    float curlX = 0f;
                    switch (preset.PoseType)
                    {
                        case HandPoseType.Relaxed:
                            curlX = isThumb ? 8f : 18f;
                            break;
                        case HandPoseType.GrabTool:
                            curlX = isThumb ? 28f : 52f;
                            break;
                        case HandPoseType.GripCrank:
                            curlX = isThumb ? 38f : 72f;
                            break;
                        case HandPoseType.Point:
                            curlX = isIndex ? 4f : (isThumb ? 32f : 76f);
                            break;
                    }
                    euler = new Vector3(curlX, 0f, 0f);
                }

                preset.Bones.Add(new BonePoseData
                {
                    BoneName = bone.name,
                    LocalEulerAngles = euler
                });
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

        /// <summary>
        /// Lưu toàn bộ localEulerAngles hiện tại của các đốt ngón tay trong Scene View vào preset tương ứng.
        /// </summary>
        public void CaptureCurrentPoseToPreset(HandPoseType targetPose)
        {
            if (FingerBones == null || FingerBones.Count == 0)
                AutoScanFingerBones();

            EnsureAllPresetsExist();
            var preset = GetPreset(targetPose);
            if (preset == null) return;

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

        [ContextMenu("Preview -> Relaxed")]
        private void ContextPreviewRelaxed() => ApplyPoseImmediate(HandPoseType.Relaxed);

        [ContextMenu("Preview -> GrabTool")]
        private void ContextPreviewGrabTool() => ApplyPoseImmediate(HandPoseType.GrabTool);

        [ContextMenu("Preview -> GripCrank")]
        private void ContextPreviewGripCrank() => ApplyPoseImmediate(HandPoseType.GripCrank);

        [ContextMenu("Preview -> Point")]
        private void ContextPreviewPoint() => ApplyPoseImmediate(HandPoseType.Point);
    }
}

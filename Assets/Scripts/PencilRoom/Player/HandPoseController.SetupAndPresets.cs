using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class HandPoseController : MonoBehaviour
    {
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

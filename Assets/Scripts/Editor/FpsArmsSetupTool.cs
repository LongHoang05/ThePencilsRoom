using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom.Editor
{
    /// <summary>
    /// One-click URP FPS Arms Setup Tool (Menu: Tools/Setup FPS Arms):
    /// 1. Creates Layer "FPS_Arms" in TagManager.asset if missing
    /// 2. Excludes "FPS_Arms" from Main Camera Culling Mask
    /// 3. Creates child Overlay camera "ArmsCamera" (Near = 0.01, Culling = FPS_Arms only) and adds to Main Camera Stack
    /// 4. Creates hierarchy Main Camera -> ArmsHolder (FPSHandSway) -> Right_Arm (HandPoseController + RightHand_Socket)
    /// 5. Recursively assigns Right_Arm and all its children to Layer "FPS_Arms"
    /// </summary>
    public static class FpsArmsSetupTool
    {
        public const string FpsArmsLayerName = "FPS_Arms";
        public const string DefaultRightArmGlbPath = "Assets/Art/Models/Right_Arm.glb";
        public const string RiggedRightArmPrefabPath = "Assets/Art/Models/Right_Arm_Rigged.prefab";
        public const string RiggedRightArmMeshPath = "Assets/Art/Models/Right_Arm_Mesh.asset";
        public const string RiggedLeftArmPrefabPath = "Assets/Art/Models/Left_Arm_Rigged.prefab";
        public const string RiggedLeftArmMeshPath = "Assets/Art/Models/Left_Arm_Mesh.asset";
        public const string DefaultRightArmAssetPath = "Assets/Art/Models/Right_Arm.fbx";

        [MenuItem("Tools/Setup FPS Arms")]
        [MenuItem("Tools/Setup FPS Right Arm")]
        public static void SetupFpsArmsMenu()
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = GameObject.Find("Main Camera");
                if (camObj != null) mainCam = camObj.GetComponent<Camera>();
            }
            if (mainCam == null)
                mainCam = Object.FindFirstObjectByType<Camera>();

            if (mainCam == null)
            {
                EditorUtility.DisplayDialog("Setup FPS Arms", "Không tìm thấy Main Camera trong Scene hiện tại!", "OK");
                return;
            }

            var controller = SetupFpsArmsOnCamera(mainCam);
            if (controller != null)
            {
                EditorSceneManager.MarkSceneDirty(mainCam.gameObject.scene);
                Selection.activeGameObject = controller.gameObject;
                Debug.Log($"[Setup FPS Arms] Hoàn tất! Layer='{FpsArmsLayerName}', ArmsCamera Overlay đã thêm vào Stack, Right_Arm có {controller.FingerBones.Count} xương ngón tay.");
            }
        }

        /// <summary>
        /// Programmatic entry point (also called by PencilRoomBuilder.BuildScene).
        /// </summary>
        public static HandPoseController SetupFpsArmsOnCamera(Camera mainCam)
        {
            if (mainCam == null) return null;

            // 1. Ensure Layer "FPS_Arms" exists in ProjectSettings/TagManager.asset
            int fpsLayer = EnsureLayerExists(FpsArmsLayerName);
            if (fpsLayer < 0)
            {
                Debug.LogError("[Setup FPS Arms] Không còn slot Layer trống (8..31) để tạo Layer 'FPS_Arms'!");
                return null;
            }

            // 2. Remove FPS_Arms layer from Main Camera culling mask & ensure Base render type
            mainCam.cullingMask &= ~(1 << fpsLayer);
            var mainUrp = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (mainUrp == null)
                mainUrp = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            mainUrp.renderType = CameraRenderType.Base;

            // 3. Create or update child Overlay camera "ArmsCamera"
            Transform armsCamTr = mainCam.transform.Find("ArmsCamera");
            GameObject armsCamGo = armsCamTr != null ? armsCamTr.gameObject : new GameObject("ArmsCamera");
            if (armsCamTr == null)
                armsCamGo.transform.SetParent(mainCam.transform, false);
            armsCamGo.transform.localPosition = Vector3.zero;
            armsCamGo.transform.localRotation = Quaternion.identity;
            armsCamGo.transform.localScale = Vector3.one;

            var armsCam = armsCamGo.GetComponent<Camera>();
            if (armsCam == null) armsCam = armsCamGo.AddComponent<Camera>();
            armsCam.clearFlags = CameraClearFlags.Depth;
            armsCam.cullingMask = 1 << fpsLayer;
            armsCam.nearClipPlane = 0.01f;
            armsCam.farClipPlane = 10f;
            armsCam.fieldOfView = mainCam.fieldOfView;
            armsCam.depth = mainCam.depth + 1;

            var armsUrp = armsCamGo.GetComponent<UniversalAdditionalCameraData>();
            if (armsUrp == null) armsUrp = armsCamGo.AddComponent<UniversalAdditionalCameraData>();
            armsUrp.renderType = CameraRenderType.Overlay;
            armsUrp.renderPostProcessing = false; // Inherited from Main Camera stack

            // Add ArmsCamera to Main Camera Stack (no duplicates)
            if (mainUrp.cameraStack != null)
            {
                mainUrp.cameraStack.RemoveAll(c => c == null);
                if (!mainUrp.cameraStack.Contains(armsCam))
                    mainUrp.cameraStack.Add(armsCam);
            }
            EditorUtility.SetDirty(mainCam);
            EditorUtility.SetDirty(mainUrp);
            EditorUtility.SetDirty(armsCam);
            EditorUtility.SetDirty(armsUrp);

            // 4. Create or update Main Camera -> ArmsHolder (with FPSHandSway)
            Transform holderTr = mainCam.transform.Find("ArmsHolder");
            GameObject holderGo = holderTr != null ? holderTr.gameObject : new GameObject("ArmsHolder");
            if (holderTr == null)
            {
                holderGo.transform.SetParent(mainCam.transform, false);
                holderGo.transform.localScale = Vector3.one;
            }
            // Positioned so Wrist (Hand.R) + rolled sleeve cuff sit naturally in lower-right foreground
            holderGo.transform.localPosition = new Vector3(0.27f, -0.20f, 0.36f);
            holderGo.transform.localRotation = Quaternion.identity;
            var sway = holderGo.GetComponent<FPSHandSway>();
            if (sway == null) sway = holderGo.AddComponent<FPSHandSway>();
            sway.PlayerCharacterController = mainCam.GetComponentInParent<CharacterController>();

            // 5. Ensure Right_Arm & Left_Arm prefabs are cleanly built & skinned (from Right_Arm.glb) and instantiate under ArmsHolder
            GameObject rightArmPrefab = EnsureRiggedArmPrefab(isLeft: false) ?? FindRightArmAsset();
            GameObject leftArmPrefab = EnsureRiggedArmPrefab(isLeft: true);

            GameObject InstantiateOrReplaceArm(string childName, GameObject prefab)
            {
                Transform existingTr = holderGo.transform.Find(childName);
                GameObject go = existingTr != null ? existingTr.gameObject : null;
                if (go != null && prefab != null && PrefabUtility.GetCorrespondingObjectFromSource(go) != prefab)
                {
                    Object.DestroyImmediate(go);
                    go = null;
                }
                if (go == null && prefab != null)
                {
                    go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holderGo.transform);
                    go.name = childName;
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                }
                return go;
            }

            GameObject rightArmGo = InstantiateOrReplaceArm("Right_Arm", rightArmPrefab);
            if (rightArmGo == null)
            {
                Debug.LogWarning("[Setup FPS Arms] Không tìm thấy Right_Arm.glb / Right_Arm.fbx trong Assets! Đã tạo GameObject trống 'Right_Arm'.");
                rightArmGo = new GameObject("Right_Arm");
                rightArmGo.transform.SetParent(holderGo.transform, false);
            }

            // 6. Attach HandPoseController on Right_Arm, scan bones, align to natural FPS pose & calibrate RightHand_Socket
            var poseCtrl = rightArmGo.GetComponent<HandPoseController>();
            if (poseCtrl == null) poseCtrl = rightArmGo.AddComponent<HandPoseController>();
            poseCtrl.IsLeftHand = false;
            poseCtrl.RestPoseBones?.Clear();
            poseCtrl.AutoScanFingerBones();
            poseCtrl.AutoAlignArmForFps();
            poseCtrl.AutoAlignFpsPose = false;
            poseCtrl.ApplyPoseImmediate(HandPoseType.Relaxed);

            // 6b. Setup Left_Arm (shown smoothly whenever holding 2-handed items like the Ceramic Lead Tray!)
            HandPoseController leftPoseCtrl = null;
            GameObject leftArmGo = InstantiateOrReplaceArm("Left_Arm", leftArmPrefab);
            if (leftArmGo != null)
            {
                leftPoseCtrl = leftArmGo.GetComponent<HandPoseController>();
                if (leftPoseCtrl == null) leftPoseCtrl = leftArmGo.AddComponent<HandPoseController>();
                leftPoseCtrl.IsLeftHand = true;
                leftPoseCtrl.RestPoseBones?.Clear();
                leftPoseCtrl.AutoScanFingerBones();
                leftPoseCtrl.AutoAlignArmForFps();
                leftPoseCtrl.AutoAlignFpsPose = false;
                leftPoseCtrl.ApplyPoseImmediate(HandPoseType.CarryTray);
                SetLayerRecursively(leftArmGo, fpsLayer);
                leftArmGo.SetActive(false); // Activated automatically when carrying 2-handed tray!
                EditorUtility.SetDirty(leftArmGo);
                EditorUtility.SetDirty(leftPoseCtrl);
            }

            // 7. Recursively assign Right_Arm & all children (including Socket & SkinnedMeshRenderer) to FPS_Arms layer
            SetLayerRecursively(rightArmGo, fpsLayer);

            // 8. Wire into PlayerController if present on parent Player
            var pc = mainCam.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                pc.RightArmPose = poseCtrl;
                pc.LeftArmPose = leftPoseCtrl;
                pc.ArmsHolderTransform = holderGo.transform;
                pc.ArmsSway = sway;
                // Permanently hide legacy static boxy glove placeholders so only the real Hand.glb arms ever show!
                if (pc.GloveHandTransform != null)
                    pc.GloveHandTransform.gameObject.SetActive(false);
                if (pc.LeftGloveHandTransform != null)
                    pc.LeftGloveHandTransform.gameObject.SetActive(false);
                EditorUtility.SetDirty(pc);
            }

            EditorUtility.SetDirty(holderGo);
            EditorUtility.SetDirty(rightArmGo);
            EditorUtility.SetDirty(poseCtrl);
            return poseCtrl;
        }

        public static int EnsureLayerExists(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;

            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0) return -1;

            var so = new SerializedObject(tagManagerAssets[0]);
            var layersProp = so.FindProperty("layers");
            if (layersProp == null || !layersProp.isArray) return -1;

            // Check if already exists in serialized array
            for (int i = 0; i < layersProp.arraySize; i++)
            {
                var elem = layersProp.GetArrayElementAtIndex(i);
                if (elem != null && elem.stringValue == layerName)
                    return i;
            }

            // Find first empty user layer (8..31)
            for (int i = 8; i < layersProp.arraySize; i++)
            {
                var elem = layersProp.GetArrayElementAtIndex(i);
                if (elem != null && string.IsNullOrEmpty(elem.stringValue))
                {
                    elem.stringValue = layerName;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                    return i;
                }
            }

            return -1;
        }

        private static GameObject EnsureRiggedArmPrefab(bool isLeft)
        {
            GameObject glbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultRightArmGlbPath);
            if (glbPrefab == null) return null;

            string prefabPath = isLeft ? RiggedLeftArmPrefabPath : RiggedRightArmPrefabPath;
            string meshPath = isLeft ? RiggedLeftArmMeshPath : RiggedRightArmMeshPath;
            string sideSuffix = isLeft ? ".L" : ".R";
            string otherSuffix = isLeft ? ".R" : ".L";

            // Reuse existing built rigged prefab if already generated & valid
            var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existingPrefab != null)
            {
                var existingSmr = existingPrefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (existingSmr != null && existingSmr.sharedMesh != null && existingSmr.sharedMesh.boneWeights.Length > 0 && existingSmr.sharedMaterial != null)
                    return existingPrefab;
            }

            // Instantiate GLB temporarily to extract single-side arm mesh, PBR material & build smooth skinned rig
            GameObject src = (GameObject)PrefabUtility.InstantiatePrefab(glbPrefab);
            src.transform.position = Vector3.zero;
            src.transform.rotation = Quaternion.identity;
            src.transform.localScale = Vector3.one;

            try
            {
                var srcMr = src.GetComponentInChildren<MeshRenderer>(true);
                var srcMf = srcMr != null ? srcMr.GetComponent<MeshFilter>() : null;
                if (srcMf == null || srcMf.sharedMesh == null) return isLeft ? null : glbPrefab;

                Mesh srcMesh = srcMf.sharedMesh;
                Material pbrMat = srcMr.sharedMaterial;

                Transform FindSrc(string n)
                {
                    if (string.IsNullOrEmpty(n)) return null;
                    foreach (Transform t in src.GetComponentsInChildren<Transform>(true))
                        if (t.name == n) return t;
                    return null;
                }

                Transform srcForearm = FindSrc("Forearm" + sideSuffix);
                Transform srcOtherForearm = FindSrc("Forearm" + otherSuffix);
                Transform srcWristRef = FindSrc("Forearm" + sideSuffix + ".001") ?? FindSrc("Hand" + sideSuffix) ?? srcForearm;
                if (srcForearm == null || srcWristRef == null) return isLeft ? null : glbPrefab;

                float splitX = srcOtherForearm != null ? (srcOtherForearm.position.x + srcForearm.position.x) * 0.5f : float.NegativeInfinity;
                bool keepGreater = srcOtherForearm == null || srcForearm.position.x >= srcOtherForearm.position.x;
                Vector3 origin = srcWristRef.position;

                // Build clean centered single-arm rig hierarchy
                var rootGo = new GameObject(isLeft ? "Left_Arm_Rigged" : "Right_Arm_Rigged");
                var armatureGo = new GameObject("Armature");
                armatureGo.transform.SetParent(rootGo.transform, false);

                var bonesList = new List<Transform>();
                var segA = new List<Vector3>();
                var segB = new List<Vector3>();
                var isFingerBone = new List<bool>();
                var parentIdx = new List<int>();

                Transform MakeBone(string boneName, Transform parent, Vector3 worldPos, Quaternion worldRot)
                {
                    var go = new GameObject(boneName);
                    go.transform.SetParent(parent, false);
                    go.transform.position = worldPos - origin;
                    go.transform.rotation = worldRot;
                    return go.transform;
                }

                Transform forearmTr = MakeBone("Forearm" + sideSuffix, armatureGo.transform, srcForearm.position, srcForearm.rotation);
                Transform handTr = MakeBone("Hand" + sideSuffix, forearmTr, origin, srcForearm.rotation);

                int AddBoneEntry(Transform b, Vector3 a, Vector3 end, bool finger, int pIdx)
                {
                    int idx = bonesList.Count;
                    bonesList.Add(b);
                    segA.Add(a);
                    segB.Add(end);
                    isFingerBone.Add(finger);
                    parentIdx.Add(pIdx);
                    return idx;
                }

                int idxForearm = AddBoneEntry(forearmTr, srcForearm.position - origin, Vector3.zero, false, -1);
                int idxHand = AddBoneEntry(handTr, Vector3.zero, Vector3.zero, false, idxForearm);

                void BuildFingerChain(string palmName, string prefix, string srcPalm, string src1, string src2, string src3, float tipExt)
                {
                    Transform tPalm = FindSrc(srcPalm);
                    Transform t1 = FindSrc(src1);
                    Transform t2 = FindSrc(src2);
                    Transform t3 = FindSrc(src3);
                    if (t1 == null) return;

                    int pIdx = idxHand;
                    Transform parentTr = handTr;
                    if (tPalm != null)
                    {
                        Transform palmTr = MakeBone(palmName, handTr, tPalm.position, tPalm.rotation);
                        pIdx = AddBoneEntry(palmTr, tPalm.position - origin, t1.position - origin, false, idxHand);
                        parentTr = palmTr;
                    }

                    Transform b1 = MakeBone(prefix + "_01" + sideSuffix, parentTr, t1.position, t1.rotation);
                    Vector3 b1End = t2 != null ? (t2.position - origin) : (t1.position - origin + Vector3.forward * 0.05f);
                    int i1 = AddBoneEntry(b1, t1.position - origin, b1End, true, pIdx);

                    if (t2 != null)
                    {
                        Transform b2 = MakeBone(prefix + "_02" + sideSuffix, b1, t2.position, t2.rotation);
                        Vector3 b2End = t3 != null ? (t3.position - origin) : (t2.position - origin + (t2.position - t1.position).normalized * tipExt);
                        int i2 = AddBoneEntry(b2, t2.position - origin, b2End, true, i1);

                        if (t3 != null)
                        {
                            Transform b3 = MakeBone(prefix + "_03" + sideSuffix, b2, t3.position, t3.rotation);
                            Vector3 tipDir = (t3.position - t2.position).normalized;
                            AddBoneEntry(b3, t3.position - origin, t3.position - origin + tipDir * tipExt, true, i2);
                        }
                    }
                }

                // Thumb + 4 fingers for this side (.L or .R)
                BuildFingerChain(null, "Thumb", null, "Hand" + sideSuffix, "Hand" + sideSuffix + ".001", "Hand" + sideSuffix + ".002", 0.058f);
                BuildFingerChain("Palm_Index" + sideSuffix,  "Index",  "Forearm" + sideSuffix + ".001", "Forearm" + sideSuffix + ".005", "Forearm" + sideSuffix + ".006", "Forearm" + sideSuffix + ".007", 0.050f);
                BuildFingerChain("Palm_Middle" + sideSuffix, "Middle", "Forearm" + sideSuffix + ".002", "Forearm" + sideSuffix + ".008", "Forearm" + sideSuffix + ".009", "Forearm" + sideSuffix + ".010", 0.055f);
                BuildFingerChain("Palm_Ring" + sideSuffix,   "Ring",   "Forearm" + sideSuffix + ".003", "Forearm" + sideSuffix + ".011", "Forearm" + sideSuffix + ".012", "Forearm" + sideSuffix + ".013", 0.050f);
                BuildFingerChain("Palm_Pinky" + sideSuffix,  "Pinky",  "Forearm" + sideSuffix + ".004", "Forearm" + sideSuffix + ".014", "Forearm" + sideSuffix + ".015", "Forearm" + sideSuffix + ".016", 0.045f);

                // Extract single-arm geometry in local space centered at wrist origin
                Matrix4x4 l2w = srcMf.transform.localToWorldMatrix;
                Vector3[] sVerts = srcMesh.vertices;
                Vector3[] sNorms = srcMesh.normals;
                Vector4[] sTans = srcMesh.tangents;
                Vector2[] sUvs = srcMesh.uv;
                int[] sTris = srcMesh.triangles;

                var remap = new Dictionary<int, int>(sVerts.Length / 2);
                var nVerts = new List<Vector3>(sVerts.Length / 2);
                var nNorms = new List<Vector3>(sVerts.Length / 2);
                var nTans = new List<Vector4>(sVerts.Length / 2);
                var nUvs = new List<Vector2>(sVerts.Length / 2);
                var nTris = new List<int>(sTris.Length / 2);

                int GetOrAddVert(int oldIdx)
                {
                    if (remap.TryGetValue(oldIdx, out int existing)) return existing;
                    int newIdx = nVerts.Count;
                    remap[oldIdx] = newIdx;
                    nVerts.Add(l2w.MultiplyPoint3x4(sVerts[oldIdx]) - origin);
                    if (sNorms != null && sNorms.Length == sVerts.Length)
                        nNorms.Add(l2w.MultiplyVector(sNorms[oldIdx]).normalized);
                    if (sTans != null && sTans.Length == sVerts.Length)
                    {
                        Vector3 tw = l2w.MultiplyVector(new Vector3(sTans[oldIdx].x, sTans[oldIdx].y, sTans[oldIdx].z)).normalized;
                        nTans.Add(new Vector4(tw.x, tw.y, tw.z, sTans[oldIdx].w));
                    }
                    if (sUvs != null && sUvs.Length == sVerts.Length)
                        nUvs.Add(sUvs[oldIdx]);
                    return newIdx;
                }

                for (int t = 0; t < sTris.Length; t += 3)
                {
                    Vector3 w0 = l2w.MultiplyPoint3x4(sVerts[sTris[t]]);
                    Vector3 w1 = l2w.MultiplyPoint3x4(sVerts[sTris[t + 1]]);
                    Vector3 w2 = l2w.MultiplyPoint3x4(sVerts[sTris[t + 2]]);
                    float cx = (w0.x + w1.x + w2.x) / 3f;
                    bool keep = keepGreater ? (cx >= splitX) : (cx <= splitX);
                    if (!keep) continue;

                    nTris.Add(GetOrAddVert(sTris[t]));
                    nTris.Add(GetOrAddVert(sTris[t + 1]));
                    nTris.Add(GetOrAddVert(sTris[t + 2]));
                }

                // Compute smooth chain-isolated capsule skin weights (zero cross-finger tearing!)
                int boneCount = bonesList.Count;
                var weights = new BoneWeight[nVerts.Count];
                var childrenOf = new List<int>[boneCount];
                for (int i = 0; i < boneCount; i++) childrenOf[i] = new List<int>();
                for (int i = 0; i < boneCount; i++)
                    if (parentIdx[i] >= 0) childrenOf[parentIdx[i]].Add(i);

                var candIdx = new List<int>(8);
                var candW = new List<float>(8);

                for (int v = 0; v < nVerts.Count; v++)
                {
                    Vector3 p = nVerts[v];
                    int best = 0;
                    float bestDist = float.MaxValue;
                    for (int b = 0; b < boneCount; b++)
                    {
                        float d = DistancePointToSegment(p, segA[b], segB[b]);
                        if (b == idxForearm && p.z < -0.03f) d *= 0.80f;
                        if (d < bestDist)
                        {
                            bestDist = d;
                            best = b;
                        }
                    }

                    candIdx.Clear();
                    candW.Clear();
                    candIdx.Add(best);
                    if (parentIdx[best] >= 0) candIdx.Add(parentIdx[best]);
                    if (isFingerBone[best])
                    {
                        for (int c = 0; c < childrenOf[best].Count; c++)
                            candIdx.Add(childrenOf[best][c]);
                    }
                    else
                    {
                        if (best != idxForearm) candIdx.Add(idxForearm);
                        if (best != idxHand) candIdx.Add(idxHand);
                        for (int c = 0; c < childrenOf[best].Count; c++)
                            if (!candIdx.Contains(childrenOf[best][c])) candIdx.Add(childrenOf[best][c]);
                    }

                    for (int k = 0; k < candIdx.Count; k++)
                    {
                        int bi = candIdx[k];
                        float d = DistancePointToSegment(p, segA[bi], segB[bi]);
                        candW.Add(1f / Mathf.Pow(d + 0.012f, 4.5f));
                    }

                    for (int a = 0; a < candIdx.Count - 1; a++)
                    {
                        for (int b = a + 1; b < candIdx.Count; b++)
                        {
                            if (candW[b] > candW[a])
                            {
                                float tw = candW[a]; candW[a] = candW[b]; candW[b] = tw;
                                int ti = candIdx[a]; candIdx[a] = candIdx[b]; candIdx[b] = ti;
                            }
                        }
                    }

                    int take = Mathf.Min(4, candIdx.Count);
                    float topSum = 0f;
                    for (int k = 0; k < take; k++) topSum += candW[k];
                    if (topSum < 1e-6f) topSum = 1f;

                    var bw = new BoneWeight();
                    if (take > 0) { bw.boneIndex0 = candIdx[0]; bw.weight0 = candW[0] / topSum; }
                    if (take > 1) { bw.boneIndex1 = candIdx[1]; bw.weight1 = candW[1] / topSum; }
                    if (take > 2) { bw.boneIndex2 = candIdx[2]; bw.weight2 = candW[2] / topSum; }
                    if (take > 3) { bw.boneIndex3 = candIdx[3]; bw.weight3 = candW[3] / topSum; }
                    weights[v] = bw;
                }

                // Assemble skinned Mesh asset
                var skinnedMesh = new Mesh { name = isLeft ? "Left_Arm_SkinnedMesh" : "Right_Arm_SkinnedMesh" };
                if (nVerts.Count > 65000) skinnedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                skinnedMesh.SetVertices(nVerts);
                if (nNorms.Count == nVerts.Count) skinnedMesh.SetNormals(nNorms);
                if (nTans.Count == nVerts.Count) skinnedMesh.SetTangents(nTans);
                if (nUvs.Count == nVerts.Count) skinnedMesh.SetUVs(0, nUvs);
                skinnedMesh.SetTriangles(nTris, 0);
                skinnedMesh.boneWeights = weights;

                var bindposes = new Matrix4x4[boneCount];
                for (int i = 0; i < boneCount; i++)
                    bindposes[i] = bonesList[i].worldToLocalMatrix * rootGo.transform.localToWorldMatrix;
                skinnedMesh.bindposes = bindposes;
                skinnedMesh.RecalculateBounds();

                var oldMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (oldMesh != null) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(skinnedMesh, meshPath);

                var meshGo = new GameObject(isLeft ? "Mesh_LeftArm" : "Mesh_RightArm");
                meshGo.transform.SetParent(rootGo.transform, false);
                var smr = meshGo.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = skinnedMesh;
                smr.bones = bonesList.ToArray();
                smr.rootBone = handTr;
                smr.sharedMaterial = pbrMat;
                smr.updateWhenOffscreen = true;

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
                Object.DestroyImmediate(rootGo);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[Setup FPS Arms] Đã tách & tự động skin {(isLeft ? "cánh tay trái" : "cánh tay phải")} từ Hand.glb ({nVerts.Count} vertices, {boneCount} xương) -> {prefabPath}");
                return savedPrefab;
            }
            finally
            {
                if (src != null) Object.DestroyImmediate(src);
            }
        }

        private static float DistancePointToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-8f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
            return Vector3.Distance(p, a + ab * t);
        }

        private static GameObject FindRightArmAsset()
        {
            var rigged = AssetDatabase.LoadAssetAtPath<GameObject>(RiggedRightArmPrefabPath);
            if (rigged != null) return rigged;

            var glb = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultRightArmGlbPath);
            if (glb != null) return glb;

            var direct = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultRightArmAssetPath);
            if (direct != null) return direct;

            string[] guids = AssetDatabase.FindAssets("Right_Arm t:Model");
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) return go;
            }
            return null;
        }

        public static void SetLayerRecursively(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursively(child.gameObject, layer);
        }
    }
}

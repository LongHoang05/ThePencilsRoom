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
        public const string DefaultRightArmAssetPath = "Assets/Art/Models/Right_Arm.fbx";

        [MenuItem("Tools/Setup FPS Arms")]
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
                holderGo.transform.localPosition = new Vector3(0.24f, -0.26f, 0.36f);
                holderGo.transform.localRotation = Quaternion.identity;
                holderGo.transform.localScale = Vector3.one;
            }
            var sway = holderGo.GetComponent<FPSHandSway>();
            if (sway == null) sway = holderGo.AddComponent<FPSHandSway>();
            sway.PlayerCharacterController = mainCam.GetComponentInParent<CharacterController>();

            // 5. Instantiate or find Right_Arm under ArmsHolder
            Transform rightArmTr = holderGo.transform.Find("Right_Arm");
            GameObject rightArmGo = rightArmTr != null ? rightArmTr.gameObject : null;

            if (rightArmGo == null)
            {
                GameObject armPrefab = FindRightArmAsset();
                if (armPrefab != null)
                {
                    rightArmGo = (GameObject)PrefabUtility.InstantiatePrefab(armPrefab, holderGo.transform);
                    rightArmGo.name = "Right_Arm";
                    rightArmGo.transform.localPosition = Vector3.zero;
                    rightArmGo.transform.localRotation = Quaternion.identity;
                    rightArmGo.transform.localScale = Vector3.one;
                }
                else
                {
                    Debug.LogWarning("[Setup FPS Arms] Không tìm thấy Right_Arm.fbx trong Assets! Đã tạo GameObject trống 'Right_Arm' để bạn kéo model vào.");
                    rightArmGo = new GameObject("Right_Arm");
                    rightArmGo.transform.SetParent(holderGo.transform, false);
                }
            }

            // 6. Attach HandPoseController, scan bones & create RightHand_Socket
            var poseCtrl = rightArmGo.GetComponent<HandPoseController>();
            if (poseCtrl == null) poseCtrl = rightArmGo.AddComponent<HandPoseController>();
            poseCtrl.AutoScanFingerBones();

            // 7. Recursively assign Right_Arm & all children (including Socket & SkinnedMeshRenderer) to FPS_Arms layer
            SetLayerRecursively(rightArmGo, fpsLayer);

            // 8. Wire into PlayerController if present on parent Player
            var pc = mainCam.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                pc.RightArmPose = poseCtrl;
                pc.ArmsHolderTransform = holderGo.transform;
                // Hide legacy static glove so there's no double right hand
                if (pc.GloveHandTransform != null && pc.GloveHandTransform.name == "WorkerGloveHand")
                    pc.GloveHandTransform.gameObject.SetActive(false);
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

        private static GameObject FindRightArmAsset()
        {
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

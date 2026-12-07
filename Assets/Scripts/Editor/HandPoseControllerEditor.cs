using System;
using UnityEditor;
using UnityEngine;

namespace ThePencilRoom.Editor
{
    /// <summary>
    /// Custom Inspector for HandPoseController:
    /// - 1-click Auto-Scan Finger Bones &amp; Create RightHand_Socket
    /// - 1-click Preview &amp; Capture ("Lưu Góc Hiện Tại") directly from Scene View for Relaxed, GrabTool, GripCrank, Point
    /// - 1-click Reset all finger bones to (0,0,0) for clean posing
    /// </summary>
    [CustomEditor(typeof(HandPoseController))]
    public class HandPoseControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var ctrl = (HandPoseController)target;

            DrawDefaultInspector();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("BẢNG ĐIỀU KHIỂN TƯ THẾ NGÓN TAY (SCENE VIEW)", EditorStyles.boldLabel);

            EditorGUILayout.HelpBox(
                "Cách lưu nhanh tư thế tay ôm khít dụng cụ:\n" +
                "1. Gắn thử dụng cụ vào RightHand_Socket.\n" +
                "2. Xoay trực tiếp các đốt ngón tay trong Scene View cho ôm khít.\n" +
                "3. Bấm nút [Lưu Góc Hiện Tại] tương ứng bên dưới (không cần nhập tay từng số!).",
                MessageType.Info);

            // Top utility buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Quét Xương & Tạo Socket", GUILayout.Height(28)))
            {
                Undo.RecordObject(ctrl, "Auto Scan Finger Bones");
                ctrl.AutoScanFingerBones();
                EditorUtility.SetDirty(ctrl);
            }

            if (GUILayout.Button("Reset Về Tư Thế Gốc FBX", GUILayout.Height(28)))
            {
                if (ctrl.FingerBones != null && ctrl.FingerBones.Count > 0)
                {
                    Undo.RecordObjects(ctrl.FingerBones.ToArray(), "Reset Finger Bones");
                    ctrl.ResetToRestPose();
                    SceneView.RepaintAll();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Căn Lại Hướng & Tỷ Lệ FPS", GUILayout.Height(26)))
            {
                Undo.RecordObject(ctrl.transform, "Auto Align FPS Arm");
                ctrl.AutoAlignArmForFps();
                EditorUtility.SetDirty(ctrl);
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Chọn RightHand_Socket", GUILayout.Height(26)))
            {
                ctrl.EnsureRightHandSocket();
                if (ctrl.RightHandSocket != null)
                {
                    Selection.activeTransform = ctrl.RightHandSocket;
                    EditorGUIUtility.PingObject(ctrl.RightHandSocket);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);

            // Per-pose Preview & Capture rows
            foreach (HandPoseType pose in Enum.GetValues(typeof(HandPoseType)))
            {
                var preset = ctrl.GetPreset(pose);
                int count = preset != null && preset.Bones != null ? preset.Bones.Count : 0;
                string tag = preset != null && preset.IsUserAuthored ? " ★" : "";

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

                string label = pose switch
                {
                    HandPoseType.Relaxed => "Relaxed (Thả lỏng)",
                    HandPoseType.GrabTool => "GrabTool (Cầm cán)",
                    HandPoseType.GripCrank => "GripCrank (Nắm tay quay)",
                    HandPoseType.Point => "Point (Chỉ / Bấm nút)",
                    HandPoseType.PinchPencil => "PinchPencil (Kẹp bút chì)",
                    HandPoseType.GrabBlock => "GrabBlock (Nắm thanh gỗ)",
                    HandPoseType.CarryTray => "CarryTray (Bưng khay gốm)",
                    HandPoseType.OpenReach => "OpenReach (Xòe tay vươn ra)",
                    HandPoseType.GripHandle => "GripHandle (Nắm tay quay ê-tô)",
                    HandPoseType.HoldGouge => "HoldGouge (Cầm cán đục gỗ)",
                    _ => pose.ToString()
                };

                EditorGUILayout.LabelField($"{label} [{count} xương]{tag}", GUILayout.MinWidth(185));

                if (GUILayout.Button("Preview", GUILayout.Width(68), GUILayout.Height(24)))
                {
                    if (ctrl.FingerBones != null && ctrl.FingerBones.Count > 0)
                        Undo.RecordObjects(ctrl.FingerBones.ToArray(), $"Preview {pose}");
                    ctrl.ApplyPoseImmediate(pose);
                    EditorUtility.SetDirty(ctrl);
                    SceneView.RepaintAll();
                }

                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.55f, 0.92f, 0.65f);
                if (GUILayout.Button("Lưu Góc Hiện Tại", GUILayout.Width(122), GUILayout.Height(24)))
                {
                    Undo.RecordObject(ctrl, $"Capture Pose {pose}");
                    ctrl.CaptureCurrentPoseToPreset(pose);
                    EditorUtility.SetDirty(ctrl);
                }
                GUI.backgroundColor = prevBg;

                EditorGUILayout.EndHorizontal();
            }
        }
    }
}

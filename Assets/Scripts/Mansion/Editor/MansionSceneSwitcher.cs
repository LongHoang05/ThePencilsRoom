using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Quick scene switcher under the top menu "The Pencil Room".
    /// Isolated in Assets/Scripts/Mansion/Editor/ so existing game scripts stay untouched.
    /// </summary>
    public static class MansionSceneSwitcher
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string MansionScenePath = "Assets/Scenes/MansionMap.unity";

        [MenuItem("The Pencil Room/Open SampleScene (Workshop) &1", false, 100)]
        public static void OpenSampleScene()
        {
            SwitchToScene(SampleScenePath);
        }

        [MenuItem("The Pencil Room/Open MansionMap &2", false, 101)]
        public static void OpenMansionMap()
        {
            SwitchToScene(MansionScenePath);
        }

        private static void SwitchToScene(string scenePath)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Đang chạy Play Mode",
                    "Hãy tắt Play Mode trước khi chuyển Scene nhé.",
                    "OK");
                return;
            }

            if (!File.Exists(scenePath))
            {
                EditorUtility.DisplayDialog(
                    "Không tìm thấy Scene",
                    $"Không tìm thấy file:\n{scenePath}",
                    "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }
    }
}

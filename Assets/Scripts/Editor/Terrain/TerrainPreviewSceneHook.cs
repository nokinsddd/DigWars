using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace PvpRts.Editor.Terrain
{
    /// <summary>
    /// При открытии сцены превью ставит Scene-камеру в изометрию и фокусирует на карте.
    /// </summary>
    [InitializeOnLoad]
    internal static class TerrainPreviewSceneHook
    {
        static TerrainPreviewSceneHook()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == TerrainPreviewSceneBuilder.ScenePath)
            {
                EditorApplication.delayCall += TerrainPreviewSceneBuilder.FramePreview;
            }
        }
    }
}

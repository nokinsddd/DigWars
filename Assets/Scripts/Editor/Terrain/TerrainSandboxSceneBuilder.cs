using PvpRts.Game.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PvpRts.Editor.Terrain
{
    /// <summary>
    /// Создаёт игровую сцену-песочницу: камера, контроллер, ввод.
    /// </summary>
    public static class TerrainSandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TerrainSandbox.unity";

        private const string MaterialPath = "Assets/Art/Materials/M_TerrainPreview.mat";
        private const string ShaderName = "PvpRts/TerrainVertexColor";

        [MenuItem("Tools/PvpRts/Rebuild Terrain Sandbox Scene")]
        public static void RebuildFromMenu()
        {
            RebuildScene();
        }

        public static void RebuildScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Exit Play Mode before rebuilding the sandbox scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Terrain Sandbox");
            var controller = root.AddComponent<TerrainSandboxController>();
            controller.SetMaterial(EnsureMaterial());

            var cameraObject = new GameObject("Sandbox Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 205f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 13, 12, 255);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2000f;
            cameraObject.transform.position = new Vector3(230f, 280f, -230f);
            cameraObject.transform.LookAt(Vector3.zero);
            cameraObject.AddComponent<AudioListener>();

            var input = cameraObject.AddComponent<SandboxInputRouter>();
            input.Configure(controller, camera);

            RenderSettings.ambientLight = new Color(0.35f, 0.33f, 0.3f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = root;

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.pivot = Vector3.zero;
                view.rotation = Quaternion.Euler(50f, 45f, 0f);
                view.size = 205f;
                view.orthographic = true;
                view.Repaint();
            }
        }

        public static void OpenScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }

            RebuildFromMenu();
        }

        private static Material EnsureMaterial()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"Shader '{ShaderName}' not found.");
                return null;
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                EnsureFolder("Assets/Art");
                EnsureFolder("Assets/Art/Materials");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path);
            string name = System.IO.Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
            {
                return;
            }

            parent = parent.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}

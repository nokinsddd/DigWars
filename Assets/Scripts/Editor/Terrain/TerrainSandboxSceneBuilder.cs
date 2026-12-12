using PvpRts.Game.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PvpRts.Editor.Terrain
{
    /// <summary>
    /// Создаёт игровые сцены: общую песочницу и тестовую сцену с одним юнитом.
    /// </summary>
    public static class TerrainSandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TerrainSandbox.unity";
        public const string UnitTestScenePath = "Assets/Scenes/UnitTestScene.unity";

        private const string MaterialPath = "Assets/Art/Materials/M_TerrainPreview.mat";
        private const string ShaderName = "PvpRts/TerrainVertexColor";

        [MenuItem("Tools/PvpRts/Rebuild Terrain Sandbox Scene")]
        public static void RebuildFromMenu()
        {
            RebuildScene();
        }

        [MenuItem("Tools/PvpRts/Rebuild Unit Test Scene")]
        public static void RebuildUnitTestScene()
        {
            BuildScene(UnitTestScenePath, true);
        }

        public static void RebuildScene()
        {
            BuildScene(ScenePath, false);
        }

        public static void OpenScene()
        {
            OpenOrRebuild(ScenePath, false);
        }

        public static void OpenUnitTestScene()
        {
            OpenOrRebuild(UnitTestScenePath, true);
        }

        private static void OpenOrRebuild(string path, bool singleWorker)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                return;
            }

            BuildScene(path, singleWorker);
        }

        private static void BuildScene(string path, bool singleWorker)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Exit Play Mode before rebuilding the scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject(singleWorker ? "Unit Test" : "Terrain Sandbox");
            var controller = root.AddComponent<TerrainSandboxController>();
            controller.SetMaterial(EnsureMaterial());
            controller.SetSingleWorker(singleWorker);

            Vector3 focus = singleWorker
                ? controller.GetFirstSpawnWorldPosition()
                : Vector3.zero;
            float size = singleWorker ? 90f : controller.MapSize * 1.15f;
            Vector3 cameraPosition = singleWorker
                ? focus + new Vector3(70f, 110f, -70f)
                : new Vector3(size * 1.12f, size * 1.37f, -size * 1.12f);

            var cameraObject = new GameObject(singleWorker ? "Unit Camera" : "Sandbox Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 13, 12, 255);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Mathf.Max(2000f, size * 8f);
            cameraObject.transform.position = cameraPosition;
            cameraObject.transform.LookAt(focus);
            cameraObject.AddComponent<AudioListener>();

            var input = cameraObject.AddComponent<SandboxInputRouter>();
            input.Configure(controller, camera);
            input.SetZoomRange(
                singleWorker ? 30f : 80f,
                singleWorker ? 500f : controller.MapSize * 2.4f);

            RenderSettings.ambientLight = new Color(0.35f, 0.33f, 0.3f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = root;

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.pivot = focus;
                view.rotation = Quaternion.Euler(50f, 45f, 0f);
                view.size = size;
                view.orthographic = true;
                view.Repaint();
            }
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

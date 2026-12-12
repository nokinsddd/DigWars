using PvpRts.Game.Bootstrap;
using PvpRts.Game.Data;
using PvpRts.Game.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PvpRts.Editor.Terrain
{
    /// <summary>
    /// Создаёт игровой полигон новой симуляции: World, юниты, системы и вид.
    /// </summary>
    public static class SimulationSandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/SimulationSandbox.unity";

        private const string MaterialPath = "Assets/Art/Materials/M_TerrainPreview.mat";
        private const string ShaderName = "PvpRts/TerrainVertexColor";
        private const string WorkerDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfMiner.asset";

        [MenuItem("Tools/PvpRts/Rebuild Simulation Sandbox Scene")]
        public static void RebuildFromMenu()
        {
            RebuildScene();
        }

        [MenuItem("Tools/PvpRts/Open Simulation Sandbox")]
        public static void OpenScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }

            RebuildScene();
        }

        public static void RebuildScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Exit Play Mode before rebuilding the simulation sandbox scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Simulation Sandbox");
            var bootstrap = root.AddComponent<GameBootstrap>();
            var controller = root.AddComponent<SimulationSandboxController>();
            controller.SetMaterial(EnsureMaterial());
            controller.SetWorkerDefinition(EnsureWorkerDefinition());

            Vector3 focus = controller.GetFirstSpawnWorldPosition();
            float size = 35f;
            Vector3 cameraPosition = focus + new Vector3(35f, 55f, -35f);

            var cameraObject = new GameObject("Simulation Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 13, 12, 255);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 4000f;
            cameraObject.transform.position = cameraPosition;
            cameraObject.transform.LookAt(focus);
            cameraObject.AddComponent<AudioListener>();

            var input = cameraObject.AddComponent<SimulationInputRouter>();
            input.Configure(controller, camera);
            input.SetZoomRange(15f, 1200f);

            RenderSettings.ambientLight = new Color(0.35f, 0.33f, 0.3f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = root;

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.pivot = focus;
                view.rotation = Quaternion.Euler(50f, 45f, 0f);
                view.size = 45f;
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

        private static UnitDefinitionAsset EnsureWorkerDefinition()
        {
            UnitDefinitionAsset definition =
                AssetDatabase.LoadAssetAtPath<UnitDefinitionAsset>(WorkerDefinitionPath);
            if (definition != null)
            {
                return definition;
            }

            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Factions");
            EnsureFolder("Assets/Data/Factions/Dwarves");
            EnsureFolder("Assets/Data/Factions/Dwarves/Units");

            definition = ScriptableObject.CreateInstance<UnitDefinitionAsset>();
            AssetDatabase.CreateAsset(definition, WorkerDefinitionPath);
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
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

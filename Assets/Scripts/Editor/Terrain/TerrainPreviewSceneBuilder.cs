using System;
using PvpRts.Core.Terrain;
using PvpRts.Game.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PvpRts.Editor.Terrain
{
    /// <summary>
    /// Создаёт и пересобирает сцену превью: камера, свет, рендерер и материал.
    /// </summary>
    public static class TerrainPreviewSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TerrainPreview.unity";

        private const string MaterialPath = "Assets/Art/Materials/M_TerrainPreview.mat";
        private const string ShaderName = "PvpRts/TerrainVertexColor";

        [MenuItem("Tools/PvpRts/Rebuild Terrain Preview Scene")]
        public static void RebuildFromMenu()
        {
            RebuildScene(new TerrainGenerationConfig
            {
                Seed = 12345,
                PlayerCount = 2,
                Width = 128,
                Height = 128,
                CellSize = 4f,
                ChunkSize = 32,
                CavityRadius = 10,
                BorderThickness = 2,
                GoldVeinsPerPlayer = 2,
                MetalVeinsPerPlayer = 2,
                VeinClusterSize = 12,
                ExtraVeinClustersPerPlayer = 5,
                ExtraCavitiesPerPlayer = 3,
                ExtraCavityMinRadius = 2,
                ExtraCavityMaxRadius = 14,
                CentralCavityRadius = 8
            });
        }

        public static void RebuildScene(TerrainGenerationConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Exit Play Mode before rebuilding the terrain preview scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Terrain Preview");
            var renderer = root.AddComponent<TerrainPreviewRenderer>();
            Material material = EnsureMaterial();
            if (material != null)
            {
                renderer.SetMaterial(material);
            }

            renderer.Configure(config);

            float mapWidth = TerrainHex.Sqrt3 * config.CellSize * (config.Width + 0.5f);
            float mapHeight = 1.5f * config.CellSize * (config.Height - 1) + 2f * config.CellSize;
            float mapSize = Mathf.Max(mapWidth, mapHeight);

            var cameraObject = new GameObject("Preview Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(50f, mapHeight * 0.7f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 13, 12, 255);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Mathf.Max(500f, mapSize * 6f);
            cameraObject.transform.position = new Vector3(
                mapWidth * 0.75f,
                mapSize * 1.1f,
                -mapWidth * 0.75f);
            cameraObject.transform.LookAt(Vector3.zero);
            cameraObject.AddComponent<AudioListener>();

            RenderSettings.ambientLight = new Color(0.35f, 0.33f, 0.3f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = root;
            EditorApplication.delayCall += FramePreview;
        }

        [MenuItem("Tools/PvpRts/Frame Terrain Preview Scene")]
        public static void FramePreview()
        {
            TerrainPreviewRenderer renderer = UnityEngine.Object.FindAnyObjectByType<TerrainPreviewRenderer>();
            if (renderer == null)
            {
                return;
            }

            MeshRenderer meshRenderer = renderer.GetComponent<MeshRenderer>();
            if (meshRenderer == null)
            {
                return;
            }

            SceneView view = SceneView.lastActiveSceneView;
            if (view == null && SceneView.sceneViews.Count > 0)
            {
                view = SceneView.sceneViews[0] as SceneView;
            }

            if (view == null)
            {
                Debug.LogWarning("No Scene view is open; press F in the Scene view after opening the preview scene.");
                return;
            }

            Bounds bounds = meshRenderer.bounds;
            float size = Mathf.Max(bounds.size.x, bounds.size.z);
            view.in2DMode = false;
            view.pivot = bounds.center;
            view.rotation = Quaternion.Euler(50f, 45f, 0f);
            view.size = Mathf.Max(50f, size * 0.75f);
            view.orthographic = true;
            view.Repaint();
        }

        public static void OpenPreviewScene()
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

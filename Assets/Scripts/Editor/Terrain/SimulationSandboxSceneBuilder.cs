using PvpRts.Core.Sim;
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
        private const string MainBaseDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfMainBase.asset";
        private const string RefineryDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfRefinery.asset";
        private const string BarracksDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfBarracks.asset";
        private const string EconomySettingsPath =
            "Assets/Data/Economy/SO_Economy.asset";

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
            controller.SetBuildingDefinitions(
                EnsureMainBaseDefinition(),
                EnsureRefineryDefinition(),
                EnsureBarracksDefinition(),
                EnsureEconomySettings());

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
            if (definition == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Factions");
                EnsureFolder("Assets/Data/Factions/Dwarves");
                EnsureFolder("Assets/Data/Factions/Dwarves/Units");

                definition = ScriptableObject.CreateInstance<UnitDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, WorkerDefinitionPath);
            }

            var serialized = new SerializedObject(definition);
            SerializedProperty goldCost = serialized.FindProperty("_goldCost");
            if (goldCost != null)
            {
                goldCost.intValue = 50;
            }

            SerializedProperty metalCost = serialized.FindProperty("_metalCost");
            if (metalCost != null)
            {
                metalCost.intValue = 0;
            }

            SerializedProperty productionSeconds = serialized.FindProperty("_productionSeconds");
            if (productionSeconds != null)
            {
                productionSeconds.floatValue = 6f;
            }

            SerializedProperty buildPower = serialized.FindProperty("_buildPower");
            if (buildPower != null)
            {
                buildPower.floatValue = 1f;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static BuildingDefinitionAsset EnsureMainBaseDefinition()
        {
            return EnsureBuildingDefinition(
                MainBaseDefinitionPath,
                "building.dwarf_main_base",
                BuildingType.MainBase,
                maxHealth: 2000f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 0,
                metalCost: 0,
                buildSeconds: 0f);
        }

        private static BuildingDefinitionAsset EnsureRefineryDefinition()
        {
            return EnsureBuildingDefinition(
                RefineryDefinitionPath,
                "building.dwarf_refinery",
                BuildingType.Refinery,
                maxHealth: 800f,
                isDropOff: true,
                bufferCapacity: 120,
                conversionPerSecond: 4f,
                goldCost: 0,
                metalCost: 0,
                buildSeconds: 0f);
        }

        private static BuildingDefinitionAsset EnsureBarracksDefinition()
        {
            return EnsureBuildingDefinition(
                BarracksDefinitionPath,
                "building.dwarf_barracks",
                BuildingType.Barracks,
                maxHealth: 600f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 150,
                metalCost: 75,
                buildSeconds: 15f);
        }

        private static BuildingDefinitionAsset EnsureBuildingDefinition(
            string path,
            string id,
            BuildingType type,
            float maxHealth,
            bool isDropOff,
            int bufferCapacity,
            float conversionPerSecond,
            int goldCost,
            int metalCost,
            float buildSeconds)
        {
            BuildingDefinitionAsset definition =
                AssetDatabase.LoadAssetAtPath<BuildingDefinitionAsset>(path);
            if (definition == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Factions");
                EnsureFolder("Assets/Data/Factions/Dwarves");
                EnsureFolder("Assets/Data/Factions/Dwarves/Buildings");
                definition = ScriptableObject.CreateInstance<BuildingDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, path);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = id;
            serialized.FindProperty("_type").enumValueIndex = (int)type;
            serialized.FindProperty("_maxHealth").floatValue = maxHealth;
            serialized.FindProperty("_isResourceDropOff").boolValue = isDropOff;
            serialized.FindProperty("_bufferCapacity").intValue = bufferCapacity;
            serialized.FindProperty("_conversionPerSecond").floatValue = conversionPerSecond;
            serialized.FindProperty("_goldCost").intValue = goldCost;
            serialized.FindProperty("_metalCost").intValue = metalCost;
            serialized.FindProperty("_buildSeconds").floatValue = buildSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static EconomySettingsAsset EnsureEconomySettings()
        {
            EconomySettingsAsset settings =
                AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsPath);
            if (settings != null)
            {
                return settings;
            }

            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Economy");
            settings = ScriptableObject.CreateInstance<EconomySettingsAsset>();
            AssetDatabase.CreateAsset(settings, EconomySettingsPath);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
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

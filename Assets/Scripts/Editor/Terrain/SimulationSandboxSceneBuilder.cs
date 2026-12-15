using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using PvpRts.Game.Bootstrap;
using PvpRts.Game.Data;
using PvpRts.Game.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PvpRts.Editor.Terrain
{
    /// Создаёт игровой полигон новой симуляции: World, юниты, системы и вид.
    public static class SimulationSandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/SimulationSandbox.unity";

        private const string MaterialPath = "Assets/Art/Materials/M_TerrainPreview.mat";
        private const string ShaderName = "PvpRts/TerrainVertexColor";
        private const string WorkerDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfMiner.asset";
        private const string InfantryDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfInfantry.asset";
        private const string MainBaseDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfMainBase.asset";
        private const string RefineryDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfRefinery.asset";
        private const string BarracksDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfBarracks.asset";
        private const string GeneratorDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfGenerator.asset";
        private const string GeneratorModelPrefabPath =
            "Assets/Prefabs/Buildings/PF_Building_DwarfGenerator.prefab";
        private const string RefineryModelPrefabPath =
            "Assets/Prefabs/Buildings/PF_Building_DwarfRefinery.prefab";
        private const string MainBaseModelPrefabPath =
            "Assets/Prefabs/Buildings/PF_Building_DwarfMainBase.prefab";
        private const string BarracksModelPrefabPath =
            "Assets/Prefabs/Buildings/PF_Building_DwarfBarracks.prefab";
        private const string ScienceCenterModelPrefabPath =
            "Assets/Prefabs/Buildings/PF_Building_DwarfScienceCenter.prefab";
        private const string ScienceCenterDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfScienceCenter.asset";
        private const string HangarDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfHangar.asset";
        private const string BarricadeDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfBarricade.asset";
        private const string ListeningPostDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfListeningPost.asset";
        private const string SupplyDepotDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfSupplyDepot.asset";
        private const string PumpStationDefinitionPath =
            "Assets/Data/Factions/Dwarves/Buildings/SO_Building_DwarfPumpStation.asset";
        private const string DrillingMachineDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfDrillingMachine.asset";
        private const string SteamWalkerDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfSteamWalker.asset";
        private const string SteamLanceDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfSteamLance.asset";
        private const string SteamTankDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfSteamTank.asset";
        private const string ShieldbearerDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfShieldbearer.asset";
        private const string SteamBorerDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfSteamBorer.asset";
        private const string SteamRepeaterDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfSteamRepeater.asset";
        private const string RivetCannonDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfRivetCannon.asset";
        private const string TunnelScoutDefinitionPath =
            "Assets/Data/Factions/Dwarves/Units/SO_Unit_DwarfTunnelScout.asset";
        private const string TechTreePath =
            "Assets/Data/Factions/Dwarves/Tech/SO_TechTree.asset";
        private const string EconomySettingsPath =
            "Assets/Data/Economy/SO_Economy.asset";
        private const string RuntimeThemePath =
            "Assets/UI/UnityDefaultRuntimeTheme.tss";
        private const string PanelSettingsPath =
            "Assets/UI/SO_SimulationPanelSettings.asset";

        [MenuItem("Tools/PvpRts/Rebuild Simulation Sandbox Scene")]
        public static void RebuildFromMenu()
        {
            RebuildScene();
        }

        [MenuItem("Tools/PvpRts/Ensure Expansion Content")]
        public static void EnsureExpansionContentInScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Exit Play Mode before updating expansion content.");
                return;
            }

            BuildingDefinitionAsset barricade = EnsureBarricadeDefinition();
            BuildingDefinitionAsset listeningPost = EnsureListeningPostDefinition();
            BuildingDefinitionAsset supplyDepot = EnsureSupplyDepotDefinition();
            BuildingDefinitionAsset pumpStation = EnsurePumpStationDefinition();
            UnitDefinitionAsset shieldbearer = EnsureShieldbearerDefinition();
            UnitDefinitionAsset steamBorer = EnsureSteamBorerDefinition();
            UnitDefinitionAsset steamRepeater = EnsureSteamRepeaterDefinition();
            UnitDefinitionAsset rivetCannon = EnsureRivetCannonDefinition();
            UnitDefinitionAsset tunnelScout = EnsureTunnelScoutDefinition();
            EnsureMainBaseDefinition();
            EnsureRefineryDefinition();
            EnsureBarracksDefinition();
            EnsureGeneratorDefinition();
            EnsureScienceCenterDefinition();
            EnsureHangarDefinition();
            EnsureWorkerDefinition();
            EnsureInfantryDefinition();
            EnsureDrillingMachineDefinition();
            EnsureSteamWalkerDefinition();
            EnsureSteamLanceDefinition();
            EnsureSteamTankDefinition();
            EnsureTechTree();
            EnsureEconomySettings();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            SimulationSandboxController controller =
                Object.FindAnyObjectByType<SimulationSandboxController>();
            if (controller == null)
            {
                Debug.LogError(
                    "SimulationSandboxController was not found in the open scene.");
                return;
            }

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("_barricadeDefinition").objectReferenceValue =
                barricade;
            serialized.FindProperty("_listeningPostDefinition").objectReferenceValue =
                listeningPost;
            serialized.FindProperty("_supplyDepotDefinition").objectReferenceValue =
                supplyDepot;
            serialized.FindProperty("_pumpStationDefinition").objectReferenceValue =
                pumpStation;
            serialized.FindProperty("_shieldbearerDefinition").objectReferenceValue =
                shieldbearer;
            serialized.FindProperty("_steamBorerDefinition").objectReferenceValue =
                steamBorer;
            serialized.FindProperty("_steamRepeaterDefinition").objectReferenceValue =
                steamRepeater;
            serialized.FindProperty("_rivetCannonDefinition").objectReferenceValue =
                rivetCannon;
            serialized.FindProperty("_tunnelScoutDefinition").objectReferenceValue =
                tunnelScout;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Expansion content ensured: 4 buildings, 5 units and 37 techs.");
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
            controller.SetInfantryDefinition(EnsureInfantryDefinition());
            controller.SetBuildingDefinitions(
                EnsureMainBaseDefinition(),
                EnsureRefineryDefinition(),
                EnsureBarracksDefinition(),
                EnsureEconomySettings());
            controller.SetGeneratorDefinition(EnsureGeneratorDefinition());
            controller.SetBuildingModelPrefabs(
                AssetDatabase.LoadAssetAtPath<GameObject>(GeneratorModelPrefabPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(RefineryModelPrefabPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(MainBaseModelPrefabPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(BarracksModelPrefabPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(ScienceCenterModelPrefabPath));
            controller.SetAdvancedDefinitions(
                EnsureScienceCenterDefinition(),
                EnsureHangarDefinition(),
                EnsureDrillingMachineDefinition(),
                EnsureTechTree());
            controller.SetSteamWalkerDefinition(EnsureSteamWalkerDefinition());
            controller.SetSteamLanceDefinition(EnsureSteamLanceDefinition());
            controller.SetSteamTankDefinition(EnsureSteamTankDefinition());
            controller.SetExpansionDefinitions(
                EnsureBarricadeDefinition(),
                EnsureListeningPostDefinition(),
                EnsureSupplyDepotDefinition(),
                EnsurePumpStationDefinition(),
                EnsureShieldbearerDefinition(),
                EnsureSteamBorerDefinition());
            controller.SetAdditionalUnitDefinitions(
                EnsureSteamRepeaterDefinition(),
                EnsureRivetCannonDefinition(),
                EnsureTunnelScoutDefinition());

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

            var hudObject = new GameObject("Simulation HUD");
            var document = hudObject.AddComponent<UIDocument>();
            document.panelSettings = EnsurePanelSettings();
            var hud = hudObject.AddComponent<SimulationHud>();
            hud.Configure(controller);
            hud.SetInputRouter(input);

            var keyLightObject = new GameObject("Model Key Light");
            keyLightObject.transform.SetParent(root.transform, false);
            keyLightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            var keyLight = keyLightObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.95f, 0.86f);
            keyLight.intensity = 1.35f;
            keyLight.shadows = LightShadows.None;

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

        private static PanelSettings EnsurePanelSettings()
        {
            PanelSettings settings =
                AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                EnsureFolder("Assets/UI");
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }

            ThemeStyleSheet theme =
                AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(RuntimeThemePath);
            if (theme == null)
            {
                Debug.LogError($"Runtime theme '{RuntimeThemePath}' not found.");
            }

            settings.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = 1f;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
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
            SerializedProperty canDig = serialized.FindProperty("_canDig");
            if (canDig != null)
            {
                canDig.boolValue = true;
            }

            SerializedProperty moveSpeed = serialized.FindProperty("_moveSpeedCellsPerSecond");
            if (moveSpeed != null)
            {
                moveSpeed.floatValue = 1.6f;
            }

            SerializedProperty goldCost = serialized.FindProperty("_goldCost");
            if (goldCost != null)
            {
                goldCost.intValue = 15;
            }

            SerializedProperty metalCost = serialized.FindProperty("_metalCost");
            if (metalCost != null)
            {
                metalCost.intValue = 30;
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

            SerializedProperty attackDamage = serialized.FindProperty("_attackDamage");
            if (attackDamage != null)
            {
                attackDamage.intValue = 0;
            }

            SerializedProperty attackRange = serialized.FindProperty("_attackRangeCells");
            if (attackRange != null)
            {
                attackRange.intValue = 0;
            }

            SerializedProperty attackCooldown = serialized.FindProperty("_attackCooldownSeconds");
            if (attackCooldown != null)
            {
                attackCooldown.floatValue = 0f;
            }

            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureInfantryDefinition()
        {
            UnitDefinitionAsset definition =
                AssetDatabase.LoadAssetAtPath<UnitDefinitionAsset>(InfantryDefinitionPath);
            if (definition == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Factions");
                EnsureFolder("Assets/Data/Factions/Dwarves");
                EnsureFolder("Assets/Data/Factions/Dwarves/Units");

                definition = ScriptableObject.CreateInstance<UnitDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, InfantryDefinitionPath);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "unit.dwarf_infantry";
            serialized.FindProperty("_type").intValue = (int)UnitType.Infantry;
            serialized.FindProperty("_maxHealth").floatValue = 120f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 1.45f;
            serialized.FindProperty("_radiusCells").floatValue = 0.5f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 10;
            serialized.FindProperty("_metalCost").intValue = 40;
            serialized.FindProperty("_productionSeconds").floatValue = 8f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 18;
            serialized.FindProperty("_attackRangeCells").intValue = 1;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 1f;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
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
                buildSeconds: 0f,
                energyProduction: 40,
                footprintDirections: new[] { 0, 1, 2, 3, 4, 5 });
        }

        private static BuildingDefinitionAsset EnsureRefineryDefinition()
        {
            return EnsureBuildingDefinition(
                RefineryDefinitionPath,
                "building.dwarf_refinery",
                BuildingType.Refinery,
                maxHealth: 800f,
                isDropOff: true,
                bufferCapacity: 200,
                conversionPerSecond: 8f,
                goldCost: 40,
                metalCost: 100,
                buildSeconds: 20f,
                energyConsumption: 10);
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
                goldCost: 20,
                metalCost: 90,
                buildSeconds: 15f,
                energyConsumption: 10,
                footprintDirections: new[] { 0, 1 });
        }

        private static BuildingDefinitionAsset EnsureGeneratorDefinition()
        {
            return EnsureBuildingDefinition(
                GeneratorDefinitionPath,
                "building.dwarf_generator",
                BuildingType.Generator,
                maxHealth: 500f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 15,
                metalCost: 100,
                buildSeconds: 10f,
                energyProduction: 50);
        }

        private static BuildingDefinitionAsset EnsureScienceCenterDefinition()
        {
            return EnsureBuildingDefinition(
                ScienceCenterDefinitionPath,
                "building.dwarf_science_center",
                BuildingType.ScienceCenter,
                maxHealth: 500f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 60,
                metalCost: 150,
                buildSeconds: 20f,
                energyConsumption: 10,
                sightRadiusCells: 6f);
        }

        private static BuildingDefinitionAsset EnsureHangarDefinition()
        {
            return EnsureBuildingDefinition(
                HangarDefinitionPath,
                "building.dwarf_hangar",
                BuildingType.Hangar,
                maxHealth: 700f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 80,
                metalCost: 180,
                buildSeconds: 25f,
                energyConsumption: 10,
                footprintDirections: new[] { 0, 1, 2 });
        }

        private static BuildingDefinitionAsset EnsureBarricadeDefinition()
        {
            return EnsureBuildingDefinition(
                BarricadeDefinitionPath,
                "building.dwarf_barricade",
                BuildingType.Barricade,
                maxHealth: 600f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 5,
                metalCost: 30,
                buildSeconds: 4f,
                sightRadiusCells: 2.5f);
        }

        private static BuildingDefinitionAsset EnsureListeningPostDefinition()
        {
            return EnsureBuildingDefinition(
                ListeningPostDefinitionPath,
                "building.dwarf_listening_post",
                BuildingType.ListeningPost,
                maxHealth: 350f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 30,
                metalCost: 70,
                buildSeconds: 12f,
                energyConsumption: 5,
                sightRadiusCells: 10f);
        }

        private static BuildingDefinitionAsset EnsureSupplyDepotDefinition()
        {
            return EnsureBuildingDefinition(
                SupplyDepotDefinitionPath,
                "building.dwarf_supply_depot",
                BuildingType.SupplyDepot,
                maxHealth: 400f,
                isDropOff: true,
                bufferCapacity: 120,
                conversionPerSecond: 5f,
                goldCost: 30,
                metalCost: 100,
                buildSeconds: 20f,
                energyConsumption: 5,
                sightRadiusCells: 4f);
        }

        private static BuildingDefinitionAsset EnsurePumpStationDefinition()
        {
            return EnsureBuildingDefinition(
                PumpStationDefinitionPath,
                "building.dwarf_pump_station",
                BuildingType.PumpStation,
                maxHealth: 450f,
                isDropOff: false,
                bufferCapacity: 0,
                conversionPerSecond: 0f,
                goldCost: 30,
                metalCost: 90,
                buildSeconds: 15f,
                energyConsumption: 5,
                sightRadiusCells: 4f,
                auraRadiusCells: 6f,
                auraRefinerySpeedBonus: 0.25f);
        }

        private static UnitDefinitionAsset EnsureShieldbearerDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                ShieldbearerDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "unit.dwarf_shieldbearer";
            serialized.FindProperty("_type").intValue = (int)UnitType.Shieldbearer;
            serialized.FindProperty("_maxHealth").floatValue = 260f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 1.2f;
            serialized.FindProperty("_radiusCells").floatValue = 0.6f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 25;
            serialized.FindProperty("_metalCost").intValue = 90;
            serialized.FindProperty("_productionSeconds").floatValue = 14f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 16;
            serialized.FindProperty("_attackRangeCells").intValue = 1;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 1.4f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 4f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Large;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureSteamBorerDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                SteamBorerDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "unit.dwarf_steam_borer";
            serialized.FindProperty("_type").intValue = (int)UnitType.SteamBorer;
            serialized.FindProperty("_maxHealth").floatValue = 450f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 0.65f;
            serialized.FindProperty("_radiusCells").floatValue = 1.0f;
            serialized.FindProperty("_cargoCapacity").intValue = 120;
            serialized.FindProperty("_canDig").boolValue = true;
            serialized.FindProperty("_goldCost").intValue = 60;
            serialized.FindProperty("_metalCost").intValue = 170;
            serialized.FindProperty("_productionSeconds").floatValue = 22f;
            serialized.FindProperty("_buildPower").floatValue = 3f;
            serialized.FindProperty("_attackDamage").intValue = 0;
            serialized.FindProperty("_attackRangeCells").intValue = 0;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 0f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 5f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Large;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureSteamRepeaterDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                SteamRepeaterDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue =
                "unit.dwarf_steam_repeater";
            serialized.FindProperty("_type").intValue =
                (int)UnitType.SteamRepeater;
            serialized.FindProperty("_maxHealth").floatValue = 95f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 1.5f;
            serialized.FindProperty("_radiusCells").floatValue = 0.45f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 20;
            serialized.FindProperty("_metalCost").intValue = 60;
            serialized.FindProperty("_productionSeconds").floatValue = 9f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 11;
            serialized.FindProperty("_attackRangeCells").intValue = 4;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 0.55f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 6f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Small;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureRivetCannonDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                RivetCannonDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue =
                "unit.dwarf_rivet_cannon";
            serialized.FindProperty("_type").intValue =
                (int)UnitType.RivetCannon;
            serialized.FindProperty("_maxHealth").floatValue = 500f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 0.6f;
            serialized.FindProperty("_radiusCells").floatValue = 0.9f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 90;
            serialized.FindProperty("_metalCost").intValue = 240;
            serialized.FindProperty("_productionSeconds").floatValue = 30f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 85;
            serialized.FindProperty("_attackRangeCells").intValue = 5;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 3.2f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 7f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Large;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureTunnelScoutDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                TunnelScoutDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue =
                "unit.dwarf_tunnel_scout";
            serialized.FindProperty("_type").intValue =
                (int)UnitType.TunnelScout;
            serialized.FindProperty("_maxHealth").floatValue = 75f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 2.1f;
            serialized.FindProperty("_radiusCells").floatValue = 0.45f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 10;
            serialized.FindProperty("_metalCost").intValue = 45;
            serialized.FindProperty("_productionSeconds").floatValue = 7f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 12;
            serialized.FindProperty("_attackRangeCells").intValue = 2;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 0.9f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 9f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Small;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureDrillingMachineDefinition()
        {
            UnitDefinitionAsset definition =
                AssetDatabase.LoadAssetAtPath<UnitDefinitionAsset>(
                    DrillingMachineDefinitionPath);
            if (definition == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Factions");
                EnsureFolder("Assets/Data/Factions/Dwarves");
                EnsureFolder("Assets/Data/Factions/Dwarves/Units");
                definition = ScriptableObject.CreateInstance<UnitDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, DrillingMachineDefinitionPath);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue =
                "unit.dwarf_drilling_machine";
            serialized.FindProperty("_type").intValue =
                (int)UnitType.DrillingMachine;
            serialized.FindProperty("_maxHealth").floatValue = 250f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 1.0f;
            serialized.FindProperty("_radiusCells").floatValue = 0.6f;
            serialized.FindProperty("_cargoCapacity").intValue = 60;
            serialized.FindProperty("_canDig").boolValue = true;
            serialized.FindProperty("_goldCost").intValue = 35;
            serialized.FindProperty("_metalCost").intValue = 110;
            serialized.FindProperty("_productionSeconds").floatValue = 15f;
            serialized.FindProperty("_buildPower").floatValue = 2f;
            serialized.FindProperty("_attackDamage").intValue = 0;
            serialized.FindProperty("_attackRangeCells").intValue = 0;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 0f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 5f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Large;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureSteamWalkerDefinition()
        {
            UnitDefinitionAsset definition =
                AssetDatabase.LoadAssetAtPath<UnitDefinitionAsset>(
                    SteamWalkerDefinitionPath);
            if (definition == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Factions");
                EnsureFolder("Assets/Data/Factions/Dwarves");
                EnsureFolder("Assets/Data/Factions/Dwarves/Units");
                definition = ScriptableObject.CreateInstance<UnitDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, SteamWalkerDefinitionPath);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "unit.dwarf_steam_walker";
            serialized.FindProperty("_type").intValue =
                (int)UnitType.SteamWalker;
            serialized.FindProperty("_maxHealth").floatValue = 600f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 0.8f;
            serialized.FindProperty("_radiusCells").floatValue = 0.8f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 70;
            serialized.FindProperty("_metalCost").intValue = 190;
            serialized.FindProperty("_productionSeconds").floatValue = 28f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 40;
            serialized.FindProperty("_attackRangeCells").intValue = 2;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 1.8f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 7f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Large;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureSteamLanceDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                SteamLanceDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "unit.dwarf_steam_lance";
            serialized.FindProperty("_type").intValue = (int)UnitType.SteamLance;
            serialized.FindProperty("_maxHealth").floatValue = 100f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 1.0f;
            serialized.FindProperty("_radiusCells").floatValue = 0.5f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 20;
            serialized.FindProperty("_metalCost").intValue = 70;
            serialized.FindProperty("_productionSeconds").floatValue = 10f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 50;
            serialized.FindProperty("_attackRangeCells").intValue = 3;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 2.5f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 6f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Small;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureSteamTankDefinition()
        {
            UnitDefinitionAsset definition = EnsureUnitDefinition(
                SteamTankDefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "unit.dwarf_steam_tank";
            serialized.FindProperty("_type").intValue = (int)UnitType.SteamTank;
            serialized.FindProperty("_maxHealth").floatValue = 900f;
            serialized.FindProperty("_moveSpeedCellsPerSecond").floatValue = 0.7f;
            serialized.FindProperty("_radiusCells").floatValue = 0.8f;
            serialized.FindProperty("_cargoCapacity").intValue = 0;
            serialized.FindProperty("_canDig").boolValue = false;
            serialized.FindProperty("_goldCost").intValue = 100;
            serialized.FindProperty("_metalCost").intValue = 260;
            serialized.FindProperty("_productionSeconds").floatValue = 35f;
            serialized.FindProperty("_buildPower").floatValue = 0f;
            serialized.FindProperty("_attackDamage").intValue = 55;
            serialized.FindProperty("_attackRangeCells").intValue = 2;
            serialized.FindProperty("_attackCooldownSeconds").floatValue = 2.2f;
            serialized.FindProperty("_sightRadiusCells").floatValue = 6f;
            serialized.FindProperty("_size").intValue = (int)UnitSize.Large;
            serialized.FindProperty("_footprintRadiusCells").intValue = 0;
            serialized.FindProperty("_digSpeedMultiplier").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static UnitDefinitionAsset EnsureUnitDefinition(string path)
        {
            UnitDefinitionAsset definition =
                AssetDatabase.LoadAssetAtPath<UnitDefinitionAsset>(path);
            if (definition != null)
            {
                return definition;
            }

            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Factions");
            EnsureFolder("Assets/Data/Factions/Dwarves");
            EnsureFolder("Assets/Data/Factions/Dwarves/Units");
            definition = ScriptableObject.CreateInstance<UnitDefinitionAsset>();
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        private static TechTreeAsset EnsureTechTree()
        {
            TechTreeAsset tree = AssetDatabase.LoadAssetAtPath<TechTreeAsset>(
                TechTreePath);
            if (tree == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Factions");
                EnsureFolder("Assets/Data/Factions/Dwarves");
                EnsureFolder("Assets/Data/Factions/Dwarves/Tech");
                tree = ScriptableObject.CreateInstance<TechTreeAsset>();
                AssetDatabase.CreateAsset(tree, TechTreePath);
            }

            var serialized = new SerializedObject(tree);
            SerializedProperty techs = serialized.FindProperty("_techs");
            techs.arraySize = 57;
            SetTech(
                techs,
                0,
                "tech.dwarf_guild_charter",
                "Guild Charter",
                "A formal charter funds shared workshops and opens the dwarven tech tree.",
                TechBranch.Industry,
                25,
                60,
                20.0f,
                new string[0],
                new[] { new TechEffect(TechEffectType.BuildSpeedMultiplier, 0.05f) });
            SetTech(
                techs,
                1,
                "tech.dwarf_reinforced_pipes",
                "Reinforced Pipes",
                "Brass-lined pipe segments cost less gold.",
                TechBranch.Industry,
                45,
                110,
                35.0f,
                new[]
                {
                    "tech.dwarf_guild_charter",
                },
                new[] { new TechEffect(TechEffectType.PipeCostReduction, 1f) });
            SetTech(
                techs,
                2,
                "tech.dwarf_steam_boilers",
                "Steam Boilers",
                "Improved boilers raise generator output and unlock armoured vehicle projects.",
                TechBranch.Industry,
                55,
                150,
                45.0f,
                new[]
                {
                    "tech.dwarf_reinforced_pipes",
                },
                new[] { new TechEffect(TechEffectType.EnergyProductionMultiplier, 0.2f) });
            SetTech(
                techs,
                3,
                "tech.dwarf_auxiliary_boilers",
                "Auxiliary Boilers",
                "Auxiliary boilers increase generator output.",
                TechBranch.Industry,
                60,
                160,
                50.0f,
                new[]
                {
                    "tech.dwarf_steam_boilers",
                },
                new[] { new TechEffect(TechEffectType.EnergyProductionMultiplier, 0.2f) });
            SetTech(
                techs,
                4,
                "tech.dwarf_efficient_refining",
                "Efficient Refining",
                "Refineries convert ore into resources faster.",
                TechBranch.Industry,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_reinforced_pipes",
                },
                new[] { new TechEffect(TechEffectType.RefinerySpeedMultiplier, 0.35f) });
            SetTech(
                techs,
                5,
                "tech.dwarf_modular_refineries",
                "Modular Refineries",
                "Standardised refinery modules cost less and build faster.",
                TechBranch.Industry,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_reinforced_pipes",
                },
                new[]
                {
                    new TechEffect(TechEffectType.RefineryCostReduction, 0.15f),
                    new TechEffect(TechEffectType.RefineryBuildTimeReduction, 0.2f),
                });
            SetTech(
                techs,
                6,
                "tech.dwarf_rapid_assembly",
                "Rapid Assembly",
                "Pre-fabricated parts speed up construction.",
                TechBranch.Industry,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_reinforced_pipes",
                },
                new[] { new TechEffect(TechEffectType.BuildSpeedMultiplier, 0.2f) });
            SetTech(
                techs,
                7,
                "tech.dwarf_assembly_lines",
                "Assembly Lines",
                "Dedicated assembly lines speed up all construction.",
                TechBranch.Industry,
                80,
                210,
                70.0f,
                new[]
                {
                    "tech.dwarf_rapid_assembly",
                },
                new[] { new TechEffect(TechEffectType.BuildSpeedMultiplier, 0.2f) });
            SetTech(
                techs,
                8,
                "tech.dwarf_high_pressure_mains",
                "High-Pressure Mains",
                "High-pressure mains speed up refinery conversion.",
                TechBranch.Industry,
                75,
                195,
                60.0f,
                new[]
                {
                    "tech.dwarf_efficient_refining",
                },
                new[] { new TechEffect(TechEffectType.RefinerySpeedMultiplier, 0.2f) });
            SetTech(
                techs,
                9,
                "tech.dwarf_refinery_automation",
                "Refinery Automation",
                "Automated valves and gauges speed up refinery conversion further.",
                TechBranch.Industry,
                85,
                220,
                75.0f,
                new[]
                {
                    "tech.dwarf_high_pressure_mains",
                },
                new[] { new TechEffect(TechEffectType.RefinerySpeedMultiplier, 0.25f) });
            SetTech(
                techs,
                10,
                "tech.dwarf_industrial_mobilization",
                "Industrial Mobilization",
                "Total industrial mobilization boosts power and construction speed.",
                TechBranch.Industry,
                100,
                260,
                100.0f,
                new[]
                {
                    "tech.dwarf_assembly_lines",
                    "tech.dwarf_refinery_automation",
                },
                new[]
                {
                    new TechEffect(TechEffectType.EnergyProductionMultiplier, 0.2f),
                    new TechEffect(TechEffectType.BuildSpeedMultiplier, 0.15f),
                });
            SetTech(
                techs,
                11,
                "tech.dwarf_pump_station",
                "Pump Station",
                "Unlocks the Pump Station, a pipeline node that boosts nearby refineries.",
                TechBranch.Industry,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_reinforced_pipes",
                    "tech.dwarf_efficient_refining",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                12,
                "tech.dwarf_salvage_crews",
                "Salvage Crews",
                "Salvage crews recover 25% of the cost of buildings you destroy.",
                TechBranch.Industry,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_reinforced_pipes",
                },
                new[] { new TechEffect(TechEffectType.SalvageRefundBonus, 0.25f) });
            SetTech(
                techs,
                13,
                "tech.dwarf_armored_doctrine",
                "Armored Doctrine",
                "Unlocks the Steam Ironclad in the Hangar. Requires a full industrial and siege foundation.",
                TechBranch.Industry,
                120,
                360,
                150.0f,
                new[]
                {
                    "tech.dwarf_efficient_refining",
                    "tech.dwarf_steam_walker",
                    "tech.dwarf_boiler_discipline",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                14,
                "tech.dwarf_steam_drills",
                "Steam Drills",
                "Steam-driven drills extract ore faster.",
                TechBranch.Drilling,
                45,
                110,
                35.0f,
                new[]
                {
                    "tech.dwarf_guild_charter",
                },
                new[] { new TechEffect(TechEffectType.MiningSpeedMultiplier, 0.3f) });
            SetTech(
                techs,
                15,
                "tech.dwarf_reinforced_drill_bits",
                "Reinforced Drill Bits",
                "Hardened bits extract ore faster.",
                TechBranch.Drilling,
                55,
                130,
                45.0f,
                new[]
                {
                    "tech.dwarf_steam_drills",
                },
                new[] { new TechEffect(TechEffectType.MiningSpeedMultiplier, 0.15f) });
            SetTech(
                techs,
                16,
                "tech.dwarf_cargo_racks",
                "Cargo Racks",
                "Reinforced racks increase worker cargo capacity.",
                TechBranch.Drilling,
                65,
                150,
                50.0f,
                new[]
                {
                    "tech.dwarf_steam_drills",
                },
                new[] { new TechEffect(TechEffectType.CargoCapacityBonus, 15f) });
            SetTech(
                techs,
                17,
                "tech.dwarf_deep_survey",
                "Deep Survey",
                "Deep survey maps gold and metal veins within 16 cells of explored tunnels.",
                TechBranch.Drilling,
                65,
                160,
                50.0f,
                new[]
                {
                    "tech.dwarf_steam_drills",
                },
                new[] { new TechEffect(TechEffectType.DeepSurveyReveal, 16f) });
            SetTech(
                techs,
                18,
                "tech.dwarf_steam_winch",
                "Steam Winch",
                "A steam winch increases worker cargo capacity and movement speed.",
                TechBranch.Drilling,
                65,
                160,
                50.0f,
                new[]
                {
                    "tech.dwarf_cargo_racks",
                },
                new[]
                {
                    new TechEffect(TechEffectType.CargoCapacityBonus, 10f),
                    new TechEffect(TechEffectType.WorkerSpeedMultiplier, 0.1f),
                });
            SetTech(
                techs,
                19,
                "tech.dwarf_ore_sorter",
                "Ore Sorter",
                "Ore sorters extract 12% more gold and metal from every vein.",
                TechBranch.Drilling,
                70,
                180,
                55.0f,
                new[]
                {
                    "tech.dwarf_reinforced_drill_bits",
                },
                new[] { new TechEffect(TechEffectType.VeinYieldMultiplier, 0.12f) });
            SetTech(
                techs,
                20,
                "tech.dwarf_steam_haulers",
                "Steam Haulers",
                "Steam-powered haulers carry more ore and move workers faster.",
                TechBranch.Drilling,
                75,
                190,
                60.0f,
                new[]
                {
                    "tech.dwarf_steam_winch",
                },
                new[]
                {
                    new TechEffect(TechEffectType.CargoCapacityBonus, 10f),
                    new TechEffect(TechEffectType.WorkerSpeedMultiplier, 0.08f),
                });
            SetTech(
                techs,
                21,
                "tech.dwarf_prospecting_guild",
                "Prospecting Guild",
                "Guild prospectors get more usable ore from every vein.",
                TechBranch.Drilling,
                70,
                180,
                60.0f,
                new[]
                {
                    "tech.dwarf_deep_survey",
                },
                new[] { new TechEffect(TechEffectType.VeinYieldMultiplier, 0.1f) });
            SetTech(
                techs,
                22,
                "tech.dwarf_mining_automation",
                "Mining Automation",
                "Automated drilling and hauling raise mining speed.",
                TechBranch.Drilling,
                90,
                240,
                80.0f,
                new[]
                {
                    "tech.dwarf_ore_sorter",
                    "tech.dwarf_steam_haulers",
                },
                new[] { new TechEffect(TechEffectType.MiningSpeedMultiplier, 0.2f) });
            SetTech(
                techs,
                23,
                "tech.dwarf_deep_core_mining",
                "Deep Core Mining",
                "Deep-core rigs extract more ore from every vein and speed up all mining.",
                TechBranch.Drilling,
                120,
                320,
                120.0f,
                new[]
                {
                    "tech.dwarf_mining_automation",
                    "tech.dwarf_refinery_automation",
                },
                new[]
                {
                    new TechEffect(TechEffectType.MiningSpeedMultiplier, 0.2f),
                    new TechEffect(TechEffectType.VeinYieldMultiplier, 0.1f),
                });
            SetTech(
                techs,
                24,
                "tech.dwarf_rifled_bores",
                "Rifled Bores",
                "Rifled barrels increase infantry damage.",
                TechBranch.Siege,
                45,
                130,
                35.0f,
                new[]
                {
                    "tech.dwarf_guild_charter",
                },
                new[] { new TechEffect(TechEffectType.AttackDamageBonus, 5f) });
            SetTech(
                techs,
                25,
                "tech.dwarf_long_barrels",
                "Long Barrels",
                "Longer barrels increase infantry attack range.",
                TechBranch.Siege,
                70,
                185,
                50.0f,
                new[]
                {
                    "tech.dwarf_rifled_bores",
                },
                new[] { new TechEffect(TechEffectType.AttackRangeBonus, 1f) });
            SetTech(
                techs,
                26,
                "tech.dwarf_plated_greatcoats",
                "Plated Greatcoats",
                "Armoured greatcoats reduce infantry damage taken.",
                TechBranch.Siege,
                55,
                150,
                45.0f,
                new[]
                {
                    "tech.dwarf_rifled_bores",
                },
                new[] { new TechEffect(TechEffectType.InfantryDamageReduction, 0.15f) });
            SetTech(
                techs,
                27,
                "tech.dwarf_steam_repeater",
                "Steam Repeater",
                "Unlocks the Steam Repeater in the Barracks: rapid-firing ranged infantry.",
                TechBranch.Siege,
                65,
                170,
                45.0f,
                new[]
                {
                    "tech.dwarf_rifled_bores",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                28,
                "tech.dwarf_steam_lance",
                "Steam Lance",
                "Pressurised steam cuts armour at close range. Unlocks the Steam Lance crew in the Barracks.",
                TechBranch.Siege,
                75,
                200,
                55.0f,
                new[]
                {
                    "tech.dwarf_long_barrels",
                    "tech.dwarf_steam_drills",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                29,
                "tech.dwarf_field_kit",
                "Field Kit",
                "Field kits and layered padding further reduce infantry damage taken.",
                TechBranch.Siege,
                55,
                140,
                40.0f,
                new[]
                {
                    "tech.dwarf_plated_greatcoats",
                },
                new[] { new TechEffect(TechEffectType.InfantryDamageReduction, 0.1f) });
            SetTech(
                techs,
                30,
                "tech.dwarf_rivet_charges",
                "Rivet Charges",
                "Shaped rivet charges damage buildings more effectively.",
                TechBranch.Siege,
                70,
                190,
                50.0f,
                new[]
                {
                    "tech.dwarf_long_barrels",
                },
                new[] { new TechEffect(TechEffectType.BuildingDamageBonus, 0.2f) });
            SetTech(
                techs,
                31,
                "tech.dwarf_shieldbearer_doctrine",
                "Shieldbearer Doctrine",
                "Unlocks the Shieldbearer in the Barracks: heavy frontline infantry.",
                TechBranch.Siege,
                80,
                220,
                65.0f,
                new[]
                {
                    "tech.dwarf_field_kit",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                32,
                "tech.dwarf_combat_engineers",
                "Combat Engineers",
                "Workers automatically repair adjacent buildings and vehicles.",
                TechBranch.Siege,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_plated_greatcoats",
                },
                new[] { new TechEffect(TechEffectType.WorkerRepairRate, 25f) });
            SetTech(
                techs,
                33,
                "tech.dwarf_overpressure_lances",
                "Overpressure Lances",
                "Higher steam pressure increases Steam Lance damage and range.",
                TechBranch.Siege,
                75,
                200,
                60.0f,
                new[]
                {
                    "tech.dwarf_steam_lance",
                },
                new[]
                {
                    new TechEffect(TechEffectType.SteamLanceDamageBonus, 8f),
                    new TechEffect(TechEffectType.SteamLanceRangeBonus, 1f),
                });
            SetTech(
                techs,
                34,
                "tech.dwarf_armored_spearhead",
                "Armored Spearhead",
                "Armoured vehicle tactics reduce damage taken and improve vehicle speed.",
                TechBranch.Siege,
                80,
                210,
                65.0f,
                new[]
                {
                    "tech.dwarf_long_barrels",
                    "tech.dwarf_steam_boilers",
                },
                new[]
                {
                    new TechEffect(TechEffectType.VehicleDamageReduction, 0.1f),
                    new TechEffect(TechEffectType.VehicleSpeedMultiplier, 0.05f),
                });
            SetTech(
                techs,
                35,
                "tech.dwarf_steam_walker",
                "Steam Walker",
                "Unlocks the Steam Walker in the Hangar.",
                TechBranch.Siege,
                120,
                330,
                100.0f,
                new[]
                {
                    "tech.dwarf_armored_spearhead",
                    "tech.dwarf_boiler_discipline",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                36,
                "tech.dwarf_boiler_discipline",
                "Boiler Discipline",
                "Trained crews keep vehicles fighting through damage and move faster.",
                TechBranch.Siege,
                80,
                210,
                65.0f,
                new[]
                {
                    "tech.dwarf_armored_spearhead",
                },
                new[]
                {
                    new TechEffect(TechEffectType.VehicleDamageReduction, 0.12f),
                    new TechEffect(TechEffectType.VehicleSpeedMultiplier, 0.08f),
                });
            SetTech(
                techs,
                37,
                "tech.dwarf_heavy_ordnance",
                "Heavy Ordnance",
                "Heavy direct-fire ordnance damages buildings more effectively.",
                TechBranch.Siege,
                85,
                230,
                75.0f,
                new[]
                {
                    "tech.dwarf_rivet_charges",
                    "tech.dwarf_steam_repeater",
                },
                new[] { new TechEffect(TechEffectType.BuildingDamageBonus, 0.2f) });
            SetTech(
                techs,
                38,
                "tech.dwarf_combined_arms",
                "Combined Arms",
                "Coordinated infantry and vehicle crews improve damage and movement.",
                TechBranch.Siege,
                100,
                260,
                90.0f,
                new[]
                {
                    "tech.dwarf_armored_spearhead",
                    "tech.dwarf_plated_greatcoats",
                },
                new[]
                {
                    new TechEffect(TechEffectType.AttackDamageBonus, 4f),
                    new TechEffect(TechEffectType.MoveSpeedMultiplier, 0.05f),
                });
            SetTech(
                techs,
                39,
                "tech.dwarf_rivet_cannon",
                "Rivet Cannon",
                "Unlocks the Rivet Cannon in the Hangar: a direct-fire siege gun.",
                TechBranch.Siege,
                110,
                320,
                120.0f,
                new[]
                {
                    "tech.dwarf_heavy_ordnance",
                    "tech.dwarf_steam_walker",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                40,
                "tech.dwarf_tunnel_braces",
                "Tunnel Braces",
                "Reinforced braces let troops move faster through the mine.",
                TechBranch.Tunneling,
                45,
                110,
                35.0f,
                new[]
                {
                    "tech.dwarf_guild_charter",
                },
                new[] { new TechEffect(TechEffectType.MoveSpeedMultiplier, 0.12f) });
            SetTech(
                techs,
                41,
                "tech.dwarf_ventilation_shaft",
                "Ventilation Shaft",
                "Air shafts extend sight in the tunnels.",
                TechBranch.Tunneling,
                50,
                120,
                40.0f,
                new[]
                {
                    "tech.dwarf_tunnel_braces",
                },
                new[] { new TechEffect(TechEffectType.SightRadiusBonus, 1f) });
            SetTech(
                techs,
                42,
                "tech.dwarf_tunnel_logistics",
                "Tunnel Logistics",
                "Signed routes and supply caches speed up movement through tunnels.",
                TechBranch.Tunneling,
                55,
                135,
                45.0f,
                new[]
                {
                    "tech.dwarf_tunnel_braces",
                },
                new[] { new TechEffect(TechEffectType.MoveSpeedMultiplier, 0.08f) });
            SetTech(
                techs,
                43,
                "tech.dwarf_barricades",
                "Barricades",
                "Unlocks the Mine Barricade, a cheap one-cell wall to seal tunnels.",
                TechBranch.Tunneling,
                45,
                110,
                35.0f,
                new[]
                {
                    "tech.dwarf_tunnel_braces",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                44,
                "tech.dwarf_listening_post",
                "Listening Post",
                "Unlocks the Listening Post with a wide sight radius.",
                TechBranch.Tunneling,
                55,
                135,
                40.0f,
                new[]
                {
                    "tech.dwarf_ventilation_shaft",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                45,
                "tech.dwarf_tunnel_scouts",
                "Tunnel Scouts",
                "Unlocks the Tunnel Scout in the Barracks: fast recon with wide sight.",
                TechBranch.Tunneling,
                55,
                135,
                40.0f,
                new[]
                {
                    "tech.dwarf_ventilation_shaft",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                46,
                "tech.dwarf_collapse_charges",
                "Collapse Charges",
                "Unlocks Collapse Charges to seal empty tunnel cells back into earth.",
                TechBranch.Tunneling,
                65,
                170,
                50.0f,
                new[]
                {
                    "tech.dwarf_barricades",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                47,
                "tech.dwarf_collapse_engineering",
                "Collapse Engineering",
                "Engineered charges damage buildings more effectively.",
                TechBranch.Tunneling,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_collapse_charges",
                },
                new[] { new TechEffect(TechEffectType.BuildingDamageBonus, 0.15f) });
            SetTech(
                techs,
                48,
                "tech.dwarf_underground_depots",
                "Underground Depots",
                "Hidden supply depots extend sight through the tunnels.",
                TechBranch.Tunneling,
                75,
                190,
                60.0f,
                new[]
                {
                    "tech.dwarf_listening_post",
                    "tech.dwarf_supply_depot",
                },
                new[] { new TechEffect(TechEffectType.SightRadiusBonus, 1f) });
            SetTech(
                techs,
                49,
                "tech.dwarf_steam_borer",
                "Steam Borer",
                "Unlocks the Steam Borer in the Hangar, a heavy machine that digs twice as fast.",
                TechBranch.Tunneling,
                100,
                290,
                100.0f,
                new[]
                {
                    "tech.dwarf_tunnel_braces",
                    "tech.dwarf_steam_haulers",
                    "tech.dwarf_tunnel_logistics",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                50,
                "tech.dwarf_mine_cart_rails",
                "Mine Cart Rails",
                "Cart rails speed up worker movement.",
                TechBranch.Command,
                65,
                160,
                50.0f,
                new[]
                {
                    "tech.dwarf_guild_charter",
                },
                new[] { new TechEffect(TechEffectType.WorkerSpeedMultiplier, 0.12f) });
            SetTech(
                techs,
                51,
                "tech.dwarf_rail_network",
                "Rail Network",
                "A connected rail network speeds up workers further.",
                TechBranch.Command,
                70,
                180,
                55.0f,
                new[]
                {
                    "tech.dwarf_mine_cart_rails",
                },
                new[] { new TechEffect(TechEffectType.WorkerSpeedMultiplier, 0.12f) });
            SetTech(
                techs,
                52,
                "tech.dwarf_signal_flares",
                "Signal Flares",
                "Unlocks Signal Flares (F) to temporarily reveal an area of the tunnels.",
                TechBranch.Command,
                55,
                140,
                40.0f,
                new[]
                {
                    "tech.dwarf_mine_cart_rails",
                },
                new[] { new TechEffect(TechEffectType.SignalFlareRadius, 8f) });
            SetTech(
                techs,
                53,
                "tech.dwarf_field_command",
                "Field Command",
                "Forward observers extend the army's sight.",
                TechBranch.Command,
                60,
                160,
                50.0f,
                new[]
                {
                    "tech.dwarf_signal_flares",
                },
                new[] { new TechEffect(TechEffectType.SightRadiusBonus, 1f) });
            SetTech(
                techs,
                54,
                "tech.dwarf_supply_depot",
                "Supply Depot",
                "Unlocks the Supply Depot, a forward drop-off that converts cargo without pipes.",
                TechBranch.Command,
                70,
                185,
                55.0f,
                new[]
                {
                    "tech.dwarf_mine_cart_rails",
                },
                new TechEffect[0]);
            SetTech(
                techs,
                55,
                "tech.dwarf_quartermaster_corps",
                "Quartermaster Corps",
                "Quartermasters increase cargo capacity and construction speed.",
                TechBranch.Command,
                80,
                210,
                65.0f,
                new[]
                {
                    "tech.dwarf_supply_depot",
                    "tech.dwarf_steam_winch",
                },
                new[]
                {
                    new TechEffect(TechEffectType.CargoCapacityBonus, 10f),
                    new TechEffect(TechEffectType.BuildSpeedMultiplier, 0.1f),
                });
            SetTech(
                techs,
                56,
                "tech.dwarf_rapid_mobilization",
                "Rapid Mobilization",
                "Mobilisation orders speed up all units and workers.",
                TechBranch.Command,
                85,
                220,
                75.0f,
                new[]
                {
                    "tech.dwarf_rail_network",
                    "tech.dwarf_assembly_lines",
                },
                new[]
                {
                    new TechEffect(TechEffectType.MoveSpeedMultiplier, 0.08f),
                    new TechEffect(TechEffectType.WorkerSpeedMultiplier, 0.05f),
                });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tree);
            AssetDatabase.SaveAssets();
            return tree;
        }

        private static void SetTech(
            SerializedProperty techs,
            int index,
            string id,
            string displayName,
            string description,
            TechBranch branch,
            int gold,
            int metal,
            float seconds,
            string[] prerequisites,
            TechEffect[] effects)
        {
            SerializedProperty tech = techs.GetArrayElementAtIndex(index);
            tech.FindPropertyRelative("Id").stringValue = id;
            tech.FindPropertyRelative("DisplayName").stringValue = displayName;
            tech.FindPropertyRelative("Description").stringValue = description;
            tech.FindPropertyRelative("Branch").intValue = (int)branch;
            tech.FindPropertyRelative("GoldCost").intValue = gold;
            tech.FindPropertyRelative("MetalCost").intValue = metal;
            tech.FindPropertyRelative("ResearchSeconds").floatValue = seconds;

            SerializedProperty prerequisiteProperty =
                tech.FindPropertyRelative("Prerequisites");
            prerequisiteProperty.arraySize =
                prerequisites != null ? prerequisites.Length : 0;
            for (int i = 0; i < prerequisiteProperty.arraySize; i++)
            {
                prerequisiteProperty.GetArrayElementAtIndex(i).stringValue =
                    prerequisites[i];
            }

            SerializedProperty effectProperty =
                tech.FindPropertyRelative("Effects");
            effectProperty.arraySize = effects != null ? effects.Length : 0;
            for (int i = 0; i < effectProperty.arraySize; i++)
            {
                SerializedProperty effect = effectProperty.GetArrayElementAtIndex(i);
                effect.FindPropertyRelative("Type").intValue =
                    (int)effects[i].Type;
                effect.FindPropertyRelative("Value").floatValue =
                    effects[i].Value;
            }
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
            float buildSeconds,
            int energyProduction = 0,
            int energyConsumption = 0,
            float sightRadiusCells = -1f,
            float auraRadiusCells = 0f,
            float auraRefinerySpeedBonus = 0f,
            int[] footprintDirections = null)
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
            serialized.FindProperty("_energyProduction").intValue = energyProduction;
            serialized.FindProperty("_energyConsumption").intValue = energyConsumption;
            serialized.FindProperty("_auraRadiusCells").floatValue = auraRadiusCells;
            serialized.FindProperty("_auraRefinerySpeedBonus").floatValue =
                auraRefinerySpeedBonus;
            SerializedProperty footprintProperty =
                serialized.FindProperty("_footprintDirections");
            if (footprintProperty != null)
            {
                int directionCount = footprintDirections != null
                    ? footprintDirections.Length
                    : 0;
                footprintProperty.arraySize = directionCount;
                for (int i = 0; i < directionCount; i++)
                {
                    footprintProperty.GetArrayElementAtIndex(i).intValue =
                        footprintDirections[i];
                }
            }

            if (sightRadiusCells >= 0f)
            {
                serialized.FindProperty("_sightRadiusCells").floatValue =
                    sightRadiusCells;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            return definition;
        }

        private static EconomySettingsAsset EnsureEconomySettings()
        {
            EconomySettingsAsset settings =
                AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomySettingsPath);
            if (settings == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder("Assets/Data/Economy");
                settings = ScriptableObject.CreateInstance<EconomySettingsAsset>();
                AssetDatabase.CreateAsset(settings, EconomySettingsPath);
            }

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("_goldPerSecond").floatValue = 4f;
            serialized.FindProperty("_metalPerSecond").floatValue = 7f;
            serialized.FindProperty("_earthDamagePerSecond").floatValue = 100f;
            serialized.FindProperty("_startingGold").intValue = 150;
            serialized.FindProperty("_startingMetal").intValue = 240;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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

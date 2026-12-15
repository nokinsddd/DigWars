using System.Collections.Generic;
using PvpRts.Core.Ai;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using PvpRts.Game.Bootstrap;
using PvpRts.Game.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// Игровой полигон новой симуляции: карта, World, юниты, системы движения/копания
    /// и визуальные представления. Старый TerrainSandbox остаётся прототипом.
    public sealed class SimulationSandboxController : MonoBehaviour
    {
        [SerializeField] private int _seed = 12345;
        [SerializeField] private int _playerCount = 2;
        [SerializeField] private int _width = 128;
        [SerializeField] private int _height = 128;
        [SerializeField] private float _cellSize = 4f;
        [SerializeField] private int _chunkSize = 32;
        [SerializeField] private int _cavityRadius = 10;
        [SerializeField] private int _borderThickness = 2;
        [SerializeField] private int _goldVeins = 1;
        [SerializeField] private int _metalVeins = 3;
        [SerializeField] private int _veinClusterSize = 12;
        [SerializeField] private int _extraVeinClusters = 5;
        [SerializeField] private int _extraCavities = 3;
        [SerializeField] private int _extraCavityMinRadius = 2;
        [SerializeField] private int _extraCavityMaxRadius = 14;
        [SerializeField] private int _centralCavityRadius = 8;
        [SerializeField] private int _workersPerPlayer = 3;
        [SerializeField] private Material _terrainMaterial;
        [SerializeField] private UnitDefinitionAsset _workerDefinition;
        [SerializeField] private UnitDefinitionAsset _infantryDefinition;
        [SerializeField] private BuildingDefinitionAsset _mainBaseDefinition;
        [SerializeField] private BuildingDefinitionAsset _refineryDefinition;
        [SerializeField] private BuildingDefinitionAsset _barracksDefinition;
        [SerializeField] private BuildingDefinitionAsset _generatorDefinition;
        [SerializeField] private BuildingDefinitionAsset _scienceCenterDefinition;
        [SerializeField] private BuildingDefinitionAsset _hangarDefinition;
        [SerializeField] private BuildingDefinitionAsset _barricadeDefinition;
        [SerializeField] private BuildingDefinitionAsset _listeningPostDefinition;
        [SerializeField] private BuildingDefinitionAsset _supplyDepotDefinition;
        [SerializeField] private BuildingDefinitionAsset _pumpStationDefinition;
        [SerializeField] private GameObject _generatorModelPrefab;
        [SerializeField] private GameObject _refineryModelPrefab;
        [SerializeField] private GameObject _mainBaseModelPrefab;
        [SerializeField] private GameObject _barracksModelPrefab;
        [SerializeField] private GameObject _scienceCenterModelPrefab;
        [SerializeField] private UnitDefinitionAsset _drillingMachineDefinition;
        [SerializeField] private UnitDefinitionAsset _steamWalkerDefinition;
        [SerializeField] private UnitDefinitionAsset _steamLanceDefinition;
        [SerializeField] private UnitDefinitionAsset _steamTankDefinition;
        [SerializeField] private UnitDefinitionAsset _shieldbearerDefinition;
        [SerializeField] private UnitDefinitionAsset _steamBorerDefinition;
        [SerializeField] private UnitDefinitionAsset _steamRepeaterDefinition;
        [SerializeField] private UnitDefinitionAsset _rivetCannonDefinition;
        [SerializeField] private UnitDefinitionAsset _tunnelScoutDefinition;
        [SerializeField] private TechTreeAsset _techTree;
        [SerializeField] private EconomySettingsAsset _economySettings;
        [SerializeField] private GameBootstrap _bootstrap;

        private Camera _camera;

        private readonly List<UnitView> _unitViews = new List<UnitView>();
        private readonly List<BuildingView> _buildingViews = new List<BuildingView>();
        private readonly Dictionary<EntityId, BuildingView> _buildingViewById =
            new Dictionary<EntityId, BuildingView>();
        private readonly Dictionary<EntityId, UnitView> _unitViewById =
            new Dictionary<EntityId, UnitView>();
        private readonly List<bool> _lastConstructed = new List<bool>();
        private readonly List<Material> _buildingMaterials = new List<Material>();
        private readonly List<EntityView> _selectionCandidates = new List<EntityView>();
        private const int ControlGroupCount = 9;
        private readonly List<EntityView> _selectedViews = new List<EntityView>();
        private readonly List<EntityView> _selectionBuffer = new List<EntityView>();
        private readonly List<EntityId>[] _controlGroups = CreateControlGroups();
        private readonly List<EntityId> _controlGroupBuffer = new List<EntityId>();
        private readonly List<EntityId> _demolishBuffer = new List<EntityId>();
        private readonly List<EntityId> _builders = new List<EntityId>(2);
        private readonly List<UnitActivity> _lastActivities = new List<UnitActivity>();
        private readonly List<Material> _teamMaterials = new List<Material>();
        private readonly List<int> _designationBuffer = new List<int>();
        private readonly List<int> _dragPreviewBuffer = new List<int>();
        private readonly List<int> _cancelPreviewBuffer = new List<int>();
        private readonly List<int> _areaBuffer = new List<int>();

        private TerrainMap _map;
        private TerrainChunkRenderer _chunkRenderer;
        private UnitDefinitionCatalog _catalog;
        private UnitFactory _factory;
        private BuildingDefinitionCatalog _buildingCatalog;
        private BuildingFactory _buildingFactory;
        private MiningRates _miningRates;
        private TerrainPathfinder _pathfinderShared;
        private TerrainDigPlanner _digPlanner;
        private UnitPathStore _movementPaths;
        private UnitPathStore _digPaths;
        private UnitPathStore _buildPaths;
        private UnitPathStore _combatPaths;
        private WorkerMovementSystem _movementSystem;
        private TerrainDigSystem _digSystem;
        private DigDesignationSystem _designationSystem;
        private WorkerBuildSystem _buildSystem;
        private CombatSystem _combatSystem;
        private WorkerHaulSystem _haulSystem;
        private RefineryConversionSystem _conversionSystem;
        private EnergySystem _energySystem;
        private ProductionSystem _productionSystem;
        private ConstructionSystem _constructionSystem;
        private LineRenderer _pathLine;
        private LineRenderer _digDragLine;
        private LineRenderer _selectionDragLine;
        private Material _pathMaterial;
        private Material _selectionMaterial;
        private GameObject _buildPreview;
        private Material _buildPreviewMaterial;
        private BuildingType _buildPreviewType = BuildingType.None;
        private TerrainDigOverlay _digOverlay;
        private TerrainDigOverlay _digPreviewOverlay;
        private TerrainDigOverlay _cancelPreviewOverlay;
        private TerrainDigOverlay _cellSelectionOverlay;
        private FogOfWar _fog;
        private VisionSystem _visionSystem;
        private TechCatalog _techCatalog;
        private ResearchSystem _researchSystem;
        private OccupancySystem _occupancySystem;
        private DwarfSkirmishAi _aiSystem;
        private int _steamWalkerTechIndex = -1;
        private int _steamLanceTechIndex = -1;
        private int _steamTankTechIndex = -1;
        private int _shieldbearerTechIndex = -1;
        private int _steamBorerTechIndex = -1;
        private int _barricadesTechIndex = -1;
        private int _listeningPostTechIndex = -1;
        private int _collapseChargesTechIndex = -1;
        private int _pumpStationTechIndex = -1;
        private int _signalFlaresTechIndex = -1;
        private int _supplyDepotTechIndex = -1;
        private int _steamRepeaterTechIndex = -1;
        private int _rivetCannonTechIndex = -1;
        private int _tunnelScoutTechIndex = -1;
        private TerrainDigOverlay _rallyOverlay;
        private RallyPointMarkers _rallyMarkers;
        private PipeView _pipeView;
        private TerrainDigOverlay _pipePreviewOverlay;
        private readonly List<int> _pipePreviewBuffer = new List<int>(1);
        private readonly List<int> _cellSelectionBuffer = new List<int>(1);
        private readonly List<int> _rallyCells = new List<int>(4);
        private readonly List<int> _lastRallyCells = new List<int>(4);
        private int _selectedCellX = -1;
        private int _selectedCellY = -1;
        private CombatEffects _combatEffects;
        private readonly List<float> _lastAttackCooldowns = new List<float>();
        private int _lastDesignationVersion = -1;
        private EntityView _primaryView;
        private int _activeOwnerPlayer;
        private bool _initialized;
        private SimulationDevConsole _devConsole;

        public World World
        {
            get { return _bootstrap != null ? _bootstrap.World : null; }
        }

        public TerrainGrid Grid
        {
            get { return _map != null ? _map.Grid : null; }
        }

        public FogOfWar Fog
        {
            get { return _fog; }
        }

        public TechCatalog TechCatalog
        {
            get { return _techCatalog; }
        }

        public ResearchSystem Research
        {
            get { return _researchSystem; }
        }

        public TerrainMap Map
        {
            get { return _map; }
        }

        public SimCommandQueue Commands
        {
            get { return _bootstrap != null ? _bootstrap.Commands : null; }
        }

        public EntityView SelectedView
        {
            get { return _primaryView; }
        }

        public int SelectedCount
        {
            get { return _selectedViews.Count; }
        }

        public int ActiveOwnerPlayer
        {
            get { return _activeOwnerPlayer; }
        }

        public bool IsMatchStarted { get; private set; }

        public bool HasAi
        {
            get { return _aiSystem != null; }
        }

        public SimulationDevConsole DevConsole
        {
            get
            {
                if (_devConsole == null)
                {
                    _devConsole = new SimulationDevConsole(this);
                }

                return _devConsole;
            }
        }

        public void StartMatch()
        {
            if (_bootstrap == null)
            {
                return;
            }

            _bootstrap.SetPaused(false);
            IsMatchStarted = true;
            SimulationDebug.Log("1v1 match started: dwarves vs dwarf AI");
        }

        public void RestartMatch()
        {
            UnityEngine.SceneManagement.Scene scene =
                SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(scene.name);
            }
        }

        public float MapSize
        {
            get { return Mathf.Max(MapWorldWidth, MapWorldHeight) * 0.5f; }
        }

        private float MapWorldWidth
        {
            get { return TerrainHex.Sqrt3 * _cellSize * (_width + 0.5f); }
        }

        private float MapWorldHeight
        {
            get { return 1.5f * _cellSize * (_height - 1) + 2f * _cellSize; }
        }

        public void SetMaterial(Material material)
        {
            _terrainMaterial = material;
        }

        public void SetWorkerDefinition(UnitDefinitionAsset definition)
        {
            _workerDefinition = definition;
        }

        public void SetInfantryDefinition(UnitDefinitionAsset definition)
        {
            _infantryDefinition = definition;
        }

        public void SetBuildingDefinitions(
            BuildingDefinitionAsset mainBase,
            BuildingDefinitionAsset refinery,
            BuildingDefinitionAsset barracks,
            EconomySettingsAsset economySettings)
        {
            _mainBaseDefinition = mainBase;
            _refineryDefinition = refinery;
            _barracksDefinition = barracks;
            _economySettings = economySettings;
        }

        public void SetGeneratorDefinition(BuildingDefinitionAsset generator)
        {
            _generatorDefinition = generator;
        }

        public void SetBuildingModelPrefabs(
            GameObject generator,
            GameObject refinery,
            GameObject mainBase,
            GameObject barracks,
            GameObject scienceCenter)
        {
            _generatorModelPrefab = generator;
            _refineryModelPrefab = refinery;
            _mainBaseModelPrefab = mainBase;
            _barracksModelPrefab = barracks;
            _scienceCenterModelPrefab = scienceCenter;
        }

        public void SetAdditionalUnitDefinitions(
            UnitDefinitionAsset steamRepeater,
            UnitDefinitionAsset rivetCannon,
            UnitDefinitionAsset tunnelScout)
        {
            _steamRepeaterDefinition = steamRepeater;
            _rivetCannonDefinition = rivetCannon;
            _tunnelScoutDefinition = tunnelScout;
        }

        public void SetExpansionDefinitions(
            BuildingDefinitionAsset barricade,
            BuildingDefinitionAsset listeningPost,
            BuildingDefinitionAsset supplyDepot,
            BuildingDefinitionAsset pumpStation,
            UnitDefinitionAsset shieldbearer,
            UnitDefinitionAsset steamBorer)
        {
            _barricadeDefinition = barricade;
            _listeningPostDefinition = listeningPost;
            _supplyDepotDefinition = supplyDepot;
            _pumpStationDefinition = pumpStation;
            _shieldbearerDefinition = shieldbearer;
            _steamBorerDefinition = steamBorer;
        }

        public void SetAdvancedDefinitions(
            BuildingDefinitionAsset scienceCenter,
            BuildingDefinitionAsset hangar,
            UnitDefinitionAsset drillingMachine,
            TechTreeAsset techTree)
        {
            _scienceCenterDefinition = scienceCenter;
            _hangarDefinition = hangar;
            _drillingMachineDefinition = drillingMachine;
            _techTree = techTree;
        }

        public void SetSteamWalkerDefinition(UnitDefinitionAsset definition)
        {
            _steamWalkerDefinition = definition;
        }

        public void SetSteamLanceDefinition(UnitDefinitionAsset definition)
        {
            _steamLanceDefinition = definition;
        }

        public void SetSteamTankDefinition(UnitDefinitionAsset definition)
        {
            _steamTankDefinition = definition;
        }

        public void SetCamera(Camera camera)
        {
            _camera = camera;
        }

        public Vector3 GetFirstSpawnWorldPosition()
        {
            float centerX = _width * 0.5f;
            float centerY = _height * 0.5f;
            int cellX;
            int cellY;

            if (_playerCount <= 1)
            {
                cellX = _width / 2;
                cellY = _height / 2;
            }
            else
            {
                float ring = Mathf.Min(_width, _height) * 0.3f;
                cellX = Mathf.RoundToInt(centerX + ring);
                cellY = Mathf.RoundToInt(centerY);
            }

            float originX = -TerrainHex.Sqrt3 * _cellSize * (_width - 0.5f) * 0.5f;
            float originZ = -1.5f * _cellSize * (_height - 1) * 0.5f;
            TerrainHex.OffsetToWorld(
                cellX,
                cellY,
                _cellSize,
                originX,
                originZ,
                out float worldX,
                out float worldZ);
            return new Vector3(worldX, 0f, worldZ);
        }

        private void Start()
        {
            Initialize();
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            _chunkRenderer.RefreshDirtyChunks(2, _activeOwnerPlayer);
            _pipeView?.Refresh(Grid, World, _activeOwnerPlayer);
            DrainEvents();
            UpdateUnitViews();
            UpdateBuildingViews();
            if (_combatEffects != null)
            {
                _combatEffects.Tick(Time.deltaTime);
            }

            TrackActivities();
            UpdatePathLine();
            RefreshDigOverlayIfNeeded();
            RefreshRallyOverlay();
        }

        private void OnDestroy()
        {
            _digOverlay?.Dispose();
            _digPreviewOverlay?.Dispose();
            _cancelPreviewOverlay?.Dispose();
            _cellSelectionOverlay?.Dispose();
            _rallyOverlay?.Dispose();
            _rallyMarkers?.Dispose();
            _pipePreviewOverlay?.Dispose();
            _pipeView?.Dispose();
            _chunkRenderer?.Dispose();
            if (_combatEffects != null)
            {
                _combatEffects.Dispose();
                _combatEffects = null;
            }

            DestroySafe(_pathMaterial);
            DestroySafe(_selectionMaterial);
            DestroySafe(_buildPreviewMaterial);
            DestroySafe(_buildPreview);

            for (int i = 0; i < _teamMaterials.Count; i++)
            {
                DestroySafe(_teamMaterials[i]);
            }

            for (int i = 0; i < _buildingMaterials.Count; i++)
            {
                DestroySafe(_buildingMaterials[i]);
            }
        }

        public void SelectEntity(EntityView view)
        {
            if (view == null)
            {
                ClearSelection();
                return;
            }

            _selectionBuffer.Clear();
            _selectionBuffer.Add(view);
            ApplySelection(_selectionBuffer, view.OwnerPlayer);
        }

        public void ToggleEntityInSelection(EntityView view)
        {
            if (view == null)
            {
                return;
            }

            if (_selectedViews.Count == 0)
            {
                SelectEntity(view);
                return;
            }

            if (view.OwnerPlayer != _activeOwnerPlayer)
            {
                return;
            }

            if (_selectedViews.Remove(view))
            {
                view.SetSelected(false);
                if (_primaryView == view)
                {
                    _primaryView = _selectedViews.Count > 0
                        ? _selectedViews[0]
                        : null;
                }

                SimulationDebug.Log(
                    $"Removed entity; {_selectedViews.Count} selected P{_activeOwnerPlayer + 1}");
                UpdatePathLine();
                return;
            }

            ClearCellSelection();
            _selectedViews.Add(view);
            view.SetSelected(true);
            SimulationDebug.Log(
                $"Added entity; {_selectedViews.Count} selected P{_activeOwnerPlayer + 1}");
            UpdatePathLine();
        }

        public void ToggleEntitiesInRect(Vector2 screenStart, Vector2 screenEnd)
        {
            if (_camera == null)
            {
                return;
            }

            if (_selectedViews.Count == 0)
            {
                SelectEntitiesInRect(screenStart, screenEnd);
                return;
            }

            CollectSelectionCandidates(screenStart, screenEnd);
            ClearCellSelection();

            int changed = 0;
            for (int i = 0; i < _selectionCandidates.Count; i++)
            {
                EntityView view = _selectionCandidates[i];
                if (view.OwnerPlayer != _activeOwnerPlayer)
                {
                    continue;
                }

                if (_selectedViews.Remove(view))
                {
                    view.SetSelected(false);
                    if (_primaryView == view)
                    {
                        _primaryView = null;
                    }

                    changed++;
                }
                else
                {
                    _selectedViews.Add(view);
                    view.SetSelected(true);
                    changed++;
                }
            }

            if (_primaryView == null && _selectedViews.Count > 0)
            {
                _primaryView = _selectedViews[0];
            }

            SimulationDebug.Log(
                $"Toggled {changed} entity(ies); {_selectedViews.Count} selected");
            UpdatePathLine();
        }

        private static List<EntityId>[] CreateControlGroups()
        {
            var groups = new List<EntityId>[ControlGroupCount];
            for (int i = 0; i < groups.Length; i++)
            {
                groups[i] = new List<EntityId>();
            }

            return groups;
        }

        public bool AssignSelectedUnitsToControlGroup(int groupIndex)
        {
            if ((uint)groupIndex >= (uint)ControlGroupCount
                || World == null)
            {
                return false;
            }

            _controlGroupBuffer.Clear();
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || !World.TryGetUnit(view.UnitId, out UnitState unit)
                    || !unit.IsAlive
                    || unit.OwnerPlayer != _activeOwnerPlayer)
                {
                    continue;
                }

                if (!_controlGroupBuffer.Contains(view.UnitId))
                {
                    _controlGroupBuffer.Add(view.UnitId);
                }
            }

            if (_controlGroupBuffer.Count == 0)
            {
                SimulationDebug.Warn(
                    $"Control group {groupIndex + 1}: no own units selected");
                return false;
            }

            List<EntityId> group = _controlGroups[groupIndex];
            group.Clear();
            group.AddRange(_controlGroupBuffer);
            SimulationDebug.Log(
                $"Control group {groupIndex + 1} assigned: {group.Count} unit(s)");
            return true;
        }

        public bool SelectControlGroup(int groupIndex)
        {
            if ((uint)groupIndex >= (uint)ControlGroupCount
                || World == null)
            {
                return false;
            }

            List<EntityId> group = _controlGroups[groupIndex];
            for (int i = group.Count - 1; i >= 0; i--)
            {
                EntityId id = group[i];
                if (!World.TryGetUnit(id, out UnitState unit)
                    || !unit.IsAlive
                    || unit.OwnerPlayer != _activeOwnerPlayer
                    || !_unitViewById.ContainsKey(id))
                {
                    group.RemoveAt(i);
                }
            }

            if (group.Count == 0)
            {
                return false;
            }

            _selectionBuffer.Clear();
            for (int i = 0; i < group.Count; i++)
            {
                if (_unitViewById.TryGetValue(group[i], out UnitView view)
                    && view != null)
                {
                    _selectionBuffer.Add(view);
                }
            }

            if (_selectionBuffer.Count == 0)
            {
                return false;
            }

            ApplySelection(_selectionBuffer, _activeOwnerPlayer);
            SimulationDebug.Log(
                $"Control group {groupIndex + 1}: {_selectionBuffer.Count} unit(s) selected");
            return true;
        }

        public void SelectCell(Vector3 worldPoint)
        {
            if (!TryGetCell(worldPoint, out int cellX, out int cellY)
                || (_fog != null
                    && !_fog.IsExplored(_activeOwnerPlayer, cellX, cellY)))
            {
                ClearSelection();
                return;
            }

            if (TryGetBuildingAtCell(cellX, cellY, out BuildingState footprintBuilding)
                && _buildingViewById.TryGetValue(
                    footprintBuilding.Id,
                    out BuildingView footprintView))
            {
                SelectEntity(footprintView);
                return;
            }

            ClearSelection();
            _selectedCellX = cellX;
            _selectedCellY = cellY;
            _cellSelectionBuffer.Clear();
            _cellSelectionBuffer.Add(Grid.IndexOf(cellX, cellY));
            if (_cellSelectionOverlay != null)
            {
                _cellSelectionOverlay.Refresh(Grid, _cellSelectionBuffer);
            }

            SimulationDebug.Log(
                $"Selected terrain cell ({cellX}, {cellY}): {Grid.GetCell(cellX, cellY)}");
        }

        public bool HasSelectedCell
        {
            get { return _selectedCellX >= 0; }
        }

        public int SelectedCellX
        {
            get { return _selectedCellX; }
        }

        public int SelectedCellY
        {
            get { return _selectedCellY; }
        }

        public TerrainCellType SelectedCellType
        {
            get
            {
                return HasSelectedCell
                    ? Grid.GetCell(_selectedCellX, _selectedCellY)
                    : TerrainCellType.Empty;
            }
        }

        public int SelectedCellHealth
        {
            get
            {
                return HasSelectedCell
                    ? Grid.GetCellHealth(_selectedCellX, _selectedCellY)
                    : 0;
            }
        }

        public int SelectedCellMaxHealth
        {
            get
            {
                return HasSelectedCell
                    ? Grid.GetCellMaxHealth(_selectedCellX, _selectedCellY)
                    : 0;
            }
        }

        public ResourceType SelectedCellResource
        {
            get
            {
                return HasSelectedCell && _miningRates != null
                    ? _miningRates.GetResource(SelectedCellType)
                    : ResourceType.None;
            }
        }

        public int SelectedCellResourceAmount
        {
            get
            {
                return HasSelectedCell
                    && SelectedCellResource != ResourceType.None
                    ? Grid.GetCellHealth(_selectedCellX, _selectedCellY)
                    : 0;
            }
        }

        public bool SelectedCellIsDiggable
        {
            get
            {
                return HasSelectedCell
                    && Grid.IsDiggable(_selectedCellX, _selectedCellY);
            }
        }

        private void ClearCellSelection()
        {
            _selectedCellX = -1;
            _selectedCellY = -1;
            _cellSelectionBuffer.Clear();
            _cellSelectionOverlay?.Clear();
        }

        private void CollectSelectionCandidates(Vector2 screenStart, Vector2 screenEnd)
        {
            _selectionCandidates.Clear();
            if (_camera == null)
            {
                return;
            }

            float minX = Mathf.Min(screenStart.x, screenEnd.x);
            float maxX = Mathf.Max(screenStart.x, screenEnd.x);
            float minY = Mathf.Min(screenStart.y, screenEnd.y);
            float maxY = Mathf.Max(screenStart.y, screenEnd.y);
            var rect = Rect.MinMaxRect(minX, minY, maxX, maxY);

            for (int i = 0; i < _unitViews.Count; i++)
            {
                UnitView view = _unitViews[i];
                if (!view.IsVisible
                    || !World.TryGetUnit(view.UnitId, out UnitState unit))
                {
                    continue;
                }

                Vector3 screen = _camera.WorldToScreenPoint(
                    new Vector3(unit.WorldX, view.transform.position.y, unit.WorldZ));
                if (screen.z <= 0f
                    || screen.x < rect.xMin
                    || screen.x > rect.xMax
                    || screen.y < rect.yMin
                    || screen.y > rect.yMax)
                {
                    continue;
                }

                _selectionCandidates.Add(view);
            }

            for (int i = 0; i < _buildingViews.Count; i++)
            {
                BuildingView view = _buildingViews[i];
                if (!view.IsVisible
                    || !World.TryGetBuilding(view.BuildingId, out BuildingState building))
                {
                    continue;
                }

                Vector3 screen = _camera.WorldToScreenPoint(view.transform.position);
                if (screen.z <= 0f
                    || screen.x < rect.xMin
                    || screen.x > rect.xMax
                    || screen.y < rect.yMin
                    || screen.y > rect.yMax)
                {
                    continue;
                }

                _selectionCandidates.Add(view);
            }
        }

        public void SelectEntitiesInRect(Vector2 screenStart, Vector2 screenEnd)
        {
            CollectSelectionCandidates(screenStart, screenEnd);
            if (_camera == null)
            {
                return;
            }

            if (_selectionCandidates.Count == 0)
            {
                ClearSelection();
                SimulationDebug.Log("Selection box: no entities");
                return;
            }

            _selectionBuffer.Clear();
            for (int i = 0; i < _selectionCandidates.Count; i++)
            {
                EntityView view = _selectionCandidates[i];
                if (view.OwnerPlayer == _activeOwnerPlayer)
                {
                    _selectionBuffer.Add(view);
                }
            }

            if (_selectionBuffer.Count == 0)
            {
                ClearSelection();
                SimulationDebug.Log("Selection box: no own entities");
                return;
            }

            ApplySelection(_selectionBuffer, _activeOwnerPlayer);
        }

        public void ClearSelection()
        {
            if (_selectedViews.Count == 0 && !HasSelectedCell)
            {
                return;
            }

            ClearCellSelection();

            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (_selectedViews[i] != null)
                {
                    _selectedViews[i].SetSelected(false);
                }
            }

            _selectedViews.Clear();
            _primaryView = null;
            SimulationDebug.Log("Selection cleared");
            UpdatePathLine();
        }

        private void ApplySelection(
            IReadOnlyList<EntityView> entities,
            int ownerPlayer)
        {
            ClearCellSelection();

            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (_selectedViews[i] != null)
                {
                    _selectedViews[i].SetSelected(false);
                }
            }

            _selectedViews.Clear();
            _primaryView = null;

            for (int i = 0; i < entities.Count; i++)
            {
                EntityView view = entities[i];
                if (view == null)
                {
                    continue;
                }

                _selectedViews.Add(view);
                view.SetSelected(true);
                if (_primaryView == null)
                {
                    _primaryView = view;
                }
            }

            SimulationDebug.Log(
                $"Selected {_selectedViews.Count} entity(ies) P{ownerPlayer + 1}");
            UpdatePathLine();
        }

        public bool IssueMove(Vector3 worldPoint, bool queued = false)
        {
            if (_selectedViews.Count == 0)
            {
                SimulationDebug.Warn("MOVE ignored: no selected units");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY)
                || !Grid.IsWalkable(cellX, cellY))
            {
                SimulationDebug.Warn("MOVE ignored: target is outside or blocked");
                return false;
            }

            int moved = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || view.OwnerPlayer != _activeOwnerPlayer)
                {
                    continue;
                }

                int targetX = cellX;
                int targetY = cellY;

                if (moved > 0)
                {
                    Grid.GetNeighbor(
                        cellX,
                        cellY,
                        (moved - 1) % TerrainHex.NeighborCount,
                        out int neighborX,
                        out int neighborY);
                    if (Grid.IsWalkable(neighborX, neighborY))
                    {
                        targetX = neighborX;
                        targetY = neighborY;
                    }
                }

                Commands.Enqueue(SimCommand.Move(
                    view.UnitId,
                    view.OwnerPlayer,
                    targetX,
                    targetY,
                    queued));
                moved++;
            }

            if (moved == 0)
            {
                SimulationDebug.Warn("MOVE ignored: no selected units");
                return false;
            }

            SimulationDebug.Log(
                $"MOVE {moved} unit(s) -> cell ({cellX}, {cellY})");
            return true;
        }

        public bool IssueDig(Vector3 worldPoint, bool queued = false)
        {
            if (_selectedViews.Count == 0)
            {
                SimulationDebug.Warn("DIG ignored: no selected units");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY)
                || !Grid.IsDiggable(cellX, cellY))
            {
                SimulationDebug.Warn("DIG ignored: target is outside or not diggable");
                return false;
            }

            int digging = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || view.OwnerPlayer != _activeOwnerPlayer)
                {
                    continue;
                }

                Commands.Enqueue(SimCommand.Dig(
                    view.UnitId,
                    view.OwnerPlayer,
                    cellX,
                    cellY,
                    queued));
                digging++;
            }

            if (digging == 0)
            {
                SimulationDebug.Warn("DIG ignored: no selected units");
                return false;
            }

            SimulationDebug.Log(
                $"DIG {digging} unit(s) -> cell ({cellX}, {cellY})");
            return true;
        }

        public bool IssueStop()
        {
            if (_selectedViews.Count == 0)
            {
                return false;
            }

            int stopped = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || view.OwnerPlayer != _activeOwnerPlayer)
                {
                    continue;
                }

                Commands.Enqueue(SimCommand.Stop(view.UnitId, view.OwnerPlayer));
                stopped++;
            }

            SimulationDebug.Log($"STOP {stopped} unit(s)");
            return stopped > 0;
        }

        public bool TryGetCell(Vector3 worldPoint, out int cellX, out int cellY)
        {
            TerrainGrid grid = Grid;
            if (grid == null)
            {
                cellX = -1;
                cellY = -1;
                return false;
            }

            grid.WorldToCell(worldPoint.x, worldPoint.z, out cellX, out cellY);
            return grid.InBounds(cellX, cellY);
        }

        public UnitDefinition GetUnitDefinition(EntityId unitId)
        {
            if (_catalog == null
                || !World.TryGetUnit(unitId, out UnitState unit)
                || !unit.IsAlive)
            {
                return null;
            }

            return _catalog.Get(unit.DefinitionIndex);
        }

        public int GetEnergyProduction(int player)
        {
            return _energySystem != null
                ? _energySystem.GetProduction(player)
                : 0;
        }

        public int GetEnergyConsumption(int player)
        {
            return _energySystem != null
                ? _energySystem.GetConsumption(player)
                : 0;
        }

        public bool IsEnergyPowered(int player)
        {
            return _energySystem == null || _energySystem.IsPowered(player);
        }

        public bool TryQueueWorker()
        {
            int player = _activeOwnerPlayer;
            EntityId mainBase = FindBuilding(player, BuildingType.MainBase);
            if (!mainBase.IsValid)
            {
                SimulationDebug.Warn("PRODUCE ignored: no main base");
                return false;
            }

            bool queued = _productionSystem.TryQueueWorker(
                World,
                mainBase,
                player,
                _workerDefinition.Id);
            if (queued)
            {
                SimulationDebug.Log($"Worker production queued for P{player + 1}");
            }
            else
            {
                SimulationDebug.Warn(
                    $"PRODUCE rejected: cap, resources or queue limit for P{player + 1}");
            }

            return queued;
        }

        public bool TryQueueInfantry()
        {
            int player = _activeOwnerPlayer;
            EntityId barracks = EntityId.Invalid;
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.OwnerPlayer == player
                    && building.Type == BuildingType.Barracks
                    && building.IsAlive
                    && building.IsConstructed)
                {
                    barracks = building.Id;
                    break;
                }
            }

            if (!barracks.IsValid)
            {
                SimulationDebug.Warn("PRODUCE ignored: no constructed barracks");
                return false;
            }

            bool queued = _productionSystem.TryQueueUnit(
                World,
                barracks,
                player,
                _infantryDefinition.Id);
            if (queued)
            {
                SimulationDebug.Log($"Infantry production queued for P{player + 1}");
            }
            else
            {
                SimulationDebug.Warn(
                    $"PRODUCE rejected: cap, resources or queue limit for P{player + 1}");
            }

            return queued;
        }

        public bool TryQueueSteamLance()
        {
            return TryQueueFromBuilding(
                BuildingType.Barracks,
                _steamLanceDefinition.Id,
                _steamLanceTechIndex,
                "Steam lance");
        }

        public bool TryQueueSteamTank()
        {
            return TryQueueFromBuilding(
                BuildingType.Hangar,
                _steamTankDefinition.Id,
                _steamTankTechIndex,
                "Steam Ironclad");
        }

        public bool TryQueueShieldbearer()
        {
            return TryQueueFromBuilding(
                BuildingType.Barracks,
                _shieldbearerDefinition.Id,
                _shieldbearerTechIndex,
                "Shieldbearer");
        }

        public bool TryQueueSteamBorer()
        {
            return TryQueueFromBuilding(
                BuildingType.Hangar,
                _steamBorerDefinition.Id,
                _steamBorerTechIndex,
                "Steam Borer");
        }

        public bool TryQueueSteamRepeater()
        {
            return TryQueueFromBuilding(
                BuildingType.Barracks,
                _steamRepeaterDefinition.Id,
                _steamRepeaterTechIndex,
                "Steam Repeater");
        }

        public bool TryQueueRivetCannon()
        {
            return TryQueueFromBuilding(
                BuildingType.Hangar,
                _rivetCannonDefinition.Id,
                _rivetCannonTechIndex,
                "Rivet Cannon");
        }

        public bool TryQueueTunnelScout()
        {
            return TryQueueFromBuilding(
                BuildingType.Barracks,
                _tunnelScoutDefinition.Id,
                _tunnelScoutTechIndex,
                "Tunnel Scout");
        }

        public bool ToggleSelectedWorkerBehavior()
        {
            if (_selectedViews.Count == 0 || _catalog == null)
            {
                return false;
            }

            bool determined = false;
            WorkerBehaviorMode target = WorkerBehaviorMode.Autonomous;
            int changed = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || !World.TryGetUnit(view.UnitId, out UnitState unit)
                    || !unit.IsAlive
                    || unit.OwnerPlayer != _activeOwnerPlayer)
                {
                    continue;
                }

                UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
                if (definition.Type != UnitType.Worker)
                {
                    continue;
                }

                if (!determined)
                {
                    target = unit.BehaviorMode == WorkerBehaviorMode.Autonomous
                        ? WorkerBehaviorMode.Manual
                        : WorkerBehaviorMode.Autonomous;
                    determined = true;
                }

                ref UnitState unitRef = ref World.GetUnitRef(view.UnitId);
                unitRef.BehaviorMode = target;
                changed++;
            }

            if (changed == 0)
            {
                SimulationDebug.Warn("Worker mode: no workers selected");
                return false;
            }

            SimulationDebug.Log(
                $"Worker mode -> {target} ({changed} worker(s))");
            return true;
        }

        public bool TryDemolishSelectedBuildings()
        {
            if (_constructionSystem == null || World == null)
            {
                return false;
            }

            _demolishBuffer.Clear();
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is BuildingView view)
                    || view.OwnerPlayer != _activeOwnerPlayer
                    || !World.TryGetBuilding(view.BuildingId, out BuildingState building)
                    || !building.IsAlive
                    || building.Type == BuildingType.MainBase)
                {
                    continue;
                }

                if (!_demolishBuffer.Contains(view.BuildingId))
                {
                    _demolishBuffer.Add(view.BuildingId);
                }
            }

            if (_demolishBuffer.Count == 0)
            {
                SimulationDebug.Warn("DEMOLISH ignored: no own non-base buildings selected");
                return false;
            }

            int demolished = 0;
            int refundGold = 0;
            int refundMetal = 0;
            for (int i = 0; i < _demolishBuffer.Count; i++)
            {
                if (_constructionSystem.TryDemolishBuilding(
                        World,
                        _demolishBuffer[i],
                        _activeOwnerPlayer,
                        out int gold,
                        out int metal))
                {
                    demolished++;
                    refundGold += gold;
                    refundMetal += metal;
                }
            }

            if (demolished == 0)
            {
                SimulationDebug.Warn("DEMOLISH rejected");
                return false;
            }

            SimulationDebug.Log(
                $"DEMOLISH {demolished} building(s): +{refundGold}g +{refundMetal}m");
            return true;
        }

        public bool IsTechResearchedByPlayer(int player, string techId)
        {
            if (_researchSystem == null || _techCatalog == null)
            {
                return false;
            }

            int index = _techCatalog.IndexOf(techId);
            return index >= 0 && _researchSystem.IsResearched(player, index);
        }

        private bool TryQueueFromBuilding(
            BuildingType buildingType,
            string unitId,
            int techIndex,
            string label)
        {
            int player = _activeOwnerPlayer;
            if (techIndex < 0
                || _researchSystem == null
                || !_researchSystem.IsResearched(player, techIndex))
            {
                SimulationDebug.Warn(
                    $"PRODUCE ignored: {label} technology is not researched");
                return false;
            }

            EntityId buildingId = EntityId.Invalid;
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.OwnerPlayer == player
                    && building.Type == buildingType
                    && building.IsAlive
                    && building.IsConstructed)
                {
                    buildingId = building.Id;
                    break;
                }
            }

            if (!buildingId.IsValid)
            {
                SimulationDebug.Warn(
                    $"PRODUCE ignored: no constructed {buildingType}");
                return false;
            }

            bool queued = _productionSystem.TryQueueUnit(
                World,
                buildingId,
                player,
                unitId);
            if (queued)
            {
                SimulationDebug.Log(
                    $"{label} production queued for P{player + 1}");
            }
            else
            {
                SimulationDebug.Warn(
                    $"PRODUCE rejected: cap, resources or queue limit for P{player + 1}");
            }

            return queued;
        }

        public bool TryStartResearch(int techIndex)
        {
            int player = _activeOwnerPlayer;
            bool started = _researchSystem != null
                && _researchSystem.TryStartResearch(World, player, techIndex);
            if (started)
            {
                SimulationDebug.Log(
                    $"Research started: {_techCatalog.Get(techIndex).DisplayName} P{player + 1}");
            }
            else
            {
                SimulationDebug.Warn(
                    $"RESEARCH rejected: index {techIndex} for P{player + 1}");
            }

            return started;
        }

        private void ApplyStartingResources()
        {
            for (int i = 0; i < _map.Spawns.Count; i++)
            {
                int player = _map.Spawns[i].PlayerIndex;
                if (_economySettings.StartingGold > 0)
                {
                    World.AddResource(
                        player,
                        ResourceType.Gold,
                        _economySettings.StartingGold);
                }

                if (_economySettings.StartingMetal > 0)
                {
                    World.AddResource(
                        player,
                        ResourceType.Metal,
                        _economySettings.StartingMetal);
                }
            }
        }

        public bool TryQueueSteamWalker()
        {
            int player = _activeOwnerPlayer;
            if (_steamWalkerTechIndex < 0
                || _researchSystem == null
                || !_researchSystem.IsResearched(player, _steamWalkerTechIndex))
            {
                SimulationDebug.Warn(
                    "PRODUCE ignored: Steam Walker technology is not researched");
                return false;
            }

            EntityId hangar = EntityId.Invalid;
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.OwnerPlayer == player
                    && building.Type == BuildingType.Hangar
                    && building.IsAlive
                    && building.IsConstructed)
                {
                    hangar = building.Id;
                    break;
                }
            }

            if (!hangar.IsValid)
            {
                SimulationDebug.Warn("PRODUCE ignored: no constructed hangar");
                return false;
            }

            bool queued = _productionSystem.TryQueueUnit(
                World,
                hangar,
                player,
                _steamWalkerDefinition.Id);
            if (queued)
            {
                SimulationDebug.Log(
                    $"Steam Walker production queued for P{player + 1}");
            }
            else
            {
                SimulationDebug.Warn(
                    $"PRODUCE rejected: cap, resources or queue limit for P{player + 1}");
            }

            return queued;
        }

        public bool TryQueueDrillingMachine()
        {
            int player = _activeOwnerPlayer;
            EntityId hangar = EntityId.Invalid;
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.OwnerPlayer == player
                    && building.Type == BuildingType.Hangar
                    && building.IsAlive
                    && building.IsConstructed)
                {
                    hangar = building.Id;
                    break;
                }
            }

            if (!hangar.IsValid)
            {
                SimulationDebug.Warn("PRODUCE ignored: no constructed hangar");
                return false;
            }

            bool queued = _productionSystem.TryQueueUnit(
                World,
                hangar,
                player,
                _drillingMachineDefinition.Id);
            if (queued)
            {
                SimulationDebug.Log(
                    $"Drilling machine production queued for P{player + 1}");
            }
            else
            {
                SimulationDebug.Warn(
                    $"PRODUCE rejected: cap, resources or queue limit for P{player + 1}");
            }

            return queued;
        }

        public int BuildableCount
        {
            get { return 9; }
        }

        public BuildingType GetBuildableType(int index)
        {
            switch (index)
            {
                case 0:
                    return BuildingType.Barracks;
                case 1:
                    return BuildingType.Generator;
                case 2:
                    return BuildingType.ScienceCenter;
                case 3:
                    return BuildingType.Hangar;
                case 4:
                    return BuildingType.Refinery;
                case 5:
                    return BuildingType.Barricade;
                case 6:
                    return BuildingType.ListeningPost;
                case 7:
                    return BuildingType.SupplyDepot;
                case 8:
                    return BuildingType.PumpStation;
                default:
                    return BuildingType.None;
            }
        }

        public string GetBuildableName(int index)
        {
            switch (index)
            {
                case 0:
                    return "Barracks";
                case 1:
                    return "Generator";
                case 2:
                    return "Science Center";
                case 3:
                    return "Hangar";
                case 4:
                    return "Refinery";
                case 5:
                    return "Barricade";
                case 6:
                    return "Listening Post";
                case 7:
                    return "Supply Depot";
                case 8:
                    return "Pump Station";
                default:
                    return "Unknown";
            }
        }

        public string GetBuildableShortName(int index)
        {
            switch (index)
            {
                case 2:
                    return "Science";
                case 6:
                    return "Listening";
                case 7:
                    return "Depot";
                case 8:
                    return "Pump";
                default:
                    return GetBuildableName(index);
            }
        }

        public bool IsBuildableUnlocked(int index)
        {
            if (index < 0 || index >= BuildableCount)
            {
                return false;
            }

            return IsBuildingUnlocked(
                GetBuildableType(index),
                _activeOwnerPlayer);
        }

        public string GetBuildableDescription(int index)
        {
            BuildingDefinitionAsset asset = GetBuildableDefinition(
                GetBuildableType(index));
            if (asset == null)
            {
                return GetBuildableName(index);
            }

            BuildingDefinition definition = asset.ToDefinition();
            string suffix = IsBuildableUnlocked(index)
                ? string.Empty
                : " (locked: research)";
            return $"{GetBuildableName(index)} — {definition.GoldCost}g / {definition.MetalCost}m{suffix}";
        }

        public void ShowBuildPreview(BuildingType type, Vector3 worldPoint)
        {
            BuildingDefinitionAsset definitionAsset = GetBuildableDefinition(type);
            if (definitionAsset == null
                || _constructionSystem == null
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                HideBuildPreview();
                return;
            }

            BuildingDefinition definition = definitionAsset.ToDefinition();
            if (!AreFootprintCellsExplored(
                    _activeOwnerPlayer,
                    definition,
                    cellX,
                    cellY))
            {
                HideBuildPreview();
                return;
            }

            EnsureBuildPreview(type);
            Vector3 center = GetFootprintCenterWorld(definition, cellX, cellY);
            _buildPreview.transform.position = new Vector3(
                center.x,
                GetBuildingHeight(type),
                center.z);

            bool valid = IsBuildingUnlocked(type, _activeOwnerPlayer)
                && _constructionSystem.CanPlaceBuilding(
                    World,
                    definition.Id,
                    _activeOwnerPlayer,
                    cellX,
                    cellY);
            SetBuildPreviewColor(_buildPreviewMaterial, valid);

            if (!_buildPreview.activeSelf)
            {
                _buildPreview.SetActive(true);
            }
        }

        public void HideBuildPreview()
        {
            if (_buildPreview != null)
            {
                _buildPreview.SetActive(false);
            }
        }

        public bool TryPlaceBuilding(BuildingType type, Vector3 worldPoint)
        {
            BuildingDefinitionAsset definition = GetBuildableDefinition(type);
            if (definition == null)
            {
                SimulationDebug.Warn($"BUILD ignored: {type} is not buildable");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                SimulationDebug.Warn("BUILD ignored: no cell under cursor");
                return false;
            }

            int player = _activeOwnerPlayer;
            if (!IsBuildingUnlocked(type, player))
            {
                SimulationDebug.Warn($"BUILD rejected: {type} requires research");
                return false;
            }

            BuildingDefinition placedDefinition = definition.ToDefinition();
            if (!AreFootprintCellsExplored(
                    player,
                    placedDefinition,
                    cellX,
                    cellY))
            {
                SimulationDebug.Warn(
                    $"BUILD ignored: footprint at ({cellX}, {cellY}) is not explored");
                return false;
            }

            if (!_constructionSystem.TryPlaceBuilding(
                    World,
                    definition.Id,
                    player,
                    cellX,
                    cellY,
                    out EntityId buildingId))
            {
                SimulationDebug.Warn(
                    $"BUILD rejected: {type} at ({cellX}, {cellY}); cell blocked, occupied or not enough resources");
                return false;
            }

            AddBuildingView(buildingId, type, player, cellX, cellY);
            AssignBuilders(buildingId, player, cellX, cellY);
            HideBuildPreview();
            SimulationDebug.Log(
                $"{type} {buildingId.Index} construction started at ({cellX}, {cellY})");
            return true;
        }

        public bool TryIssueAttackOnBuilding(Vector3 worldPoint, bool queued = false)
        {
            if (_selectedViews.Count == 0
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                return false;
            }

            if (TryGetBuildingAtCell(cellX, cellY, out BuildingState targetBuilding))
            {
                return IssueAttack(targetBuilding.Id, queued);
            }

            return false;
        }

        public bool IssueAttack(EntityId targetId, bool queued = false)
        {
            if (_selectedViews.Count == 0)
            {
                SimulationDebug.Warn("ATTACK ignored: no selected units");
                return false;
            }

            int targetOwner;
            int targetX;
            int targetY;
            if (World.TryGetUnit(targetId, out UnitState targetUnit)
                && targetUnit.IsAlive)
            {
                targetOwner = targetUnit.OwnerPlayer;
                targetX = targetUnit.CellX;
                targetY = targetUnit.CellY;
            }
            else if (World.TryGetBuilding(targetId, out BuildingState targetBuilding)
                && targetBuilding.IsAlive)
            {
                targetOwner = targetBuilding.OwnerPlayer;
                targetX = targetBuilding.CellX;
                targetY = targetBuilding.CellY;
            }
            else
            {
                SimulationDebug.Warn("ATTACK ignored: target is not alive");
                return false;
            }

            int attackers = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || view.OwnerPlayer != _activeOwnerPlayer
                    || !World.TryGetUnit(view.UnitId, out UnitState unit)
                    || !unit.IsAlive
                    || unit.OwnerPlayer != _activeOwnerPlayer
                    || unit.OwnerPlayer == targetOwner)
                {
                    continue;
                }

                UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
                if (definition.AttackDamage <= 0)
                {
                    continue;
                }

                Commands.Enqueue(SimCommand.Attack(
                    view.UnitId,
                    unit.OwnerPlayer,
                    targetId,
                    targetX,
                    targetY,
                    queued));
                attackers++;
            }

            if (attackers == 0)
            {
                SimulationDebug.Warn("ATTACK ignored: no combat units selected");
                return false;
            }

            SimulationDebug.Log(
                $"ATTACK {attackers} unit(s) -> entity {targetId.Index} at ({targetX}, {targetY})");
            return true;
        }

        public bool TryAssignBuildingAtPoint(Vector3 worldPoint)
        {
            if (_selectedViews.Count == 0
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                return false;
            }

            if (TryGetBuildingAtCell(cellX, cellY, out BuildingState building)
                && building.OwnerPlayer == _activeOwnerPlayer)
            {
                return TryAssignBuildingToSelectedWorkers(building.Id);
            }

            return false;
        }

        public bool TryAssignBuildingToSelectedWorkers(EntityId buildingId)
        {
            if (!World.TryGetBuilding(buildingId, out BuildingState building)
                || !building.IsAlive
                || building.OwnerPlayer != _activeOwnerPlayer
                || building.IsConstructed)
            {
                return false;
            }

            int assigned = AssignSelectedWorkersToBuild(building);
            SimulationDebug.Log(
                $"BUILD task {building.Id.Index}: {assigned} selected worker(s) assigned");
            return true;
        }

        public bool TryAssignSelectedToTask(Vector3 worldPoint)
        {
            if (_selectedViews.Count == 0
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                return false;
            }

            if (TryGetFoundationAtCell(cellX, cellY, out BuildingState building))
            {
                int assigned = AssignSelectedWorkersToBuild(building);
                SimulationDebug.Log(
                    $"BUILD task {building.Id.Index}: {assigned} selected worker(s) assigned");
                return true;
            }

            if (_designationSystem.IsDesignated(cellX, cellY))
            {
                int assigned = AssignSelectedWorkersToDig(cellX, cellY);
                SimulationDebug.Log(
                    $"DIG task ({cellX}, {cellY}): {assigned} selected worker(s) assigned");
                return true;
            }

            return false;
        }

        private bool TryGetFoundationAtCell(
            int cellX,
            int cellY,
            out BuildingState building)
        {
            if (TryGetBuildingAtCell(cellX, cellY, out BuildingState candidate)
                && !candidate.IsConstructed)
            {
                building = candidate;
                return true;
            }

            building = default;
            return false;
        }

        private int AssignSelectedWorkersToBuild(BuildingState building)
        {
            int assigned = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || view.OwnerPlayer != _activeOwnerPlayer
                    || view.OwnerPlayer != building.OwnerPlayer
                    || !World.TryGetUnit(view.UnitId, out UnitState unit)
                    || !unit.IsAlive
                    || unit.OwnerPlayer != _activeOwnerPlayer
                    || !CanBuildUnit(unit))
                {
                    continue;
                }

                ref UnitState unitRef = ref World.GetUnitRef(view.UnitId);
                UnitOrder previous = unit.Order;
                if (previous.Type == UnitOrderType.Build
                    && previous.Building == building.Id)
                {
                    assigned++;
                    continue;
                }

                unitRef.Order = new UnitOrder(
                    UnitOrderType.Build,
                    building.CellX,
                    building.CellY,
                    building.Id);
                unitRef.PreviousOrder = previous.HasOrder
                    ? previous
                    : UnitOrder.None;
                unitRef.AssignedDigOrder = UnitOrder.None;
                unitRef.IsHauling = false;
                unitRef.TargetCellX = building.CellX;
                unitRef.TargetCellY = building.CellY;
                assigned++;
            }

            return assigned;
        }

        private int AssignSelectedWorkersToDig(int cellX, int cellY)
        {
            int assigned = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is UnitView view)
                    || view.OwnerPlayer != _activeOwnerPlayer
                    || !World.TryGetUnit(view.UnitId, out UnitState unit)
                    || !unit.IsAlive
                    || unit.OwnerPlayer != _activeOwnerPlayer
                    || !CanDigUnit(unit))
                {
                    continue;
                }

                if (unit.Order.Type == UnitOrderType.Dig
                    && unit.Order.CellX == cellX
                    && unit.Order.CellY == cellY)
                {
                    assigned++;
                    continue;
                }

                UnitOrder previous = unit.Order;
                if (_designationSystem.TryAssignUnit(
                        World,
                        view.UnitId,
                        cellX,
                        cellY))
                {
                    World.GetUnitRef(view.UnitId).PreviousOrder = previous.HasOrder
                        ? previous
                        : UnitOrder.None;
                    assigned++;
                }
            }

            return assigned;
        }

        private bool IsBuildingUnlocked(BuildingType type, int player)
        {
            int techIndex;
            switch (type)
            {
                case BuildingType.Barricade:
                    techIndex = _barricadesTechIndex;
                    break;
                case BuildingType.ListeningPost:
                    techIndex = _listeningPostTechIndex;
                    break;
                case BuildingType.SupplyDepot:
                    techIndex = _supplyDepotTechIndex;
                    break;
                case BuildingType.PumpStation:
                    techIndex = _pumpStationTechIndex;
                    break;
                default:
                    return true;
            }

            return _researchSystem != null
                && techIndex >= 0
                && _researchSystem.IsResearched(player, techIndex);
        }

        public const int CollapseCostGold = 15;
        public const int SignalFlareCostGold = 10;
        public const float SignalFlareDurationSeconds = 15f;
        public const float SignalFlareCooldownSeconds = 25f;

        public bool CanUseCollapse
        {
            get
            {
                return _researchSystem != null
                    && _collapseChargesTechIndex >= 0
                    && _researchSystem.IsResearched(
                        _activeOwnerPlayer,
                        _collapseChargesTechIndex);
            }
        }

        public bool CanUseSignalFlare
        {
            get
            {
                return _researchSystem != null
                    && _signalFlaresTechIndex >= 0
                    && _researchSystem.IsResearched(
                        _activeOwnerPlayer,
                        _signalFlaresTechIndex)
                    && World.Modifiers.GetSignalFlareRadius(_activeOwnerPlayer) > 0;
            }
        }

        public float SignalFlareCooldownRemaining
        {
            get
            {
                return _visionSystem != null
                    ? _visionSystem.GetFlareCooldownRemaining(_activeOwnerPlayer)
                    : 0f;
            }
        }

        public bool TryCollapseAt(Vector3 worldPoint)
        {
            int player = _activeOwnerPlayer;
            if (!CanUseCollapse)
            {
                SimulationDebug.Warn("COLLAPSE ignored: Collapse Charges not researched");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY)
                || !Grid.InBounds(cellX, cellY))
            {
                SimulationDebug.Warn("COLLAPSE ignored: no cell under cursor");
                return false;
            }

            if (Grid.GetCell(cellX, cellY) != TerrainCellType.Empty
                || !IsExploredCell(player, cellX, cellY))
            {
                SimulationDebug.Warn("COLLAPSE ignored: cell must be explored empty tunnel");
                return false;
            }

            if (HasBuildingAtCell(cellX, cellY)
                || HasUnitAtCell(cellX, cellY)
                || (World.Pipes != null && World.Pipes.HasAnyPipe(cellX, cellY)))
            {
                SimulationDebug.Warn("COLLAPSE ignored: cell is occupied");
                return false;
            }

            bool workerNear = false;
            for (int i = 0; i < World.UnitCount; i++)
            {
                UnitState unit = World.GetUnitAt(i);
                if (!unit.IsAlive
                    || unit.OwnerPlayer != player
                    || _catalog.Get(unit.DefinitionIndex).Type != UnitType.Worker)
                {
                    continue;
                }

                if (TerrainHex.Distance(unit.CellX, unit.CellY, cellX, cellY) <= 8)
                {
                    workerNear = true;
                    break;
                }
            }

            if (!workerNear)
            {
                SimulationDebug.Warn("COLLAPSE ignored: no worker within 8 cells");
                return false;
            }

            if (World.GetResource(player, ResourceType.Gold) < CollapseCostGold)
            {
                SimulationDebug.Warn("COLLAPSE ignored: not enough gold");
                return false;
            }

            if (!Grid.TryCollapseToEarth(cellX, cellY))
            {
                return false;
            }

            World.TrySpendResource(player, ResourceType.Gold, CollapseCostGold);
            SimulationDebug.Log($"COLLAPSE at ({cellX}, {cellY}) for P{player + 1}");
            return true;
        }

        public bool TryLaunchSignalFlare(Vector3 worldPoint)
        {
            int player = _activeOwnerPlayer;
            if (!CanUseSignalFlare)
            {
                SimulationDebug.Warn("FLARE ignored: Signal Flares not researched");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                SimulationDebug.Warn("FLARE ignored: no cell under cursor");
                return false;
            }

            if (SignalFlareCooldownRemaining > 0f)
            {
                SimulationDebug.Warn(
                    $"FLARE ignored: cooldown {SignalFlareCooldownRemaining:0.0}s");
                return false;
            }

            if (World.GetResource(player, ResourceType.Gold) < SignalFlareCostGold)
            {
                SimulationDebug.Warn("FLARE ignored: not enough gold");
                return false;
            }

            int radius = World.Modifiers.GetSignalFlareRadius(player);
            if (_visionSystem == null
                || !_visionSystem.TryLaunchFlare(
                    World,
                    player,
                    cellX,
                    cellY,
                    radius,
                    SignalFlareDurationSeconds,
                    SignalFlareCooldownSeconds))
            {
                SimulationDebug.Warn("FLARE ignored: target out of support range");
                return false;
            }

            World.TrySpendResource(player, ResourceType.Gold, SignalFlareCostGold);
            SimulationDebug.Log($"FLARE launched at ({cellX}, {cellY}) for P{player + 1}");
            return true;
        }

        private bool HasBuildingAtCell(int cellX, int cellY)
        {
            return TryGetBuildingAtCell(cellX, cellY, out _);
        }

        private bool TryGetBuildingAtCell(
            int cellX,
            int cellY,
            out BuildingState target)
        {
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (!building.IsAlive
                    || _buildingCatalog == null
                    || (uint)building.DefinitionIndex
                        >= (uint)_buildingCatalog.Count)
                {
                    continue;
                }

                BuildingDefinition definition = _buildingCatalog.Get(
                    building.DefinitionIndex);
                if (BuildingFootprint.ContainsCell(
                        definition,
                        building.CellX,
                        building.CellY,
                        cellX,
                        cellY))
                {
                    target = building;
                    return true;
                }
            }

            target = default;
            return false;
        }

        private bool AreFootprintCellsExplored(
            int player,
            BuildingDefinition definition,
            int cellX,
            int cellY)
        {
            int footprintCount = BuildingFootprint.GetCellCount(definition);
            for (int i = 0; i < footprintCount; i++)
            {
                BuildingFootprint.GetCell(
                    definition,
                    cellX,
                    cellY,
                    i,
                    out int footprintX,
                    out int footprintY);
                if (!IsExploredCell(player, footprintX, footprintY))
                {
                    return false;
                }
            }

            return true;
        }

        private Vector3 GetFootprintCenterWorld(
            BuildingDefinition definition,
            int cellX,
            int cellY)
        {
            int footprintCount = BuildingFootprint.GetCellCount(definition);
            float sumX = 0f;
            float sumZ = 0f;
            for (int i = 0; i < footprintCount; i++)
            {
                BuildingFootprint.GetCell(
                    definition,
                    cellX,
                    cellY,
                    i,
                    out int footprintX,
                    out int footprintY);
                sumX += _map.Grid.CellToWorldX(footprintX, footprintY);
                sumZ += _map.Grid.CellToWorldZ(footprintX, footprintY);
            }

            return new Vector3(
                sumX / footprintCount,
                0f,
                sumZ / footprintCount);
        }

        private float GetFootprintDiameter(
            BuildingDefinition definition,
            int cellX,
            int cellY)
        {
            int footprintCount = BuildingFootprint.GetCellCount(definition);
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;
            for (int i = 0; i < footprintCount; i++)
            {
                BuildingFootprint.GetCell(
                    definition,
                    cellX,
                    cellY,
                    i,
                    out int footprintX,
                    out int footprintY);
                float x = _map.Grid.CellToWorldX(footprintX, footprintY);
                float z = _map.Grid.CellToWorldZ(footprintX, footprintY);
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minZ = Mathf.Min(minZ, z);
                maxZ = Mathf.Max(maxZ, z);
            }

            return Mathf.Max(maxX - minX, maxZ - minZ)
                + _map.Grid.CellSize * 1.35f;
        }

        private bool HasUnitAtCell(int cellX, int cellY)
        {
            for (int i = 0; i < World.UnitCount; i++)
            {
                UnitState unit = World.GetUnitAt(i);
                if (unit.IsAlive && unit.CellX == cellX && unit.CellY == cellY)
                {
                    return true;
                }
            }

            return false;
        }

        private BuildingDefinitionAsset GetBuildableDefinition(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Barracks:
                    return _barracksDefinition;
                case BuildingType.Generator:
                    return _generatorDefinition;
                case BuildingType.ScienceCenter:
                    return _scienceCenterDefinition;
                case BuildingType.Hangar:
                    return _hangarDefinition;
                case BuildingType.Refinery:
                    return _refineryDefinition;
                case BuildingType.Barricade:
                    return _barricadeDefinition;
                case BuildingType.ListeningPost:
                    return _listeningPostDefinition;
                case BuildingType.SupplyDepot:
                    return _supplyDepotDefinition;
                case BuildingType.PumpStation:
                    return _pumpStationDefinition;
                default:
                    return null;
            }
        }

        private void EnsureBuildPreview(BuildingType type)
        {
            if (_buildPreview != null && _buildPreviewType == type)
            {
                return;
            }

            if (_buildPreview != null)
            {
                DestroySafe(_buildPreview);
            }

            if (_buildPreviewMaterial == null)
            {
                _buildPreviewMaterial = CreateBuildPreviewMaterial();
            }

            GameObject modelPrefab = GetBuildingModelPrefab(type);
            GameObject preview;
            if (modelPrefab != null)
            {
                preview = Instantiate(modelPrefab, transform);
                preview.name = $"Build Preview {type}";
                preview.transform.localPosition = Vector3.zero;
                preview.transform.localRotation = Quaternion.identity;
                preview.transform.localScale = Vector3.one;

                Collider[] colliders = preview.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    Destroy(colliders[i]);
                }

                MeshRenderer[] renderers =
                    preview.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].sharedMaterial = _buildPreviewMaterial;
                    renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                    renderers[i].receiveShadows = false;
                }
            }
            else
            {
                PrimitiveType primitive = type == BuildingType.Refinery
                    ? PrimitiveType.Cylinder
                    : PrimitiveType.Cube;
                preview = GameObject.CreatePrimitive(primitive);
                preview.name = $"Build Preview {type}";
                preview.transform.SetParent(transform, false);
                preview.transform.localScale = BuildingView.GetScale(type);

                Collider collider = preview.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }

                MeshRenderer renderer = preview.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = _buildPreviewMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }

            preview.SetActive(false);
            _buildPreview = preview;
            _buildPreviewType = type;
        }

        private static void SetBuildPreviewColor(Material material, bool valid)
        {
            if (material == null)
            {
                return;
            }

            Color color = valid
                ? new Color(0.35f, 1f, 0.5f, 0.42f)
                : new Color(1f, 0.28f, 0.22f, 0.42f);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        private static Material CreateBuildPreviewMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };

            material.SetOverrideTag("RenderType", "Transparent");
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            if (material.HasProperty("_Blend"))
            {
                material.SetFloat("_Blend", 0f);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 0f);
            }

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            SetBuildPreviewColor(material, true);
            return material;
        }

        private bool CanDigUnit(in UnitState unit)
        {
            return _catalog != null
                && _catalog.Get(unit.DefinitionIndex).CanDig;
        }

        private bool CanBuildUnit(in UnitState unit)
        {
            return _catalog != null
                && _catalog.Get(unit.DefinitionIndex).BuildPower > 0f;
        }

        private void AssignBuilders(
            EntityId buildingId,
            int player,
            int cellX,
            int cellY)
        {
            _builders.Clear();

            for (int i = 0; i < _selectedViews.Count && _builders.Count < 4; i++)
            {
                if (_selectedViews[i] is UnitView view
                    && view.OwnerPlayer == player
                    && World.TryGetUnit(view.UnitId, out UnitState unit)
                    && unit.IsAlive
                    && CanBuildUnit(unit))
                {
                    _builders.Add(view.UnitId);
                }
            }

            if (_builders.Count == 0)
            {
                for (int i = 0; i < World.UnitCount && _builders.Count < 2; i++)
                {
                    UnitState unit = World.GetUnitAt(i);
                    if (unit.OwnerPlayer != player
                        || !unit.IsAlive
                        || !CanBuildUnit(unit)
                        || unit.Order.HasOrder
                        || unit.CargoAmount > 0)
                    {
                        continue;
                    }

                    _builders.Add(unit.Id);
                }
            }

            for (int i = 0; i < _builders.Count; i++)
            {
                EntityId unitId = _builders[i];
                if (!World.TryGetUnit(unitId, out UnitState unit)
                    || !unit.IsAlive)
                {
                    continue;
                }

                ref UnitState unitRef = ref World.GetUnitRef(unitId);
                unitRef.Order = new UnitOrder(
                    UnitOrderType.Build,
                    cellX,
                    cellY,
                    buildingId);
                unitRef.AssignedDigOrder = UnitOrder.None;
                unitRef.IsHauling = false;
                unitRef.TargetCellX = cellX;
                unitRef.TargetCellY = cellY;

                SimulationDebug.Log(
                    $"Unit {unitId.Index}: assigned to build building {buildingId.Index}");
            }

            if (_builders.Count == 0)
            {
                SimulationDebug.Warn("No free workers available to build barracks");
            }
        }

        private EntityId FindBuilding(int player, BuildingType type)
        {
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.OwnerPlayer == player && building.Type == type)
                {
                    return building.Id;
                }
            }

            return EntityId.Invalid;
        }

        private bool IsExploredCell(int player, int cellX, int cellY)
        {
            return _fog == null || _fog.IsExplored(player, cellX, cellY);
        }

        private int GetDesignationOwner()
        {
            return _primaryView != null
                ? _primaryView.OwnerPlayer
                : _activeOwnerPlayer;
        }

        public int DesignateDigArea(Vector2 screenStart, Vector2 screenEnd)
        {
            HideDigDrag();
            BuildScreenSelection(screenStart, screenEnd, _areaBuffer, out _);
            int ownerPlayer = _primaryView != null
                ? _primaryView.OwnerPlayer
                : _activeOwnerPlayer;
            int added = _designationSystem.DesignateCells(ownerPlayer, _areaBuffer);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();
            RefreshRallyOverlay();

            SimulationDebug.Log(
                $"Dig designation P{ownerPlayer + 1}: +{added} cells in box, {_designationSystem.DesignationCount} total");
            return added;
        }

        public int DesignateDigCell(Vector3 worldPoint)
        {
            TerrainGrid grid = Grid;
            if (grid == null
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                SimulationDebug.Warn("DIG click ignored: no cell under cursor");
                return 0;
            }

            int ownerPlayer = _primaryView != null
                ? _primaryView.OwnerPlayer
                : _activeOwnerPlayer;

            if (!CanDesignateDigCell(cellX, cellY))
            {
                SimulationDebug.Warn(
                    $"DIG click ignored: cell ({cellX}, {cellY}) cannot be designated");
                return 0;
            }

            _areaBuffer.Clear();
            _areaBuffer.Add(grid.IndexOf(cellX, cellY));
            int added = _designationSystem.DesignateCells(ownerPlayer, _areaBuffer);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();
            RefreshRallyOverlay();

            SimulationDebug.Log(
                $"Dig designation P{ownerPlayer + 1}: +{added} cell ({cellX}, {cellY}), {_designationSystem.DesignationCount} total");
            return added;
        }

        public int CancelDigCell(Vector3 worldPoint)
        {
            TerrainGrid grid = Grid;
            if (grid == null
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                SimulationDebug.Warn("DIG cancel ignored: no cell under cursor");
                return 0;
            }

            int cell = grid.IndexOf(cellX, cellY);
            if (!_designationSystem.IsDesignated(cellX, cellY))
            {
                return 0;
            }

            _areaBuffer.Clear();
            _areaBuffer.Add(cell);
            int removed = _designationSystem.CancelCells(World, _areaBuffer);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();
            RefreshRallyOverlay();

            SimulationDebug.Log(
                $"Dig cancellation: -{removed} cell ({cellX}, {cellY}), {_designationSystem.DesignationCount} total");
            return removed;
        }

        public bool IsDigDesignated(int cellX, int cellY)
        {
            return _designationSystem != null
                && _designationSystem.IsDesignated(cellX, cellY);
        }

        /// В тумане клетку можно разметить, не зная породы; разметка снимется,
        /// если после разведки клетка окажется пустой.
        public bool CanDesignateDigCell(int cellX, int cellY)
        {
            TerrainGrid grid = Grid;
            if (grid == null || !grid.InBounds(cellX, cellY))
            {
                return false;
            }

            int ownerPlayer = _primaryView != null
                ? _primaryView.OwnerPlayer
                : _activeOwnerPlayer;
            return !IsExploredCell(ownerPlayer, cellX, cellY)
                || grid.IsDiggable(cellX, cellY);
        }

        public int PipeCostGold
        {
            get
            {
                if (World == null)
                {
                    return PipeNetwork.PlaceGoldCost;
                }

                return World.Modifiers.GetPipeCost(
                    _activeOwnerPlayer,
                    PipeNetwork.PlaceGoldCost);
            }
        }

        public int OwnPipeCount
        {
            get
            {
                return World.Pipes != null
                    ? World.Pipes.GetPipeCount(_activeOwnerPlayer)
                    : 0;
            }
        }

        public BuildingDefinition GetBuildingDefinition(EntityId buildingId)
        {
            if (World == null
                || _buildingCatalog == null
                || !World.TryGetBuilding(buildingId, out BuildingState building)
                || (uint)building.DefinitionIndex >= (uint)_buildingCatalog.Count)
            {
                return null;
            }

            return _buildingCatalog.Get(building.DefinitionIndex);
        }

        public bool IsRefineryConnected(BuildingState building)
        {
            return World.Pipes == null
                || World.Pipes.IsConnected(
                    building.OwnerPlayer,
                    building.CellX,
                    building.CellY);
        }

        public bool CanPlacePipeAt(Vector3 worldPoint)
        {
            if (World.Pipes == null
                || !TryGetCell(worldPoint, out int cellX, out int cellY)
                || !IsExploredCell(_activeOwnerPlayer, cellX, cellY))
            {
                return false;
            }

            return World.Pipes.CanPlacePipe(
                World,
                _activeOwnerPlayer,
                cellX,
                cellY);
        }

        public bool TryPlacePipe(Vector3 worldPoint)
        {
            if (!TryGetCell(worldPoint, out int cellX, out int cellY)
                || !CanPlacePipeAt(worldPoint))
            {
                return false;
            }

            if (!World.Pipes.TryPlacePipe(
                    World,
                    _activeOwnerPlayer,
                    cellX,
                    cellY))
            {
                return false;
            }

            SimulationDebug.Log(
                $"Pipe placed at ({cellX}, {cellY}); {OwnPipeCount} segment(s)");
            return true;
        }

        public bool TryRemovePipe(Vector3 worldPoint)
        {
            if (World.Pipes == null
                || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                return false;
            }

            if (!World.Pipes.TryRemovePipe(
                    _activeOwnerPlayer,
                    cellX,
                    cellY))
            {
                return false;
            }

            SimulationDebug.Log(
                $"Pipe removed at ({cellX}, {cellY}); {OwnPipeCount} segment(s)");
            return true;
        }

        public void ShowPipePreview(Vector3 worldPoint)
        {
            if (_pipePreviewOverlay == null
                || !TryGetCell(worldPoint, out int cellX, out int cellY)
                || !CanPlacePipeAt(worldPoint))
            {
                HidePipePreview();
                return;
            }

            _pipePreviewBuffer.Clear();
            _pipePreviewBuffer.Add(Grid.IndexOf(cellX, cellY));
            _pipePreviewOverlay.Refresh(Grid, _pipePreviewBuffer, true);
        }

        public void HidePipePreview()
        {
            _pipePreviewOverlay?.Clear();
        }

        public int CancelDigArea(Vector2 screenStart, Vector2 screenEnd)
        {
            HideCancelDrag();
            BuildScreenSelection(screenStart, screenEnd, _areaBuffer, out _);
            int removed = _designationSystem.CancelCells(World, _areaBuffer);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();
            RefreshRallyOverlay();

            SimulationDebug.Log(
                $"Dig cancellation: -{removed} cells in box, {_designationSystem.DesignationCount} total");
            return removed;
        }

        public int CancelAllDig()
        {
            HideCancelDrag();
            HideDigDrag();
            int removed = _designationSystem.CancelAll(World);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();
            RefreshRallyOverlay();

            SimulationDebug.Log(
                $"Dig cancellation: -{removed} cells, all pending cleared");
            return removed;
        }

        public void ShowDigDrag(Vector2 screenStart, Vector2 screenEnd)
        {
            if (_digDragLine == null || Grid == null)
            {
                return;
            }

            BuildScreenSelection(screenStart, screenEnd, _areaBuffer, out float maxHeight);
            TerrainGrid grid = Grid;

            _dragPreviewBuffer.Clear();
            for (int i = 0; i < _areaBuffer.Count; i++)
            {
                int cell = _areaBuffer[i];
                int x = cell % grid.Width;
                int y = cell / grid.Width;
                if (CanDesignateDigCell(x, y))
                {
                    _dragPreviewBuffer.Add(cell);
                }
            }

            _digPreviewOverlay.Refresh(
                grid,
                _dragPreviewBuffer,
                false,
                _fog,
                GetDesignationOwner());
            ShowScreenBox(_digDragLine, screenStart, screenEnd, maxHeight + 0.3f);
        }

        public void HideDigDrag()
        {
            if (_digDragLine != null)
            {
                _digDragLine.enabled = false;
            }

            _digPreviewOverlay?.Clear();
        }

        public void ShowCancelDrag(Vector2 screenStart, Vector2 screenEnd)
        {
            if (_digDragLine == null || Grid == null)
            {
                return;
            }

            BuildScreenSelection(screenStart, screenEnd, _areaBuffer, out float maxHeight);
            _designationSystem.CopyDesignatedCellsIn(
                _areaBuffer,
                _cancelPreviewBuffer);
            _cancelPreviewOverlay.Refresh(
                Grid,
                _cancelPreviewBuffer,
                false,
                _fog,
                GetDesignationOwner());
            ShowScreenBox(_digDragLine, screenStart, screenEnd, maxHeight + 0.3f);
        }

        public void ShowSelectionDrag(Vector2 screenStart, Vector2 screenEnd)
        {
            ShowScreenBox(_selectionDragLine, screenStart, screenEnd, 8.5f);
        }

        public void HideSelectionDrag()
        {
            if (_selectionDragLine != null)
            {
                _selectionDragLine.enabled = false;
            }
        }

        public void HideCancelDrag()
        {
            if (_digDragLine != null)
            {
                _digDragLine.enabled = false;
            }

            _cancelPreviewOverlay?.Clear();
        }

        private void BuildScreenSelection(
            Vector2 screenStart,
            Vector2 screenEnd,
            List<int> cells,
            out float maxHeight)
        {
            cells.Clear();
            maxHeight = 0f;

            if (_camera == null || Grid == null)
            {
                return;
            }

            float minX = Mathf.Min(screenStart.x, screenEnd.x);
            float maxX = Mathf.Max(screenStart.x, screenEnd.x);
            float minY = Mathf.Min(screenStart.y, screenEnd.y);
            float maxY = Mathf.Max(screenStart.y, screenEnd.y);
            TerrainGrid grid = Grid;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    TerrainCellType type = grid.GetCell(x, y);
                    float height = TerrainPreviewHeights.GetTopHeight(type);
                    Vector3 screen = _camera.WorldToScreenPoint(
                        new Vector3(
                            grid.CellToWorldX(x, y),
                            height,
                            grid.CellToWorldZ(x, y)));

                    if (screen.z <= 0f
                        || screen.x < minX
                        || screen.x > maxX
                        || screen.y < minY
                        || screen.y > maxY)
                    {
                        continue;
                    }

                    cells.Add(grid.IndexOf(x, y));
                    maxHeight = Mathf.Max(maxHeight, height);
                }
            }
        }

        private void ShowScreenBox(
            LineRenderer line,
            Vector2 screenStart,
            Vector2 screenEnd,
            float height)
        {
            if (_camera == null || line == null)
            {
                return;
            }

            float minX = Mathf.Min(screenStart.x, screenEnd.x);
            float maxX = Mathf.Max(screenStart.x, screenEnd.x);
            float minY = Mathf.Min(screenStart.y, screenEnd.y);
            float maxY = Mathf.Max(screenStart.y, screenEnd.y);
            var plane = new Plane(Vector3.up, new Vector3(0f, height, 0f));

            if (!TryScreenToPlane(new Vector2(minX, minY), plane, out Vector3 bottomLeft)
                || !TryScreenToPlane(new Vector2(minX, maxY), plane, out Vector3 topLeft)
                || !TryScreenToPlane(new Vector2(maxX, maxY), plane, out Vector3 topRight)
                || !TryScreenToPlane(new Vector2(maxX, minY), plane, out Vector3 bottomRight))
            {
                line.enabled = false;
                return;
            }

            line.positionCount = 4;
            line.SetPosition(0, bottomLeft);
            line.SetPosition(1, topLeft);
            line.SetPosition(2, topRight);
            line.SetPosition(3, bottomRight);
            line.enabled = true;
        }

        private bool TryScreenToPlane(Vector2 screenPoint, Plane plane, out Vector3 point)
        {
            Ray ray = _camera.ScreenPointToRay(new Vector3(screenPoint.x, screenPoint.y, 0f));
            if (plane.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }

        private void RefreshDigOverlayIfNeeded()
        {
            if (_digOverlay == null || _designationSystem == null)
            {
                return;
            }

            if (_lastDesignationVersion == _designationSystem.Version)
            {
                return;
            }

            _lastDesignationVersion = _designationSystem.Version;
            _designationSystem.CopyDesignatedCells(_designationBuffer);
            _digOverlay.Refresh(
                Grid,
                _designationBuffer,
                false,
                _fog,
                GetDesignationOwner());
        }

        private void RefreshRallyOverlay()
        {
            _rallyCells.Clear();
            if (Grid != null)
            {
                for (int i = 0; i < _selectedViews.Count; i++)
                {
                    if (!(_selectedViews[i] is BuildingView view)
                        || view.OwnerPlayer != _activeOwnerPlayer
                        || !World.TryGetBuilding(
                            view.BuildingId,
                            out BuildingState building)
                        || !building.IsAlive
                        || !building.HasRallyPoint
                        || !IsRallyBuilding(building.Type))
                    {
                        continue;
                    }

                    int cell = Grid.IndexOf(
                        building.RallyCellX,
                        building.RallyCellY);
                    if (cell >= 0 && !_rallyCells.Contains(cell))
                    {
                        _rallyCells.Add(cell);
                    }
                }
            }

            if (RallyCellsMatch())
            {
                return;
            }

            _lastRallyCells.Clear();
            _lastRallyCells.AddRange(_rallyCells);

            if (_rallyCells.Count == 0)
            {
                _rallyOverlay?.Clear();
                _rallyMarkers?.Clear();
                return;
            }

            _rallyOverlay?.Refresh(Grid, _rallyCells, true);
            _rallyMarkers?.Refresh(Grid, _rallyCells);
        }

        private bool RallyCellsMatch()
        {
            if (_lastRallyCells.Count != _rallyCells.Count)
            {
                return false;
            }

            for (int i = 0; i < _rallyCells.Count; i++)
            {
                if (_lastRallyCells[i] != _rallyCells[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsRallyBuilding(BuildingType type)
        {
            return type == BuildingType.MainBase
                || type == BuildingType.Barracks
                || type == BuildingType.Hangar;
        }

        public bool TrySetRallyPoint(Vector3 worldPoint)
        {
            if (_selectedViews.Count == 0
                || !TryGetCell(worldPoint, out int cellX, out int cellY)
                || !Grid.IsWalkable(cellX, cellY)
                || !IsExploredCell(_activeOwnerPlayer, cellX, cellY))
            {
                return false;
            }

            int set = 0;
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                if (!(_selectedViews[i] is BuildingView view)
                    || view.OwnerPlayer != _activeOwnerPlayer
                    || !World.TryGetBuilding(view.BuildingId, out BuildingState building)
                    || !building.IsAlive
                    || !IsRallyBuilding(building.Type))
                {
                    continue;
                }

                ref BuildingState buildingRef = ref World.GetBuildingRef(building.Id);
                buildingRef.HasRallyPoint = true;
                buildingRef.RallyCellX = cellX;
                buildingRef.RallyCellY = cellY;
                set++;
            }

            if (set == 0)
            {
                return false;
            }

            SimulationDebug.Log(
                $"Rally point set to ({cellX}, {cellY}) for {set} building(s)");
            _lastRallyCells.Clear();
            RefreshRallyOverlay();
            return true;
        }

        private void Initialize()
        {
            _bootstrap = _bootstrap != null ? _bootstrap : GetComponent<GameBootstrap>();
            if (_bootstrap == null)
            {
                _bootstrap = gameObject.AddComponent<GameBootstrap>();
            }

            _bootstrap.Initialize();
            Time.timeScale = 1f;

            if (_workerDefinition == null
                || _infantryDefinition == null
                || _mainBaseDefinition == null
                || _refineryDefinition == null
                || _barracksDefinition == null
                || _generatorDefinition == null
                || _scienceCenterDefinition == null
                || _hangarDefinition == null
                || _drillingMachineDefinition == null
                || _steamWalkerDefinition == null
                || _steamLanceDefinition == null
                || _steamTankDefinition == null
                || _barricadeDefinition == null
                || _listeningPostDefinition == null
                || _supplyDepotDefinition == null
                || _pumpStationDefinition == null
                || _shieldbearerDefinition == null
                || _steamBorerDefinition == null
                || _steamRepeaterDefinition == null
                || _rivetCannonDefinition == null
                || _tunnelScoutDefinition == null
                || _techTree == null
                || _economySettings == null)
            {
                Debug.LogError(
                    "SimulationSandboxController: unit, building or economy definition asset is not assigned.",
                    this);
                enabled = false;
                return;
            }

            SimulationDebug.Log(
                $"Generating map: seed={_seed}, {_width}x{_height}, cell={_cellSize}m, players={_playerCount}");

            _map = new TerrainGenerator(CreateConfig()).Generate();
            TerrainGrid grid = _map.Grid;
            _fog = new FogOfWar(grid);
            World.InitializeOccupancy(grid);
            World.InitializePipes(grid);
            ApplyStartingResources();

            _catalog = new UnitDefinitionCatalog(new[]
            {
                _workerDefinition.ToDefinition(),
                _infantryDefinition.ToDefinition(),
                _drillingMachineDefinition.ToDefinition(),
                _steamWalkerDefinition.ToDefinition(),
                _steamLanceDefinition.ToDefinition(),
                _steamTankDefinition.ToDefinition(),
                _shieldbearerDefinition.ToDefinition(),
                _steamBorerDefinition.ToDefinition(),
                _steamRepeaterDefinition.ToDefinition(),
                _rivetCannonDefinition.ToDefinition(),
                _tunnelScoutDefinition.ToDefinition()
            });
            _factory = new UnitFactory(_catalog);
            _buildingCatalog = new BuildingDefinitionCatalog(new[]
            {
                _mainBaseDefinition.ToDefinition(),
                _refineryDefinition.ToDefinition(),
                _barracksDefinition.ToDefinition(),
                _generatorDefinition.ToDefinition(),
                _scienceCenterDefinition.ToDefinition(),
                _hangarDefinition.ToDefinition(),
                _barricadeDefinition.ToDefinition(),
                _listeningPostDefinition.ToDefinition(),
                _supplyDepotDefinition.ToDefinition(),
                _pumpStationDefinition.ToDefinition()
            });
            _buildingFactory = new BuildingFactory(_buildingCatalog);
            _miningRates = _economySettings.ToMiningRates();
            _techCatalog = _techTree.ToCatalog();
            _steamWalkerTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_steam_walker");
            _steamLanceTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_steam_lance");
            _steamTankTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_armored_doctrine");
            _shieldbearerTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_shieldbearer_doctrine");
            _steamBorerTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_steam_borer");
            _barricadesTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_barricades");
            _listeningPostTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_listening_post");
            _collapseChargesTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_collapse_charges");
            _pumpStationTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_pump_station");
            _signalFlaresTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_signal_flares");
            _supplyDepotTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_supply_depot");
            _steamRepeaterTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_steam_repeater");
            _rivetCannonTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_rivet_cannon");
            _tunnelScoutTechIndex = _techCatalog.IndexOf(
                "tech.dwarf_tunnel_scouts");
            _movementPaths = new UnitPathStore(grid.CellCount);
            _digPaths = new UnitPathStore(grid.CellCount);
            _buildPaths = new UnitPathStore(grid.CellCount);
            _combatPaths = new UnitPathStore(grid.CellCount);
            _pathfinderShared = new TerrainPathfinder(grid);
            _digPlanner = new TerrainDigPlanner(grid, _pathfinderShared);
            _movementSystem = new WorkerMovementSystem(
                grid,
                _pathfinderShared,
                _catalog,
                _movementPaths);
            _digSystem = new TerrainDigSystem(
                grid,
                _digPlanner,
                _catalog,
                _miningRates,
                _digPaths);
            _designationSystem = new DigDesignationSystem(
                grid,
                _digPlanner,
                _catalog,
                _miningRates);
            _designationSystem.SetFog(_fog);
            _haulSystem = new WorkerHaulSystem(
                grid,
                _pathfinderShared,
                _buildingCatalog,
                _catalog,
                _designationSystem);
            _buildSystem = new WorkerBuildSystem(
                grid,
                _pathfinderShared,
                _catalog,
                _buildingCatalog,
                _buildPaths);
            _combatSystem = new CombatSystem(
                grid,
                _pathfinderShared,
                _catalog,
                _combatPaths,
                _buildingCatalog);
            _conversionSystem = new RefineryConversionSystem(_buildingCatalog);
            _energySystem = new EnergySystem(_buildingCatalog);
            _productionSystem = new ProductionSystem(
                grid,
                _catalog,
                _factory,
                unitCap: 100);
            _constructionSystem = new ConstructionSystem(
                grid,
                _buildingCatalog,
                _buildingFactory);
            _visionSystem = new VisionSystem(
                grid,
                _fog,
                _catalog,
                _buildingCatalog);
            _researchSystem = new ResearchSystem(
                _techCatalog,
                _buildingCatalog);
            _researchSystem.SetSurveyMap(grid, _fog);
            _occupancySystem = new OccupancySystem(grid, _catalog, _buildingCatalog);
            if (_playerCount > 1)
            {
                _aiSystem = new DwarfSkirmishAi(
                    grid,
                    _pathfinderShared,
                    _catalog,
                    _buildingCatalog,
                    _constructionSystem,
                    _productionSystem,
                    _bootstrap.Commands,
                    _workerDefinition.Id,
                    _infantryDefinition.Id,
                    _barracksDefinition.Id,
                    aiPlayer: 1,
                    enemyPlayer: 0);
            }

            _bootstrap.Pipeline.AddSystem(new OrderQueueSystem());
            if (_aiSystem != null)
            {
                _bootstrap.Pipeline.AddSystem(_aiSystem);
            }

            _bootstrap.Pipeline.AddSystem(_researchSystem);
            _bootstrap.Pipeline.AddSystem(_occupancySystem);
            _bootstrap.Pipeline.AddSystem(new PipeSystem(grid, _buildingCatalog));
            _bootstrap.Pipeline.AddSystem(_energySystem);
            _bootstrap.Pipeline.AddSystem(_productionSystem);
            _bootstrap.Pipeline.AddSystem(_designationSystem);
            _bootstrap.Pipeline.AddSystem(_movementSystem);
            _bootstrap.Pipeline.AddSystem(_digSystem);
            _bootstrap.Pipeline.AddSystem(_buildSystem);
            _bootstrap.Pipeline.AddSystem(new WorkerRepairSystem(_catalog));
            _bootstrap.Pipeline.AddSystem(_combatSystem);
            _bootstrap.Pipeline.AddSystem(_haulSystem);
            _bootstrap.Pipeline.AddSystem(_conversionSystem);
            _bootstrap.Pipeline.AddSystem(_visionSystem);

            if (_terrainMaterial == null)
            {
                _terrainMaterial = CreateFallbackTerrainMaterial();
            }

            _chunkRenderer = new TerrainChunkRenderer();
            _chunkRenderer.Initialize(grid, _terrainMaterial, transform, _fog);

            CreateTeamMaterials();
            CreatePathLine();
            CreateDigDragLine();
            CreateSelectionLine();

            _digOverlay = new TerrainDigOverlay();
            _digOverlay.Initialize(transform, new Color32(255, 110, 40, 255), 0.08f);
            _digPreviewOverlay = new TerrainDigOverlay();
            _digPreviewOverlay.Initialize(transform, new Color32(255, 235, 140, 255), 0.16f);
            _cancelPreviewOverlay = new TerrainDigOverlay();
            _cancelPreviewOverlay.Initialize(transform, new Color32(255, 80, 60, 255), 0.16f);
            _cellSelectionOverlay = new TerrainDigOverlay();
            _cellSelectionOverlay.Initialize(transform, new Color32(120, 220, 255, 255), 0.18f);
            _rallyOverlay = new TerrainDigOverlay();
            _rallyOverlay.Initialize(transform, new Color32(185, 95, 15, 255), 0.22f);
            _rallyMarkers = new RallyPointMarkers();
            _rallyMarkers.Initialize(transform);
            _pipePreviewOverlay = new TerrainDigOverlay();
            _pipePreviewOverlay.Initialize(transform, new Color32(120, 220, 180, 255), 0.1f);
            _pipeView = new PipeView();
            _pipeView.Initialize(transform);
            _combatEffects = new CombatEffects(transform);

            SpawnBuildings(_map);
            World.Occupancy.Rebuild(World, _catalog, _buildingCatalog);
            SpawnUnits(_map);

            if (_unitViews.Count > 0)
            {
                SelectEntity(_unitViews[0]);
            }

            _initialized = true;
            _bootstrap.SetPaused(true);
            SimulationDebug.Log(
                $"Simulation ready: {_map.Spawns.Count} spawns, {World.UnitCount} units, tick={SimulationTime.TickSeconds:0.00}s");
        }

        private void SpawnBuildings(TerrainMap map)
        {
            TerrainGrid grid = map.Grid;
            for (int i = 0; i < map.Spawns.Count; i++)
            {
                TerrainSpawn spawn = map.Spawns[i];

                EntityId baseId = _buildingFactory.CreateBuilding(
                    World,
                    _mainBaseDefinition.Id,
                    spawn.PlayerIndex,
                    spawn.CellX,
                    spawn.CellY);
                AddBuildingView(baseId, BuildingType.MainBase, spawn.PlayerIndex, spawn.CellX, spawn.CellY);

                BuildingDefinition baseDefinition = _buildingCatalog.Get(
                    _buildingCatalog.IndexOf(_mainBaseDefinition.Id));
                int refineryX = spawn.CellX;
                int refineryY = spawn.CellY;
                bool foundRefineryCell = false;
                for (int radius = 2; radius <= 4 && !foundRefineryCell; radius++)
                {
                    for (int dy = -radius; dy <= radius && !foundRefineryCell; dy++)
                    {
                        for (int dx = -radius; dx <= radius && !foundRefineryCell; dx++)
                        {
                            if (TerrainHex.Distance(0, 0, dx, dy) != radius)
                            {
                                continue;
                            }

                            int candidateX = spawn.CellX + dx;
                            int candidateY = spawn.CellY + dy;
                            if (!grid.IsWalkable(candidateX, candidateY))
                            {
                                continue;
                            }

                            if (BuildingFootprint.GetDistance(
                                    baseDefinition,
                                    spawn.CellX,
                                    spawn.CellY,
                                    candidateX,
                                    candidateY) != 1)
                            {
                                continue;
                            }

                            refineryX = candidateX;
                            refineryY = candidateY;
                            foundRefineryCell = true;
                        }
                    }
                }

                EntityId refineryId = _buildingFactory.CreateBuilding(
                    World,
                    _refineryDefinition.Id,
                    spawn.PlayerIndex,
                    refineryX,
                    refineryY);
                AddBuildingView(
                    refineryId,
                    BuildingType.Refinery,
                    spawn.PlayerIndex,
                    refineryX,
                    refineryY);

                SimulationDebug.Log(
                    $"Spawned base {baseId.Index} and refinery {refineryId.Index} (P{spawn.PlayerIndex + 1})");
            }
        }

        private static float GetBuildingHeight(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.MainBase:
                    return 3f;
                case BuildingType.Hangar:
                    return 2.5f;
                case BuildingType.Barracks:
                    return 2f;
                case BuildingType.ScienceCenter:
                    return 1.75f;
                case BuildingType.Barricade:
                    return 0.9f;
                case BuildingType.ListeningPost:
                    return 2.1f;
                case BuildingType.SupplyDepot:
                    return 1.2f;
                case BuildingType.PumpStation:
                    return 1.4f;
                default:
                    return 1.5f;
            }
        }

        private void AddBuildingView(
            EntityId id,
            BuildingType type,
            int ownerPlayer,
            int cellX,
            int cellY)
        {
            Color team = TerrainPreviewPalette.GetSpawnColor(ownerPlayer);
            Color color;
            switch (type)
            {
                case BuildingType.MainBase:
                    color = Color.Lerp(team, Color.white, 0.2f);
                    break;
                case BuildingType.Refinery:
                    color = new Color(0.85f, 0.66f, 0.22f);
                    break;
                case BuildingType.Generator:
                    color = new Color(0.88f, 0.58f, 0.18f);
                    break;
                case BuildingType.ScienceCenter:
                    color = new Color(0.42f, 0.63f, 0.78f);
                    break;
                case BuildingType.Hangar:
                    color = new Color(0.62f, 0.44f, 0.28f);
                    break;
                case BuildingType.Barricade:
                    color = new Color(0.44f, 0.37f, 0.29f);
                    break;
                case BuildingType.ListeningPost:
                    color = new Color(0.47f, 0.57f, 0.62f);
                    break;
                case BuildingType.SupplyDepot:
                    color = new Color(0.63f, 0.51f, 0.31f);
                    break;
                case BuildingType.PumpStation:
                    color = new Color(0.34f, 0.5f, 0.55f);
                    break;
                default:
                    color = new Color(0.52f, 0.58f, 0.45f);
                    break;
            }
            Material material = CreateColoredMaterial(color);
            _buildingMaterials.Add(material);

            BuildingDefinition definition = null;
            int definitionIndex = _buildingCatalog.IndexOf(
                GetBuildableDefinition(type) != null
                    ? GetBuildableDefinition(type).Id
                    : _mainBaseDefinition.Id);
            if (type == BuildingType.MainBase)
            {
                definitionIndex = _buildingCatalog.IndexOf(_mainBaseDefinition.Id);
            }
            else if (type == BuildingType.Refinery && definitionIndex < 0)
            {
                definitionIndex = _buildingCatalog.IndexOf(_refineryDefinition.Id);
            }

            if ((uint)definitionIndex < (uint)_buildingCatalog.Count)
            {
                definition = _buildingCatalog.Get(definitionIndex);
            }

            GameObject modelPrefab = GetBuildingModelPrefab(type);
            float modelDiameter = definition != null
                && definition.FootprintCellCount > 1
                ? GetFootprintDiameter(definition, cellX, cellY)
                : 0f;
            BuildingView view = BuildingView.Create(
                transform,
                id,
                type,
                ownerPlayer,
                material,
                _selectionMaterial,
                modelPrefab,
                modelDiameter);
            Vector3 center = definition != null
                ? GetFootprintCenterWorld(definition, cellX, cellY)
                : new Vector3(
                    _map.Grid.CellToWorldX(cellX, cellY),
                    0f,
                    _map.Grid.CellToWorldZ(cellX, cellY));
            view.transform.position = new Vector3(
                center.x,
                modelPrefab != null ? 0f : GetBuildingHeight(type),
                center.z);
            _buildingViews.Add(view);
            _buildingViewById[id] = view;

            bool constructed = !World.TryGetBuilding(id, out BuildingState building)
                || building.IsConstructed;
            _lastConstructed.Add(constructed);
        }

        private GameObject GetBuildingModelPrefab(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.MainBase:
                    return _mainBaseModelPrefab;
                case BuildingType.Barracks:
                    return _barracksModelPrefab;
                case BuildingType.Generator:
                    return _generatorModelPrefab;
                case BuildingType.Refinery:
                    return _refineryModelPrefab;
                case BuildingType.ScienceCenter:
                    return _scienceCenterModelPrefab;
                default:
                    return null;
            }
        }

        private void SpawnUnits(TerrainMap map)
        {
            TerrainGrid grid = map.Grid;
            int workersPerPlayer = Mathf.Max(1, _workersPerPlayer);

            UnitDefinition workerDefinition = _catalog.Get(0);
            for (int i = 0; i < map.Spawns.Count; i++)
            {
                TerrainSpawn spawn = map.Spawns[i];

                for (int workerIndex = 0; workerIndex < workersPerPlayer; workerIndex++)
                {
                    World.Occupancy.FindNearestFreeCell(
                        workerDefinition,
                        spawn.CellX,
                        spawn.CellY,
                        5,
                        out int cellX,
                        out int cellY);

                    EntityId id = _factory.CreateUnit(
                        World,
                        _workerDefinition.Id,
                        spawn.PlayerIndex,
                        cellX,
                        cellY);

                    ref UnitState unit = ref World.GetUnitRef(id);
                    unit.WorldX = grid.CellToWorldX(cellX, cellY);
                    unit.WorldZ = grid.CellToWorldZ(cellX, cellY);
                    World.Occupancy.Register(workerDefinition, cellX, cellY);
                    CreateUnitView(unit);

                    SimulationDebug.Log(
                        $"Spawned unit {id.Index} (P{spawn.PlayerIndex + 1}) at ({cellX}, {cellY})");
                }
            }
        }

        internal bool DevIsReady
        {
            get
            {
                return _initialized
                    && _bootstrap != null
                    && World != null
                    && Grid != null
                    && _catalog != null
                    && _buildingCatalog != null;
            }
        }

        internal UnitDefinitionCatalog DevUnitCatalog
        {
            get { return _catalog; }
        }

        internal BuildingDefinitionCatalog DevBuildingCatalog
        {
            get { return _buildingCatalog; }
        }

        internal int DevPlayerCount
        {
            get { return _map != null && _map.Spawns != null ? _map.Spawns.Count : 0; }
        }

        internal bool DevIsPaused
        {
            get { return _bootstrap != null && _bootstrap.IsPaused; }
        }

        internal int DevGetOpponentPlayer(int player)
        {
            if (_map != null && _map.Spawns != null)
            {
                for (int i = 0; i < _map.Spawns.Count; i++)
                {
                    if (_map.Spawns[i].PlayerIndex != player)
                    {
                        return _map.Spawns[i].PlayerIndex;
                    }
                }
            }

            return player == 0 ? 1 : 0;
        }

        internal bool DevTryGetPlayerAnchorCell(
            int player,
            out int cellX,
            out int cellY)
        {
            cellX = 0;
            cellY = 0;
            if (!DevIsReady)
            {
                return false;
            }

            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.IsAlive
                    && building.OwnerPlayer == player
                    && building.Type == BuildingType.MainBase)
                {
                    cellX = building.CellX;
                    cellY = building.CellY;
                    return true;
                }
            }

            if (_map.Spawns != null)
            {
                for (int i = 0; i < _map.Spawns.Count; i++)
                {
                    if (_map.Spawns[i].PlayerIndex == player)
                    {
                        cellX = _map.Spawns[i].CellX;
                        cellY = _map.Spawns[i].CellY;
                        return true;
                    }
                }
            }

            cellX = Grid.Width / 2;
            cellY = Grid.Height / 2;
            return true;
        }

        internal bool DevTrySpawnUnit(
            string unitId,
            int player,
            int preferredX,
            int preferredY,
            int maxRadius,
            out EntityId unitEntity,
            out int cellX,
            out int cellY)
        {
            unitEntity = EntityId.Invalid;
            cellX = preferredX;
            cellY = preferredY;
            if (!DevIsReady || _factory == null || World.Occupancy == null)
            {
                return false;
            }

            int definitionIndex = _catalog.IndexOf(unitId);
            if (definitionIndex < 0)
            {
                return false;
            }

            UnitDefinition definition = _catalog.Get(definitionIndex);
            if (!World.Occupancy.FindNearestFreeCell(
                    definition,
                    preferredX,
                    preferredY,
                    maxRadius,
                    out cellX,
                    out cellY))
            {
                return false;
            }

            unitEntity = _factory.CreateUnit(
                World,
                definition.Id,
                player,
                cellX,
                cellY);
            ref UnitState unit = ref World.GetUnitRef(unitEntity);
            unit.WorldX = Grid.CellToWorldX(cellX, cellY);
            unit.WorldZ = Grid.CellToWorldZ(cellX, cellY);
            World.Occupancy.Register(definition, cellX, cellY);
            return true;
        }

        internal bool DevIsFootprintFree(
            BuildingDefinition definition,
            int originX,
            int originY)
        {
            if (!DevIsReady || definition == null)
            {
                return false;
            }

            int footprintCount = BuildingFootprint.GetCellCount(definition);
            for (int i = 0; i < footprintCount; i++)
            {
                BuildingFootprint.GetCell(
                    definition,
                    originX,
                    originY,
                    i,
                    out int footprintX,
                    out int footprintY);
                if (!Grid.IsWalkable(footprintX, footprintY)
                    || HasBuildingAtCell(footprintX, footprintY)
                    || HasUnitAtCell(footprintX, footprintY)
                    || (World.Pipes != null
                        && World.Pipes.HasAnyPipe(footprintX, footprintY)))
                {
                    return false;
                }
            }

            return true;
        }

        internal bool DevTryFindBuildingCell(
            BuildingDefinition definition,
            int preferredX,
            int preferredY,
            int maxRadius,
            out int cellX,
            out int cellY)
        {
            cellX = preferredX;
            cellY = preferredY;
            if (!DevIsReady || definition == null)
            {
                return false;
            }

            if (Grid.InBounds(preferredX, preferredY)
                && DevIsFootprintFree(definition, preferredX, preferredY))
            {
                return true;
            }

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (TerrainHex.Distance(0, 0, dx, dy) != radius)
                        {
                            continue;
                        }

                        int candidateX = preferredX + dx;
                        int candidateY = preferredY + dy;
                        if (Grid.InBounds(candidateX, candidateY)
                            && DevIsFootprintFree(
                                definition,
                                candidateX,
                                candidateY))
                        {
                            cellX = candidateX;
                            cellY = candidateY;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        internal EntityId DevCreateBuilding(
            string buildingId,
            int player,
            int cellX,
            int cellY)
        {
            if (!DevIsReady || _buildingFactory == null)
            {
                return EntityId.Invalid;
            }

            int definitionIndex = _buildingCatalog.IndexOf(buildingId);
            if (definitionIndex < 0)
            {
                return EntityId.Invalid;
            }

            BuildingDefinition definition = _buildingCatalog.Get(definitionIndex);
            if (!DevIsFootprintFree(definition, cellX, cellY))
            {
                return EntityId.Invalid;
            }

            EntityId id = _buildingFactory.CreateBuilding(
                World,
                definition.Id,
                player,
                cellX,
                cellY,
                isConstructed: true);
            ref BuildingState building = ref World.GetBuildingRef(id);
            building.IsConstructed = true;
            building.ConstructionProgress = 1f;
            building.IsPowered = true;
            RebuildDevSpatialState();
            if (!_buildingViewById.ContainsKey(id))
            {
                AddBuildingView(id, definition.Type, player, cellX, cellY);
            }

            return id;
        }

        internal int DevCompleteBuildings(int player)
        {
            if (!DevIsReady)
            {
                return 0;
            }

            int completed = 0;
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState snapshot = World.GetBuildingAt(i);
                if (!snapshot.IsAlive
                    || snapshot.OwnerPlayer != player
                    || snapshot.IsConstructed)
                {
                    continue;
                }

                ref BuildingState building = ref World.GetBuildingRef(snapshot.Id);
                building.IsConstructed = true;
                building.ConstructionProgress = 1f;
                completed++;
            }

            return completed;
        }

        internal void RebuildDevSpatialState()
        {
            if (World == null)
            {
                return;
            }

            if (World.Occupancy != null && _catalog != null && _buildingCatalog != null)
            {
                World.Occupancy.Rebuild(World, _catalog, _buildingCatalog);
            }

            if (World.Pipes != null && _buildingCatalog != null)
            {
                World.Pipes.Rebuild(World, _buildingCatalog);
            }
        }

        internal int DevRevealAll(int player)
        {
            if (!DevIsReady || _fog == null)
            {
                return 0;
            }

            return _fog.RevealAll(player);
        }

        internal bool DevTogglePause()
        {
            if (_bootstrap == null)
            {
                return false;
            }

            _bootstrap.SetPaused(!_bootstrap.IsPaused);
            return _bootstrap.IsPaused;
        }

        internal int DevStepTicks(int ticks)
        {
            if (_bootstrap == null || _bootstrap.Pipeline == null)
            {
                return 0;
            }

            int count = Mathf.Clamp(ticks, 1, 2000);
            for (int i = 0; i < count; i++)
            {
                _bootstrap.Pipeline.Tick();
            }

            return count;
        }

        internal bool DevTryFocusCell(int cellX, int cellY)
        {
            if (_camera == null || Grid == null || !Grid.InBounds(cellX, cellY))
            {
                return false;
            }

            Transform cameraTransform = _camera.transform;
            Vector3 forward = cameraTransform.forward;
            if (forward.y >= -0.0001f)
            {
                return false;
            }

            float groundDistance = cameraTransform.position.y / -forward.y;
            Vector3 focus = cameraTransform.position + forward * groundDistance;
            Vector3 offset = cameraTransform.position - focus;
            Vector3 target = new Vector3(
                Grid.CellToWorldX(cellX, cellY),
                0f,
                Grid.CellToWorldZ(cellX, cellY));
            cameraTransform.position = target + offset;
            return true;
        }

        internal bool DevSetCameraSize(float size)
        {
            if (_camera == null || !_camera.orthographic)
            {
                return false;
            }

            _camera.orthographicSize = Mathf.Clamp(size, 15f, 1200f);
            return true;
        }

        internal float DevGetCameraSize()
        {
            return _camera != null && _camera.orthographic
                ? _camera.orthographicSize
                : 0f;
        }

        internal bool DevEndMatch(int winnerPlayer)
        {
            if (!DevIsReady || World.IsMatchOver)
            {
                return false;
            }

            if (winnerPlayer < 0 || winnerPlayer >= DevPlayerCount)
            {
                return false;
            }

            World.EndMatch(winnerPlayer);
            World.Events.Publish(SimEvent.MatchEnded(winnerPlayer));
            return true;
        }

        internal void DevDamageSelected(
            float amount,
            out int hits,
            out int destroyed,
            out bool matchEnded)
        {
            hits = 0;
            destroyed = 0;
            matchEnded = false;
            if (!DevIsReady || amount <= 0f || _selectedViews.Count == 0)
            {
                return;
            }

            var ids = new List<EntityId>(_selectedViews.Count);
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                EntityView view = _selectedViews[i];
                if (view != null && !ids.Contains(view.Id))
                {
                    ids.Add(view.Id);
                }
            }

            for (int i = 0; i < ids.Count; i++)
            {
                EntityId id = ids[i];
                if (World.TryGetUnit(id, out UnitState unit) && unit.IsAlive)
                {
                    ref UnitState target = ref World.GetUnitRef(id);
                    target.Health = Mathf.Max(0f, target.Health - amount);
                    World.Events.Publish(
                        SimEvent.UnitDamaged(id, Mathf.Max(1, Mathf.RoundToInt(amount))));
                    hits++;
                    if (target.Health <= 0f)
                    {
                        int owner = target.OwnerPlayer;
                        int cellX = target.CellX;
                        int cellY = target.CellY;
                        World.DestroyEntity(id);
                        World.Events.Publish(
                            SimEvent.UnitDied(id, owner, cellX, cellY));
                        destroyed++;
                    }
                }
                else if (World.TryGetBuilding(id, out BuildingState building)
                    && building.IsAlive)
                {
                    ref BuildingState target = ref World.GetBuildingRef(id);
                    target.Health = Mathf.Max(0f, target.Health - amount);
                    World.Events.Publish(
                        SimEvent.BuildingDamaged(id, Mathf.Max(1, Mathf.RoundToInt(amount))));
                    hits++;
                    if (target.Health <= 0f)
                    {
                        int winner = building.OwnerPlayer == _activeOwnerPlayer
                            ? DevGetOpponentPlayer(_activeOwnerPlayer)
                            : _activeOwnerPlayer;
                        bool wasBase = building.Type == BuildingType.MainBase;
                        if (DevDestroyBuildingInternal(id, winner))
                        {
                            destroyed++;
                            matchEnded |= wasBase && World.IsMatchOver;
                        }
                    }
                }
            }

            RebuildDevSpatialState();
        }

        internal void DevKillSelected(
            out int units,
            out int buildings,
            out bool matchEnded)
        {
            units = 0;
            buildings = 0;
            matchEnded = false;
            if (!DevIsReady || _selectedViews.Count == 0)
            {
                return;
            }

            var ids = new List<EntityId>(_selectedViews.Count);
            for (int i = 0; i < _selectedViews.Count; i++)
            {
                EntityView view = _selectedViews[i];
                if (view != null && !ids.Contains(view.Id))
                {
                    ids.Add(view.Id);
                }
            }

            for (int i = 0; i < ids.Count; i++)
            {
                EntityId id = ids[i];
                if (DevKillUnitInternal(id))
                {
                    units++;
                }
                else if (World.TryGetBuilding(id, out BuildingState building)
                    && building.IsAlive)
                {
                    int winner = building.OwnerPlayer == _activeOwnerPlayer
                        ? DevGetOpponentPlayer(_activeOwnerPlayer)
                        : _activeOwnerPlayer;
                    bool wasBase = building.Type == BuildingType.MainBase;
                    if (DevDestroyBuildingInternal(id, winner))
                    {
                        buildings++;
                        matchEnded |= wasBase && World.IsMatchOver;
                    }
                }
            }

            RebuildDevSpatialState();
        }

        internal void DevKillEnemies(
            out int units,
            out int buildings,
            out bool matchEnded)
        {
            units = 0;
            buildings = 0;
            matchEnded = false;
            if (!DevIsReady)
            {
                return;
            }

            var unitIds = new List<EntityId>();
            var buildingIds = new List<EntityId>();
            for (int i = 0; i < World.UnitCount; i++)
            {
                UnitState unit = World.GetUnitAt(i);
                if (unit.IsAlive && unit.OwnerPlayer != _activeOwnerPlayer)
                {
                    unitIds.Add(unit.Id);
                }
            }

            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (building.IsAlive && building.OwnerPlayer != _activeOwnerPlayer)
                {
                    buildingIds.Add(building.Id);
                }
            }

            for (int i = 0; i < unitIds.Count; i++)
            {
                if (DevKillUnitInternal(unitIds[i]))
                {
                    units++;
                }
            }

            for (int i = 0; i < buildingIds.Count; i++)
            {
                bool wasBase = World.TryGetBuilding(
                        buildingIds[i],
                        out BuildingState building)
                    && building.Type == BuildingType.MainBase;
                if (DevDestroyBuildingInternal(buildingIds[i], _activeOwnerPlayer))
                {
                    buildings++;
                    matchEnded |= wasBase && World.IsMatchOver;
                }
            }

            RebuildDevSpatialState();
        }

        internal int DevKillAllUnits()
        {
            if (!DevIsReady)
            {
                return 0;
            }

            var unitIds = new List<EntityId>();
            for (int i = 0; i < World.UnitCount; i++)
            {
                UnitState unit = World.GetUnitAt(i);
                if (unit.IsAlive)
                {
                    unitIds.Add(unit.Id);
                }
            }

            int killed = 0;
            for (int i = 0; i < unitIds.Count; i++)
            {
                if (DevKillUnitInternal(unitIds[i]))
                {
                    killed++;
                }
            }

            if (killed > 0)
            {
                RebuildDevSpatialState();
            }

            return killed;
        }

        private bool DevKillUnitInternal(EntityId id)
        {
            if (!World.TryGetUnit(id, out UnitState unit) || !unit.IsAlive)
            {
                return false;
            }

            int owner = unit.OwnerPlayer;
            int cellX = unit.CellX;
            int cellY = unit.CellY;
            World.DestroyEntity(id);
            World.Events.Publish(SimEvent.UnitDied(id, owner, cellX, cellY));
            return true;
        }

        private bool DevDestroyBuildingInternal(EntityId id, int winnerOnBase)
        {
            if (!World.TryGetBuilding(id, out BuildingState building)
                || !building.IsAlive)
            {
                return false;
            }

            BuildingType type = building.Type;
            int cellX = building.CellX;
            int cellY = building.CellY;
            World.DestroyEntity(id);
            World.Events.Publish(
                SimEvent.BuildingDestroyed(id, type, cellX, cellY));
            if (type == BuildingType.MainBase && !World.IsMatchOver)
            {
                DevEndMatch(winnerOnBase);
            }

            return true;
        }

        private void CreateTeamMaterials()
        {
            for (int i = 0; i < 4; i++)
            {
                Color teamColor = TerrainPreviewPalette.GetSpawnColor(i);
                _teamMaterials.Add(CreateColoredMaterial(Color.Lerp(teamColor, Color.white, 0.55f)));
            }
        }

        private void CreatePathLine()
        {
            var lineObject = new GameObject("Unit Path");
            lineObject.transform.SetParent(transform, false);

            _pathLine = lineObject.AddComponent<LineRenderer>();
            _pathMaterial = CreateColoredMaterial(new Color(1f, 0.82f, 0.28f, 0.9f));
            _pathLine.sharedMaterial = _pathMaterial;
            _pathLine.useWorldSpace = true;
            _pathLine.widthMultiplier = 0.45f;
            _pathLine.startColor = new Color(1f, 0.82f, 0.28f, 0.9f);
            _pathLine.endColor = new Color(1f, 0.82f, 0.28f, 0.9f);
            _pathLine.numCapVertices = 0;
            _pathLine.enabled = false;
        }

        private void CreateDigDragLine()
        {
            var lineObject = new GameObject("Sim Dig Drag");
            lineObject.transform.SetParent(transform, false);

            _digDragLine = lineObject.AddComponent<LineRenderer>();
            _digDragLine.sharedMaterial = _pathMaterial;
            _digDragLine.useWorldSpace = true;
            _digDragLine.loop = true;
            _digDragLine.widthMultiplier = 0.35f;
            _digDragLine.startColor = new Color(1f, 0.75f, 0.25f, 1f);
            _digDragLine.endColor = new Color(1f, 0.75f, 0.25f, 1f);
            _digDragLine.positionCount = 4;
            _digDragLine.enabled = false;
        }

        private void CreateSelectionLine()
        {
            var lineObject = new GameObject("Sim Selection Drag");
            lineObject.transform.SetParent(transform, false);

            _selectionMaterial = CreateColoredMaterial(new Color(0.72f, 0.9f, 1f, 0.95f));
            _selectionDragLine = lineObject.AddComponent<LineRenderer>();
            _selectionDragLine.sharedMaterial = _selectionMaterial;
            _selectionDragLine.useWorldSpace = true;
            _selectionDragLine.loop = true;
            _selectionDragLine.widthMultiplier = 0.35f;
            _selectionDragLine.startColor = new Color(0.72f, 0.9f, 1f, 0.95f);
            _selectionDragLine.endColor = new Color(0.72f, 0.9f, 1f, 0.95f);
            _selectionDragLine.positionCount = 4;
            _selectionDragLine.enabled = false;
        }

        private void UpdateUnitViews()
        {
            for (int i = 0; i < World.UnitCount; i++)
            {
                UnitState unit = World.GetUnitAt(i);
                if (unit.IsAlive && !_unitViewById.ContainsKey(unit.Id))
                {
                    CreateUnitView(unit);
                }
            }

            for (int i = _unitViews.Count - 1; i >= 0; i--)
            {
                UnitView view = _unitViews[i];
                if (!World.TryGetUnit(view.UnitId, out UnitState unit) || !unit.IsAlive)
                {
                    RemoveUnitViewAt(i);
                    continue;
                }

                Vector3 facingPoint;
                bool hasFacing = TryGetUnitFacingPoint(unit, out facingPoint);
                view.UpdateView(unit, hasFacing ? (Vector3?)facingPoint : null);

                bool isVisible = unit.OwnerPlayer == _activeOwnerPlayer
                    || _fog == null
                    || _fog.IsVisible(_activeOwnerPlayer, unit.CellX, unit.CellY);
                if (!isVisible)
                {
                    DeselectView(view);
                }

                view.SetVisible(isVisible);
                UpdateAttackEffects(i, unit, isVisible);
            }
        }

        private bool TryGetUnitFacingPoint(
            in UnitState unit,
            out Vector3 point)
        {
            int cellX = -1;
            int cellY = -1;
            if (unit.Activity == UnitActivity.Attacking)
            {
                cellX = unit.TargetCellX;
                cellY = unit.TargetCellY;
            }
            else if (unit.Activity == UnitActivity.Digging
                || unit.Activity == UnitActivity.MovingToDig)
            {
                if (unit.DigCellX >= 0 && unit.DigCellY >= 0)
                {
                    cellX = unit.DigCellX;
                    cellY = unit.DigCellY;
                }
                else if (unit.Order.Type == UnitOrderType.Dig)
                {
                    cellX = unit.Order.CellX;
                    cellY = unit.Order.CellY;
                }
            }
            else if (unit.Activity == UnitActivity.Building
                || unit.Activity == UnitActivity.MovingToBuild)
            {
                if (unit.Order.Type == UnitOrderType.Build)
                {
                    cellX = unit.Order.CellX;
                    cellY = unit.Order.CellY;
                }
            }

            if (cellX < 0 || cellY < 0 || _map == null || !_map.Grid.InBounds(cellX, cellY))
            {
                point = default;
                return false;
            }

            TerrainGrid grid = _map.Grid;
            point = new Vector3(
                grid.CellToWorldX(cellX, cellY),
                0f,
                grid.CellToWorldZ(cellX, cellY));
            return true;
        }

        private void UpdateAttackEffects(
            int viewIndex,
            in UnitState unit,
            bool isVisible)
        {
            if (viewIndex < 0 || viewIndex >= _lastAttackCooldowns.Count)
            {
                return;
            }

            float previous = _lastAttackCooldowns[viewIndex];
            float current = unit.AttackCooldown;
            _lastAttackCooldowns[viewIndex] = current;
            if (!isVisible
                || _combatEffects == null
                || current <= previous + 0.0005f
                || _catalog == null
                || (uint)unit.DefinitionIndex >= (uint)_catalog.Count)
            {
                return;
            }

            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            if (definition.AttackDamage <= 0 || definition.AttackCooldownSeconds <= 0f)
            {
                return;
            }

            int targetCellX = unit.TargetCellX;
            int targetCellY = unit.TargetCellY;
            TerrainGrid grid = _map.Grid;
            if (!grid.InBounds(targetCellX, targetCellY))
            {
                return;
            }

            float targetHeight = 1.15f;
            if (TryGetBuildingAtCell(
                    targetCellX,
                    targetCellY,
                    out BuildingState targetBuilding))
            {
                targetCellX = targetBuilding.CellX;
                targetCellY = targetBuilding.CellY;
                targetHeight = GetBuildingEffectHeight(targetBuilding.Type);
            }

            Vector3 targetWorld = new Vector3(
                grid.CellToWorldX(targetCellX, targetCellY),
                targetHeight,
                grid.CellToWorldZ(targetCellX, targetCellY));
            Vector3 attackerWorld = new Vector3(unit.WorldX, 0f, unit.WorldZ);
            _combatEffects.PlayAttack(
                unit.Type,
                attackerWorld,
                targetWorld,
                unit.OwnerPlayer);
        }

        private static float GetBuildingEffectHeight(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.MainBase:
                    return 1.8f;
                case BuildingType.Hangar:
                    return 1.4f;
                case BuildingType.Barracks:
                    return 1.2f;
                case BuildingType.ScienceCenter:
                    return 1.3f;
                case BuildingType.Refinery:
                    return 1.0f;
                case BuildingType.Generator:
                    return 0.9f;
                default:
                    return 1.0f;
            }
        }

        private bool IsCellVisibleForEffect(int cellX, int cellY)
        {
            return _fog == null
                || _fog.IsVisible(_activeOwnerPlayer, cellX, cellY);
        }

        private void DeselectView(EntityView view)
        {
            if (!_selectedViews.Remove(view))
            {
                return;
            }

            view.SetSelected(false);
            if (_primaryView == view)
            {
                _primaryView = _selectedViews.Count > 0
                    ? _selectedViews[0]
                    : null;
            }

            UpdatePathLine();
        }

        private void CreateUnitView(in UnitState unit)
        {
            Material bodyMaterial =
                _teamMaterials[unit.OwnerPlayer % _teamMaterials.Count];
            UnitView view = UnitView.Create(
                transform,
                unit.Id,
                unit.Type,
                unit.OwnerPlayer,
                bodyMaterial,
                _selectionMaterial);
            view.UpdateView(unit);
            _unitViews.Add(view);
            _unitViewById.Add(unit.Id, view);
            _lastActivities.Add(unit.Activity);
            _lastAttackCooldowns.Add(unit.AttackCooldown);
        }

        private void RemoveUnitViewAt(int index)
        {
            UnitView view = _unitViews[index];
            bool wasSelected = _selectedViews.Remove(view);
            if (wasSelected)
            {
                view.SetSelected(false);
            }

            if (_primaryView == view)
            {
                _primaryView = _selectedViews.Count > 0
                    ? _selectedViews[0]
                    : null;
            }

            _unitViewById.Remove(view.UnitId);
            _unitViews.RemoveAt(index);
            _lastActivities.RemoveAt(index);
            if (index < _lastAttackCooldowns.Count)
            {
                _lastAttackCooldowns.RemoveAt(index);
            }

            Destroy(view.gameObject);
            UpdatePathLine();
        }

        private void UpdateBuildingViews()
        {
            for (int i = 0; i < World.BuildingCount; i++)
            {
                BuildingState building = World.GetBuildingAt(i);
                if (!building.IsAlive
                    || _buildingViewById.ContainsKey(building.Id))
                {
                    continue;
                }

                AddBuildingView(
                    building.Id,
                    building.Type,
                    building.OwnerPlayer,
                    building.CellX,
                    building.CellY);
            }

            for (int i = _buildingViews.Count - 1; i >= 0; i--)
            {
                BuildingView view = _buildingViews[i];
                if (!World.TryGetBuilding(view.BuildingId, out BuildingState building))
                {
                    _buildingViewById.Remove(view.BuildingId);
                    if (_selectedViews.Remove(view))
                    {
                        view.SetSelected(false);
                        if (_primaryView == view)
                        {
                            _primaryView = _selectedViews.Count > 0
                                ? _selectedViews[0]
                                : null;
                        }
                    }

                    _buildingViews.RemoveAt(i);
                    _lastConstructed.RemoveAt(i);
                    Destroy(view.gameObject);
                    continue;
                }

                view.UpdateConstruction(building);

                bool isVisible = building.OwnerPlayer == _activeOwnerPlayer
                    || _fog == null
                    || _fog.GetState(
                        _activeOwnerPlayer,
                        building.CellX,
                        building.CellY) != FogState.Unexplored;
                if (!isVisible)
                {
                    DeselectView(view);
                }

                view.SetVisible(isVisible);

                if (building.IsConstructed && !_lastConstructed[i])
                {
                    _lastConstructed[i] = true;
                    SimulationDebug.Log(
                        $"Building {building.Id.Index} ({building.Type}) construction complete");
                }
            }
        }

        private void TrackActivities()
        {
            for (int i = 0; i < _unitViews.Count; i++)
            {
                UnitView view = _unitViews[i];
                if (!World.TryGetUnit(view.UnitId, out UnitState unit))
                {
                    continue;
                }

                if (_lastActivities[i] == unit.Activity)
                {
                    continue;
                }

                _lastActivities[i] = unit.Activity;

                switch (unit.Activity)
                {
                    case UnitActivity.Moving:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: moving to ({unit.TargetCellX}, {unit.TargetCellY})");
                        break;
                    case UnitActivity.MovingToDig:
                        int digX = unit.DigCellX >= 0
                            ? unit.DigCellX
                            : unit.TargetCellX;
                        int digY = unit.DigCellY >= 0
                            ? unit.DigCellY
                            : unit.TargetCellY;
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: moving to dig ({digX}, {digY})");
                        break;
                    case UnitActivity.Digging:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: digging ({unit.DigCellX}, {unit.DigCellY})");
                        break;
                    case UnitActivity.MovingToBuild:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: moving to build ({unit.Order.CellX}, {unit.Order.CellY})");
                        break;
                    case UnitActivity.Building:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: building ({unit.Order.CellX}, {unit.Order.CellY})");
                        break;
                    case UnitActivity.MovingToAttack:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: moving to attack ({unit.TargetCellX}, {unit.TargetCellY})");
                        break;
                    case UnitActivity.Attacking:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: attacking ({unit.TargetCellX}, {unit.TargetCellY})");
                        break;
                    case UnitActivity.Idle:
                        SimulationDebug.Log(
                            $"Unit {unit.Id.Index}: idle at ({unit.CellX}, {unit.CellY})");
                        break;
                }
            }
        }

        private void DrainEvents()
        {
            SimEventQueue events = _bootstrap.Events;
            while (events.TryDequeue(out SimEvent simEvent))
            {
                if (simEvent.Type == SimEventType.CellDug)
                {
                    SimulationDebug.Log(
                        $"Unit {simEvent.Entity.Index}: dug {(TerrainCellType)simEvent.Value} at ({simEvent.CellX}, {simEvent.CellY})");
                }
                else if (simEvent.Type == SimEventType.UnitDied)
                {
                    SimulationDebug.Log(
                        $"Unit {simEvent.Entity.Index} (P{simEvent.Value + 1}) died at ({simEvent.CellX}, {simEvent.CellY})");
                    if (_combatEffects != null
                        && IsCellVisibleForEffect(simEvent.CellX, simEvent.CellY))
                    {
                        Vector3 deathPosition;
                        if (_unitViewById.TryGetValue(
                                simEvent.Entity,
                                out UnitView deadView)
                            && deadView != null)
                        {
                            deathPosition = deadView.GetEffectCenter();
                        }
                        else
                        {
                            deathPosition = new Vector3(
                                Grid.CellToWorldX(simEvent.CellX, simEvent.CellY),
                                1.1f,
                                Grid.CellToWorldZ(simEvent.CellX, simEvent.CellY));
                        }

                        _combatEffects.PlayUnitDeath(deathPosition);
                    }
                }
                else if (simEvent.Type == SimEventType.BuildingDestroyed)
                {
                    BuildingType destroyedType = (BuildingType)simEvent.Value;
                    SimulationDebug.Log(
                        $"Building {simEvent.Entity.Index} ({destroyedType}) destroyed at ({simEvent.CellX}, {simEvent.CellY})");
                    if (_combatEffects != null
                        && IsCellVisibleForEffect(simEvent.CellX, simEvent.CellY))
                    {
                        Vector3 explosionPosition;
                        if (_buildingViewById.TryGetValue(
                                simEvent.Entity,
                                out BuildingView destroyedView)
                            && destroyedView != null)
                        {
                            explosionPosition = destroyedView.transform.position;
                        }
                        else
                        {
                            explosionPosition = new Vector3(
                                Grid.CellToWorldX(simEvent.CellX, simEvent.CellY),
                                0f,
                                Grid.CellToWorldZ(simEvent.CellX, simEvent.CellY));
                        }

                        explosionPosition.y = GetBuildingEffectHeight(destroyedType);
                        _combatEffects.PlayBuildingDestroyed(
                            explosionPosition,
                            destroyedType);
                    }
                }
                else if (simEvent.Type == SimEventType.MatchEnded)
                {
                    SimulationDebug.Log($"MATCH OVER: P{simEvent.Value + 1} wins");
                }
            }
        }

        private void UpdatePathLine()
        {
            if (_pathLine == null || _primaryView == null)
            {
                if (_pathLine != null)
                {
                    _pathLine.enabled = false;
                }

                return;
            }

            if (!(_primaryView is UnitView primaryUnit)
                || !World.TryGetUnit(primaryUnit.UnitId, out UnitState unit))
            {
                _pathLine.enabled = false;
                return;
            }

            IReadOnlyList<TerrainPathStep> path;
            switch (unit.Activity)
            {
                case UnitActivity.Moving:
                    path = _movementSystem.Paths.ReadOnlyPath(unit.Id);
                    break;
                case UnitActivity.MovingToDig:
                case UnitActivity.Digging:
                    path = _digSystem.Paths.ReadOnlyPath(unit.Id);
                    break;
                default:
                    _pathLine.enabled = false;
                    return;
            }

            if (path.Count == 0)
            {
                _pathLine.enabled = false;
                return;
            }

            TerrainGrid grid = Grid;
            _pathLine.enabled = true;
            _pathLine.positionCount = path.Count;

            for (int i = 0; i < path.Count; i++)
            {
                TerrainPathStep step = path[i];
                _pathLine.SetPosition(
                    i,
                    new Vector3(
                        grid.CellToWorldX(step.X, step.Y),
                        0.35f,
                        grid.CellToWorldZ(step.X, step.Y)));
            }
        }

        private TerrainGenerationConfig CreateConfig()
        {
            return new TerrainGenerationConfig
            {
                Seed = _seed,
                PlayerCount = _playerCount,
                Width = _width,
                Height = _height,
                CellSize = _cellSize,
                ChunkSize = _chunkSize,
                CavityRadius = _cavityRadius,
                BorderThickness = _borderThickness,
                GoldVeinsPerPlayer = _goldVeins,
                MetalVeinsPerPlayer = _metalVeins,
                VeinClusterSize = _veinClusterSize,
                ExtraVeinClustersPerPlayer = _extraVeinClusters,
                ExtraCavitiesPerPlayer = _extraCavities,
                ExtraCavityMinRadius = _extraCavityMinRadius,
                ExtraCavityMaxRadius = _extraCavityMaxRadius,
                CentralCavityRadius = _centralCavityRadius
            };
        }

        private static Material CreateFallbackTerrainMaterial()
        {
            Shader shader = Shader.Find("PvpRts/TerrainVertexColor");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            return new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
        }

        private static Material CreateColoredMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            return material;
        }

        private static void DestroySafe(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}

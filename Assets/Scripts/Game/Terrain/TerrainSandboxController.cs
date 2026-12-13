using System.Collections.Generic;
using PvpRts.Core.Terrain;
using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Песочница: генерация карты, чанковый рендер, рабочие, приказы и путь.
    /// </summary>
    public sealed class TerrainSandboxController : MonoBehaviour
    {
        [SerializeField] private int _seed = 12345;
        [SerializeField] private int _playerCount = 2;
        [SerializeField] private int _width = 128;
        [SerializeField] private int _height = 128;
        [SerializeField] private float _cellSize = 4f;
        [SerializeField] private int _chunkSize = 32;
        [SerializeField] private int _cavityRadius = 10;
        [SerializeField] private int _borderThickness = 2;
        [SerializeField] private int _goldVeins = 2;
        [SerializeField] private int _metalVeins = 2;
        [SerializeField] private int _veinClusterSize = 12;
        [SerializeField] private int _extraVeinClusters = 5;
        [SerializeField] private int _extraCavities = 3;
        [SerializeField] private int _extraCavityMinRadius = 2;
        [SerializeField] private int _extraCavityMaxRadius = 14;
        [SerializeField] private int _centralCavityRadius = 8;
        [SerializeField] private bool _singleWorker;
        [SerializeField] private Material _terrainMaterial;

        private readonly List<WorkerView> _workerViews = new List<WorkerView>();
        private readonly List<Material> _teamMaterials = new List<Material>();
        private readonly List<WorkerAction> _lastActions = new List<WorkerAction>();
        private TerrainChunkRenderer _chunkRenderer;
        private TerrainSandbox _sandbox;
        private LineRenderer _pathLine;
        private LineRenderer _digDragLine;
        private Material _pathMaterial;
        private TerrainDigOverlay _digOverlay;
        private TerrainDigOverlay _digPreviewOverlay;
        private TerrainDigOverlay _cancelPreviewOverlay;
        private readonly List<int> _designationBuffer = new List<int>();
        private readonly List<int> _dragPreviewBuffer = new List<int>();
        private readonly List<int> _cancelPreviewBuffer = new List<int>();
        private int _lastDesignationVersion = -1;
        private WorkerView _selectedView;
        private float _accumulator;
        private bool _initialized;

        public TerrainSandbox Sandbox
        {
            get { return _sandbox; }
        }

        public TerrainGrid Grid
        {
            get { return _sandbox != null ? _sandbox.Grid : null; }
        }

        public TerrainMap Map
        {
            get { return _sandbox != null ? _sandbox.Map : null; }
        }

        public WorkerState SelectedWorker
        {
            get { return _selectedView != null ? _selectedView.Worker : null; }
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

        public void SetSingleWorker(bool singleWorker)
        {
            _singleWorker = singleWorker;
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

            _accumulator += Time.deltaTime;
            int steps = 0;
            while (_accumulator >= TerrainSandbox.FixedDelta && steps < 5)
            {
                _sandbox.Tick();
                _accumulator -= TerrainSandbox.FixedDelta;
                steps++;
            }

            _chunkRenderer.RefreshDirtyChunks(2, 0);
            TrackWorkerActions();
            UpdateWorkerViews();
            UpdatePathLine();
            RefreshDigOverlayIfNeeded();
        }

        private void OnDestroy()
        {
            _digOverlay?.Dispose();
            _digPreviewOverlay?.Dispose();
            _cancelPreviewOverlay?.Dispose();

            if (_sandbox != null)
            {
                _sandbox.CellDug -= OnCellDug;
            }

            _chunkRenderer?.Dispose();

            for (int i = 0; i < _teamMaterials.Count; i++)
            {
                DestroySafe(_teamMaterials[i]);
            }

            DestroySafe(_pathMaterial);
        }

        public void SelectWorker(WorkerView view)
        {
            if (_selectedView == view)
            {
                return;
            }

            if (_selectedView != null)
            {
                _selectedView.SetSelected(false);
            }

            _selectedView = view;
            if (_selectedView != null)
            {
                _selectedView.SetSelected(true);
                SandboxDebug.Log(
                    $"Selected worker {_selectedView.Worker.Id} (P{_selectedView.Worker.Team + 1})");
            }
            else
            {
                SandboxDebug.Log("Selection cleared");
            }

            UpdatePathLine();
        }

        public void ClearSelection()
        {
            SelectWorker(null);
        }

        public bool IssueMove(Vector3 worldPoint)
        {
            if (_selectedView == null)
            {
                SandboxDebug.Warn("MOVE ignored: no selected worker");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                SandboxDebug.Warn("MOVE ignored: point is outside the map");
                return false;
            }

            WorkerState worker = _selectedView.Worker;
            SandboxDebug.Log($"MOVE worker {worker.Id} -> cell ({cellX}, {cellY})");

            bool issued = _sandbox.MoveWorker(worker.Id, cellX, cellY);
            if (issued)
            {
                SandboxDebug.Log(
                    $"  accepted: path {worker.CurrentPath.Count} cells, action {worker.Action}");
            }
            else
            {
                SandboxDebug.Warn("  rejected: target is blocked or unreachable");
            }

            UpdatePathLine();
            return issued;
        }

        public bool IssueDig(Vector3 worldPoint)
        {
            if (_selectedView == null)
            {
                SandboxDebug.Warn("DIG ignored: no selected worker");
                return false;
            }

            if (!TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                SandboxDebug.Warn("DIG ignored: point is outside the map");
                return false;
            }

            TerrainGrid grid = Grid;
            TerrainCellType cell = grid.GetCell(cellX, cellY);
            SandboxDebug.Log($"DIG worker {_selectedView.Worker.Id} -> cell ({cellX}, {cellY}) [{cell}]");

            bool issued = _sandbox.DigWorker(_selectedView.Worker.Id, cellX, cellY);
            if (issued)
            {
                SandboxDebug.Log(
                    $"  accepted: path {_selectedView.Worker.CurrentPath.Count} cells, action {_selectedView.Worker.Action}");
            }
            else
            {
                SandboxDebug.Warn("  rejected: not diggable or no walkable approach");
            }

            UpdatePathLine();
            return issued;
        }

        public int DesignateDigArea(int startX, int startY, int endX, int endY)
        {
            HideDigDrag();
            int added = _sandbox.DesignateDigArea(startX, startY, endX, endY);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();

            SandboxDebug.Log(
                $"Dig designation: +{added} cells, {_sandbox.DesignationCount} total");

            if (added == 0)
            {
                SandboxDebug.Warn("Dig designation: no diggable cells in the selected area");
            }

            return added;
        }

        public void ShowDigDrag(int startX, int startY, int endX, int endY)
        {
            if (_digDragLine == null || Grid == null)
            {
                return;
            }

            int minX = Mathf.Min(startX, endX);
            int maxX = Mathf.Max(startX, endX);
            int minY = Mathf.Min(startY, endY);
            int maxY = Mathf.Max(startY, endY);
            TerrainGrid grid = Grid;

            _dragPreviewBuffer.Clear();
            float maxHeight = 0f;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!grid.InBounds(x, y))
                    {
                        continue;
                    }

                    TerrainCellType type = grid.GetCell(x, y);
                    maxHeight = Mathf.Max(maxHeight, TerrainPreviewHeights.GetTopHeight(type));

                    if (grid.IsDiggable(x, y))
                    {
                        _dragPreviewBuffer.Add(grid.IndexOf(x, y));
                    }
                }
            }

            _digPreviewOverlay.Refresh(grid, _dragPreviewBuffer);

            GetCellRangeWorldBounds(
                grid,
                minX,
                minY,
                maxX,
                maxY,
                out float x0,
                out float x1,
                out float z0,
                out float z1);
            float height = maxHeight + 0.18f;

            _digDragLine.positionCount = 4;
            _digDragLine.SetPosition(0, new Vector3(x0, height, z0));
            _digDragLine.SetPosition(1, new Vector3(x0, height, z1));
            _digDragLine.SetPosition(2, new Vector3(x1, height, z1));
            _digDragLine.SetPosition(3, new Vector3(x1, height, z0));
            _digDragLine.enabled = true;
        }

        public void HideDigDrag()
        {
            if (_digDragLine != null)
            {
                _digDragLine.enabled = false;
            }

            _digPreviewOverlay?.Clear();
        }

        public int CancelDigArea(int startX, int startY, int endX, int endY)
        {
            HideCancelDrag();
            int removed = _sandbox.CancelDesignationArea(startX, startY, endX, endY);
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();

            SandboxDebug.Log(
                $"Dig cancellation: -{removed} cells, {_sandbox.DesignationCount} total");

            return removed;
        }

        public int CancelAllDig()
        {
            HideCancelDrag();
            HideDigDrag();
            int removed = _sandbox.CancelAllDesignations();
            _lastDesignationVersion = -1;
            RefreshDigOverlayIfNeeded();

            SandboxDebug.Log(
                $"Dig cancellation: -{removed} cells, all pending cleared");

            return removed;
        }

        public void ShowCancelDrag(int startX, int startY, int endX, int endY)
        {
            if (_digDragLine == null || Grid == null || _sandbox == null)
            {
                return;
            }

            int minX = Mathf.Min(startX, endX);
            int maxX = Mathf.Max(startX, endX);
            int minY = Mathf.Min(startY, endY);
            int maxY = Mathf.Max(startY, endY);
            TerrainGrid grid = Grid;

            _sandbox.CopyDesignatedCells(_designationBuffer);
            _cancelPreviewBuffer.Clear();
            for (int i = 0; i < _designationBuffer.Count; i++)
            {
                int cell = _designationBuffer[i];
                int x = cell % grid.Width;
                int y = cell / grid.Width;
                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                {
                    _cancelPreviewBuffer.Add(cell);
                }
            }

            _cancelPreviewOverlay.Refresh(grid, _cancelPreviewBuffer);

            float maxHeight = 0f;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (grid.InBounds(x, y))
                    {
                        maxHeight = Mathf.Max(
                            maxHeight,
                            TerrainPreviewHeights.GetTopHeight(grid.GetCell(x, y)));
                    }
                }
            }

            GetCellRangeWorldBounds(
                grid,
                minX,
                minY,
                maxX,
                maxY,
                out float x0,
                out float x1,
                out float z0,
                out float z1);
            float height = maxHeight + 0.18f;

            _digDragLine.positionCount = 4;
            _digDragLine.SetPosition(0, new Vector3(x0, height, z0));
            _digDragLine.SetPosition(1, new Vector3(x0, height, z1));
            _digDragLine.SetPosition(2, new Vector3(x1, height, z1));
            _digDragLine.SetPosition(3, new Vector3(x1, height, z0));
            _digDragLine.enabled = true;
        }

        public void HideCancelDrag()
        {
            if (_digDragLine != null)
            {
                _digDragLine.enabled = false;
            }

            _cancelPreviewOverlay?.Clear();
        }

        private void RefreshDigOverlayIfNeeded()
        {
            if (_sandbox == null || _digOverlay == null)
            {
                return;
            }

            if (_lastDesignationVersion == _sandbox.DesignationVersion)
            {
                return;
            }

            _lastDesignationVersion = _sandbox.DesignationVersion;
            _sandbox.CopyDesignatedCells(_designationBuffer);
            _digOverlay.Refresh(Grid, _designationBuffer);
        }

        public bool TryGetCell(Vector3 worldPoint, out int cellX, out int cellY)
        {
            TerrainGrid grid = Grid;
            grid.WorldToCell(worldPoint.x, worldPoint.z, out cellX, out cellY);
            return grid.InBounds(cellX, cellY);
        }

        private static void GetCellRangeWorldBounds(
            TerrainGrid grid,
            int minX,
            int minY,
            int maxX,
            int maxY,
            out float x0,
            out float x1,
            out float z0,
            out float z1)
        {
            float minCenterX = Mathf.Min(
                grid.CellToWorldX(minX, minY),
                grid.CellToWorldX(minX, maxY));
            float maxCenterX = Mathf.Max(
                grid.CellToWorldX(maxX, minY),
                grid.CellToWorldX(maxX, maxY));
            float minCenterZ = Mathf.Min(
                grid.CellToWorldZ(minX, minY),
                grid.CellToWorldZ(maxX, minY));
            float maxCenterZ = Mathf.Max(
                grid.CellToWorldZ(minX, maxY),
                grid.CellToWorldZ(maxX, maxY));
            float margin = grid.CellSize;

            x0 = minCenterX - margin;
            x1 = maxCenterX + margin;
            z0 = minCenterZ - margin;
            z1 = maxCenterZ + margin;
        }

        private void Initialize()
        {
            SandboxDebug.Log(
                $"Generating map: seed={_seed}, {_width}x{_height}, cell={_cellSize}m, players={_playerCount}");

            TerrainMap map = new TerrainGenerator(CreateConfig()).Generate();
            _sandbox = new TerrainSandbox(map);
            _sandbox.CellDug += OnCellDug;

            SandboxDebug.Log(
                $"Map ready: {map.Spawns.Count} spawns, {map.Grid.CellCount} cells");

            for (int i = 0; i < map.Spawns.Count; i++)
            {
                TerrainSpawn spawn = map.Spawns[i];
                SandboxDebug.Log(
                    $"Spawn P{spawn.PlayerIndex + 1}: cell ({spawn.CellX}, {spawn.CellY}), world ({spawn.WorldX:0}, {spawn.WorldY:0})");
            }

            if (_terrainMaterial == null)
            {
                _terrainMaterial = CreateFallbackTerrainMaterial();
            }

            _chunkRenderer = new TerrainChunkRenderer();
            _chunkRenderer.Initialize(map.Grid, _terrainMaterial, transform, null);

            CreateTeamMaterials();
            CreateSpawnPads(map);
            SpawnWorkers(map);
            CreatePathLine();
            CreateDigDragLine();

            _digOverlay = new TerrainDigOverlay();
            _digOverlay.Initialize(transform, new Color32(255, 110, 40, 255), 0.08f);
            _digPreviewOverlay = new TerrainDigOverlay();
            _digPreviewOverlay.Initialize(transform, new Color32(255, 235, 140, 255), 0.16f);
            _cancelPreviewOverlay = new TerrainDigOverlay();
            _cancelPreviewOverlay.Initialize(transform, new Color32(255, 80, 60, 255), 0.16f);

            if (_workerViews.Count > 0)
            {
                SelectWorker(_workerViews[0]);
            }

            _initialized = true;
            SandboxDebug.Log("Sandbox initialized");
        }

        private void SpawnWorkers(TerrainMap map)
        {
            int count = _singleWorker ? Mathf.Min(1, map.Spawns.Count) : map.Spawns.Count;
            for (int i = 0; i < count; i++)
            {
                TerrainSpawn spawn = map.Spawns[i];
                WorkerState worker = _sandbox.SpawnWorker(
                    spawn.PlayerIndex,
                    spawn.CellX,
                    spawn.CellY);

                Color teamColor = TerrainPreviewPalette.GetSpawnColor(spawn.PlayerIndex);
                Color bodyColor = Color.Lerp(teamColor, Color.white, 0.55f);
                Material bodyMaterial = CreateColoredMaterial(bodyColor);
                _teamMaterials.Add(bodyMaterial);
                _workerViews.Add(WorkerView.Create(transform, worker, bodyMaterial));
                _lastActions.Add(worker.Action);

                SandboxDebug.Log(
                    $"Spawned worker {worker.Id} (P{spawn.PlayerIndex + 1}) at ({spawn.CellX}, {spawn.CellY})");
            }
        }

        private void CreateSpawnPads(TerrainMap map)
        {
            int count = _singleWorker ? Mathf.Min(1, map.Spawns.Count) : map.Spawns.Count;
            for (int i = 0; i < count; i++)
            {
                TerrainSpawn spawn = map.Spawns[i];
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = $"Spawn Pad P{spawn.PlayerIndex + 1}";
                pad.transform.SetParent(transform, false);
                pad.transform.position = new Vector3(
                    map.Grid.CellToWorldX(spawn.CellX, spawn.CellY),
                    0.05f,
                    map.Grid.CellToWorldZ(spawn.CellX, spawn.CellY));
                pad.transform.localScale = new Vector3(
                    map.Grid.CellSize * 5f,
                    0.1f,
                    map.Grid.CellSize * 5f);

                Collider padCollider = pad.GetComponent<Collider>();
                if (padCollider != null)
                {
                    Destroy(padCollider);
                }

                MeshRenderer renderer = pad.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = _teamMaterials[spawn.PlayerIndex % _teamMaterials.Count];
                }
            }
        }

        private void CreateTeamMaterials()
        {
            for (int i = 0; i < 4; i++)
            {
                Color color = TerrainPreviewPalette.GetSpawnColor(i);
                _teamMaterials.Add(CreateColoredMaterial(color));
            }
        }

        private void CreatePathLine()
        {
            var lineObject = new GameObject("Worker Path");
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
            var lineObject = new GameObject("Dig Drag");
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

        private void UpdateWorkerViews()
        {
            for (int i = 0; i < _workerViews.Count; i++)
            {
                _workerViews[i].UpdateView();
            }
        }

        private void TrackWorkerActions()
        {
            IReadOnlyList<WorkerState> workers = _sandbox.Workers;

            for (int i = 0; i < workers.Count; i++)
            {
                WorkerState worker = workers[i];
                if (i >= _lastActions.Count)
                {
                    _lastActions.Add(worker.Action);
                    continue;
                }

                if (worker.Action == _lastActions[i])
                {
                    continue;
                }

                _lastActions[i] = worker.Action;

                switch (worker.Action)
                {
                    case WorkerAction.Moving:
                        SandboxDebug.Log(
                            $"Worker {worker.Id}: moving, path {worker.CurrentPath.Count} cells");
                        break;
                    case WorkerAction.MovingToDig:
                        int digX = worker.DigCellX >= 0
                            ? worker.DigCellX
                            : worker.TargetCellX;
                        int digY = worker.DigCellY >= 0
                            ? worker.DigCellY
                            : worker.TargetCellY;
                        SandboxDebug.Log(
                            $"Worker {worker.Id}: moving to dig cell ({digX}, {digY})");
                        break;
                    case WorkerAction.Digging:
                        SandboxDebug.Log(
                            $"Worker {worker.Id}: digging cell ({worker.DigCellX}, {worker.DigCellY})");
                        break;
                    case WorkerAction.Idle:
                        SandboxDebug.Log(
                            $"Worker {worker.Id}: idle at ({worker.CellX}, {worker.CellY})");
                        break;
                }
            }
        }

        private void OnCellDug(WorkerState worker, TerrainCellType cell)
        {
            SandboxDebug.Log(
                $"Worker {worker.Id}: dug {cell} at ({worker.DigCellX}, {worker.DigCellY})");
        }

        private void UpdatePathLine()
        {
            if (_pathLine == null)
            {
                return;
            }

            WorkerState worker = SelectedWorker;
            if (worker == null
                || worker.Action == WorkerAction.Idle
                || worker.CurrentPath.Count == 0)
            {
                _pathLine.enabled = false;
                return;
            }

            TerrainGrid grid = Grid;
            IReadOnlyList<TerrainPathStep> path = worker.CurrentPath;
            _pathLine.enabled = true;
            _pathLine.positionCount = path.Count;

            for (int i = 0; i < path.Count; i++)
            {
                _pathLine.SetPosition(
                    i,
                    new Vector3(
                        grid.CellToWorldX(path[i].X, path[i].Y),
                        0.35f,
                        grid.CellToWorldZ(path[i].X, path[i].Y)));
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

            var material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            return material;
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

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
        [SerializeField] private float _cellSize = 2f;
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
        private TerrainChunkRenderer _chunkRenderer;
        private TerrainSandbox _sandbox;
        private LineRenderer _pathLine;
        private Material _pathMaterial;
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
            get { return Mathf.Min(_width, _height) * _cellSize; }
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

            float originX = -_width * _cellSize * 0.5f;
            float originZ = -_height * _cellSize * 0.5f;
            return new Vector3(
                originX + (cellX + 0.5f) * _cellSize,
                0f,
                originZ + (cellY + 0.5f) * _cellSize);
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

            _chunkRenderer.RefreshDirtyChunks(2);
            UpdateWorkerViews();
            UpdatePathLine();
        }

        private void OnDestroy()
        {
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
            }

            UpdatePathLine();
        }

        public void ClearSelection()
        {
            SelectWorker(null);
        }

        public bool IssueMove(Vector3 worldPoint)
        {
            if (_selectedView == null || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                return false;
            }

            bool issued = _sandbox.MoveWorker(_selectedView.Worker.Id, cellX, cellY);
            UpdatePathLine();
            return issued;
        }

        public bool IssueDig(Vector3 worldPoint)
        {
            if (_selectedView == null || !TryGetCell(worldPoint, out int cellX, out int cellY))
            {
                return false;
            }

            bool issued = _sandbox.DigWorker(_selectedView.Worker.Id, cellX, cellY);
            UpdatePathLine();
            return issued;
        }

        private bool TryGetCell(Vector3 worldPoint, out int cellX, out int cellY)
        {
            TerrainGrid grid = Grid;
            cellX = grid.WorldToCellX(worldPoint.x);
            cellY = grid.WorldToCellY(worldPoint.z);
            return grid.InBounds(cellX, cellY);
        }

        private void Initialize()
        {
            TerrainMap map = new TerrainGenerator(CreateConfig()).Generate();
            _sandbox = new TerrainSandbox(map);

            if (_terrainMaterial == null)
            {
                _terrainMaterial = CreateFallbackTerrainMaterial();
            }

            _chunkRenderer = new TerrainChunkRenderer();
            _chunkRenderer.Initialize(map.Grid, _terrainMaterial, transform);

            CreateTeamMaterials();
            CreateSpawnPads(map);
            SpawnWorkers(map);
            CreatePathLine();

            if (_workerViews.Count > 0)
            {
                SelectWorker(_workerViews[0]);
            }

            _initialized = true;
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
                _workerViews.Add(WorkerView.Create(transform, worker, bodyMaterial));            }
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
                    map.Grid.CellToWorldX(spawn.CellX),
                    0.05f,
                    map.Grid.CellToWorldY(spawn.CellY));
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

        private void UpdateWorkerViews()
        {
            for (int i = 0; i < _workerViews.Count; i++)
            {
                _workerViews[i].UpdateView();
            }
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
                        grid.CellToWorldX(path[i].X),
                        0.35f,
                        grid.CellToWorldY(path[i].Y)));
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

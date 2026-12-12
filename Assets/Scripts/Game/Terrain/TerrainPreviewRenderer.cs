using PvpRts.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Собирает превью карты в Edit Mode и Play Mode: генерирует TerrainMap,
    /// строит меш и держит его в MeshFilter. Работает без запуска игры.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TerrainPreviewRenderer : MonoBehaviour
    {
        [SerializeField] private int _seed = 12345;
        [SerializeField] private int _playerCount = 2;
        [SerializeField] private int _width = 128;
        [SerializeField] private int _height = 128;
        [SerializeField] private float _cellSize = 2f;
        [SerializeField] private int _chunkSize = 32;
        [SerializeField] private int _cavityRadius = 7;
        [SerializeField] private int _borderThickness = 2;
        [SerializeField] private int _goldVeinsPerPlayer = 2;
        [SerializeField] private int _metalVeinsPerPlayer = 2;
        [SerializeField] private int _veinClusterSize = 12;
        [SerializeField] private int _extraVeinClustersPerPlayer = 5;
        [SerializeField] private int _extraCavitiesPerPlayer = 3;
        [SerializeField] private int _extraCavityMinRadius = 2;
        [SerializeField] private int _extraCavityMaxRadius = 14;
        [SerializeField] private int _centralCavityRadius = 8;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Material _fallbackMaterial;
        private TerrainMap _map;
        private int _lastHash;
#if UNITY_EDITOR
        private bool _rebuildQueued;
#endif

        public TerrainMap Map
        {
            get { return _map; }
        }

        private void OnEnable()
        {
            EnsureComponents();
            RebuildIfNeeded(true);
        }

        private void OnValidate()
        {
            EnsureComponents();
#if UNITY_EDITOR
            if (_rebuildQueued)
            {
                return;
            }

            _rebuildQueued = true;
            UnityEditor.EditorApplication.delayCall += RebuildDeferred;
#else
            RebuildIfNeeded(true);
#endif
        }

#if UNITY_EDITOR
        private void RebuildDeferred()
        {
            _rebuildQueued = false;
            if (this == null)
            {
                return;
            }

            RebuildIfNeeded(false);
        }
#endif

        private void OnDisable()
        {
            ReleaseMesh();
            ReleaseFallbackMaterial();
        }

        public void Configure(TerrainGenerationConfig config)
        {
            if (config == null)
            {
                throw new System.ArgumentNullException(nameof(config));
            }

            _seed = config.Seed;
            _playerCount = config.PlayerCount;
            _width = config.Width;
            _height = config.Height;
            _cellSize = config.CellSize;
            _chunkSize = config.ChunkSize;
            _cavityRadius = config.CavityRadius;
            _borderThickness = config.BorderThickness;
            _goldVeinsPerPlayer = config.GoldVeinsPerPlayer;
            _metalVeinsPerPlayer = config.MetalVeinsPerPlayer;
            _veinClusterSize = config.VeinClusterSize;
            _extraVeinClustersPerPlayer = config.ExtraVeinClustersPerPlayer;
            _extraCavitiesPerPlayer = config.ExtraCavitiesPerPlayer;
            _extraCavityMinRadius = config.ExtraCavityMinRadius;
            _extraCavityMaxRadius = config.ExtraCavityMaxRadius;
            _centralCavityRadius = config.CentralCavityRadius;
            RebuildIfNeeded(true);
        }

        public void SetMaterial(Material material)
        {
            EnsureComponents();
            _meshRenderer.sharedMaterial = material;
        }

        [ContextMenu("Regenerate")]
        public void Regenerate()
        {
            RebuildIfNeeded(true);
        }

        private void RebuildIfNeeded(bool force)
        {
            EnsureComponents();

            int hash = ComputeHash();
            if (!force && hash == _lastHash && _mesh != null)
            {
                return;
            }

            _lastHash = hash;

            try
            {
                TerrainGenerationConfig config = CreateConfig();
                _map = new TerrainGenerator(config).Generate();
                TerrainValidationResult validation = TerrainValidator.Validate(_map, config.PlayerCount);
                if (!validation.IsValid)
                {
                    Debug.LogError("Terrain preview validation failed:\n" + validation, this);
                }

                ReleaseMesh();
                _mesh = TerrainMeshBuilder.Build(_map);
                _mesh.hideFlags = HideFlags.DontSave;
                _meshFilter.sharedMesh = _mesh;

                if (_meshRenderer.sharedMaterial == null)
                {
                    _meshRenderer.sharedMaterial = EnsureFallbackMaterial();
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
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
                GoldVeinsPerPlayer = _goldVeinsPerPlayer,
                MetalVeinsPerPlayer = _metalVeinsPerPlayer,
                VeinClusterSize = _veinClusterSize,
                ExtraVeinClustersPerPlayer = _extraVeinClustersPerPlayer,
                ExtraCavitiesPerPlayer = _extraCavitiesPerPlayer,
                ExtraCavityMinRadius = _extraCavityMinRadius,
                ExtraCavityMaxRadius = _extraCavityMaxRadius,
                CentralCavityRadius = _centralCavityRadius
            };
        }

        private int ComputeHash()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + _seed;
                hash = hash * 31 + _playerCount;
                hash = hash * 31 + _width;
                hash = hash * 31 + _height;
                hash = hash * 31 + _chunkSize;
                hash = hash * 31 + _cavityRadius;
                hash = hash * 31 + _borderThickness;
                hash = hash * 31 + _goldVeinsPerPlayer;
                hash = hash * 31 + _metalVeinsPerPlayer;
                hash = hash * 31 + _veinClusterSize;
                hash = hash * 31 + _extraVeinClustersPerPlayer;
                hash = hash * 31 + _extraCavitiesPerPlayer;
                hash = hash * 31 + _extraCavityMinRadius;
                hash = hash * 31 + _extraCavityMaxRadius;
                hash = hash * 31 + _centralCavityRadius;
                hash = hash * 31 + _cellSize.GetHashCode();
                return hash;
            }
        }

        private void EnsureComponents()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }

            if (_meshFilter == null)
            {
                _meshFilter = gameObject.AddComponent<MeshFilter>();
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = gameObject.AddComponent<MeshRenderer>();
            }

            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
        }

        private void ReleaseMesh()
        {
            if (_meshFilter != null)
            {
                _meshFilter.sharedMesh = null;
            }

            if (_mesh == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_mesh);
            }

            _mesh = null;
        }

        private Material EnsureFallbackMaterial()
        {
            if (_fallbackMaterial != null)
            {
                return _fallbackMaterial;
            }

            Shader shader = Shader.Find("PvpRts/TerrainVertexColor");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                Debug.LogError("Terrain preview shader not found.", this);
                return null;
            }

            _fallbackMaterial = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            return _fallbackMaterial;
        }

        private void ReleaseFallbackMaterial()
        {
            if (_fallbackMaterial == null)
            {
                return;
            }

            if (_meshRenderer != null && _meshRenderer.sharedMaterial == _fallbackMaterial)
            {
                _meshRenderer.sharedMaterial = null;
            }

            if (Application.isPlaying)
            {
                Destroy(_fallbackMaterial);
            }
            else
            {
                DestroyImmediate(_fallbackMaterial);
            }

            _fallbackMaterial = null;
        }
    }
}

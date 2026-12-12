using System;
using PvpRts.Core.Terrain;
using PvpRts.Game.Terrain;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace PvpRts.Editor.Terrain
{
    /// <summary>
    /// Окно предпросмотра: 2D-план карты, параметры генерации и быстрый переход к 3D-сцене.
    /// </summary>
    public sealed class TerrainPreviewWindow : EditorWindow
    {
        private int _seed = 12345;
        private int _playerCount = 2;
        private int _width = 128;
        private int _height = 128;
        private float _cellSize = 4f;
        private int _chunkSize = 32;
        private int _cavityRadius = 10;
        private int _borderThickness = 2;
        private int _goldVeins = 2;
        private int _metalVeins = 2;
        private int _veinClusterSize = 12;
        private int _extraVeinClusters = 5;
        private int _extraCavities = 3;
        private int _extraCavityMinRadius = 2;
        private int _extraCavityMaxRadius = 14;
        private int _centralCavityRadius = 8;

        private Texture2D _preview;
        private TerrainMap _map;
        private TerrainValidationResult _validation;
        private int _openRegions;
        private double _generationMs;
        private string _error;
        private Vector2 _scroll;
        private bool _showSettings = true;

        [MenuItem("Tools/PvpRts/Terrain Preview")]
        public static void Open()
        {
            TerrainPreviewWindow window = GetWindow<TerrainPreviewWindow>("Terrain Preview");
            window.minSize = new Vector2(460f, 620f);
            window.Show();
            window.Regenerate();
        }

        private void OnEnable()
        {
            Regenerate();
        }

        private void OnFocus()
        {
            if (_preview == null)
            {
                Regenerate();
            }
        }

        private void OnDisable()
        {
            ReleasePreviewTexture();
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Terrain Preview", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "2D-план карты. Побочные пещеры процедурные (random walkers), ресурсы — у спавнов, по всей карте и вокруг центра. 3D-сцена: Tools → PvpRts → Rebuild Terrain Preview Scene.",
                MessageType.None);

            EditorGUI.BeginChangeCheck();
            DrawSettings();
            if (EditorGUI.EndChangeCheck())
            {
                Regenerate();
            }

            EditorGUILayout.Space(6f);
            DrawActions();
            EditorGUILayout.Space(6f);
            DrawPreview();
            DrawStats();

            EditorGUILayout.EndScrollView();
        }

        private void DrawSettings()
        {
            _showSettings = EditorGUILayout.Foldout(_showSettings, "Generation", true);
            if (!_showSettings)
            {
                return;
            }

            _seed = EditorGUILayout.IntField("Seed", _seed);
            _playerCount = EditorGUILayout.IntPopup(
                "Players",
                _playerCount,
                new[] { "1", "2", "4" },
                new[] { 1, 2, 4 });

            _width = Mathf.Max(32, EditorGUILayout.IntField("Width (cells)", _width));
            _height = Mathf.Max(32, EditorGUILayout.IntField("Height (cells)", _height));
            _cellSize = Mathf.Max(0.1f, EditorGUILayout.FloatField("Cell size (m)", _cellSize));
            _chunkSize = Mathf.Max(1, EditorGUILayout.IntField("Chunk size", _chunkSize));
            _cavityRadius = EditorGUILayout.IntSlider("Cavity radius", _cavityRadius, 3, 20);
            _borderThickness = EditorGUILayout.IntSlider("Border", _borderThickness, 1, 8);
            _goldVeins = EditorGUILayout.IntSlider("Gold veins / player", _goldVeins, 1, 4);
            _metalVeins = EditorGUILayout.IntSlider("Metal veins / player", _metalVeins, 1, 4);
            _veinClusterSize = EditorGUILayout.IntSlider("Vein cluster size", _veinClusterSize, 4, 30);
            _extraVeinClusters = EditorGUILayout.IntSlider("Extra veins / player", _extraVeinClusters, 0, 8);
            _extraCavities = EditorGUILayout.IntSlider("Extra caves / player", _extraCavities, 0, 6);
            _extraCavityMaxRadius = EditorGUILayout.IntSlider("Cave max radius", _extraCavityMaxRadius, 1, 20);
            _extraCavityMinRadius = EditorGUILayout.IntSlider("Cave min radius", _extraCavityMinRadius, 1, 20);
            if (_extraCavityMinRadius > _extraCavityMaxRadius)
            {
                _extraCavityMinRadius = _extraCavityMaxRadius;
            }

            _centralCavityRadius = EditorGUILayout.IntSlider("Central cave radius", _centralCavityRadius, 0, 20);
        }

        private void DrawActions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Random Seed"))
                {
                    _seed = Random.Range(int.MinValue, int.MaxValue);
                    Regenerate();
                }

                if (GUILayout.Button("Generate"))
                {
                    Regenerate();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open Preview Scene"))
                {
                    try
                    {
                        TerrainPreviewSceneBuilder.OpenPreviewScene();
                    }
                    catch (Exception exception)
                    {
                        _error = exception.Message;
                        Repaint();
                    }
                }

                if (GUILayout.Button("Rebuild Preview Scene"))
                {
                    try
                    {
                        TerrainPreviewSceneBuilder.RebuildScene(CreateConfig());
                    }
                    catch (Exception exception)
                    {
                        _error = exception.Message;
                        Repaint();
                    }
                }
            }
        }

        private void DrawPreview()
        {
            if (_preview == null || _map == null)
            {
                if (!string.IsNullOrEmpty(_error))
                {
                    EditorGUILayout.HelpBox(_error, MessageType.Error);
                }

                return;
            }

            float width = Mathf.Min(position.width - 28f, 300f);
            float height = width * _preview.height / _preview.width;
            Rect rect = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(false));
            GUI.DrawTexture(rect, _preview, ScaleMode.ScaleToFit, false);
            EditorGUILayout.Space(4f);
            DrawLegend();
        }

        private static void DrawLegend()
        {
            EditorGUILayout.BeginHorizontal();
            DrawSwatch("Empty", TerrainPreviewPalette.Empty);
            DrawSwatch("Earth", TerrainPreviewPalette.EarthTop);
            DrawSwatch("Gold", TerrainPreviewPalette.GoldTop);
            DrawSwatch("Metal", TerrainPreviewPalette.MetalTop);
            DrawSwatch("Bedrock", TerrainPreviewPalette.BedrockTop);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < 4; i++)
            {
                DrawSwatch("P" + (i + 1), TerrainPreviewPalette.GetSpawnColor(i));
            }

            EditorGUILayout.EndHorizontal();
        }

        private static void DrawSwatch(string label, Color32 color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUILayout.Box(Texture2D.whiteTexture, GUILayout.Width(12f), GUILayout.Height(12f));
            GUI.color = previous;
            GUILayout.Label(label, GUILayout.Width(56f));
        }

        private void DrawStats()
        {
            if (!string.IsNullOrEmpty(_error))
            {
                EditorGUILayout.HelpBox(_error, MessageType.Error);
            }

            if (_map == null)
            {
                return;
            }

            TerrainGrid grid = _map.Grid;
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Stats", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Grid", $"{grid.Width} × {grid.Height} = {grid.CellCount:N0} hexes");
            EditorGUILayout.LabelField("World", $"{grid.MapWidth:0} × {grid.MapHeight:0} m");
            EditorGUILayout.LabelField("Cell data", $"{grid.CellCount / 1024f:0.0} KB");
            EditorGUILayout.LabelField("Generated", $"{_generationMs:0.0} ms");
            EditorGUILayout.LabelField("Open regions", _openRegions.ToString());

            if (_validation != null)
            {
                if (_validation.IsValid)
                {
                    EditorGUILayout.HelpBox(
                        $"Valid: {_map.Spawns.Count} isolated cavities with starting resources.",
                        MessageType.Info);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        string.Join(Environment.NewLine, _validation.Errors),
                        MessageType.Error);
                }
            }

            for (int i = 0; i < _map.Spawns.Count; i++)
            {
                TerrainSpawn spawn = _map.Spawns[i];
                EditorGUILayout.LabelField(
                    $"P{spawn.PlayerIndex + 1}",
                    $"cell ({spawn.CellX}, {spawn.CellY})  world ({spawn.WorldX:0}, {spawn.WorldY:0})");
            }
        }

        private void Regenerate()
        {
            ReleasePreviewTexture();
            _error = null;

            try
            {
                TerrainGenerationConfig config = CreateConfig();
                var stopwatch = Stopwatch.StartNew();
                _map = new TerrainGenerator(config).Generate();
                stopwatch.Stop();

                _generationMs = stopwatch.Elapsed.TotalMilliseconds;
                _validation = TerrainValidator.Validate(_map, config.PlayerCount);
                _openRegions = TerrainTopology.CountOpenRegions(_map.Grid);
                _preview = BuildPreviewTexture(_map);
            }
            catch (Exception exception)
            {
                _map = null;
                _validation = null;
                _openRegions = 0;
                _error = exception.Message;
            }

            Repaint();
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

        private static Texture2D BuildPreviewTexture(TerrainMap map)
        {
            TerrainGrid grid = map.Grid;
            const int pixelsPerCell = 3;
            int textureWidth = Mathf.Max(
                1,
                Mathf.CeilToInt(grid.MapWidth / grid.CellSize * pixelsPerCell));
            int textureHeight = Mathf.Max(
                1,
                Mathf.CeilToInt(grid.MapHeight / grid.CellSize * pixelsPerCell));

            var texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false)
            {
                name = "Terrain Preview Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[textureWidth * textureHeight];
            float minX = grid.OriginX - TerrainHex.Sqrt3 * 0.5f * grid.CellSize;
            float minZ = grid.OriginY - grid.CellSize;
            float stepX = grid.MapWidth / textureWidth;
            float stepZ = grid.MapHeight / textureHeight;

            for (int py = 0; py < textureHeight; py++)
            {
                float worldZ = minZ + (py + 0.5f) * stepZ;
                int row = py * textureWidth;

                for (int px = 0; px < textureWidth; px++)
                {
                    float worldX = minX + (px + 0.5f) * stepX;
                    grid.WorldToCell(worldX, worldZ, out int x, out int y);
                    pixels[row + px] = grid.InBounds(x, y)
                        ? TerrainPreviewPalette.GetPreviewColor(grid.GetCell(x, y))
                        : TerrainPreviewPalette.BedrockTop;
                }
            }

            int spawnRadius = Mathf.Max(2, pixelsPerCell);
            for (int i = 0; i < map.Spawns.Count; i++)
            {
                TerrainSpawn spawn = map.Spawns[i];
                Color32 color = TerrainPreviewPalette.GetSpawnColor(spawn.PlayerIndex);
                int centerX = Mathf.RoundToInt(
                    (grid.CellToWorldX(spawn.CellX, spawn.CellY) - minX) / stepX);
                int centerY = Mathf.RoundToInt(
                    (grid.CellToWorldZ(spawn.CellX, spawn.CellY) - minZ) / stepZ);

                for (int dy = -spawnRadius; dy <= spawnRadius; dy++)
                {
                    for (int dx = -spawnRadius; dx <= spawnRadius; dx++)
                    {
                        if (dx * dx + dy * dy > spawnRadius * spawnRadius)
                        {
                            continue;
                        }

                        int px = centerX + dx;
                        int py = centerY + dy;
                        if (px < 0 || py < 0 || px >= textureWidth || py >= textureHeight)
                        {
                            continue;
                        }

                        pixels[py * textureWidth + px] = color;
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void ReleasePreviewTexture()
        {
            if (_preview == null)
            {
                return;
            }

            DestroyImmediate(_preview);
            _preview = null;
        }
    }
}

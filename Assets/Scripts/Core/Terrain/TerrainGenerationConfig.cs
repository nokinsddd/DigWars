namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Параметры генерации карты. В игре заполняется из ScriptableObject.
    /// </summary>
    public sealed class TerrainGenerationConfig
    {
        public int Width { get; set; } = 128;
        public int Height { get; set; } = 128;
        public float CellSize { get; set; } = 2f;
        public int ChunkSize { get; set; } = 32;
        public int Seed { get; set; } = 12345;
        public int PlayerCount { get; set; } = 2;

        public int CavityRadius { get; set; } = 7;
        public int BorderThickness { get; set; } = 2;

        public int GoldVeinsPerPlayer { get; set; } = 2;
        public int MetalVeinsPerPlayer { get; set; } = 2;
        public int VeinClusterSize { get; set; } = 12;
        public int ExtraVeinClustersPerPlayer { get; set; } = 5;

        public int ExtraCavitiesPerPlayer { get; set; } = 3;
        public int ExtraCavityMinRadius { get; set; } = 2;
        public int ExtraCavityMaxRadius { get; set; } = 14;
        public int CentralCavityRadius { get; set; } = 8;
    }
}

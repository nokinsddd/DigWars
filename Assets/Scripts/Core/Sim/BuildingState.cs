namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Состояние здания в симуляции.
    /// </summary>
    public struct BuildingState
    {
        public EntityId Id;
        public int OwnerPlayer;
        public BuildingType Type;
        public int DefinitionIndex;
        public float Health;
        public float MaxHealth;
        public int CellX;
        public int CellY;
        public int BufferGold;
        public int BufferMetal;
        public float GoldConversionAccumulator;
        public float MetalConversionAccumulator;
        public bool IsConstructed;
        public float ConstructionProgress;
        public bool IsPowered;
        public int ProductionUnitDefinitionIndex;
        public float ProductionProgress;
        public int ProductionQueued;
        public bool HasRallyPoint;
        public int RallyCellX;
        public int RallyCellY;

        public bool IsAlive
        {
            get { return Id.IsValid && Health > 0f; }
        }
    }
}

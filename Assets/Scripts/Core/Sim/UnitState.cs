namespace PvpRts.Core.Sim
{
    using PvpRts.Core.Economy;
    using PvpRts.Core.Terrain;

    /// Состояние юнита в симуляции. DefinitionIndex ссылается на UnitDefinitionCatalog,
    /// Health и MaxHealth хранятся отдельно, чтобы модификаторы могли менять их во времени.
    public struct UnitState
    {
        public EntityId Id;
        public int OwnerPlayer;
        public UnitType Type;
        public int DefinitionIndex;
        public float Health;
        public float MaxHealth;
        public int CellX;
        public int CellY;
        public UnitOrder Order;
        public UnitOrder PreviousOrder;
        public UnitOrder AssignedDigOrder;
        public UnitActivity Activity;
        public int TargetCellX;
        public int TargetCellY;
        public int DigCellX;
        public int DigCellY;
        public TerrainCellType DigTargetType;
        public int PathIndex;
        public float MoveProgress;
        public float MoveSegmentStartX;
        public float MoveSegmentStartZ;
        public float MoveSegmentLengthCells;
        public float DigProgress;
        public float AttackCooldown;
        public float AutoAttackRetry;
        public float WorldX;
        public float WorldZ;
        public bool IsTunneling;
        public ResourceType CargoType;
        public int CargoAmount;
        public bool IsHauling;
        public WorkerBehaviorMode BehaviorMode;

        public bool IsAlive
        {
            get { return Id.IsValid && Health > 0f; }
        }
    }
}

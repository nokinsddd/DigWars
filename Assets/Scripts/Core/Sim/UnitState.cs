namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Состояние юнита в симуляции. DefinitionIndex ссылается на UnitDefinitionCatalog,
    /// Health и MaxHealth хранятся отдельно, чтобы модификаторы могли менять их во времени.
    /// </summary>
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

        public bool IsAlive
        {
            get { return Id.IsValid && Health > 0f; }
        }
    }
}

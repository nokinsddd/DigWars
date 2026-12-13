using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Восстановление задачи, которую юнит выполнял до явного переназначения.
    /// Используется, когда новая задача исчезла раньше, чем юнит до неё дошёл.
    /// </summary>
    public static class UnitOrderHelper
    {
        public static bool TryRestorePreviousOrder(
            World world,
            TerrainGrid grid,
            EntityId unitId)
        {
            if (world == null)
            {
                throw new System.ArgumentNullException(nameof(world));
            }

            if (grid == null)
            {
                throw new System.ArgumentNullException(nameof(grid));
            }

            if (!world.TryGetUnit(unitId, out UnitState unit) || !unit.IsAlive)
            {
                return false;
            }

            UnitOrder previous = unit.PreviousOrder;
            if (!previous.HasOrder)
            {
                return false;
            }

            if (!IsValid(world, grid, previous))
            {
                ref UnitState invalid = ref world.GetUnitRef(unitId);
                invalid.PreviousOrder = UnitOrder.None;
                return false;
            }

            ref UnitState unitRef = ref world.GetUnitRef(unitId);
            unitRef.Order = previous;
            unitRef.PreviousOrder = UnitOrder.None;
            unitRef.Activity = UnitActivity.Idle;
            unitRef.TargetCellX = previous.CellX;
            unitRef.TargetCellY = previous.CellY;
            unitRef.PathIndex = 0;
            unitRef.MoveProgress = 0f;
            unitRef.DigProgress = 0f;
            unitRef.IsTunneling = false;
            unitRef.DigCellX = -1;
            unitRef.DigCellY = -1;
            unitRef.DigTargetType = previous.Type == UnitOrderType.Dig
                ? grid.GetCell(previous.CellX, previous.CellY)
                : TerrainCellType.Empty;
            unitRef.IsHauling = false;
            return true;
        }

        public static bool IsValid(
            World world,
            TerrainGrid grid,
            in UnitOrder order)
        {
            switch (order.Type)
            {
                case UnitOrderType.Move:
                    return grid.InBounds(order.CellX, order.CellY)
                        && grid.IsWalkable(order.CellX, order.CellY);

                case UnitOrderType.Dig:
                    return grid.InBounds(order.CellX, order.CellY)
                        && grid.IsDiggable(order.CellX, order.CellY);

                case UnitOrderType.Build:
                    return world.TryGetBuilding(order.Building, out BuildingState building)
                        && building.IsAlive
                        && !building.IsConstructed;

                default:
                    return false;
            }
        }
    }
}

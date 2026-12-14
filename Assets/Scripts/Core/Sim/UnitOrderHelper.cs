using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Восстановление задачи, которую юнит выполнял до явного переназначения.
    /// Используется, когда новая задача исчезла раньше, чем юнит до неё дошёл.
    public static class UnitOrderHelper
    {
        public static bool TryStartQueuedOrder(World world, ref UnitState unit)
        {
            if (world == null)
            {
                throw new System.ArgumentNullException(nameof(world));
            }

            if (!world.Orders.TryDequeue(unit.Id, out UnitOrder order))
            {
                return false;
            }

            unit.Order = order;
            unit.PreviousOrder = UnitOrder.None;
            unit.AssignedDigOrder = order.Type == UnitOrderType.Dig
                ? order
                : UnitOrder.None;
            unit.Activity = GetActivity(order.Type);
            unit.TargetCellX = order.CellX;
            unit.TargetCellY = order.CellY;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            unit.MoveSegmentLengthCells = 0f;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            unit.DigTargetType = TerrainCellType.Empty;
            unit.IsHauling = false;
            return true;
        }

        private static UnitActivity GetActivity(UnitOrderType type)
        {
            switch (type)
            {
                case UnitOrderType.Move:
                    return UnitActivity.Moving;
                case UnitOrderType.Dig:
                    return UnitActivity.MovingToDig;
                case UnitOrderType.Build:
                    return UnitActivity.MovingToBuild;
                case UnitOrderType.Attack:
                    return UnitActivity.MovingToAttack;
                default:
                    return UnitActivity.Idle;
            }
        }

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
            unitRef.AssignedDigOrder = previous.Type == UnitOrderType.Dig
                ? previous
                : UnitOrder.None;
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

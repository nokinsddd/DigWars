using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Разбирает очередь приказов и применяет их к юнитам.
    /// Проверяет существование юнита, его живость и владельца.
    public sealed class UnitCommandSystem : ISimSystem
    {
        private readonly SimCommandQueue _commands;

        public UnitCommandSystem(SimCommandQueue commands)
        {
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        public void Tick(World world)
        {
            while (_commands.TryDequeue(out SimCommand command))
            {
                Apply(world, command);
            }
        }

        private static void Apply(World world, in SimCommand command)
        {
            if (!world.TryGetUnit(command.Unit, out UnitState unit)
                || !unit.IsAlive
                || unit.OwnerPlayer != command.Player)
            {
                return;
            }

            ref UnitState unitRef = ref world.GetUnitRef(command.Unit);

            if (command.Type == SimCommandType.Stop)
            {
                world.Orders.Clear(command.Unit);
                unitRef.Order = UnitOrder.None;
                unitRef.PreviousOrder = UnitOrder.None;
                unitRef.AssignedDigOrder = UnitOrder.None;
                unitRef.DigTargetType = TerrainCellType.Empty;
                unitRef.IsHauling = false;
                unitRef.AutoAttackRetry = 0f;
                return;
            }

            UnitOrder order = BuildOrder(command);
            if (!order.HasOrder)
            {
                return;
            }

            if (command.Queued
                && (unitRef.Order.HasOrder
                    || world.Orders.Count(command.Unit) > 0))
            {
                world.Orders.TryEnqueue(command.Unit, order);
                return;
            }

            if (!command.Queued)
            {
                world.Orders.Clear(command.Unit);
            }

            unitRef.IsHauling = false;
            unitRef.PreviousOrder = UnitOrder.None;
            unitRef.AssignedDigOrder = order.Type == UnitOrderType.Dig
                ? order
                : UnitOrder.None;
            unitRef.DigTargetType = TerrainCellType.Empty;
            unitRef.AutoAttackRetry = 0f;
            unitRef.Order = order;
        }

        private static UnitOrder BuildOrder(in SimCommand command)
        {
            switch (command.Type)
            {
                case SimCommandType.Move:
                    return new UnitOrder(
                        UnitOrderType.Move,
                        command.CellX,
                        command.CellY);
                case SimCommandType.Dig:
                    return new UnitOrder(
                        UnitOrderType.Dig,
                        command.CellX,
                        command.CellY);
                case SimCommandType.Attack:
                    return new UnitOrder(
                        UnitOrderType.Attack,
                        command.CellX,
                        command.CellY,
                        default,
                        command.Target);
                default:
                    return UnitOrder.None;
            }
        }
    }
}

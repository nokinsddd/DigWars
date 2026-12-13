using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Разбирает очередь приказов и применяет их к юнитам.
    /// Проверяет существование юнита, его живость и владельца.
    /// </summary>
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
            unitRef.IsHauling = false;
            unitRef.PreviousOrder = UnitOrder.None;
            unitRef.DigTargetType = TerrainCellType.Empty;

            switch (command.Type)
            {
                case SimCommandType.Move:
                    unitRef.Order = new UnitOrder(
                        UnitOrderType.Move,
                        command.CellX,
                        command.CellY);
                    break;

                case SimCommandType.Dig:
                    unitRef.Order = new UnitOrder(
                        UnitOrderType.Dig,
                        command.CellX,
                        command.CellY);
                    break;

                case SimCommandType.Attack:
                    unitRef.Order = new UnitOrder(
                        UnitOrderType.Attack,
                        command.CellX,
                        command.CellY,
                        default,
                        command.Target);
                    break;

                case SimCommandType.Stop:
                    unitRef.Order = UnitOrder.None;
                    break;
            }
        }
    }
}

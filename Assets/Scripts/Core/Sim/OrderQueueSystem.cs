using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Поднимает следующий отложенный приказ, когда текущий завершён.
    /// Системы завершают приказ, очищая Order; очередь подхватывает следующий
    /// до того, как авто-распределение назначит юниту новую работу.
    /// </summary>
    public sealed class OrderQueueSystem : ISimSystem
    {
        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState snapshot = units[i];
                if (!snapshot.IsAlive
                    || snapshot.Order.HasOrder
                    || world.Orders.Count(snapshot.Id) == 0)
                {
                    continue;
                }

                ref UnitState unit = ref world.GetUnitRef(snapshot.Id);
                UnitOrderHelper.TryStartQueuedOrder(world, ref unit);
            }
        }
    }
}

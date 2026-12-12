namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Приёмник доменных событий. Позволяет системам писать события
    /// без зависимости от конкретной очереди.
    /// </summary>
    public interface ISimEventSink
    {
        void Publish(in SimEvent simEvent);
    }
}

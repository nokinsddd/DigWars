namespace PvpRts.Core.Sim
{
    /// Приёмник доменных событий. Позволяет системам писать события
    /// без зависимости от конкретной очереди.
    public interface ISimEventSink
    {
        void Publish(in SimEvent simEvent);
    }
}

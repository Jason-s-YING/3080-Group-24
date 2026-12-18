namespace Osmos.Core.Events;

/// <summary>
/// Observer-style event bus keeping WPF decoupled from Osmos.Core.
/// </summary>
public interface IGameEventBus
{
    void Publish<TEvent>(TEvent gameEvent);

    void Subscribe<TEvent>(Action<TEvent> handler);

    void Unsubscribe<TEvent>(Action<TEvent> handler);
}

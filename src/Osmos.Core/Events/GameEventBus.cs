namespace Osmos.Core.Events;

public sealed class GameEventBus : IGameEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();

    public void Publish<TEvent>(TEvent gameEvent)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out List<Delegate>? list))
        {
            return;
        }

        // Copy to allow unsubscribe during dispatch.
        Delegate[] snapshot = list.ToArray();
        for (int i = 0; i < snapshot.Length; i++)
        {
            ((Action<TEvent>)snapshot[i]).Invoke(gameEvent);
        }
    }

    public void Subscribe<TEvent>(Action<TEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(typeof(TEvent), out List<Delegate>? list))
        {
            list = new List<Delegate>();
            _handlers[typeof(TEvent)] = list;
        }

        list.Add(handler);
    }

    public void Unsubscribe<TEvent>(Action<TEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(typeof(TEvent), out List<Delegate>? list))
        {
            return;
        }

        list.Remove(handler);
    }
}

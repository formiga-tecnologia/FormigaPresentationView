using FormigaPresentationView.APIFormiga.Components;

namespace FormigaPresentationView.APIFormiga.Events;

/// <summary>
/// Registro centralizado de eventos de componentes (OnClick, OnHover, OnFocus, etc.)
/// com controle de ciclo de vida para impedir que eventos de views descartadas continuem disparando.
/// </summary>
public sealed class EventManager
{
    private sealed class Subscription
    {
        public required Guid Id { get; init; }
        public required WeakReference<FormigaView> Target { get; init; }
        public required Guid TargetId { get; init; }
        public required ViewEventType EventType { get; init; }
        public required Action<ViewEventArgs> Handler { get; init; }
        public bool IsRevoked { get; set; }
    }

    private readonly object _sync = new();
    private readonly List<Subscription> _subscriptions = new();

    /// <summary>Registra um handler de evento associado a um componente.</summary>
    public Guid Subscribe(FormigaView view, ViewEventType eventType, Action<ViewEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(handler);

        if (view.IsDisposed)
            return Guid.Empty;

        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            Target = new WeakReference<FormigaView>(view),
            TargetId = view.Id,
            EventType = eventType,
            Handler = handler
        };

        lock (_sync)
        {
            _subscriptions.Add(sub);
        }

        return sub.Id;
    }

    /// <summary>Remove uma assinatura específica pelo seu identificador.</summary>
    public void Unsubscribe(Guid subscriptionId)
    {
        lock (_sync)
        {
            foreach (Subscription sub in _subscriptions)
            {
                if (sub.Id == subscriptionId)
                {
                    sub.IsRevoked = true;
                    break;
                }
            }
        }
    }

    /// <summary>Remove imediatamente todos os eventos vinculados a um componente descartado.</summary>
    public void UnsubscribeAllForView(Guid viewId)
    {
        lock (_sync)
        {
            foreach (Subscription sub in _subscriptions)
            {
                if (sub.TargetId == viewId)
                    sub.IsRevoked = true;
            }
        }
    }

    /// <summary>Dispara um evento para todos os handlers ativos da view alvo.</summary>
    public void Dispatch(FormigaView target, ViewEventArgs args)
    {
        if (target.IsDisposed || !target.IsEnabled || !target.IsVisible)
            return;

        List<Action<ViewEventArgs>> handlersToInvoke = new();

        lock (_sync)
        {
            foreach (Subscription sub in _subscriptions)
            {
                if (sub.IsRevoked || sub.TargetId != target.Id || sub.EventType != args.EventType)
                    continue;

                if (!sub.Target.TryGetTarget(out FormigaView? liveView) || liveView.IsDisposed)
                {
                    sub.IsRevoked = true;
                    continue;
                }

                handlersToInvoke.Add(sub.Handler);
            }
        }

        foreach (Action<ViewEventArgs> handler in handlersToInvoke)
        {
            if (target.IsDisposed || args.Handled)
                break;

            handler(args);
        }
    }

    /// <summary>
    /// Remove fisicamente da memória assinaturas revogadas ou cujos componentes foram descartados.
    /// Chamado automaticamente pelo serviço de limpeza em segundo plano.
    /// </summary>
    public int PurgeDeadSubscriptions()
    {
        lock (_sync)
        {
            int before = _subscriptions.Count;
            _subscriptions.RemoveAll(sub =>
                sub.IsRevoked ||
                !sub.Target.TryGetTarget(out FormigaView? view) ||
                view.IsDisposed);
            return before - _subscriptions.Count;
        }
    }

    /// <summary>Total de assinaturas atualmente armazenadas.</summary>
    public int ActiveSubscriptionCount
    {
        get
        {
            lock (_sync)
            {
                return _subscriptions.Count(s => !s.IsRevoked);
            }
        }
    }
}

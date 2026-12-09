namespace Qhatu.Api.Common.DomainEvents;

/// <summary>Despachador post-commit con aislamiento de fallos para efectos secundarios externos (Redis, Email, SignalR).</summary>
public sealed class PostCommitDispatcher(
    IServiceProvider serviceProvider,
    ILogger<PostCommitDispatcher> logger)
{
    /// <summary>Ejecuta los handlers registrados para el evento capturando errores transitorios sin revertir el commit.</summary>
    public async Task DispatchAsync<TEvent>(TEvent postCommitEvent, CancellationToken ct)
        where TEvent : IPostCommitEvent
    {
        var handlers = serviceProvider.GetServices<IPostCommitEventHandler<TEvent>>();
        foreach (var handler in handlers)
        {
            try
            {
                await handler.HandleAsync(postCommitEvent, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(
                    ex,
                    "Post-commit handler {HandlerType} failed for event {EventType}",
                    handler.GetType().Name,
                    typeof(TEvent).Name);
            }
        }
    }
}

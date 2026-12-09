namespace Qhatu.Api.Common.DomainEvents;

/// <summary>Evento de dominio in-process ejecutado dentro de la misma transacción ACID.</summary>
public interface IDomainEvent;

/// <summary>Evento post-commit ejecutado únicamente tras confirmar la transacción en PostgreSQL.</summary>
public interface IPostCommitEvent;

/// <summary>Manejador síncrono que comparte el QhatuDbContext y la transacción RLS activa.</summary>
/// <typeparam name="TEvent">Tipo del evento de dominio.</typeparam>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    /// <summary>Procesa el evento antes de confirmar la transacción.</summary>
    Task HandleAsync(TEvent domainEvent, CancellationToken ct);
}

/// <summary>Manejador post-commit con aislamiento de fallos para side-effects externos.</summary>
/// <typeparam name="TEvent">Tipo del evento post-commit.</typeparam>
public interface IPostCommitEventHandler<in TEvent> where TEvent : IPostCommitEvent
{
    /// <summary>Procesa el evento una vez que los datos están confirmados en PostgreSQL.</summary>
    Task HandleAsync(TEvent postCommitEvent, CancellationToken ct);
}

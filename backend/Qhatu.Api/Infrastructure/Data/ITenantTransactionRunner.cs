namespace Qhatu.Api.Infrastructure.Data;

/// <summary>
/// Seam transaccional que garantiza un scope RLS (`app.current_university_id`) y una transacción
/// explícita (`statement_timeout = '5s'`) compatible con PgBouncer/Supavisor Transaction Mode.
/// </summary>
public interface ITenantTransactionRunner
{
    /// <summary>Ejecuta una operación dentro de una transacción con el tenant indicado y retorna un resultado.</summary>
    Task<TResult> ExecuteAsync<TResult>(
        Guid universityId,
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken ct);

    /// <summary>Ejecuta una operación sin retorno dentro de una transacción con el tenant indicado.</summary>
    Task ExecuteAsync(
        Guid universityId,
        Func<CancellationToken, Task> action,
        CancellationToken ct);

    /// <summary>Ejecuta una operación dentro de una transacción usando el tenant ya resuelto en <see cref="ITenantContext"/>.</summary>
    Task<TResult> ExecuteInCurrentTenantAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken ct);
}

/// <summary>Implementación EF Core de <see cref="ITenantTransactionRunner"/>.</summary>
public sealed class TenantTransactionRunner(
    QhatuDbContext db,
    ITenantContext tenantContext) : ITenantTransactionRunner
{
    /// <inheritdoc />
    public async Task<TResult> ExecuteAsync<TResult>(
        Guid universityId,
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken ct)
    {
        using var _ = tenantContext.BeginScope(universityId);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var result = await action(ct);
        await tx.CommitAsync(ct);
        return result;
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(
        Guid universityId,
        Func<CancellationToken, Task> action,
        CancellationToken ct)
    {
        using var _ = tenantContext.BeginScope(universityId);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await action(ct);
        await tx.CommitAsync(ct);
    }

    /// <inheritdoc />
    public async Task<TResult> ExecuteInCurrentTenantAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var result = await action(ct);
        await tx.CommitAsync(ct);
        return result;
    }
}

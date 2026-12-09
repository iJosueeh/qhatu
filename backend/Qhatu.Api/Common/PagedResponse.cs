namespace Qhatu.Api.Common;

/// <summary>Respuesta paginada estándar para listados de la API.</summary>
/// <typeparam name="T">Tipo del elemento paginado.</typeparam>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);

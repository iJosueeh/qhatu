using System.Text.Json;
using StackExchange.Redis;

namespace Qhatu.Api.Infrastructure.Caching;

/// <summary>Servicio de caché de catálogo público en Redis (TTL 60 s) con invalidación por categoría y `all`.</summary>
public interface ICatalogCacheService
{
    /// <summary>Obtiene un valor cacheado deserializado o null si no existe.</summary>
    Task<T?> GetAsync<T>(Guid universityId, Guid campusId, Guid? categoryId, int page, int pageSize, CancellationToken ct);

    /// <summary>Almacena una página de catálogo con TTL de 60 segundos.</summary>
    Task SetAsync<T>(Guid universityId, Guid campusId, Guid? categoryId, int page, int pageSize, T value, CancellationToken ct);

    /// <summary>Invalida las entradas de caché para la categoría afectada y `all` en la sede.</summary>
    Task InvalidateCampusAsync(Guid universityId, Guid campusId, Guid? categoryId, CancellationToken ct);
}

/// <summary>Implementación Redis de <see cref="ICatalogCacheService"/>.</summary>
public sealed class CatalogCacheService(IConnectionMultiplexer redis) : ICatalogCacheService
{
    private static readonly TimeSpan CatalogTtl = TimeSpan.FromSeconds(60);

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(Guid universityId, Guid campusId, Guid? categoryId, int page, int pageSize, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var raw = await db.StringGetAsync(BuildKey(universityId, campusId, categoryId, page, pageSize));
        return raw.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>(raw.ToString());
    }

    /// <inheritdoc />
    public async Task SetAsync<T>(Guid universityId, Guid campusId, Guid? categoryId, int page, int pageSize, T value, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();
        var key = BuildKey(universityId, campusId, categoryId, page, pageSize);
        var setKey = CampusKeysSet(universityId, campusId, categoryId);

        await db.StringSetAsync(key, JsonSerializer.Serialize(value), CatalogTtl);
        await db.SetAddAsync(setKey, key);
        await db.KeyExpireAsync(setKey, CatalogTtl);
    }

    /// <inheritdoc />
    public async Task InvalidateCampusAsync(Guid universityId, Guid campusId, Guid? categoryId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var db = redis.GetDatabase();

        await InvalidateSetAsync(db, CampusKeysSet(universityId, campusId, null));
        if (categoryId.HasValue)
        {
            await InvalidateSetAsync(db, CampusKeysSet(universityId, campusId, categoryId));
        }
    }

    private static async Task InvalidateSetAsync(IDatabase db, string setKey)
    {
        var keys = await db.SetMembersAsync(setKey);
        foreach (var k in keys)
        {
            await db.KeyDeleteAsync(k.ToString());
        }

        await db.KeyDeleteAsync(setKey);
    }

    private static string BuildKey(Guid universityId, Guid campusId, Guid? categoryId, int page, int pageSize) =>
        $"cat:{universityId}:{campusId}:{(categoryId?.ToString() ?? "all")}:p{page}:s{pageSize}";

    private static string CampusKeysSet(Guid universityId, Guid campusId, Guid? categoryId) =>
        $"cat:keys:{universityId}:{campusId}:{(categoryId?.ToString() ?? "all")}";
}

using Qhatu.Api.Common;

namespace Qhatu.Api.Infrastructure.Data;

/// <summary>Resuelve el tenant activo desde un scope explícito o desde el claim `university_id` del JWT.</summary>
public sealed class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    private Guid? _scopedUniversityId;

    /// <inheritdoc />
    public Guid? UniversityId =>
        _scopedUniversityId ?? httpContextAccessor.HttpContext?.User.GetUniversityId();

    /// <inheritdoc />
    public IDisposable BeginScope(Guid universityId)
    {
        var previous = _scopedUniversityId;
        _scopedUniversityId = universityId;
        return new TenantScope(this, previous);
    }

    private sealed class TenantScope(HttpTenantContext owner, Guid? previous) : IDisposable
    {
        public void Dispose() => owner._scopedUniversityId = previous;
    }
}

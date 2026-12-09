using Qhatu.Api.Infrastructure.Caching;

namespace Qhatu.Api.Features.Auth.UseCases;

/// <summary>Caso de uso de cierre de sesión (revocación de familia en Redis).</summary>
public interface ILogoutUseCase
{
    /// <summary>Revoca la familia asociada al Refresh Token si existe.</summary>
    Task ExecuteAsync(string? rawRefreshToken, CancellationToken ct);
}

/// <inheritdoc cref="ILogoutUseCase" />
public sealed class LogoutUseCase(IRefreshTokenStore refreshTokenStore) : ILogoutUseCase
{
    /// <inheritdoc />
    public async Task ExecuteAsync(string? rawRefreshToken, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            await refreshTokenStore.RevokeByTokenAsync(rawRefreshToken, ct);
        }
    }
}

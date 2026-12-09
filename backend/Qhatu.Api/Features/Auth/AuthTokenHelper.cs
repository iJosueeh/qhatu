using Qhatu.Api.Common.Security;
using Qhatu.Api.Domain.Entities.Identity;
using Qhatu.Api.Features.Auth.Contracts;

namespace Qhatu.Api.Features.Auth;

internal static class AuthTokenHelper
{
    public const string RefreshCookieName = "qhatu_refresh";

    public static (string RawToken, string TokenHash) CreateOpaqueTokenWithSha256() =>
        OpaqueTokenGenerator.GenerateWithSha256();

    public static string HashSha256(string rawToken) =>
        OpaqueTokenGenerator.HashSha256(rawToken);

    public static void SetRefreshCookie(HttpContext httpContext, string rawToken, int days, IHostEnvironment env)
    {
        httpContext.Response.Cookies.Append(
            RefreshCookieName,
            rawToken,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = !env.IsDevelopment(),
                SameSite = SameSiteMode.Lax,
                Path = "/api/auth",
                Expires = DateTimeOffset.UtcNow.AddDays(days)
            });
    }

    public static void ClearRefreshCookie(HttpContext httpContext, IHostEnvironment env)
    {
        httpContext.Response.Cookies.Delete(
            RefreshCookieName,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = !env.IsDevelopment(),
                SameSite = SameSiteMode.Lax,
                Path = "/api/auth"
            });
    }

    public static CurrentUserResponse ToCurrentUserResponse(User user, StudentProfile profile) =>
        new(
            user.Id,
            profile.UniversityId,
            user.InstitutionalEmail.Value,
            user.EmailVerified,
            user.Role,
            profile.StudentCode.Value,
            profile.FullName,
            profile.Career,
            profile.DefaultCampusId,
            profile.ReputationScore,
            profile.MissedAppointments,
            profile.BlockedUntil);
}

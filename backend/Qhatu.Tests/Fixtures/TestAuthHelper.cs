using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Qhatu.Api.Features.Auth.Contracts;

namespace Qhatu.Tests.Fixtures;

internal static class TestAuthHelper
{
    public static readonly Guid LimaCentroCampusId = Guid.Parse("01930000-0000-7000-8100-000000000001");
    public static readonly Guid ElectronicsCategoryId = Guid.Parse("01930000-0000-7000-8300-000000000001");

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<(HttpClient Client, AuthSessionResponse Session)> CreateVerifiedStudentClientAsync(
        QhatuTestFixture fixture,
        string? fullName = null)
    {
        var client = fixture.Factory.CreateClient();
        var unique = Guid.NewGuid().ToString("N")[..8];
        var email = $"u{unique}@utp.edu.pe";
        var code = $"U{unique.ToUpperInvariant()}";
        const string password = "QhatuPassword2026!";

        var reg = await client.PostAsJsonAsync("/api/auth/register", new
        {
            institutionalEmail = email,
            password,
            studentCode = code,
            fullName = fullName ?? $"Estudiante {unique}",
            career = "Ingeniería de Sistemas",
            defaultCampusId = LimaCentroCampusId,
            acceptPrivacyPolicy = true,
            termsVersion = "1.0"
        });
        reg.StatusCode.Should().Be(HttpStatusCode.Created);

        fixture.EmailSender.VerificationTokens.TryGetValue(email, out var token).Should().BeTrue();
        var verify = await client.PostAsJsonAsync("/api/auth/verify-email", new { token });
        verify.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            institutionalEmail = email,
            password
        });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var session = await login.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        session.Should().NotBeNull();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.AccessToken);

        return (client, session);
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Qhatu.Api.Features.Account.Contracts;
using Qhatu.Api.Features.Auth.Contracts;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class AuthFlowTests(QhatuTestFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid LimaCentroCampusId = Guid.Parse("01930000-0000-7000-8100-000000000001");

    [Fact]
    public async Task Register_WithNonUtpEmail_ShouldReturn422()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            institutionalEmail = "student@gmail.com",
            password = "Password123!",
            studentCode = "U20209999",
            fullName = "Estudiante Prueba",
            career = "Ingeniería de Sistemas",
            defaultCampusId = LimaCentroCampusId,
            acceptPrivacyPolicy = true,
            termsVersion = "1.0"
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task AuthAndArcoFlow_IncludingRefreshReuseDetectionAndAnonymization_ShouldSucceed()
    {
        // Handler con CookieContainer para simular navegador / BFF
        using var client = fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        var unique = Guid.NewGuid().ToString("N")[..8];
        var email = $"u{unique}@utp.edu.pe";
        var studentCode = $"U{unique.ToUpperInvariant()}";
        const string password = "QhatuPassword2026!";

        // 1. Register
        var regResp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            institutionalEmail = email,
            password,
            studentCode,
            fullName = "Juan Perez",
            career = "Ingeniería de Software",
            defaultCampusId = LimaCentroCampusId,
            acceptPrivacyPolicy = true,
            termsVersion = "1.0"
        });
        regResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // 2. Verify Email
        fixture.EmailSender.VerificationTokens.TryGetValue(email, out var verifyToken).Should().BeTrue();
        var verifyResp = await client.PostAsJsonAsync("/api/auth/verify-email", new { token = verifyToken });
        verifyResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // 3. Login
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            institutionalEmail = email,
            password
        });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var setCookieHeader = loginResp.Headers.GetValues("Set-Cookie").FirstOrDefault(c => c.StartsWith("qhatu_refresh="));
        setCookieHeader.Should().NotBeNull();
        var firstRefreshCookie = setCookieHeader!.Split(';')[0];

        var session = await loginResp.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        session.Should().NotBeNull();
        session!.User.EmailVerified.Should().BeTrue();

        // 4. GET /api/auth/me (JWT válido vs ST-03 alterado)
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var meResp = await client.GetAsync("/api/auth/me");
        meResp.StatusCode.Should().Be(HttpStatusCode.OK);

        using var tamperedClient = fixture.Factory.CreateClient();
        tamperedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken + "tamper");
        var tamperedResp = await tamperedClient.GetAsync("/api/auth/me");
        tamperedResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 5. ARCO Update & Export
        var patchResp = await client.PatchAsJsonAsync("/api/account/profile", new
        {
            fullName = "Juan Perez Actualizado",
            career = "Ciencia de la Computación",
            defaultCampusId = LimaCentroCampusId
        });
        patchResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var exportResp = await client.GetAsync("/api/account/export");
        exportResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var exported = await exportResp.Content.ReadFromJsonAsync<AccountDataExportResponse>(JsonOptions);
        exported!.FullName.Should().Be("Juan Perez Actualizado");

        // 6. IT-06: Refresh rotation & reuse detection
        var refresh1Resp = await client.PostAsync("/api/auth/refresh", null);
        refresh1Resp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Simular atacante reutilizando la cookie antigua (firstRefreshCookie) sin HandleCookies
        using var replayClient = fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });
        var replayReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        replayReq.Headers.Add("Cookie", firstRefreshCookie);
        var replayResp = await replayClient.SendAsync(replayReq);
        replayResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // La familia completa quedó revocada: el token nuevo del cliente legítimo también debe fallar con 401
        var postReuseResp = await client.PostAsync("/api/auth/refresh", null);
        postReuseResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 7. Re-login y ST-08: Anonimización ARCO (DELETE /api/account)
        var login2Resp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            institutionalEmail = email,
            password
        });
        login2Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var session2 = await login2Resp.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session2!.AccessToken);

        var deleteReq = new HttpRequestMessage(HttpMethod.Delete, "/api/account")
        {
            Content = JsonContent.Create(new { confirmPassword = password })
        };
        var deleteResp = await client.SendAsync(deleteReq);
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Refresh después de anonimización debe retornar 401
        var refreshAfterDelete = await client.PostAsync("/api/auth/refresh", null);
        refreshAfterDelete.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

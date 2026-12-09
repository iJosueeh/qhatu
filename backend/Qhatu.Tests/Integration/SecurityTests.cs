using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Api.Infrastructure.Security;
using Qhatu.Api.Infrastructure.Storage;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class SecurityTests(QhatuTestFixture fixture)
{
    private static readonly Guid LimaCentroMeetingPointId = Guid.Parse("01930000-0000-7000-8200-000000000001");

    [Fact]
    public async Task ST03_AlgNoneJwt_ShouldReturn401()
    {
        var header = Base64UrlEncode("""{"alg":"none","typ":"JWT"}""");
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var payload = Base64UrlEncode(JsonSerializer.Serialize(new
        {
            sub = Guid.CreateVersion7().ToString(),
            university_id = QhatuTestFixture.UtpUniversityId.ToString(),
            email_verified = "true",
            role = "Student",
            iss = "https://api.qhatu.pe",
            aud = "qhatu-web",
            nbf = now - 60,
            exp = now + 600
        }));

        using var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"{header}.{payload}.");

        var response = await client.GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ST03_TamperedSignatureJwt_ShouldReturn401()
    {
        var (client, session) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Tamper Sig");
        using var _ = client;

        var parts = session.AccessToken.Split('.');
        parts.Should().HaveCount(3);
        var lastChar = parts[2][^1] == 'a' ? 'b' : 'a';
        var tampered = $"{parts[0]}.{parts[1]}.{parts[2][..^1]}{lastChar}";

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);
        var response = await client.GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ST03_ManipulatedUniversityIdJwt_ShouldReturn401()
    {
        var (client, session) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Tamper Tenant");
        using var _ = client;

        var parts = session.AccessToken.Split('.');
        var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
        var modifiedPayloadJson = payloadJson.Replace(
            QhatuTestFixture.UtpUniversityId.ToString(),
            Guid.CreateVersion7().ToString(),
            StringComparison.OrdinalIgnoreCase);

        var tampered = $"{parts[0]}.{Base64UrlEncode(modifiedPayloadJson)}.{parts[2]}";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        var response = await client.GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ST03_UnverifiedEmailJwt_ShouldReturn403OnVerifiedStudentRoute()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var jwtProvider = scope.ServiceProvider.GetRequiredService<IJwtProvider>();
        var (token, _) = jwtProvider.CreateAccessToken(
            Guid.CreateVersion7(),
            QhatuTestFixture.UtpUniversityId,
            emailVerified: false,
            UserRole.Student);

        using var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/products", new
        {
            title = "Producto no verificado",
            description = "Intento de publicación sin correo verificado.",
            price = 20.00m,
            stock = 1,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ST04_FiveInvalidOtpAttempts_ShouldLockAppointmentWith403()
    {
        var (sellerClient, orderId, appointment) = await CreateConfirmedAppointmentAsync(fixture.Factory, "ST04 Lock");
        using var _ = sellerClient;

        var version = appointment.Version;
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var failResp = await sellerClient.PostAsJsonAsync($"/api/appointments/{appointment.Id}/complete", new
            {
                otpQrCode = "000000",
                version
            });
            failResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var failProblem = await failResp.Content.ReadFromJsonAsync<ProblemDetails>();
            ((JsonElement)failProblem!.Extensions["errorCode"]!).GetString().Should().Be("INVALID_OTP");

            var refreshed = await sellerClient.GetFromJsonAsync<OrderDetailResponse>(
                $"/api/orders/{orderId}",
                TestAuthHelper.JsonOptions);
            version = refreshed!.Appointment.Version;
        }

        var lockResp = await sellerClient.PostAsJsonAsync($"/api/appointments/{appointment.Id}/complete", new
        {
            otpQrCode = "000000",
            version
        });
        lockResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var lockProblem = await lockResp.Content.ReadFromJsonAsync<ProblemDetails>();
        ((JsonElement)lockProblem!.Extensions["errorCode"]!).GetString().Should().Be("OTP_LOCKED");

        using var scope = fixture.Factory.Services.CreateScope();
        var txRunner = scope.ServiceProvider.GetRequiredService<ITenantTransactionRunner>();
        var db = scope.ServiceProvider.GetRequiredService<QhatuDbContext>();
        var failedAttempts = await txRunner.ExecuteAsync(QhatuTestFixture.UtpUniversityId, async ct =>
            await db.Appointments.AsNoTracking()
                .Where(a => a.Id == appointment.Id)
                .Select(a => a.FailedAttempts)
                .SingleAsync(ct),
            CancellationToken.None);

        failedAttempts.Should().Be(5);
    }

    [Fact]
    public async Task ST04_ExcessiveOtpAttempts_ShouldReturn429WithRetryAfter()
    {
        using var limitedFactory = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:PermitMultiplier"] = "1"
                });
            });
        });

        var (sellerClient, _, appointment) = await CreateConfirmedAppointmentAsync(limitedFactory, "ST04 RateLimit");
        using var _ = sellerClient;

        for (var i = 0; i < 5; i++)
        {
            var resp = await sellerClient.PostAsJsonAsync($"/api/appointments/{appointment.Id}/complete", new
            {
                otpQrCode = "000000",
                version = appointment.Version
            });
            resp.StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);
        }

        var limitedResp = await sellerClient.PostAsJsonAsync($"/api/appointments/{appointment.Id}/complete", new
        {
            otpQrCode = "000000",
            version = appointment.Version
        });

        limitedResp.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        limitedResp.Headers.RetryAfter.Should().NotBeNull();

        var problem = await limitedResp.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(429);
        ((JsonElement)problem.Extensions["errorCode"]!).GetString().Should().Be("RATE_LIMIT_EXCEEDED");
    }

    [Fact]
    public async Task ST06_ForeignUniversityR2ObjectKey_ShouldReturn403()
    {
        var (sellerClient, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "ST06 ForeignKey");
        using var _ = sellerClient;

        var product = await CreateProductAsync(sellerClient, "Producto R2 Scope");
        var foreignKey = $"products/{Guid.CreateVersion7()}/{product.Id}/{Guid.CreateVersion7()}.jpg";

        var resp = await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new
        {
            r2ObjectKey = foreignKey,
            publicUrl = $"https://media.qhatu.local/{foreignKey}",
            isPrimary = true,
            sortOrder = 1
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await resp.Content.ReadFromJsonAsync<ProblemDetails>();
        ((JsonElement)problem!.Extensions["errorCode"]!).GetString().Should().Be("INVALID_R2_KEY_SCOPE");
    }

    [Theory]
    [InlineData("MZ\x90\x00\x03\x00\x00\x00\x04\x00\x00\x00\xFF\xFF\x00\x00")]
    [InlineData("<html><body><script>alert(1)</script></body></html>")]
    public async Task ST06_SpoofedMagicBytesInUploadedObject_ShouldReturn400AndDeleteObject(string spoofedPayload)
    {
        var storage = new InMemoryObjectStorage();
        using var factoryWithStorage = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IObjectStorage>();
                services.AddSingleton<IObjectStorage>(storage);
            });
        });

        var (sellerClient, _) = await CreateVerifiedStudentClientAsync(factoryWithStorage, "ST06 Spoof");
        using var _ = sellerClient;

        var product = await CreateProductAsync(sellerClient, "Producto Spoof");
        var key = $"products/{QhatuTestFixture.UtpUniversityId}/{product.Id}/{Guid.CreateVersion7()}.jpg";
        storage.Put(key, Encoding.ASCII.GetBytes(spoofedPayload));

        var resp = await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new
        {
            r2ObjectKey = key,
            publicUrl = $"https://media.qhatu.local/{key}",
            isPrimary = true,
            sortOrder = 1
        });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await resp.Content.ReadFromJsonAsync<ProblemDetails>();
        ((JsonElement)problem!.Extensions["errorCode"]!).GetString().Should().Be("INVALID_IMAGE_MAGIC_BYTES");
        storage.Contains(key).Should().BeFalse("el objeto inválido debe eliminarse de R2");
    }

    private async Task<(HttpClient SellerClient, Guid OrderId, AppointmentResponse Appointment)> CreateConfirmedAppointmentAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory,
        string label)
    {
        var (sellerClient, _) = await CreateVerifiedStudentClientAsync(factory, $"Seller {label}");
        var (buyerClient, _) = await CreateVerifiedStudentClientAsync(factory, $"Buyer {label}");

        (await sellerClient.PutAsJsonAsync("/api/seller-availabilities", new
        {
            campusId = TestAuthHelper.LimaCentroCampusId,
            dayOfWeek = 2,
            startTime = "09:00:00",
            endTime = "18:00:00",
            isActive = true
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        var product = await CreateProductAsync(sellerClient, $"Producto {label}");

        (await buyerClient.PutAsJsonAsync($"/api/cart/items/{product.Id}", new { quantity = 1 }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var start = NextTuesdayLima(10, 0);
        var orderResp = await buyerClient.PostAsJsonAsync("/api/orders", new
        {
            sellerId = product.SellerId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = start,
            endsAt = start.AddMinutes(30),
            paymentMethod = PaymentMethod.Yape
        });
        orderResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = (await orderResp.Content.ReadFromJsonAsync<OrderDetailResponse>(TestAuthHelper.JsonOptions))!;

        var confirmResp = await sellerClient.PostAsJsonAsync($"/api/appointments/{order.Appointment!.AppointmentId}/confirm", new
        {
            version = order.Appointment.Version
        });
        confirmResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var confirmed = (await confirmResp.Content.ReadFromJsonAsync<AppointmentResponse>(TestAuthHelper.JsonOptions))!;

        buyerClient.Dispose();
        return (sellerClient, order.Id, confirmed);
    }

    private async Task<(HttpClient Client, Qhatu.Api.Features.Auth.Contracts.AuthSessionResponse Session)> CreateVerifiedStudentClientAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory,
        string fullName)
    {
        var client = factory.CreateClient();
        var unique = Guid.NewGuid().ToString("N")[..8];
        var email = $"u{unique}@utp.edu.pe";
        const string password = "QhatuPassword2026!";

        var reg = await client.PostAsJsonAsync("/api/auth/register", new
        {
            institutionalEmail = email,
            password,
            studentCode = $"U{unique.ToUpperInvariant()}",
            fullName,
            career = "Ingeniería de Sistemas",
            defaultCampusId = TestAuthHelper.LimaCentroCampusId,
            acceptPrivacyPolicy = true,
            termsVersion = "1.0"
        });
        reg.StatusCode.Should().Be(HttpStatusCode.Created);

        fixture.EmailSender.VerificationTokens.TryGetValue(email, out var token).Should().BeTrue();
        (await client.PostAsJsonAsync("/api/auth/verify-email", new { token })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { institutionalEmail = email, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var session = (await login.Content.ReadFromJsonAsync<Qhatu.Api.Features.Auth.Contracts.AuthSessionResponse>(TestAuthHelper.JsonOptions))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return (client, session);
    }

    private static async Task<ProductDetailResponse> CreateProductAsync(HttpClient sellerClient, string title)
    {
        var resp = await sellerClient.PostAsJsonAsync("/api/products", new
        {
            title,
            description = "Producto de prueba de seguridad AppSec.",
            price = 30.00m,
            stock = 2,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ProductDetailResponse>(TestAuthHelper.JsonOptions))!;
    }

    private static DateTimeOffset NextTuesdayLima(int hour, int minute)
    {
        var limaTz = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        var nowLima = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, limaTz);
        var daysUntilTuesday = ((int)DayOfWeek.Tuesday - (int)nowLima.DayOfWeek + 7) % 7;
        if (daysUntilTuesday == 0)
        {
            daysUntilTuesday = 7;
        }

        var targetDate = nowLima.Date.AddDays(daysUntilTuesday).AddHours(hour).AddMinutes(minute);
        return new DateTimeOffset(targetDate, limaTz.GetUtcOffset(targetDate));
    }

    private static string Base64UrlEncode(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod != 0)
        {
            padded = padded.PadRight(padded.Length + (4 - mod), '=');
        }
        return Convert.FromBase64String(padded);
    }

    private sealed class InMemoryObjectStorage : IObjectStorage
    {
        private readonly ConcurrentDictionary<string, byte[]> _objects = new(StringComparer.Ordinal);

        public void Put(string key, byte[] content) => _objects[key] = content;
        public bool Contains(string key) => _objects.ContainsKey(key);

        public PresignedUploadResult CreatePresignedUploadUrl(Guid universityId, Guid productId, string contentType) =>
            throw new NotSupportedException();

        public Task ValidateUploadedImageAsync(string objectKey, CancellationToken ct)
        {
            if (!_objects.TryGetValue(objectKey, out var bytes))
            {
                throw new NotFoundException("IMAGE_NOT_UPLOADED", "La imagen aún no fue subida al almacenamiento.");
            }

            if (bytes.Length == 0 || bytes.Length > R2ObjectStorage.MaxFileSizeBytes)
            {
                _objects.TryRemove(objectKey, out _);
                throw new DomainException("INVALID_IMAGE_SIZE", "El archivo supera el tamaño máximo permitido de 5 MB.");
            }

            if (!R2ObjectStorage.IsValidImageMagicBytes(bytes))
            {
                _objects.TryRemove(objectKey, out _);
                throw new DomainException("INVALID_IMAGE_MAGIC_BYTES", "El contenido del archivo no corresponde a una imagen JPEG, PNG o WebP válida.");
            }

            return Task.CompletedTask;
        }

        public Task DeleteObjectAsync(string objectKey, CancellationToken ct)
        {
            _objects.TryRemove(objectKey, out _);
            return Task.CompletedTask;
        }
    }
}

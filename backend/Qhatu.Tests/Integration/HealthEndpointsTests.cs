using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Qhatu.Api.Features.Infrastructure;
using Qhatu.Api.Middleware;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class HealthEndpointsTests(QhatuTestFixture fixture)
{
    [Fact]
    public async Task GetHealthz_ShouldReturnOkWithCorrelationHeaders()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/healthz");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains(CorrelationIdMiddleware.HeaderName).Should().BeTrue();
        response.Headers.Contains("X-Trace-Id").Should().BeTrue();

        var body = await response.Content.ReadFromJsonAsync<HealthEndpoints.HealthStatusResponse>();
        body.Should().NotBeNull();
        body!.Status.Should().Be("Healthy");
    }

    [Fact]
    public async Task GetReadyz_ShouldReturnHealthyWhenPostgresAndRedisAreUp()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/readyz");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<HealthEndpoints.HealthStatusResponse>();
        body.Should().NotBeNull();
        body!.Status.Should().Be("Healthy");
    }

    [Fact]
    public async Task GetOpenApi_ShouldReturnDocumentInDevelopment()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("/healthz");
    }
}

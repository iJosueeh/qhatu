using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Universities.Contracts;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class MasterEndpointsTests(QhatuTestFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task PublicMasterEndpoints_ShouldReturnSeededUtpData()
    {
        using var client = fixture.Factory.CreateClient();

        var universities = await client.GetFromJsonAsync<List<UniversityResponse>>(
            "/api/universities", JsonOptions);
        universities.Should().NotBeNull().And.ContainSingle(u => u.Acronym == "UTP");

        var utpId = universities![0].Id;
        var campuses = await client.GetFromJsonAsync<List<CampusResponse>>(
            $"/api/universities/{utpId}/campuses", JsonOptions);
        campuses.Should().NotBeNull().And.HaveCount(3);

        var limaCentro = campuses!.First(c => c.Name == "Lima Centro");
        var meetingPoints = await client.GetFromJsonAsync<List<MeetingPointResponse>>(
            $"/api/campuses/{limaCentro.Id}/meeting-points", JsonOptions);
        meetingPoints.Should().NotBeNull().And.HaveCountGreaterThanOrEqualTo(2);

        var academicCategories = await client.GetFromJsonAsync<List<CategoryResponse>>(
            "/api/categories?type=Academic", JsonOptions);
        academicCategories.Should().NotBeNull().And.OnlyContain(c => c.Type == CategoryType.Academic);
    }

    [Fact]
    public async Task ListCampuses_ForUnknownUniversity_ShouldReturnEmptyList()
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.GetAsync($"/api/universities/{Guid.CreateVersion7()}/campuses");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<CampusResponse>>(JsonOptions);
        items.Should().BeEmpty();
    }
}

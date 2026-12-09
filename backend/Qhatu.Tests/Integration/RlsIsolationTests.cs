using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class RlsIsolationTests(QhatuTestFixture fixture)
{
    [Fact]
    public async Task QueryCampuses_WithoutTenantContext_ShouldReturnZeroRows()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QhatuDbContext>();

        await using var tx = await db.Database.BeginTransactionAsync();
        var count = await db.Campuses.AsNoTracking().CountAsync();
        await tx.CommitAsync();

        count.Should().Be(0);
    }

    [Fact]
    public async Task QueryCampuses_WithOtherUniversityId_ShouldReturnZeroRows()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<QhatuDbContext>();

        using var _ = tenantContext.BeginScope(Guid.CreateVersion7());
        await using var tx = await db.Database.BeginTransactionAsync();
        var count = await db.Campuses.AsNoTracking().CountAsync();
        await tx.CommitAsync();

        count.Should().Be(0);
    }

    [Fact]
    public async Task QueryCampuses_WithUtpUniversityId_ShouldReturnSeededCampuses()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<QhatuDbContext>();

        using var _ = tenantContext.BeginScope(QhatuTestFixture.UtpUniversityId);
        await using var tx = await db.Database.BeginTransactionAsync();
        var campuses = await db.Campuses
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();
        await tx.CommitAsync();

        campuses.Should().Equal("Arequipa", "Lima Centro", "Lima Norte");
    }
}

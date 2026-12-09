using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class RlsIsolationTests(QhatuTestFixture fixture)
{
    private static readonly string[] ProtectedTables =
    [
        "campuses",
        "meeting_points",
        "student_profiles",
        "products",
        "favorites",
        "seller_availabilities",
        "orders",
        "order_status_history",
        "appointments",
        "user_penalties"
    ];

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

    [Fact]
    public async Task ST02_AllTenProtectedTables_ShouldHaveForceRowLevelSecurityInPgCatalog()
    {
        await using var conn = new NpgsqlConnection(fixture.AppConnectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand("""
            SELECT c.relname, c.relrowsecurity, c.relforcerowsecurity
            FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'public'
              AND c.relname = ANY(@tables)
            ORDER BY c.relname;
            """, conn);
        cmd.Parameters.AddWithValue("tables", ProtectedTables);

        var results = new Dictionary<string, (bool Rls, bool ForceRls)>(StringComparer.Ordinal);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results[reader.GetString(0)] = (reader.GetBoolean(1), reader.GetBoolean(2));
        }

        results.Keys.Should().BeEquivalentTo(ProtectedTables);
        foreach (var table in ProtectedTables)
        {
            results[table].Should().Be((true, true), $"la tabla {table} debe tener ENABLE + FORCE ROW LEVEL SECURITY");
        }
    }

    [Fact]
    public async Task ST02_AllTenProtectedTables_WithoutTenantContext_ShouldReturnZeroRows()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QhatuDbContext>();

        await AssertAllProtectedTablesReturnZeroRowsAsync(db);
    }

    [Fact]
    public async Task ST02_AllTenProtectedTables_WithOtherUniversityId_ShouldReturnZeroRows()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<QhatuDbContext>();

        using var _ = tenantContext.BeginScope(Guid.CreateVersion7());
        await AssertAllProtectedTablesReturnZeroRowsAsync(db);
    }

    private static async Task AssertAllProtectedTablesReturnZeroRowsAsync(QhatuDbContext db)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        (await db.Campuses.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.MeetingPoints.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.StudentProfiles.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.Products.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.Favorites.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.SellerAvailabilities.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.Orders.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.OrderStatusHistories.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.Appointments.AsNoTracking().CountAsync()).Should().Be(0);
        (await db.UserPenalties.AsNoTracking().CountAsync()).Should().Be(0);

        await tx.CommitAsync();
    }
}

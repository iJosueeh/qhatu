using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Qhatu.Api.Infrastructure.Data;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class StatementTimeoutTests(QhatuTestFixture fixture)
{
    [Fact]
    public async Task IT08_QueryExceeding5Seconds_ShouldAbortWithSqlState57014AndReturn504ProblemDetails()
    {
        using var factory = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IStartupFilter, PgSleepTestStartupFilter>();
            });
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/__test/pg-sleep");

        response.StatusCode.Should().Be(HttpStatusCode.GatewayTimeout);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(504);
        ((JsonElement)problem.Extensions["errorCode"]!).GetString().Should().Be("DATABASE_TIMEOUT");
    }

    private sealed class PgSleepTestStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                next(app);

                app.Map("/__test/pg-sleep", branch =>
                {
                    branch.Run(async context =>
                    {
                        var txRunner = context.RequestServices.GetRequiredService<ITenantTransactionRunner>();
                        var db = context.RequestServices.GetRequiredService<QhatuDbContext>();

                        await txRunner.ExecuteAsync(QhatuTestFixture.UtpUniversityId, async ct =>
                        {
                            await db.Database.ExecuteSqlRawAsync("SELECT pg_sleep(6);", ct);
                        }, context.RequestAborted);
                    });
                });
            };
    }
}

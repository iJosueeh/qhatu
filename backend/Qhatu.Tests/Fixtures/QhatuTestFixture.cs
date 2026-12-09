using System.Collections.Concurrent;
using DotNet.Testcontainers.Builders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Qhatu.Api.Infrastructure.Email;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace Qhatu.Tests.Fixtures;

/// <summary>Fixture compartida que levanta PostgreSQL 17 y Redis 7 reales con esquema y seed UTP.</summary>
public sealed class QhatuTestFixture : IAsyncLifetime
{
    /// <summary>UUID de la Universidad Tecnológica del Perú (seed 002_seed_utp.sql).</summary>
    public static readonly Guid UtpUniversityId = Guid.Parse("01930000-0000-7000-8000-000000000001");

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("qhatu_db")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("redis-cli", "ping"))
        .Build();

    private WebApplicationFactory<Program>? _factory;

    /// <summary>Cadena de conexión usando el rol restringido `qhatu_app` (sin BYPASSRLS).</summary>
    public string AppConnectionString { get; private set; } = string.Empty;

    /// <summary>Cadena de conexión de Redis.</summary>
    public string RedisConnectionString { get; private set; } = string.Empty;

    /// <summary>Factory HTTP configurada contra los contenedores de prueba.</summary>
    public WebApplicationFactory<Program> Factory =>
        _factory ?? throw new InvalidOperationException("El fixture no ha sido inicializado.");

    /// <summary>Captura de tokens de correo emitidos durante pruebas de integración.</summary>
    public CapturingEmailSender EmailSender { get; } = new();

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        var adminConnectionString = _postgres.GetConnectionString();
        await ApplySqlScriptsAsync(adminConnectionString);

        var connBuilder = new NpgsqlConnectionStringBuilder(adminConnectionString)
        {
            Username = "qhatu_app",
            Password = "qhatu_dev_pass",
            MaxPoolSize = 15,
            MaxAutoPrepare = 0
        };
        AppConnectionString = connBuilder.ConnectionString;
        RedisConnectionString = _redis.GetConnectionString();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = AppConnectionString,
                        ["Redis:ConnectionString"] = RedisConnectionString,
                        ["RateLimiting:PermitMultiplier"] = "100"
                    });
                });
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IEmailSender>();
                    services.AddSingleton<IEmailSender>(EmailSender);
                });
            });
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }

    private static async Task ApplySqlScriptsAsync(string adminConnectionString)
    {
        var repoRoot = FindRepoRoot();
        var schemaSql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "docs", "sql", "001_schema_qhatu.sql"));
        var seedSql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "docs", "sql", "002_seed_utp.sql"));

        await using var conn = new NpgsqlConnection(adminConnectionString);
        await conn.OpenAsync();

        await using (var schemaCmd = new NpgsqlCommand(schemaSql, conn))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        await using (var seedCmd = new NpgsqlCommand(seedSql, conn))
        {
            await seedCmd.ExecuteNonQueryAsync();
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "GEMINI.md")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró la raíz del repositorio Qhatu (GEMINI.md).");
    }
}

/// <summary>Colección xUnit para compartir los contenedores PostgreSQL 17 y Redis 7.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresRedisCollection : ICollectionFixture<QhatuTestFixture>
{
    /// <summary>Nombre de la colección.</summary>
    public const string Name = "PostgresRedis";
}

/// <summary>Implementación de prueba de <see cref="IEmailSender"/> que captura tokens enviados.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    public ConcurrentDictionary<string, string> VerificationTokens { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, string> ResetTokens { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task SendEmailVerificationAsync(string toEmail, string verificationToken, CancellationToken ct)
    {
        VerificationTokens[toEmail] = verificationToken;
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string toEmail, string resetToken, CancellationToken ct)
    {
        ResetTokens[toEmail] = resetToken;
        return Task.CompletedTask;
    }
}

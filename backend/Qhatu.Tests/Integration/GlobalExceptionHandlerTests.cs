using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Middleware;

namespace Qhatu.Tests.Integration;

public sealed class GlobalExceptionHandlerTests
{
    [Theory]
    [InlineData(typeof(ValidationDomainException), 422, "RULE_ERROR")]
    [InlineData(typeof(ConflictException), 409, "CONFLICT_ERROR")]
    [InlineData(typeof(ForbiddenException), 403, "FORBIDDEN_ERROR")]
    [InlineData(typeof(NotFoundException), 404, "NOT_FOUND")]
    [InlineData(typeof(DomainException), 400, "DOMAIN_ERROR")]
    [InlineData(typeof(ExternalServiceException), 502, "EXTERNAL_ERROR")]
    public async Task TryHandleAsync_ShouldMapDomainExceptionsToRfc9457(
        Type exceptionType,
        int expectedStatus,
        string errorCode)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, errorCode, "Mensaje seguro")!;
        var (status, problem) = await ExecuteHandlerAsync(exception, Environments.Production);

        status.Should().Be(expectedStatus);
        problem.Status.Should().Be(expectedStatus);
        problem.Extensions["errorCode"]!.ToString().Should().Be(errorCode);
        problem.Detail.Should().Be("Mensaje seguro");
    }

    [Fact]
    public async Task TryHandleAsync_ShouldMapDbUpdateConcurrencyExceptionTo409()
    {
        var (status, problem) = await ExecuteHandlerAsync(
            new DbUpdateConcurrencyException("xmin mismatch"),
            Environments.Production);

        status.Should().Be(StatusCodes.Status409Conflict);
        problem.Extensions["errorCode"]!.ToString().Should().Be("CONCURRENCY_CONFLICT");
    }

    [Theory]
    [InlineData("23P01", "ex_appointments_no_seller_overlap", 409, "APPOINTMENT_OVERLAP")]
    [InlineData("23P01", "ex_seller_availabilities_no_overlap", 409, "AVAILABILITY_OVERLAP")]
    [InlineData("23505", "uq_users_institutional_email", 409, "EMAIL_ALREADY_REGISTERED")]
    [InlineData("23505", "uq_student_profiles_univ_code", 409, "STUDENT_CODE_ALREADY_REGISTERED")]
    [InlineData("57014", null, 504, "DATABASE_TIMEOUT")]
    public async Task TryHandleAsync_ShouldMapPostgresErrorsToRfc9457(
        string sqlState,
        string? constraintName,
        int expectedStatus,
        string expectedCode)
    {
        var pgEx = new PostgresException(
            "pg error",
            "ERROR",
            "ERROR",
            sqlState,
            constraintName: constraintName);

        var (status, problem) = await ExecuteHandlerAsync(pgEx, Environments.Production);

        status.Should().Be(expectedStatus);
        problem.Extensions["errorCode"]!.ToString().Should().Be(expectedCode);
    }

    [Fact]
    public async Task TryHandleAsync_ShouldRedactUnhandledExceptionsInProduction()
    {
        var secretMessage = "SELECT * FROM users WHERE password_hash = 'leak'";
        var (status, problem) = await ExecuteHandlerAsync(
            new InvalidOperationException(secretMessage),
            Environments.Production);

        status.Should().Be(StatusCodes.Status500InternalServerError);
        problem.Extensions["errorCode"]!.ToString().Should().Be("INTERNAL_SERVER_ERROR");
        problem.Detail.Should().NotContain(secretMessage);
        problem.Extensions.Should().ContainKey("traceId");
        problem.Extensions.Should().ContainKey("correlationId");
    }

    private static async Task<(int StatusCode, ProblemDetails Problem)> ExecuteHandlerAsync(
        Exception exception,
        string environmentName)
    {
        var handler = new GlobalExceptionHandler(
            new StubHostEnvironment(environmentName),
            NullLogger<GlobalExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Path = "/api/test";
        context.Items[CorrelationIdMiddleware.ItemKey] = "corr-123";
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);
        handled.Should().BeTrue();

        context.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(context.Response.Body);
        problem.Should().NotBeNull();

        return (context.Response.StatusCode, problem!);
    }

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Qhatu.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

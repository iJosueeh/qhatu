using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Features.Orders.UseCases;

namespace Qhatu.Api.Features.Orders.Endpoints;

/// <summary>Crea un pedido contraentrega single-seller/campus desde el carrito con cita 1:1.</summary>
public sealed class CreateOrder : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost("/api/orders", HandleAsync)
            .WithTags("Orders")
            .WithName("CreateOrder")
            .WithSummary("Confirma un pedido contraentrega descontando stock atómicamente")
            .RequireAuthorization(AuthExtensions.VerifiedStudentPolicy)
            .RequireRateLimiting(RateLimitingExtensions.OrderCreate);

    private static async Task<Results<Created<OrderDetailResponse>, UnauthorizedHttpResult>> HandleAsync(
        CreateOrderRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        ICreateOrderUseCase useCase,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var created = await useCase.ExecuteAsync(
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            request,
            ct);

        return TypedResults.Created($"/api/orders/{created.Id}", created);
    }
}
